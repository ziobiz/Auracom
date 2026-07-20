using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>Energy Level — 제목 바로 아래 Paras, 작은 디지털 리드아웃(위로).</summary>
public class EnergyLevelNeedleGaugePanel : Panel
{
    private int _energy = 63;

    public EnergyLevelNeedleGaugePanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    public void SetEnergy(int energy)
    {
        _energy = Math.Clamp(energy, 0, 100);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, bounds, 12f);

        float cx = bounds.X + bounds.Width / 2f;

        using var titleFont = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        const string title = "Energy Level";
        g.DrawString(title, titleFont, titleBrush, bounds.X + 10, bounds.Y + 6);
        var titleSz = g.MeasureString(title, titleFont);

        // Energy Level 바로 밑 — Parasympathetic (현재 수준 여백 유지)
        using var paraFont = new Font("Segoe UI", 7f);
        using var paraBrush = new SolidBrush(DashDraw.TextMuted);
        string para = $"Parasympathetic Activity: {_energy}  (Ref: >50)";
        var psz = g.MeasureString(para, paraFont);
        float paraY = bounds.Y + 6 + titleSz.Height + 2;
        g.DrawString(para, paraFont, paraBrush, cx - psz.Width / 2f, paraY);

        // 리드아웃 축소 + 하단 여백 줄여 위로
        float readoutH = 18f;
        float readoutBottomPad = 4f;
        float gaugeTop = paraY + psz.Height + 4;
        float gaugeBottom = bounds.Bottom - readoutH - readoutBottomPad - 2;
        float gaugeH = Math.Max(36f, gaugeBottom - gaugeTop);
        float cy = gaugeTop + gaugeH * 0.70f;
        float radius = Math.Min(bounds.Width * 0.38f, gaugeH * 0.55f);
        var arc = new RectangleF(cx - radius, cy - radius, radius * 2, radius * 2);

        using (var track = new Pen(Color.FromArgb(215, 225, 235), 11f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(track, arc, 180, 180);

        float sweep = 180f * (_energy / 100f);
        using (var fill = new Pen(Color.FromArgb(55, 175, 155), 11f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(fill, arc, 180, sweep);

        double ang = Math.PI + Math.PI * (_energy / 100.0);
        float nx = cx + (radius - 10) * (float)Math.Cos(ang);
        float ny = cy + (radius - 10) * (float)Math.Sin(ang);
        using (var needle = new Pen(Color.FromArgb(55, 70, 90), 2.6f) { EndCap = LineCap.Round })
            g.DrawLine(needle, cx, cy, nx, ny);
        using (var hub = new SolidBrush(Color.FromArgb(70, 90, 110)))
            g.FillEllipse(hub, cx - 5, cy - 5, 10, 10);
        using (var hubHi = new SolidBrush(Color.White))
            g.FillEllipse(hubHi, cx - 2, cy - 2, 4, 4);

        using var big = new Font("Segoe UI", 13f, FontStyle.Bold);
        using var bigBrush = new SolidBrush(Color.FromArgb(30, 110, 130));
        string val = _energy.ToString();
        var sz = g.MeasureString(val, big);
        g.DrawString(val, big, bigBrush, cx - sz.Width / 2, cy - radius * 0.52f);

        // 63 / >30 — 그래프 하단과 패널 하단의 중간
        string readout = $"{_energy}  /  >30";
        using var readFont = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        var rsz = g.MeasureString(readout, readFont);
        float graphBottom = cy; // 반원 게이지 하단(허브 라인)
        float boxY = graphBottom + (bounds.Bottom - graphBottom - readoutH) / 2f;
        boxY = Math.Max(graphBottom + 4f, Math.Min(boxY, bounds.Bottom - readoutH - 2f));
        var box = new RectangleF(cx - rsz.Width / 2 - 10, boxY, rsz.Width + 20, readoutH);
        using (var path = DashDraw.RoundRect(box, 5f))
        using (var bb = new SolidBrush(Color.FromArgb(235, 242, 248)))
        using (var bp = new Pen(Color.FromArgb(150, 175, 200), 1f))
        {
            g.FillPath(bb, path);
            g.DrawPath(bp, path);
        }
        using var rb = new SolidBrush(DashDraw.TextDark);
        g.DrawString(readout, readFont, rb, box.X + (box.Width - rsz.Width) / 2, box.Y + (box.Height - rsz.Height) / 2);
    }
}
