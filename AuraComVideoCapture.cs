using System.Runtime.InteropServices;
using System.Text;

namespace AuraComNext;

/// <summary>
/// 오라컴 <c>capturewnd.cpp</c>와 동일: Video for Windows(AVICAP32)로 320×240 프레임 캡처.
/// COLOR/ADATA와 별개로 홀리스틱 JPEG의 픽셀 원본이 됩니다.
/// </summary>
public static class AuraComVideoCapture
{
    public const int Width = 320;
    public const int Height = 240;

    private const int WsChild = 0x40000000;
    private const int WsVisible = 0x10000000;
    private const int WmCapStart = 0x0400; // WM_USER
    private const int WmCapDriverConnect = WmCapStart + 10;
    private const int WmCapDriverDisconnect = WmCapStart + 11;
    private const int WmCapSetPreview = WmCapStart + 50;
    private const int WmCapSetOverlay = WmCapStart + 51;
    private const int WmCapSetPreviewRate = WmCapStart + 52;
    private const int WmCapGrabFrame = WmCapStart + 60;
    private const int WmCapGrabFrameNoStop = WmCapStart + 61;
    private const int WmCapEditCopy = WmCapStart + 30;
    private const int WmCapSetScale = WmCapStart + 53;
    private const int WmUser = 0x0400;

    [DllImport("avicap32.dll", CharSet = CharSet.Ansi)]
    private static extern IntPtr capCreateCaptureWindowA(
        string lpszWindowName, int dwStyle, int x, int y, int nWidth, int nHeight,
        IntPtr hwndParent, int nId);

    [DllImport("avicap32.dll", CharSet = CharSet.Ansi)]
    private static extern bool capGetDriverDescriptionA(
        short wDriverIndex, StringBuilder lpszName, int cbName,
        StringBuilder lpszVer, int cbVer);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    public sealed class DriverInfo
    {
        public short Index { get; init; }
        public string Name { get; init; } = "";
        public string Version { get; init; } = "";
    }

    public static IReadOnlyList<DriverInfo> ListDrivers()
    {
        var list = new List<DriverInfo>();
        for (short i = 0; i < 10; i++)
        {
            var name = new StringBuilder(128);
            var ver = new StringBuilder(128);
            if (!capGetDriverDescriptionA(i, name, name.Capacity, ver, ver.Capacity))
                break;
            list.Add(new DriverInfo { Index = i, Name = name.ToString(), Version = ver.ToString() });
        }
        return list;
    }

    /// <summary>
    /// 오라컴 CaptureDrvIndex에 해당하는 드라이버에서 1프레임을 잡습니다.
    /// 실패 시 null (뱅크 JPEG로 대체하지 않음).
    /// </summary>
    public static Bitmap? GrabFrame(short driverIndex = 0, int width = Width, int height = Height)
    {
        // 숨김 부모 — cap 창이 메시지를 처리할 수 있게
        using var host = new Form
        {
            ShowInTaskbar = false,
            FormBorderStyle = FormBorderStyle.None,
            Opacity = 0,
            Size = new Size(width, height),
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-4000, -4000)
        };
        host.Show();
        host.CreateControl();

