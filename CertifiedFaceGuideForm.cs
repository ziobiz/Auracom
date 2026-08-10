using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AuraComNext;

/// <summary>
/// 인증측정: 얼굴 사진 첨부 또는 근접 촬영.
/// 오라에 얼굴을 합성하지 않는다 — 원본 사진을 그대로 넘긴다.
/// </summary>
public sealed class CertifiedFaceGuideForm : Form
{
    private readonly PictureBox _preview;
    private readonly Label _status;
    private readonly Button _btnPickPhoto;
    private readonly Button _btnCapture;
    private readonly Button _btnCancel;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly short _driverIndex;
    private Bitmap? _lastCam;
    private bool _capturing;
    private bool _closing;
    private bool _grabBusy;
    private bool _sessionReady;
    private CancellationTokenSource? _cts;
    private AuraComCameraSession? _session;

    public Bitmap? CapturedFace { get; private set; }

    public CertifiedFaceGuideForm()
    {
        Text = AppUiLanguage.T("인증측정 — 얼굴 사진", "Certified — Face photo");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = true;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 480);
        BackColor = Color.FromArgb(24, 28, 36);

        _driverIndex = AuraComVideoCapture.ResolvePreferredDriverIndex(AuraComVideoCapture.LoadDriverIndex());

        var title = new Label
        {
            Text = AppUiLanguage.T(
                "인증측정: 얼굴 사진이 필요합니다 (촬영 또는 첨부)",
                "Certified: face photo required (capture or attach)"),
            Dock = DockStyle.Top,
            Height = 40,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Padding = new Padding(8, 0, 8, 0)
        };

        _preview = new PictureBox
        {
            Size = new Size(400, 300),
            Location = new Point((ClientSize.Width - 400) / 2, 52),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black,
            BorderStyle = BorderStyle.FixedSingle
        };
        _preview.Image = BuildEmptyGuide();

        _status = new Label
        {
            Text = AppUiLanguage.T(
                "권장: [사진 선택] — 또는 얼굴을 화면 중앙에 크게 두고 [촬영]",
                "Recommended: [Choose photo] — or fill the center and Capture"),
            Location = new Point(20, 364),
            Size = new Size(520, 36),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(180, 200, 220),
            Font = new Font("Segoe UI", 9f)
        };

