using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AuraComNext;

/// <summary>
/// 오라컴과 동일: <c>ijl15.dll</c> (Intel JPEG Library 1.5)로 320×240 JPEG 저장.
/// </summary>
public static class AuraComIjlJpeg
{
    private const int IjlOk = 0;
    private const int IjlBgr = 2;
    private const int IjlYcbcr = 3;
    private const int Ijl411 = 1;
    private const int IjlJfileWriteWholeImage = 8;
    private const int JpegCoreAllocBytes = 65536;

    // JPEG_CORE_PROPERTIES field offsets — AuraCom/AURIC are x86 (IntPtr=4)
    private const int OffDibBytes = 4;
    private const int OffDibWidth = 8;
    private const int OffDibHeight = 12;
    private const int OffDibPadBytes = 16;
    private const int OffDibChannels = 20;
    private const int OffDibColor = 24;
    private const int OffDibSubsampling = 28;
    private const int OffJpgFile = 32;
    private const int OffJpgSizeBytes = 40;
    private const int OffJpgWidth = 44;
    private const int OffJpgHeight = 48;
    private const int OffJpgChannels = 52;
    private const int OffJpgColor = 56;
    private const int OffJpgSubsampling = 60;
    private const int OffCconversion = 72;
    private const int OffUpsampling = 76;
    private const int OffJquality = 80;

    private static readonly object Lock = new();
    private static bool _resolved;
    private static IntPtr _module = IntPtr.Zero;
    private static IjlInitDelegate? _ijlInit;
    private static IjlFreeDelegate? _ijlFree;
    private static IjlWriteDelegate? _ijlWrite;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibrary(string lpFileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int IjlInitDelegate(IntPtr jcprops);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int IjlFreeDelegate(IntPtr jcprops);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int IjlWriteDelegate(IntPtr jcprops, int iotype);

    /// <summary>캡처 비트맵을 오라컴 Data와 같은 확장자 없는 JPEG로 저장.</summary>
    public static bool Save(string path, Bitmap source, out string? error)
    {
        error = null;
        if (source == null)
        {
            error = "캡처 이미지가 없습니다.";
            return false;
        }

        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using var sized = EnsureSize(source, AuraComVideoCapture.Width, AuraComVideoCapture.Height);
            if (TrySaveWithIjl(path, sized, out error))
                return true;

            // IJL 실패 시에만 동일 캡처 프레임을 GDI+로 저장 (뱅크 대체 금지)
            SaveWithGdiPlus(path, sized);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static Bitmap EnsureSize(Bitmap src, int w, int h)
    {
        if (src.Width == w && src.Height == h &&
            src.PixelFormat == PixelFormat.Format24bppRgb)
            return (Bitmap)src.Clone();

        var dst = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(dst);
        g.Clear(Color.Black);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, 0, 0, w, h);
        return dst;
    }

    private static void SaveWithGdiPlus(string path, Bitmap bmp)
    {
        ImageCodecInfo? jpeg = null;
        foreach (var c in ImageCodecInfo.GetImageEncoders())
        {
            if (c.FormatID == ImageFormat.Jpeg.Guid) { jpeg = c; break; }
        }
        if (jpeg == null)
        {
            bmp.Save(path, ImageFormat.Jpeg);
            return;
        }
        using var ep = new EncoderParameters(1);
        ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 75L); // IJL 기본 jquality=75
        bmp.Save(path, jpeg, ep);
    }