        IntPtr cap = IntPtr.Zero;
        try
        {
            cap = capCreateCaptureWindowA(
                "AURIC Capture Window",
                WsChild | WsVisible,
                0, 0, width, height,
                host.Handle,
                0);
            if (cap == IntPtr.Zero)
                return null;

            var ok = SendMessage(cap, WmCapDriverConnect, (IntPtr)driverIndex, IntPtr.Zero);
            if (ok == IntPtr.Zero)
                return null;

            SendMessage(cap, WmCapSetPreviewRate, (IntPtr)66, IntPtr.Zero);
            SendMessage(cap, WmCapSetScale, (IntPtr)1, IntPtr.Zero);
            SendMessage(cap, WmCapSetPreview, (IntPtr)1, IntPtr.Zero);
            SendMessage(cap, WmCapSetOverlay, IntPtr.Zero, IntPtr.Zero);

            // 장치가 프레임을 준비할 시간
            Thread.Sleep(400);
            Application.DoEvents();

            SendMessage(cap, WmCapGrabFrame, IntPtr.Zero, IntPtr.Zero);
            SendMessage(cap, WmCapGrabFrameNoStop, IntPtr.Zero, IntPtr.Zero);
            SendMessage(cap, WmCapEditCopy, IntPtr.Zero, IntPtr.Zero);

            Thread.Sleep(50);
            Application.DoEvents();

            if (!Clipboard.ContainsImage())
                return null;

            using var clip = Clipboard.GetImage();
            if (clip == null) return null;

            var bmp = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(clip, 0, 0, width, height);
            }
            return bmp;
        }
        catch
        {
            return null;
        }
        finally
        {
            try
            {
                if (cap != IntPtr.Zero)
                {
                    SendMessage(cap, WmCapDriverDisconnect, IntPtr.Zero, IntPtr.Zero);
                    DestroyWindow(cap);
                }
            }
            catch { /* ignore */ }
        }
    }

    /// <summary>설정에 저장된 드라이버 인덱스 (오라컴 CaptureDrvIndex).</summary>
    public static short LoadDriverIndex()
    {
        // 1) AURIC 전용 파일
        foreach (var path in EnumerateCaptureConfigPaths())
        {
            try
            {
                if (!File.Exists(path)) continue;
                var t = File.ReadAllText(path).Trim();
                if (short.TryParse(t, out var i) && i >= 0) return i;
            }
            catch { }
        }

        // 2) 오라컴 INI (AuraCom.INI / AuraCom_English.INI) — 동일 PC 설정 공유
        if (TryReadAuraComIniIndex(out var fromIni) && fromIni >= 0)
            return fromIni;

        return 0;
    }

    public static void SaveDriverIndex(short index)
    {
        var text = index.ToString();
        foreach (var path in EnumerateCaptureConfigPaths())
        {
            try
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, text);
            }
            catch { }
        }

        // 오라컴 INI의 CaptureDrvIndex도 같이 맞춤
        foreach (var ini in EnumerateAuraComIniPaths())
            TryWriteAuraComIniIndex(ini, index);
    }

    private static IEnumerable<string> EnumerateCaptureConfigPaths()
    {
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AURIC", "CaptureDrvIndex.txt");
        yield return @"C:\AuraCom\CaptureDrvIndex.txt";
    }

    private static IEnumerable<string> EnumerateAuraComIniPaths()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return Path.Combine(local, "VirtualStore", "Windows", "AuraCom_English.INI");
        yield return Path.Combine(local, "VirtualStore", "Windows", "AuraCom.INI");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "AuraCom_English.INI");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "AuraCom.INI");
    }

    private static bool TryReadAuraComIniIndex(out short index)
    {
        index = 0;
        foreach (var ini in EnumerateAuraComIniPaths())
        {
            try
            {
                if (!File.Exists(ini)) continue;
                foreach (var line in File.ReadAllLines(ini))
                {
                    var t = line.Trim();
                    if (!t.StartsWith("CaptureDrvIndex=", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var v = t.Substring("CaptureDrvIndex=".Length).Trim();
                    if (short.TryParse(v, out var i))
                    {
                        index = i;
                        return true;
                    }
                }
            }
            catch { }
        }
        return false;
    }

    private static void TryWriteAuraComIniIndex(string iniPath, short index)
    {
        try
        {
            if (!File.Exists(iniPath)) return;
            var lines = File.ReadAllLines(iniPath).ToList();
            bool found = false;
            for (int i = 0; i < lines.Count; i++)
            {
                if (!lines[i].TrimStart().StartsWith("CaptureDrvIndex=", StringComparison.OrdinalIgnoreCase))
                    continue;
                lines[i] = "CaptureDrvIndex=" + index;
                found = true;
                break;
            }
            if (!found)
            {
                // [Option] 섹션 아래에 추가
                int opt = lines.FindIndex(l => l.Trim().Equals("[Option]", StringComparison.OrdinalIgnoreCase));
                if (opt >= 0)
                    lines.Insert(opt + 1, "CaptureDrvIndex=" + index);
                else
                    lines.Add("CaptureDrvIndex=" + index);
            }
            File.WriteAllLines(iniPath, lines);
        }
        catch { }
    }
}
