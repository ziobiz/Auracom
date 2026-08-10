using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AuraComNext;

/// <summary>
/// CH340 등에서 <see cref="System.IO.Ports.SerialPort.Open"/> 이
/// 「장치에 부착된 장치가 작동하지 않습니다」(ERROR_GEN_FAILURE)로 실패할 때 쓰는 Win32 시리얼.
/// CreateFile(\\.\COMn) + ReadFile/WriteFile. SetCommState는 드라이버가 거절하면 생략.
/// </summary>
public sealed class AuraComNativeSerialPort : IDisposable
{
    private SafeFileHandle? _handle;
    private int _readTimeoutMs = 500;
    private int _writeTimeoutMs = 2000;
    private bool _disposed;

    public bool IsOpen => _handle is { IsInvalid: false, IsClosed: false };

    public static AuraComNativeSerialPort Open(
        string portName,
        int baudRate = 9600,
        int readTimeoutMs = 500,
        int writeTimeoutMs = 2000,
        int settleMs = 150)
    {
        var name = AuraComSensorProtocol.NormalizePortName(portName);
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Invalid COM port", nameof(portName));

        var path = @"\\.\" + name;
        var handle = CreateFile(
            path,
            GenericRead | GenericWrite,
            0,
            IntPtr.Zero,
            OpenExisting,
            FileAttributeNormal,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            int err = Marshal.GetLastWin32Error();
            throw new IOException(
                $"Win32 CreateFile({path}) failed: {new Win32Exception(err).Message}",
                new Win32Exception(err));
        }

        var port = new AuraComNativeSerialPort
        {
            _handle = handle,
            _readTimeoutMs = Math.Max(50, readTimeoutMs),
            _writeTimeoutMs = Math.Max(200, writeTimeoutMs)
        };

        try
        {
            port.TryConfigure(baudRate);
            port.ApplyTimeouts();
            try
            {
                EscapeCommFunction(handle, SetDtr);
                EscapeCommFunction(handle, SetRts);
            }
            catch { /* CH340: Escape 실패 무시 */ }

            PurgeComm(handle, PurgeAll);
            if (settleMs > 0)
                Thread.Sleep(settleMs);
            return port;
        }
        catch
        {
            port.Dispose();
            throw;
        }
    }

    private void TryConfigure(int baudRate)
    {
        if (_handle == null || _handle.IsInvalid) return;

        var dcb = new Dcb { DCBlength = (uint)Marshal.SizeOf<Dcb>() };
        if (!GetCommState(_handle, ref dcb))
            return;

        // 이미 9600 8N1이면 SetCommState를 건드리지 않음 (CH340가 ERROR_GEN_FAILURE로 거절하는 경우 많음)
        bool alreadyOk =
            dcb.BaudRate == (uint)baudRate &&
            dcb.ByteSize == 8 &&
            dcb.Parity == 0 &&
            dcb.StopBits == 0;

        if (alreadyOk)
            return;

        dcb.BaudRate = (uint)baudRate;
        dcb.ByteSize = 8;
        dcb.Parity = 0;
        dcb.StopBits = 0;
        // Flags는 드라이버 값 유지 — DTR/RTS는 EscapeCommFunction으로만

        if (!SetCommState(_handle, ref dcb))
        {
            // CH340: SetCommState 실패해도 CreateFile+Read/Write는 동작하는 경우가 있음
            int err = Marshal.GetLastWin32Error();
            System.Diagnostics.Debug.WriteLine(
                $"[AuraComNativeSerial] SetCommState skipped/failed ({err}): {new Win32Exception(err).Message}");
        }
    }

    private void ApplyTimeouts()
    {
        if (_handle == null || _handle.IsInvalid) return;
        var t = new CommTimeouts
        {
            // MAXDWORD interval + constant = per-read timeout semantics
            ReadIntervalTimeout = 0xFFFFFFFF,
            ReadTotalTimeoutMultiplier = 0,
            ReadTotalTimeoutConstant = (uint)Math.Max(1, _readTimeoutMs),
            WriteTotalTimeoutMultiplier = 0,
            WriteTotalTimeoutConstant = (uint)Math.Max(1, _writeTimeoutMs)
        };
        SetCommTimeouts(_handle, ref t);
    }

