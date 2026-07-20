using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>중앙 — 오행 5각 레이더 + 입체 플랫폼.</summary>
public class FiveElementsRadarPanel : Panel
{
    private static readonly string[] Labels =
    {
        "A  Hepatic Metabolic",
        "B  Cardio-Pulmonary",
        "C  Gastrointestinal",
        "D  Kidney / Water",
        "E  Lung"
    };

    private float[] _values = { 76, 83, 64, 64, 65 };

    public FiveElementsRadarPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    public void SetBalance(float a, float b, float c, float d, float e)
    {
        _values = new[]
        {
            Math.Clamp(a, 0, 100), Math.Clamp(b, 0, 100), Math.Clamp(c, 0, 100),
            Math.Clamp(d, 0, 100), Math.Clamp(e, 0, 100)
        };
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, bounds, 18f);

        using var titleFont = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        string title = "Holistic View · Five Elements Balance";
        var tsz = g.MeasureString(title, titleFont);
        float titleX = bounds.X + (bounds.Width - tsz.Width) / 2;
        g.DrawString(title, titleFont, titleBrush, titleX, bounds.Y + 12);

        // 제목 하단 ↔ 패널 하단 사이 중앙에 레이더
        float titleBottom = bounds.Y + 12 + tsz.Height;
        float contentTop = titleBottom;
        float contentBottom = bounds.Bottom - 8;
        float plotH = Math.Max(40f, contentBottom - contentTop);
        float plotW = bounds.Width - 16;

        int n = 5;
        float cx = bounds.X + bounds.Width / 2f;
        float cy = (contentTop + contentBottom) / 2f;
        // 라벨 여유를 두고 원 크기 산정
        float radius = Math.Min(plotW, plotH) * 0.30f;

        var disc = new RectangleF(cx - radius - 22, cy - radius - 22, (radius + 22) * 2, (radius + 22) * 2);
        using (var glow = new SolidBrush(Color.FromArgb(45, 100, 200, 175)))
            g.FillEllipse(glow, disc);
        using (var rim = new Pen(Color.FromArgb(100, 180, 210, 220), 2f))
            g.DrawEllipse(rim, disc);

        using (var gridPen = new Pen(Color.FromArgb(160, 195, 210), 1.1f))
        {
            for (int ring = 1; ring <= 4; ring++)
                g.DrawPolygon(gridPen, DashDraw.RegularPolygon(cx, cy, radius * ring / 4f, n, -Math.PI / 2));
        }

        var elementColors = new[]
        {
            Color.FromArgb(70, 190, 120),
            Color.FromArgb(220, 80, 60),
            Color.FromArgb(230, 190, 50),
            Color.FromArgb(200, 205, 215),
            Color.FromArgb(55, 65, 85)
        };

        using var labFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var valFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        for (int i = 0; i < n; i++)
        {
            float angle = (float)(Math.PI * 2 * i / n - Math.PI / 2);
            var tip = new PointF(cx + radius * (float)Math.Cos(angle), cy + radius * (float)Math.Sin(angle));
            using (var spoke = new Pen(Color.FromArgb(150, 185, 200), 1.1f))
                g.DrawLine(spoke, cx, cy, tip.X, tip.Y);

            float lx = cx + (radius + 34f) * (float)Math.Cos(angle);
            float ly = cy + (radius + 34f) * (float)Math.Sin(angle);

            DrawElementIcon(g, new RectangleF(lx - 10, ly - 28, 20, 20), i, elementColors[i]);

            using var tb = new SolidBrush(DashDraw.TextDark);
            var lsz = g.MeasureString(Labels[i], labFont);
            g.DrawString(Labels[i], labFont, tb, lx - lsz.Width / 2, ly - 4);
            using var vb = new SolidBrush(Color.FromArgb(25, 115, 140));
            string val = $"{_values[i]:0}";
            var vsz = g.MeasureString(val, valFont);
            g.DrawString(val, valFont, vb, lx - vsz.Width / 2, ly + 11);
        }

        var data = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            float angle = (float)(Math.PI * 2 * i / n - Math.PI / 2);
            float v = _values[i] / 100f * radius;
            data[i] = new PointF(cx + v * (float)Math.Cos(angle), cy + v * (float)Math.Sin(angle));
        }

        var shadow = data.Select(p => new PointF(p.X + 3, p.Y + 4)).ToArray();
        using (var sh = new SolidBrush(Color.FromArgb(45, 0, 50, 40)))
            g.FillPolygon(sh, shadow);

        using (var fill = new PathGradientBrush(data)
        {
            CenterColor = Color.FromArgb(180, 150, 235, 210),
            SurroundColors = Enumerable.Repeat(Color.FromArgb(80, 50, 170, 145), n).ToArray()
        })
            g.FillPolygon(fill, data);
        using (var stroke = new Pen(Color.FromArgb(40, 175, 155), 2.8f))
            g.DrawPolygon(stroke, data);

        for (int i = 0; i < n; i++)
        {
            using var b = new SolidBrush(elementColors[i]);
            g.FillEllipse(b, data[i].X - 5, data[i].Y - 5, 10, 10);
            using var p = new Pen(Color.White, 1.6f);
            g.DrawEllipse(p, data[i].X - 5, data[i].Y - 5, 10, 10);
        }
    }

    private static void DrawElementIcon(Graphics g, RectangleF r, int index, Color color)
    {
        using (var bg = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
            g.FillEllipse(bg, r);
        using (var bd = new Pen(Color.FromArgb(160, color), 1.2f))
            g.DrawEllipse(bd, r);

        float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var fill = new SolidBrush(Color.FromArgb(180, color));
        switch (index)
        {
            case 0:
                g.DrawEllipse(pen, cx - 4, cy - 6, 8, 12);
                g.DrawLine(pen, cx, cy - 5, cx, cy + 5);
                break;
            case 1:
                g.DrawBezier(pen, cx, cy + 5, cx + 6, cy - 2, cx + 2, cy - 7, cx, cy - 4);
                g.DrawBezier(pen, cx, cy + 5, cx - 6, cy - 2, cx - 2, cy - 7, cx, cy - 4);
                break;
            case 2:
                g.FillEllipse(fill, cx - 5, cy - 3, 10, 8);
                break;
            case 3:
                g.FillRectangle(fill, cx - 5, cy - 4, 3, 9);
                g.FillRectangle(fill, cx - 1, cy - 5, 3, 10);
                g.FillRectangle(fill, cx + 3, cy - 3, 3, 8);
                break;
            default:
                using (var drop = new GraphicsPath())
                {
                    drop.AddBezier(cx, cy - 6, cx + 5, cy - 1, cx + 4, cy + 5, cx, cy + 6);
                    drop.AddBezier(cx, cy + 6, cx - 4, cy + 5, cx - 5, cy - 1, cx, cy - 6);
                    g.FillPath(fill, drop);
                }
                break;
        }
    }
}
