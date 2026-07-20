using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>우측 — Neurotransmitter 3D 막대.</summary>
public class NeurotransmitterBarsPanel : Panel
{
    private int[] _vals = { 40, 30, 10, 20 };
    private static readonly string[] Names = { "Dopamine", "Serotonin", "GABA", "Cytokines" };
    private static readonly Color[] Colors =
    {
        Color.FromArgb(160, 110, 70),
        Color.FromArgb(70, 140, 210),
        Color.FromArgb(60, 170, 140),
        Color.FromArgb(200, 170, 60)
    };

    public NeurotransmitterBarsPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
    }

    public void SetProfile(int dopamine, int serotonin, int gaba, int cytokines)
    {
        _vals = new[]
        {
            Math.Clamp(dopamine, 0, 100),
            Math.Clamp(serotonin, 0, 100),
            Math.Clamp(gaba, 0, 100),
            Math.Clamp(cytokines, 0, 100)
        };
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-3, -3);
        DashDraw.FillGlassCard(g, bounds, 10f);

        using var titleFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        float titleH = DashDraw.DrawTextMaxTwoLines(g, "Neurotransmitter", titleFont, titleBrush,
            new RectangleF(bounds.X + 8, bounds.Y + 6, bounds.Width - 16, 20));

        float top = bounds.Y + 6 + titleH;
        float bottom = bounds.Bottom - 18;
        float depth = 8f;
        float gap = 10f;
        // Theme B: clustered floating 3D bars (first bar wider = Dopamine)
        float[] widths = { 1.35f, 0.9f, 0.85f, 0.9f };
        float unit = (bounds.Width - 28 - gap * 3) / widths.Sum();
        using var labFont = new Font("Segoe UI", 6.5f);
        float x = bounds.X + 12;

        for (int i = 0; i < 4; i++)
        {
            float barW = unit * widths[i];
            float h = Math.Max(6f, (bottom - top - 14) * (_vals[i] / 100f));
            float y = bottom - 12 - h;
            float fw = barW * 0.72f;

            // Soft floor shadow under bar
            using (var sh = new SolidBrush(Color.FromArgb(35, 40, 60, 90)))
                g.FillEllipse(sh, x - 2, bottom - 16, fw + depth + 4, 8);

            var front = new RectangleF(x, y, fw, h);
            using (var fb = new LinearGradientBrush(front, ControlPaint.Light(Colors[i]), Colors[i], LinearGradientMode.Vertical))
                g.FillRectangle(fb, front);
            var topFace = new[]
            {
                new PointF(x, y),
                new PointF(x + fw, y),
                new PointF(x + fw + depth, y - depth),
                new PointF(x + depth, y - depth)
            };
            using (var tb = new SolidBrush(ControlPaint.Light(Colors[i])))
                g.FillPolygon(tb, topFace);
            var side = new[]
            {
                new PointF(x + fw, y),
                new PointF(x + fw + depth, y - depth),
                new PointF(x + fw + depth, y + h - depth),
                new PointF(x + fw, y + h)
            };
            using (var sb = new SolidBrush(ControlPaint.Dark(Colors[i])))
                g.FillPolygon(sb, side);

            using var text = new SolidBrush(DashDraw.TextDark);
            string name = Names[i];
            var nsz = g.MeasureString(name, labFont);
            g.DrawString(name, labFont, text, x + (fw - nsz.Width) / 2, bottom - 12);
            g.DrawString($"{_vals[i]}%", labFont, text, x, y - depth - 12);
            x += barW + gap;
        }
    }
}
