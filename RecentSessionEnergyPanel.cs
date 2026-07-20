using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>최근 세션 에너지 — 카드 스택(의사 3D 그림자).</summary>
public sealed class RecentSessionEnergyPanel : Panel
{
    public readonly record struct Entry(string Label, int Energy, Color Accent);

    private Entry[] _entries = Array.Empty<Entry>();
    private int _selectedIndex = -1;

    public RecentSessionEnergyPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        Padding = new Padding(6);
    }

    public void SetEntries(IReadOnlyList<Entry> entries, int selectedIndex = -1)
    {
        _entries = entries?.ToArray() ?? Array.Empty<Entry>();
        _selectedIndex = selectedIndex;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var bounds = ClientRectangle;
        bounds.Inflate(-4, -4);

        using var titleFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(60, 90, 120));
        g.DrawString("최근 세션 에너지", titleFont, titleBrush, bounds.X + 2, bounds.Y);

        float y = bounds.Y + 22;
        if (_entries.Length == 0)
        {
            using var muted = new SolidBrush(Color.FromArgb(140, 150, 165));
            using var f = new Font("Segoe UI", 8.5f);
            g.DrawString("기록 없음", f, muted, bounds.X + 4, y);
            return;
        }

        float cardH = Math.Min(28f, (bounds.Bottom - y - 4) / Math.Max(1, _entries.Length) - 3);
        cardH = Math.Max(22f, cardH);
        using var bodyFont = new Font("Segoe UI", 8.5f);
        using var textBrush = new SolidBrush(Color.FromArgb(50, 65, 85));

        for (int i = 0; i < _entries.Length; i++)
        {
            var entry = _entries[i];
            bool sel = i == _selectedIndex;
            float lift = sel ? 1.5f : 0f;
            var card = new RectangleF(bounds.X + 2 + lift, y - lift, bounds.Width - 6 - lift, cardH);

            // Drop shadow
            using (var shadow = new SolidBrush(Color.FromArgb(sel ? 50 : 28, 0, 0, 0)))
                g.FillRoundedRect(new RectangleF(card.X + 2, card.Y + 2.5f, card.Width, card.Height), 5f, shadow);

            using (var face = new LinearGradientBrush(card,
                       Color.FromArgb(255, 255, 255),
                       Color.FromArgb(sel ? 235 : 245, sel ? 242 : 248, sel ? 248 : 252),
                       LinearGradientMode.Vertical))
                g.FillRoundedRect(card, 5f, face);

            using (var border = new Pen(Color.FromArgb(sel ? 120 : 200, 180, 190, 205), sel ? 1.5f : 1f))
                g.DrawRoundedRect(card, 5f, border);

            // Left accent bar (3D bevel)
            var accent = entry.Accent.IsEmpty ? Color.FromArgb(0, 140, 100) : entry.Accent;
            var bar = new RectangleF(card.X + 1, card.Y + 3, 5, card.Height - 6);
            using (var ab = new LinearGradientBrush(bar,
                       ControlPaint.Light(accent), accent, LinearGradientMode.Horizontal))
                g.FillRectangle(ab, bar);

            string line = $"{entry.Label}: {entry.Energy} / 100";
            g.DrawString(line, bodyFont, textBrush, card.X + 12, card.Y + (card.Height - bodyFont.Height) / 2f);

            y += cardH + 4;
            if (y > bounds.Bottom - 4) break;
        }
    }
}

internal static class GraphicsRoundExt
{
    public static void FillRoundedRect(this Graphics g, RectangleF r, float radius, Brush brush)
    {
        using var path = RoundedPath(r, radius);
        g.FillPath(brush, path);
    }

    public static void DrawRoundedRect(this Graphics g, RectangleF r, float radius, Pen pen)
    {
        using var path = RoundedPath(r, radius);
        g.DrawPath(pen, path);
    }

    private static GraphicsPath RoundedPath(RectangleF r, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        if (d <= 0) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
