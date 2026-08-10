using System.IO.Ports;
using System.IO;

namespace AuraComNext;

/// <summary>
/// 센서 측정용 시리얼 추상화 — .NET <see cref="SerialPort"/> 또는 CH340 Win32 폴백.
/// </summary>
public sealed class SensorSerialPort : IDisposable
{
    private readonly SerialPort? _net;
    private readonly AuraComNativeSerialPort? _native;
    private bool _disposed;

    private SensorSerialPort(SerialPort net)
    {
        _net = net;
    }

    private SensorSerialPort(AuraComNativeSerialPort native)
    {
        _native = native;
    }

    public bool IsOpen =>
        _net?.IsOpen == true || _native?.IsOpen == true;

    /// <summary>실제 사용된 백엔드 (진단 표시용).</summary>
    public string Backend => _native != null ? "Win32" : "SerialPort";

    public static SensorSerialPort Open(
        string portName,
        int readTimeoutMs = 500,
        int writeTimeoutMs = 2000,
        int settleMs = 200)
    {
        var raw = SerialPortCatalog.ExtractComName(portName);
        var preferNative = SerialPortCatalog.IsCh340Family(raw);

        Exception? netEx = null;

        // CH340: .NET Open이 SetCommState에서 거의 항상 실패 → Win32 우선
        if (!preferNative)
        {
            try
            {
                return OpenNet(raw, readTimeoutMs, writeTimeoutMs, settleMs);
            }
            catch (Exception ex)
            {
                netEx = ex;
                if (!IsDeviceNotFunctioning(ex))
                    throw;
            }
        }

        try
        {
            var native = AuraComNativeSerialPort.Open(
                raw, AuraComSensorProtocol.BaudRate, readTimeoutMs, writeTimeoutMs, settleMs);
            return new SensorSerialPort(native);
        }
        catch (Exception nativeEx)
        {
            if (preferNative)
            {
                // Win32도 실패하면 .NET 한 번 더 (드라이버/케이블 상태 따라 반대가 되는 경우)
                try
                {
                    return OpenNet(raw, readTimeoutMs, writeTimeoutMs, settleMs);
                }
                catch (Exception net2)
                {
                    throw new IOException(
                        AuraComSensorProtocol.FormatPortOpenError(net2, raw) +
                        "\n(Win32: " + nativeEx.Message + ")",
                        nativeEx);
                }
            }

            throw new IOException(
                AuraComSensorProtocol.FormatPortOpenError(netEx ?? nativeEx, raw) +
                "\n(Win32 fallback: " + nativeEx.Message + ")",
                nativeEx);
        }
    }

    private static SensorSerialPort OpenNet(
        string raw, int readTimeoutMs, int writeTimeoutMs, int settleMs)
    {
        var isBt = SerialPortCatalog.IsBluetoothSerialPort(raw);
        if (isBt)
        {
            if (readTimeoutMs < 1500) readTimeoutMs = 1500;
            if (writeTimeoutMs < 5000) writeTimeoutMs = 5000;
            if (settleMs < 600) settleMs = 600;
        }

        var port = new SerialPort(raw, AuraComSensorProtocol.BaudRate, Parity.None, 8, StopBits.One)
        {
            ReadTimeout = readTimeoutMs,
            WriteTimeout = writeTimeoutMs,
            NewLine = "\r\n",
            Encoding = System.Text.Encoding.ASCII,
            Handshake = Handshake.None,
            DtrEnable = false,
            RtsEnable = false
        };

        Exception? last = null;
        int attempts = isBt ? 3 : 2;
        for (int attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                port.Open();
                if (!isBt)
                {
                    try
                    {
                        port.DtrEnable = true;
                        port.RtsEnable = true;
                    }
                    catch { /* CH340: ignore */ }
                }

                if (settleMs > 0)
                    Thread.Sleep(settleMs);
                return new SensorSerialPort(port);
            }
            catch (Exception ex)
            {
                last = ex;
                try { if (port.IsOpen) port.Close(); } catch { /* ignore */ }
                if (attempt < attempts)
                    Thread.Sleep(isBt ? 500 : 250);
            }
        }

        port.Dispose();
        throw last ?? new IOException("Serial port open failed: " + raw);
    }

    public static bool IsDeviceNotFunctioning(Exception ex)
    {
        var msg = ex.Message ?? "";
        return msg.Contains("작동하지", StringComparison.Ordinal) ||
               msg.Contains("기능을 하지", StringComparison.Ordinal) ||
               msg.Contains("not functioning", StringComparison.OrdinalIgnoreCase) ||
               msg.Contains("device attached to the system is not functioning", StringComparison.OrdinalIgnoreCase) ||
               msg.Contains("SetCommState", StringComparison.OrdinalIgnoreCase) ||
               (ex is IOException && (ex.HResult & 0xFFFF) == 31);
    }

    public void DiscardInBuffer()
    {
        if (_net != null) _net.DiscardInBuffer();
        else _native?.DiscardInBuffer();
    }

    public void DiscardOutBuffer()
    {
        if (_net != null) _net.DiscardOutBuffer();
        else _native?.DiscardOutBuffer();
    }

    public void Write(byte[] buffer, int offset, int count)
    {
        if (_net != null) _net.Write(buffer, offset, count);
        else _native!.Write(buffer, offset, count);
    }

    public int ReadByte()
    {
        if (_net != null) return _net.ReadByte();
        return _native!.ReadByte();
    }

    public void Close()
    {
        try { _net?.Close(); } catch { /* ignore */ }
        try { _native?.Close(); } catch { /* ignore */ }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _net?.Dispose(); } catch { /* ignore */ }
        try { _native?.Dispose(); } catch { /* ignore */ }
    }
}
