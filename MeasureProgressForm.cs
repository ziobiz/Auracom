using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// AuraCom_English Measure 창 (N1/N3)과 동일한 UI.
/// 스톱워치 아이콘 + "Please wait for a moment" + 세그먼트 진행바.
/// </summary>
public sealed class MeasureProgressForm : Form
{
    private readonly Label _waitLabel;
    private readonly ProgressBar _progress;
    private readonly CancellationTokenSource _cts = new();

    public CancellationToken CancellationToken => _cts.Token;
    public bool UserCancelled { get; private set; }

    public MeasureProgressForm()
    {
        Text = AuraComUiMessages.MeasureTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(340, 110);
        BackColor = SystemColors.Control;
        Font = new Font("MS Sans Serif", 8.25f);

        // 스톱워치 아이콘 (N1/N3)
        var iconBox = new Panel
        {
            Location = new Point(16, 18),
            Size = new Size(40, 40),
            BackColor = Color.Transparent
        };
        iconBox.Paint += (_, e) => DrawStopwatch(e.Graphics, iconBox.ClientRectangle);

        _waitLabel = new Label
        {
            Text = AuraComUiMessages.PleaseWait,
            Location = new Point(64, 28),
            AutoSize = true,
            Font = new Font("MS Sans Serif", 8.25f)
        };

        // N1: 빈 바 / N3: Blocks 스타일 파란 세그먼트
        _progress = new ProgressBar
        {
            Location = new Point(16, 72),
            Size = new Size(308, 18),
            Minimum = 0,
            Maximum = AuraComSensorProtocol.SampleCount,
            Value = 0,
            Style = ProgressBarStyle.Blocks
        };

        Controls.Add(iconBox);
        Controls.Add(_waitLabel);
        Controls.Add(_progress);

        FormClosing += (_, _) =>
        {
            if (!_cts.IsCancellationRequested)
            {
                UserCancelled = true;
                try { _cts.Cancel(); } catch { }
            }
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try { _cts.Dispose(); } catch { }
        }
        base.Dispose(disposing);
    }

    private static void DrawStopwatch(Graphics g, Rectangle r)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(60, 60, 60), 1.6f);
        int cx = r.Width / 2;
        int cy = r.Height / 2 + 2;
        int rad = 14;
        g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
        // crown
        g.DrawLine(pen, cx - 5, cy - rad - 2, cx + 5, cy - rad - 2);
        g.DrawLine(pen, cx, cy - rad - 2, cx, cy - rad + 2);
        // hands
        g.DrawLine(pen, cx, cy, cx, cy - 8);
        g.DrawLine(pen, cx, cy, cx + 6, cy + 3);
    }

    /// <summary>N1 — 촬영 시작 직후 (빈 진행바).</summary>
    public void SetWaitingForHands()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(SetWaitingForHands); return; }
        _waitLabel.Text = AuraComUiMessages.PleaseWait;
        _progress.Value = 0;
    }

    public void SetStatus(string text)
    {
        // AuraCom UI keeps fixed "Please wait for a moment"
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => SetStatus(text))); return; }
        _waitLabel.Text = AuraComUiMessages.PleaseWait;
    }

    /// <summary>N3 — 샘플 수신마다 진행바 갱신.</summary>
    public void ReportSample(AuraComSensorProtocol.Sample sample, int count)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => ReportSample(sample, count)));
            return;
        }

        _waitLabel.Text = AuraComUiMessages.PleaseWait;
        _progress.Value = Math.Clamp(count, 0, _progress.Maximum);
    }

    public void MarkComplete(bool success)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => MarkComplete(success))); return; }
        if (success)
            _progress.Value = _progress.Maximum;
    }

    public void SetMeasuring()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(SetMeasuring); return; }
        _waitLabel.Text = AuraComUiMessages.PleaseWait;
    }
}