    private static bool TrySaveWithIjl(string path, Bitmap bmp, out string? error)
    {
        error = null;
        if (!EnsureIjlLoaded(out error))
            return false;

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var bd = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        IntPtr jc = IntPtr.Zero;
        IntPtr pathAnsi = IntPtr.Zero;
        IntPtr dibCopy = IntPtr.Zero;
        try
        {
            int stride = Math.Abs(bd.Stride);
            int byteCount = stride * bmp.Height;
            dibCopy = Marshal.AllocHGlobal(byteCount);
            // top-down → copy as-is; IJL DIBHeight > 0 = top-down
            CopyBitmapRows(bd.Scan0, dibCopy, bmp.Height, stride, bd.Stride < 0);

            pathAnsi = Marshal.StringToHGlobalAnsi(path);
            jc = Marshal.AllocHGlobal(JpegCoreAllocBytes);
            ZeroMemory(jc, JpegCoreAllocBytes);

            int init = _ijlInit!(jc);
            if (init != IjlOk)
            {
                error = "ijlInit 실패: " + init;
                return false;
            }

            int pad = stride - bmp.Width * 3;
            Marshal.WriteIntPtr(jc, OffDibBytes, dibCopy);
            Marshal.WriteInt32(jc, OffDibWidth, bmp.Width);
            Marshal.WriteInt32(jc, OffDibHeight, bmp.Height); // top-down
            Marshal.WriteInt32(jc, OffDibPadBytes, Math.Max(0, pad));
            Marshal.WriteInt32(jc, OffDibChannels, 3);
            Marshal.WriteInt32(jc, OffDibColor, IjlBgr);
            Marshal.WriteInt32(jc, OffDibSubsampling, 0); // IJL_NONE
            Marshal.WriteIntPtr(jc, OffJpgFile, pathAnsi);
            Marshal.WriteInt32(jc, OffJpgSizeBytes, bmp.Width * bmp.Height * 3);
            Marshal.WriteInt32(jc, OffJpgWidth, bmp.Width);
            Marshal.WriteInt32(jc, OffJpgHeight, bmp.Height);
            Marshal.WriteInt32(jc, OffJpgChannels, 3);
            Marshal.WriteInt32(jc, OffJpgColor, IjlYcbcr);
            Marshal.WriteInt32(jc, OffJpgSubsampling, Ijl411);
            Marshal.WriteInt32(jc, OffCconversion, 1);
            Marshal.WriteInt32(jc, OffUpsampling, 1);
            Marshal.WriteInt32(jc, OffJquality, 75);

            int wr = _ijlWrite!(jc, IjlJfileWriteWholeImage);
            _ijlFree!(jc);

            if (wr != IjlOk)
            {
                error = "ijlWrite 실패: " + wr;
                return false;
            }

            if (!File.Exists(path) || new FileInfo(path).Length < 100)
            {
                error = "ijlWrite 후 JPEG 파일이 비었습니다.";
                return false;
            }

            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
        finally
        {
            bmp.UnlockBits(bd);
            if (jc != IntPtr.Zero) Marshal.FreeHGlobal(jc);
            if (pathAnsi != IntPtr.Zero) Marshal.FreeHGlobal(pathAnsi);
            if (dibCopy != IntPtr.Zero) Marshal.FreeHGlobal(dibCopy);
        }
    }

    private static void CopyBitmapRows(IntPtr src, IntPtr dst, int height, int strideAbs, bool bottomUpSrc)
    {
        if (!bottomUpSrc)
        {
            int total = strideAbs * height;
            var all = new byte[total];
            Marshal.Copy(src, all, 0, total);
            Marshal.Copy(all, 0, dst, total);
            return;
        }

        // bottom-up source → flip to top-down for IJL
        var row = new byte[strideAbs];
        for (int y = 0; y < height; y++)
        {
            IntPtr s = IntPtr.Add(src, (height - 1 - y) * strideAbs);
            IntPtr d = IntPtr.Add(dst, y * strideAbs);
            Marshal.Copy(s, row, 0, strideAbs);
            Marshal.Copy(row, 0, d, strideAbs);
        }
    }

    private static void ZeroMemory(IntPtr ptr, int size)
    {
        for (int i = 0; i < size; i++)
            Marshal.WriteByte(ptr, i, 0);
    }

    private static bool EnsureIjlLoaded(out string? error)
    {
        error = null;
        lock (Lock)
        {
            if (_resolved)
            {
                if (_ijlWrite == null)
                {
                    error = "ijl15.dll 로드 실패";
                    return false;
                }
                return true;
            }

            _resolved = true;
            foreach (var cand in EnumerateIjlPaths())
            {
                if (!File.Exists(cand)) continue;
                var h = LoadLibrary(cand);
                if (h == IntPtr.Zero) continue;

                var pInit = GetProcAddress(h, "ijlInit");
                var pFree = GetProcAddress(h, "ijlFree");
                var pWrite = GetProcAddress(h, "ijlWrite");
                if (pInit == IntPtr.Zero || pFree == IntPtr.Zero || pWrite == IntPtr.Zero)
                    continue;

                _module = h;
                _ijlInit = Marshal.GetDelegateForFunctionPointer<IjlInitDelegate>(pInit);
                _ijlFree = Marshal.GetDelegateForFunctionPointer<IjlFreeDelegate>(pFree);
                _ijlWrite = Marshal.GetDelegateForFunctionPointer<IjlWriteDelegate>(pWrite);
                return true;
            }

            error = "ijl15.dll을 찾을 수 없습니다 (C:\\AuraCom\\ijl15.dll 또는 앱 폴더).";
            return false;
        }
    }

    public static IEnumerable<string> EnumerateIjlPaths()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        yield return Path.Combine(baseDir, "ijl15.dll");
        yield return Path.Combine(baseDir, "Native", "ijl15.dll");
        yield return @"C:\AuraCom\ijl15.dll";
        yield return Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Native", "ijl15.dll"));
    }

    public static bool IsIjlAvailable()
    {
        return EnsureIjlLoaded(out _);
    }

    public static string DescribeStatus()
    {
        if (!EnsureIjlLoaded(out var err))
            return err ?? "ijl15 unavailable";
        return "ijl15.dll ready (ijlWrite)";
    }
}
