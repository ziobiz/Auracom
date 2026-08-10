using System.Drawing.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace AuraComNext;

/// <summary>
/// 인증측정 미리보기용 — MediaCapture를 한 번만 열고 반복 Grab.
/// UI 스레드를 막지 않도록 모든 대기는 ConfigureAwait(false).
/// </summary>
public sealed class AuraComCameraSession : IAsyncDisposable, IDisposable
{
    private MediaCapture? _capture;
    private LowLagPhotoCapture? _lowLag;
    private readonly object _gate = new();
    private bool _disposed;

    public string DeviceName { get; private set; } = "";
    public bool IsOpen => _capture != null && !_disposed;

    public static async Task<AuraComCameraSession?> OpenAsync(
        short driverIndex,
        CancellationToken ct = default)
    {
        if (driverIndex < 0)
            return null;

        var drivers = AuraComVideoCapture.ListDrivers();
        if (drivers.Count == 0)
            return null;

        var idx = Math.Clamp((int)driverIndex, 0, drivers.Count - 1);
        var info = drivers[idx];
        if (string.IsNullOrEmpty(info.DeviceId))
            return null;

        ct.ThrowIfCancellationRequested();

        var session = new AuraComCameraSession { DeviceName = info.Name };
        try
        {
            await session.InitializeAsync(info.DeviceId, ct).ConfigureAwait(false);
            return session;
        }
        catch
        {
            await session.DisposeAsync().ConfigureAwait(false);
            return null;
        }
    }

    private async Task InitializeAsync(string deviceId, CancellationToken ct)
    {
        var settings = new MediaCaptureInitializationSettings
        {
            VideoDeviceId = deviceId,
            StreamingCaptureMode = StreamingCaptureMode.Video,
            PhotoCaptureSource = PhotoCaptureSource.VideoPreview
        };

        var capture = new MediaCapture();
        await capture.InitializeAsync(settings).AsTask().WaitAsync(ct).ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();

        var props = ImageEncodingProperties.CreateUncompressed(MediaPixelFormat.Bgra8);
        var lowLag = await capture.PrepareLowLagPhotoCaptureAsync(props)
            .AsTask().WaitAsync(ct).ConfigureAwait(false);

        // 첫 프레임 안정화
        await Task.Delay(280, ct).ConfigureAwait(false);

        lock (_gate)
        {
            _capture = capture;
            _lowLag = lowLag;
        }
    }

    public async Task<Bitmap?> GrabAsync(
        int width = AuraComVideoCapture.Width,
        int height = AuraComVideoCapture.Height,
        CancellationToken ct = default)
    {
        LowLagPhotoCapture? lowLag;
        lock (_gate)
        {
            if (_disposed || _lowLag == null)
                return null;
            lowLag = _lowLag;
        }

        ct.ThrowIfCancellationRequested();

        var photo = await lowLag.CaptureAsync().AsTask().WaitAsync(ct).ConfigureAwait(false);
        using var frame = photo.Frame;
        var software = frame.SoftwareBitmap;
        if (software == null)
            return null;

        using var converted = SoftwareBitmap.Convert(
            software, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        return await AuraComVideoCapture.SoftwareBitmapToGdiBitmapAsync(converted, width, height)
            .ConfigureAwait(false);
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    public async ValueTask DisposeAsync()
    {
        MediaCapture? capture;
        LowLagPhotoCapture? lowLag;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            capture = _capture;
            lowLag = _lowLag;
            _capture = null;
            _lowLag = null;
        }

        try
        {
            if (lowLag != null)
                await lowLag.FinishAsync().AsTask().ConfigureAwait(false);
        }
        catch { /* ignore */ }

        try
        {
            capture?.Dispose();
        }
        catch { /* ignore */ }
    }
}