        _btnPickPhoto = new Button
        {
            Text = AppUiLanguage.T("사진 선택", "Choose photo"),
            Size = new Size(130, 36),
            Location = new Point(70, 414),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 160, 120),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold)
        };
        _btnCapture = new Button
        {
            Text = AppUiLanguage.T("촬영", "Capture"),
            Size = new Size(130, 36),
            Location = new Point(215, 414),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(70, 130, 200),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Enabled = false
        };
        _btnCancel = new Button
        {
            Text = AppUiLanguage.T("일반측정으로", "Use Normal"),
            Size = new Size(130, 36),
            Location = new Point(360, 414),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 60, 70),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f)
        };
        _btnPickPhoto.Click += BtnPickPhotoOnClick;
        _btnCapture.Click += BtnCaptureOnClick;
        _btnCancel.Click += (_, _) => RequestCancel();

        Controls.Add(title);
        Controls.Add(_preview);
        Controls.Add(_status);
        Controls.Add(_btnPickPhoto);
        Controls.Add(_btnCapture);
        Controls.Add(_btnCancel);
        CancelButton = _btnCancel;
        AcceptButton = _btnPickPhoto;

        _timer = new System.Windows.Forms.Timer { Interval = 350 };
        _timer.Tick += TimerOnTick;

        Shown += async (_, _) => await StartCameraSessionAsync().ConfigureAwait(true);
        FormClosing += FormClosingOnCancel;
    }

    private async Task StartCameraSessionAsync()
    {
        if (_closing || IsDisposed) return;

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        _status.Text = AppUiLanguage.T(
            "카메라 연결 중… [사진 선택]으로도 진행할 수 있습니다.",
            "Connecting camera… You can also use Choose photo.");
        _btnCapture.Enabled = false;

        if (_driverIndex < 0)
        {
            _status.Text = AppUiLanguage.T(
                "카메라 없음 — 인증측정에는 [사진 선택]이 필수입니다. 없으면 [일반측정으로].",
                "No camera — Choose photo is required for Certified, or Use Normal.");
            _btnCapture.Enabled = false;
            _btnCapture.Visible = false;
            _btnPickPhoto.Location = new Point(140, 414);
            _btnCancel.Location = new Point(290, 414);
            return;
        }

        try
        {
            var session = await AuraComCameraSession.OpenAsync(_driverIndex, ct).ConfigureAwait(true);

            if (_closing || IsDisposed || ct.IsCancellationRequested)
            {
                if (session != null)
                    await session.DisposeAsync().ConfigureAwait(false);
                return;
            }

            if (session == null || !session.IsOpen)
            {
                _status.Text = AppUiLanguage.T(
                    "카메라 연결 실패 — 인증에는 [사진 선택]이 필요합니다. 없으면 [일반측정으로].",
                    "Camera failed — Choose photo required, or Use Normal.");
                _btnCapture.Enabled = false;
                return;
            }

            _session = session;
            _sessionReady = true;
            _status.Text = AppUiLanguage.T(
                $"연결됨: {session.DeviceName} — 얼굴을 크게 · [촬영] 또는 [사진 선택]",
                $"Connected: {session.DeviceName} — close-up Capture or Choose photo");
            if (!_closing && !IsDisposed)
                _timer.Start();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!_closing && !IsDisposed)
                _status.Text = AppUiLanguage.T(
                    "카메라 오류 — [사진 선택] 사용: ",
                    "Camera error — use Choose photo: ") + ex.Message;
        }
    }

    private void FormClosingOnCancel(object? sender, FormClosingEventArgs e)
    {
        _closing = true;
        _timer.Stop();
        try { _cts?.Cancel(); } catch { /* ignore */ }
        if (DialogResult == DialogResult.None)
            DialogResult = DialogResult.Cancel;

        var session = _session;
        _session = null;
        if (session != null)
        {
            _ = Task.Run(async () =>
            {
                try { await session.DisposeAsync().ConfigureAwait(false); }
                catch { /* ignore */ }
            });
        }
    }

    private void RequestCancel()
    {
        if (_closing) return;
        _closing = true;
        _timer.Stop();
        try { _cts?.Cancel(); } catch { /* ignore */ }
        CapturedFace = null;
        DialogResult = DialogResult.Cancel;
        BeginInvoke(new Action(() =>
        {
            try { if (!IsDisposed) Close(); } catch { /* ignore */ }
        }));
    }

    private void BtnPickPhotoOnClick(object? sender, EventArgs e)
    {
        if (_capturing || _closing) return;

        using var ofd = new OpenFileDialog
        {
            Title = AppUiLanguage.T("얼굴 사진 선택", "Choose face photo"),
            Filter = AppUiLanguage.T(
                "이미지|*.jpg;*.jpeg;*.png;*.bmp|모든 파일|*.*",
                "Images|*.jpg;*.jpeg;*.png;*.bmp|All files|*.*"),
            CheckFileExists = true,
            Multiselect = false
        };

        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            using var fs = File.OpenRead(ofd.FileName);
            using var loaded = Image.FromStream(fs);
            var bmp = new Bitmap(loaded.Width, loaded.Height, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                g.DrawImage(loaded, 0, 0, loaded.Width, loaded.Height);
            }

            if (AuraComMeasureImage.IsNearlyBlank(bmp))
            {
                bmp.Dispose();
                MessageBox.Show(
                    this,
                    AppUiLanguage.T(
                        "이미지가 비어 있거나 너무 어둡습니다. 다른 사진을 선택하세요.",
                        "Image is blank or too dark. Choose another photo."),
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            AcceptFace(bmp);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                AppUiLanguage.T("사진을 열 수 없습니다: ", "Cannot open photo: ") + ex.Message,
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void AcceptFace(Bitmap face)
    {
        CapturedFace = face;
        _closing = true;
        _timer.Stop();
        try { _cts?.Cancel(); } catch { /* ignore */ }
        DialogResult = DialogResult.OK;
        Close();
    }

    private static Bitmap BuildEmptyGuide()
    {
        var bmp = new Bitmap(400, 300, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.FromArgb(20, 24, 30));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(180, 120, 200, 255), 2.5f);
        g.DrawEllipse(pen, 120, 40, 160, 200);
        using var font = new Font("Segoe UI", 11f, FontStyle.Bold);
        g.DrawString(
            AppUiLanguage.T("얼굴을 중앙에 크게", "Face large in center"),
            font,
            Brushes.LightSkyBlue,
            new PointF(110, 130));
        return bmp;
    }

    private async void TimerOnTick(object? sender, EventArgs e)
    {
        if (_closing || _capturing || _grabBusy || !_sessionReady || IsDisposed)
            return;

        var session = _session;
        var ct = _cts?.Token ?? CancellationToken.None;
        if (session == null || !session.IsOpen || ct.IsCancellationRequested)
            return;

        _grabBusy = true;
        try
        {
            Bitmap? frame;
            try
            {
                frame = await session.GrabAsync(ct: ct).ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                if (!_closing && !IsDisposed)
                    _status.Text = AppUiLanguage.T("미리보기: ", "Preview: ") + ex.Message;
                return;
            }

            if (_closing || IsDisposed)
            {
                frame?.Dispose();
                return;
            }

            if (frame == null)
            {
                _status.Text = AppUiLanguage.T(
                    "프레임 없음 — [사진 선택]을 사용하세요.",
                    "No frame — use Choose photo.");
                return;
            }

            _lastCam?.Dispose();
            _lastCam = frame;
            var preview = DrawGuideOverlay(_lastCam);
            var old = _preview.Image;
            _preview.Image = preview;
            old?.Dispose();

            _btnCapture.Enabled = true;
            _status.Text = AppUiLanguage.T(
                "얼굴을 화면 중앙에 크게 — [촬영] / [사진 선택] / [취소]",
                "Fill center with face — Capture / Choose photo / Cancel");
        }
        finally
        {
            _grabBusy = false;
        }
    }

    private static Bitmap DrawGuideOverlay(Bitmap cam)
    {
        var bmp = new Bitmap(cam.Width, cam.Height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.DrawImage(cam, 0, 0, cam.Width, cam.Height);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = cam.Width * 0.5f;
        float cy = cam.Height * 0.42f;
        float rx = cam.Width * 0.22f;
        float ry = cam.Height * 0.32f;
        using var pen = new Pen(Color.FromArgb(220, 100, 200, 255), Math.Max(2f, cam.Width / 200f));
        g.DrawEllipse(pen, cx - rx, cy - ry, rx * 2, ry * 2);
        return bmp;
    }

    private async void BtnCaptureOnClick(object? sender, EventArgs e)
    {
        if (_capturing || _closing) return;
        _capturing = true;
        _timer.Stop();
        _btnCapture.Enabled = false;
        _btnPickPhoto.Enabled = false;
        _status.Text = AppUiLanguage.T("촬영 중…", "Capturing…");

        try
        {
            Bitmap? face = null;
            if (_session != null && _session.IsOpen)
            {
                try
                {
                    face = await _session.GrabAsync(ct: _cts?.Token ?? CancellationToken.None)
                        .ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            if (face == null && _lastCam != null)
                face = (Bitmap)_lastCam.Clone();

            if (_closing || IsDisposed)
            {
                face?.Dispose();
                return;
            }

            if (face == null || AuraComMeasureImage.IsNearlyBlank(face))
            {
                face?.Dispose();
                _status.Text = AppUiLanguage.T(
                    "촬영 실패 — [사진 선택]을 사용하세요.",
                    "Capture failed — use Choose photo.");
                _capturing = false;
                _btnCapture.Enabled = _sessionReady;
                _btnPickPhoto.Enabled = true;
                if (!_closing && _sessionReady) _timer.Start();
                return;
            }

            AcceptFace(face);
        }
        catch (Exception ex)
        {
            if (_closing) return;
            _status.Text = ex.Message;
            _capturing = false;
            _btnCapture.Enabled = _sessionReady;
            _btnPickPhoto.Enabled = true;
            if (!_closing && _sessionReady) _timer.Start();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _closing = true;
            _timer.Stop();
            _timer.Dispose();
            try { _cts?.Cancel(); } catch { /* ignore */ }
            _cts?.Dispose();
            _cts = null;

            var session = _session;
            _session = null;
            if (session != null)
            {
                try { session.Dispose(); } catch { /* ignore */ }
            }

            _lastCam?.Dispose();
            var img = _preview.Image;
            _preview.Image = null;
            img?.Dispose();
        }
        base.Dispose(disposing);
    }
}
