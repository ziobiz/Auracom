using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace AuraComNext;

/// <summary>
/// 카메라 열거·1프레임 캡처.
/// 노트북 등 최신 장치는 WinRT MediaCapture를 쓰고, 실패 시 레거시 VfW(AVICAP32)로 폴백합니다.
/// </summary>
public static class AuraComVideoCapture
{
    public const int Width = 320;
    public const int Height = 240;

    private const int WsChild = 0x40000000;
    private const int WsVisible = 0x10000000;
    private const int WmCapStart = 0x0400;
    private const int WmCapDriverConnect = WmCapStart + 10;
    private const int WmCapDriverDisconnect = WmCapStart + 11;
    private const int WmCapSetPreview = WmCapStart + 50;
    private const int WmCapSetOverlay = WmCapStart + 51;
    private const int WmCapSetPreviewRate = WmCapStart + 52;
    private const int WmCapGrabFrame = WmCapStart + 60;
    private const int WmCapGrabFrameNoStop = WmCapStart + 61;
    private const int WmCapEditCopy = WmCapStart + 30;
    private const int WmCapSetScale = WmCapStart + 53;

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
        /// <summary>WinRT VideoDeviceId. 비어 있으면 VfW 인덱스 캡처.</summary>
        public string DeviceId { get; init; } = "";
    }

    /// <summary>설정 콤보용 — 실제 노트북/USB 카메라 이름 우선.</summary>
    public static IReadOnlyList<DriverInfo> ListDrivers()
    {
        var modern = ListModernCameras();
        if (modern.Count > 0)
            return modern;

        return ListVfwDrivers();
    }

    private static IReadOnlyList<DriverInfo> ListModernCameras()
    {
        var list = new List<DriverInfo>();
        try
        {
            var devices = Await(DeviceInformation.FindAllAsync(DeviceClass.VideoCapture));
            short i = 0;
            foreach (var d in devices)
            {
                var name = string.IsNullOrWhiteSpace(d.Name) ? $"Camera {i}" : d.Name.Trim();
                // IR 전용은 표시만 하고 이름에 표시
                if (IsLikelyIrCamera(name))
                    name += " (IR)";
                list.Add(new DriverInfo
                {
                    Index = i,
                    Name = name,
                    Version = "WinRT",
                    DeviceId = d.Id ?? ""
                });
                i++;
            }
        }
        catch
        {
            /* WinRT 사용 불가 시 VfW 폴백 */
        }

        return list;
    }

    private static IReadOnlyList<DriverInfo> ListVfwDrivers()
    {
        var list = new List<DriverInfo>();
        for (short i = 0; i < 10; i++)
        {
            var name = new StringBuilder(128);
            var ver = new StringBuilder(128);
            if (!capGetDriverDescriptionA(i, name, name.Capacity, ver, ver.Capacity))
                break;
            list.Add(new DriverInfo
            {
                Index = i,
                Name = name.ToString(),
                Version = ver.ToString(),
                DeviceId = ""
            });
        }
        return list;
    }

    private static bool IsLikelyIrCamera(string name)
    {
        return name.Contains("IR", StringComparison.OrdinalIgnoreCase)
               || name.Contains("Infrared", StringComparison.OrdinalIgnoreCase)
               || name.Contains("적외선", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 선택한 캡처 장치에서 1프레임을 잡습니다. 실패 시 null.
    /// </summary>
    public static Bitmap? GrabFrame(short driverIndex = 0, int width = Width, int height = Height, int settleMs = 350)
    {
        if (driverIndex < 0)
            return null;

        var drivers = ListDrivers();
        if (drivers.Count == 0)
            return null;

        var idx = Math.Clamp((int)driverIndex, 0, drivers.Count - 1);
        var info = drivers[idx];

        if (!string.IsNullOrEmpty(info.DeviceId))
        {
            var bmp = GrabFrameModern(info.DeviceId, width, height, settleMs);
            if (bmp != null)
                return bmp;
        }

        // WinRT 실패 또는 VfW 전용 항목
        return GrabFrameVfw((short)idx, width, height, settleMs);
    }

    private static Bitmap? GrabFrameModern(string deviceId, int width, int height, int settleMs)
    {
        try
        {
            // UI(STA)에서 GetResult()하면 WinRT 연속이 UI로 돌아와 교착 → 스레드풀에서 실행
            return Task.Run(() =>
                GrabFrameModernAsync(deviceId, width, height, settleMs)
                    .ConfigureAwait(false).GetAwaiter().GetResult()
            ).ConfigureAwait(false).GetAwaiter().GetResult();
        }
        catch
        {
            return null;
        }
    }

    private static async Task<Bitmap?> GrabFrameModernAsync(string deviceId, int width, int height, int settleMs)
    {
        var settings = new MediaCaptureInitializationSettings
        {
            VideoDeviceId = deviceId,
            StreamingCaptureMode = StreamingCaptureMode.Video,
            PhotoCaptureSource = PhotoCaptureSource.VideoPreview
        };

        using var capture = new MediaCapture();
        await capture.InitializeAsync(settings).AsTask().ConfigureAwait(false);

        var props = ImageEncodingProperties.CreateUncompressed(MediaPixelFormat.Bgra8);
        var lowLag = await capture.PrepareLowLagPhotoCaptureAsync(props).AsTask().ConfigureAwait(false);
        try
        {
            if (settleMs > 0)
                await Task.Delay(settleMs).ConfigureAwait(false);

            var photo = await lowLag.CaptureAsync().AsTask().ConfigureAwait(false);
            using var frame = photo.Frame;
            var software = frame.SoftwareBitmap;
            if (software == null)
                return null;

            using var converted = SoftwareBitmap.Convert(software, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            return await SoftwareBitmapToGdiBitmapAsync(converted, width, height).ConfigureAwait(false);
        }
        finally
        {
            try { await lowLag.FinishAsync().AsTask().ConfigureAwait(false); } catch { /* ignore */ }
        }
    }

    /// <summary>WinRT SoftwareBitmap → GDI Bitmap (비동기, UI 교착 방지).</summary>
    internal static async Task<Bitmap> SoftwareBitmapToGdiBitmapAsync(
        SoftwareBitmap software, int width, int height)
    {
        using var stream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.BmpEncoderId, stream)
            .AsTask().ConfigureAwait(false);
        encoder.SetSoftwareBitmap(software);
        await encoder.FlushAsync().AsTask().ConfigureAwait(false);

        stream.Seek(0);
        using var netStream = stream.AsStreamForRead();
        using var src = new Bitmap(netStream);
        var bmp = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, 0, 0, width, height);
        }
        return bmp;
    }

    private static Bitmap SoftwareBitmapToGdiBitmap(SoftwareBitmap software, int width, int height)
    {
        return SoftwareBitmapToGdiBitmapAsync(software, width, height)
            .ConfigureAwait(false).GetAwaiter().GetResult();
    }

    private static Bitmap? GrabFrameVfw(short driverIndex, int width, int height, int settleMs)
    {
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

            Thread.Sleep(settleMs);
            SendMessage(cap, WmCapGrabFrame, IntPtr.Zero, IntPtr.Zero);
            SendMessage(cap, WmCapGrabFrameNoStop, IntPtr.Zero, IntPtr.Zero);
            SendMessage(cap, WmCapEditCopy, IntPtr.Zero, IntPtr.Zero);
            Thread.Sleep(40);

            if (!Clipboard.ContainsImage())
                return null;

            using var clip = Clipboard.GetImage();
            if (clip == null) return null;

            var bmp = new Bitmap(width, height, PixelFormat.Format24bppRgb);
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

    /// <summary>설정에 저장된 드라이버 인덱스. -1 = 카메라 미사용.</summary>
    public static short LoadDriverIndex()
    {
        foreach (var path in EnumerateCaptureConfigPaths())
        {
            try
            {
                if (!File.Exists(path)) continue;
                var t = File.ReadAllText(path).Trim();
                if (short.TryParse(t, out var i) && i >= -1) return i;
            }
            catch { }
        }

        if (TryReadAuraComIniIndex(out var fromIni))
            return fromIni;

        // 기본: 색상(비-IR) 카메라가 있으면 그 인덱스, 없으면 0
        var drivers = ListDrivers();
        for (int i = 0; i < drivers.Count; i++)
        {
            if (!IsLikelyIrCamera(drivers[i].Name))
                return (short)i;
        }
        return drivers.Count > 0 ? (short)0 : (short)-1;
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

        foreach (var ini in EnumerateAuraComIniPaths())
            TryWriteAuraComIniIndex(ini, index);
    }

    /// <summary>저장된 인덱스가 유효한 색상 카메라면 그대로, IR만 있으면 첫 색상 카메라로.</summary>
    public static short ResolvePreferredDriverIndex(short saved)
    {
        var drivers = ListDrivers();
        if (drivers.Count == 0) return -1;
        if (saved >= 0 && saved < drivers.Count)
            return saved;

        for (int i = 0; i < drivers.Count; i++)
        {
            if (!IsLikelyIrCamera(drivers[i].Name))
                return (short)i;
        }
        return 0;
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

    private static T Await<T>(Windows.Foundation.IAsyncOperation<T> op) =>
        op.AsTask().ConfigureAwait(false).GetAwaiter().GetResult();

    private static void Await(Windows.Foundation.IAsyncAction op) =>
        op.AsTask().ConfigureAwait(false).GetAwaiter().GetResult();

    private static T Await<T>(Task<T> task) =>
        task.ConfigureAwait(false).GetAwaiter().GetResult();
}
