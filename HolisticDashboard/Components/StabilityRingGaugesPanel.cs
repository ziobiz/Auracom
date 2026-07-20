using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>Cognitive / Emotional — 작은 원, 원 안에 % + 라벨.</summary>
public class StabilityRingGaugesPanel : Panel
{
    private int _cognitive = 80;
    private int _emotional = 75;

    public StabilityRingGaugesPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Margin = new Padding(0);
    }

    public void SetValues(int cognitivePct, int emotionalPct)
    {
        _cognitive = Math.Clamp(cognitivePct, 0, 100);
        _emotional = Math.Clamp(emotionalPct, 0, 100);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, bounds, 12f);

        using var titleFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString("COGNITIVE", titleFont, titleBrush, bounds.X + 10, bounds.Y + 6);

        float top = bounds.Y + 22;
        float areaH = Math.Max(32f, bounds.Bottom - top - 6);
        // 원 크기 축소
        float size = Math.Max(32f, Math.Min((bounds.Width - 40) / 2.6f, areaH * 0.72f));
        float gap = Math.Max(14f, bounds.Width * 0.08f);
        float totalW = size * 2 + gap;
        float startX = bounds.X + (bounds.Width - totalW) / 2f;
        float cy = top + (areaH - size) / 2f;

        DrawRing(g, new RectangleF(startX, cy, size, size), _cognitive,
            Color.FromArgb(55, 185, 150), "Cognitive");
        DrawRing(g, new RectangleF(startX + size + gap, cy, size, size), _emotional,
            Color.FromArgb(70, 150, 220), "Emotional");
    }

    private static void DrawRing(Graphics g, RectangleF box, float pct, Color color, string label)
    {
        pct = Math.Clamp(pct, 0, 100);
        float thick = Math.Max(4f, box.Width * 0.12f);
        var track = box;
        track.Inflate(-2, -2);

        using (var disc = new SolidBrush(Color.FromArgb(245, 250, 255)))
            g.FillEllipse(disc, track);
        using (var trackPen = new Pen(Color.FromArgb(220, 230, 238), thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(trackPen, track, 0, 360);
        using (var ringPen = new Pen(color, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(ringPen, track, -90, 360f * (pct / 100f));

        // 원 안: % + 풀네임 (작은 폰트, 약자 사용 안 함)
        float cx = box.X + box.Width / 2f;
        float cy = box.Y + box.Height / 2f;
        float innerW = Math.Max(12f, box.Width - thick * 2.8f);

        using var valFont = new Font("Segoe UI", Math.Max(7.5f, box.Width * 0.20f), FontStyle.Bold);
        using var brush = new SolidBrush(DashDraw.TextDark);

        string val = $"{pct:0}%";
        var vsz = g.MeasureString(val, valFont);

        // 풀 이름이 원에 들어가도록 폰트 축소
        float labSize = Math.Min(6.5f, box.Width * 0.095f);
        Font labFont;
        SizeF lsz;
        do
        {
            labFont = new Font("Segoe UI Semibold", Math.Max(4.5f, labSize), FontStyle.Bold);
            lsz = g.MeasureString(label, labFont);
            if (lsz.Width <= innerW || labSize <= 4.5f) break;
            labFont.Dispose();
            labSize -= 0.4f;
        } while (true);

        try
        {
            float blockH = vsz.Height * 0.88f + lsz.Height * 0.9f + 3f;
            float y0 = cy - blockH / 2f;
            g.DrawString(val, valFont, brush, cx - vsz.Width / 2f, y0);
            g.DrawString(label, labFont, brush, cx - lsz.Width / 2f, y0 + vsz.Height * 0.78f + 3f);
        }
        finally
        {
            labFont.Dispose();
        }
    }
}