    public void DiscardInBuffer()
    {
        if (_handle == null || _handle.IsInvalid) return;
        PurgeComm(_handle, PurgeRxAbort | PurgeRxClear);
    }

    public void DiscardOutBuffer()
    {
        if (_handle == null || _handle.IsInvalid) return;
        PurgeComm(_handle, PurgeTxAbort | PurgeTxClear);
    }

    public void Write(byte[] buffer, int offset, int count)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_handle == null || _handle.IsInvalid)
            throw new InvalidOperationException("Port not open");
        if (buffer == null) throw new ArgumentNullException(nameof(buffer));
        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new ArgumentOutOfRangeException(nameof(count));

        if (count == 0) return;
        var slice = offset == 0 && count == buffer.Length
            ? buffer
            : buffer.AsSpan(offset, count).ToArray();

        if (!WriteFile(_handle, slice, slice.Length, out int written, IntPtr.Zero))
        {
            int err = Marshal.GetLastWin32Error();
            throw new IOException("WriteFile failed: " + new Win32Exception(err).Message, new Win32Exception(err));
        }

        if (written != slice.Length)
            throw new IOException($"WriteFile partial write ({written}/{slice.Length})");
    }

    /// <summary>1바이트 읽기. 타임아웃 시 <see cref="TimeoutException"/>.</summary>
    public int ReadByte()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_handle == null || _handle.IsInvalid)
            throw new InvalidOperationException("Port not open");

        var buf = new byte[1];
        if (!ReadFile(_handle, buf, 1, out int read, IntPtr.Zero))
        {
            int err = Marshal.GetLastWin32Error();
            // ERROR_TIMEOUT / ERROR_IO_PENDING 계열은 타임아웃으로 취급
            if (err == 0 || err == 121 /* ERROR_SEM_TIMEOUT */ || err == 995)
                throw new TimeoutException();
            throw new IOException("ReadFile failed: " + new Win32Exception(err).Message, new Win32Exception(err));
        }

        if (read == 0)
            throw new TimeoutException();
        return buf[0];
    }

    public void Close() => Dispose();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (_handle is { IsInvalid: false })
            {
                try { PurgeComm(_handle, PurgeAll); } catch { /* ignore */ }
                _handle.Dispose();
            }
        }
        catch { /* ignore */ }
        _handle = null;
    }

    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint FileAttributeNormal = 0x80;
    private const uint SetDtr = 5;
    private const uint SetRts = 3;
    private const uint PurgeTxAbort = 0x0001;
    private const uint PurgeRxAbort = 0x0002;
    private const uint PurgeTxClear = 0x0004;
    private const uint PurgeRxClear = 0x0008;
    private const uint PurgeAll = PurgeTxAbort | PurgeRxAbort | PurgeTxClear | PurgeRxClear;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes,
        uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetCommState(SafeFileHandle hFile, ref Dcb lpDCB);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetCommState(SafeFileHandle hFile, ref Dcb lpDCB);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetCommTimeouts(SafeFileHandle hFile, ref CommTimeouts lpCommTimeouts);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool EscapeCommFunction(SafeFileHandle hFile, uint dwFunc);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(
        SafeFileHandle hFile, byte[] lpBuffer, int nNumberOfBytesToWrite,
        out int lpNumberOfBytesWritten, IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(
        SafeFileHandle hFile, byte[] lpBuffer, int nNumberOfBytesToRead,
        out int lpNumberOfBytesRead, IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PurgeComm(SafeFileHandle hFile, uint dwFlags);

    [StructLayout(LayoutKind.Sequential)]
    private struct Dcb
    {
        public uint DCBlength;
        public uint BaudRate;
        public uint Flags;
        public ushort wReserved;
        public ushort XonLim;
        public ushort XoffLim;
        public byte ByteSize;
        public byte Parity;
        public byte StopBits;
        public byte XonChar;
        public byte XoffChar;
        public byte ErrorChar;
        public byte EofChar;
        public byte EvtChar;
        public ushort wReserved1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CommTimeouts
    {
        public uint ReadIntervalTimeout;
        public uint ReadTotalTimeoutMultiplier;
        public uint ReadTotalTimeoutConstant;
        public uint WriteTotalTimeoutMultiplier;
        public uint WriteTotalTimeoutConstant;
    }
}
