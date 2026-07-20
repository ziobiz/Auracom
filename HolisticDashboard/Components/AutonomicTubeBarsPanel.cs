using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>홀리스틱뷰 B — 시험관형 교감/부교감.</summary>
public class AutonomicTubeBarsPanel : Panel
{
    private int _sympathetic = 64;
    private int _parasympathetic = 62;

    public AutonomicTubeBarsPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    public void SetValues(int sympathetic, int parasympathetic)
    {
        _sympathetic = Math.Clamp(sympathetic, 0, 100);
        _parasympathetic = Math.Clamp(parasympathetic, 0, 100);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, bounds, 12f);

        using var titleFont = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        DashDraw.DrawTextMaxTwoLines(g, "Autonomic Balance", titleFont, titleBrush,
            new RectangleF(bounds.X + 10, bounds.Y + 6, bounds.Width - 20, 28));

        float tubeW = Math.Min(26f, (bounds.Width - 48) / 3.2f);
        float tubeH = bounds.Height - 52;
        float baseY = bounds.Bottom - 20;
        DrawPillTube(g, bounds.X + bounds.Width * 0.28f, baseY, tubeW, tubeH, _sympathetic / 100f,
            Color.FromArgb(150, 215, 160), "Sym");
        DrawPillTube(g, bounds.X + bounds.Width * 0.62f, baseY, tubeW, tubeH, _parasympathetic / 100f,
            Color.FromArgb(35, 145, 105), "Para");
    }

    private static void DrawPillTube(Graphics g, float cx, float baseY, float w, float h, float fill, Color liquid, string label)
    {
        var body = new RectangleF(cx - w / 2, baseY - h, w, h);
        float radius = w / 2f;

        using (var path = new GraphicsPath())
        {
            path.AddArc(body.X, body.Y, w, w, 180, 180);
            path.AddArc(body.X, body.Bottom - w, w, w, 0, 180);
            path.CloseFigure();
            using var glass = new LinearGradientBrush(body,
                Color.FromArgb(245, 250, 255), Color.FromArgb(200, 215, 225), LinearGradientMode.Horizontal);
            g.FillPath(glass, path);
            using var rim = new Pen(Color.FromArgb(150, 170, 185), 1.8f);
            g.DrawPath(rim, path);
        }

        float fillH = Math.Max(w * 0.6f, (h - w) * fill + w * 0.35f);
        var liq = new RectangleF(body.X + 3, body.Bottom - fillH, body.Width - 6, fillH - 3);
        using (var path = new GraphicsPath())
        {
            float rr = Math.Min(liq.Width / 2f, liq.Height / 2f);
            path.AddArc(liq.X, Math.Max(liq.Y, body.Y + 4), liq.Width, liq.Width, 180, 180);
            path.AddArc(liq.X, liq.Bottom - liq.Width, liq.Width, liq.Width, 0, 180);
            path.CloseFigure();
            using var lb = new LinearGradientBrush(liq, ControlPaint.Light(liquid), liquid, LinearGradientMode.Vertical);
            g.FillPath(lb, path);
        }

        using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var brush = new SolidBrush(DashDraw.TextDark);
        var lsz = g.MeasureString(label, font);
        g.DrawString(label, font, brush, cx - lsz.Width / 2, baseY + 2);
        string pct = $"{(int)(fill * 100)}";
        var psz = g.MeasureString(pct, font);
        g.DrawString(pct, font, brush, cx - psz.Width / 2, body.Y + 10);
    }
}
