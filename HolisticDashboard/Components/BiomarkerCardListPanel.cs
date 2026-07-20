using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>오라 아래 Biomarkers — 값 + 좌→우 막대 그래프.</summary>
public class BiomarkerCardListPanel : Panel
{
    private static readonly Regex FirstNumber = new(@"[-+]?\d*\.?\d+", RegexOptions.Compiled);
    private static readonly Regex RefRange = new(
        @"([-+]?\d*\.?\d+)\s*[–\-~〜]\s*([-+]?\d*\.?\d+)",
        RegexOptions.Compiled);

    private List<HolisticDashboardModels.BiomarkerItem> _items = new();

    public BiomarkerCardListPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Margin = new Padding(0);
        _items = DefaultItems();
    }

    public static List<HolisticDashboardModels.BiomarkerItem> DefaultItems() => new()
    {
        new() { Name = "ACTH", ValueText = "1.5 pg/ml", RefText = "1.0–4.0", GemColor = Color.FromArgb(70, 190, 120), Level = 0.17f },
        new() { Name = "Cortisol", ValueText = "12.4 µg/dl", RefText = "5.0–25.0", GemColor = Color.FromArgb(230, 140, 55), Level = 0.37f },
        new() { Name = "Electrolytes", ValueText = "142 mmol/L", RefText = "135–145", GemColor = Color.FromArgb(230, 195, 50), Level = 0.70f },
        new() { Name = "Potassium", ValueText = "4.2 mmol/L", RefText = "3.5–5.1", GemColor = Color.FromArgb(70, 140, 220), Level = 0.44f },
        new() { Name = "Creatinine", ValueText = "0.9 mg/dl", RefText = "0.6–1.2", GemColor = Color.FromArgb(160, 175, 195), Level = 0.50f },
    };

    public void SetItems(IReadOnlyList<HolisticDashboardModels.BiomarkerItem> items)
    {
        _items = items?.Count > 0 ? items.ToList() : DefaultItems();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, bounds, 12f);

        using var titleFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString("BIOMARKERS", titleFont, titleBrush, bounds.X + 10, bounds.Y + 6);

        float y = bounds.Y + 22;
        float gap = 3f;
        int n = Math.Max(1, _items.Count);
        float cardH = Math.Max(28f, (bounds.Bottom - y - 5 - gap * (n - 1)) / n);

        using var nameFont = new Font("Segoe UI Semibold", 7f, FontStyle.Bold);
        using var valFont = new Font("Segoe UI", 7f, FontStyle.Bold);
        using var refFont = new Font("Segoe UI", 5.5f);

        foreach (var item in _items)
        {
            var card = new RectangleF(bounds.X + 8, y, bounds.Width - 16, cardH);
            using (var path = DashDraw.RoundRect(card, 6f))
            using (var fill = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                g.FillPath(fill, path);

            var strip = new RectangleF(card.X + 4, card.Y + 3, 3.5f, card.Height - 6);
            using (var sp = DashDraw.RoundRect(strip, 2f))
            using (var sb = new SolidBrush(item.GemColor))
                g.FillPath(sb, sp);

            float padL = card.X + 12;
            float padR = card.Right - 8;
            float contentW = Math.Max(20f, padR - padL);

            // 상단: 이름 | 값
            float textY = card.Y + 3;
            using (var nb = new SolidBrush(DashDraw.TextDark))
                g.DrawString(item.Name, nameFont, nb, padL, textY);

            using (var vb = new SolidBrush(Color.FromArgb(40, 110, 140)))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Far })
                g.DrawString(item.ValueText, valFont, vb,
                    new RectangleF(padL, textY, contentW, 12), fmt);

            // 중간: 좌→우 막대
            float barH = Math.Clamp(cardH * 0.28f, 5f, 8f);
            float barY = card.Y + Math.Max(14f, cardH * 0.42f);
            var track = new RectangleF(padL, barY, contentW, barH);
            DrawLevelBar(g, track, ResolveLevel(item), item.GemColor);

            // 하단: 기준 범위
            using (var rb = new SolidBrush(DashDraw.TextMuted))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Far })
                g.DrawString(item.RefText, refFont, rb,
                    new RectangleF(padL, track.Bottom + 1, contentW, 10), fmt);

            y += cardH + gap;
            if (y > bounds.Bottom - 3) break;
        }
    }

    private static void DrawLevelBar(Graphics g, RectangleF track, float level, Color gem)
    {
        level = Math.Clamp(level, 0f, 1f);

        using (var path = DashDraw.RoundRect(track, track.Height / 2f))
        using (var trackBrush = new SolidBrush(Color.FromArgb(235, 240, 246)))
            g.FillPath(trackBrush, path);

        if (level <= 0.01f) return;

        float fillW = Math.Max(track.Height, track.Width * level);
        var fillRect = new RectangleF(track.X, track.Y, fillW, track.Height);
        using (var path = DashDraw.RoundRect(fillRect, track.Height / 2f))
        using (var brush = new LinearGradientBrush(
                   fillRect,
                   Color.FromArgb(255, gem),
                   Color.FromArgb(180, gem.R, gem.G, gem.B),
                   LinearGradientMode.Horizontal))
            g.FillPath(brush, path);

        // 끝 캡 하이라이트
        float cap = Math.Min(track.Height * 0.9f, fillW);
        var highlight = new RectangleF(fillRect.Right - cap, fillRect.Y, cap, fillRect.Height);
        using (var path = DashDraw.RoundRect(highlight, track.Height / 2f))
        using (var hb = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            g.FillPath(hb, path);
    }

    private static float ResolveLevel(HolisticDashboardModels.BiomarkerItem item)
    {
        if (item.Level >= 0f)
            return Math.Clamp(item.Level, 0f, 1f);

        if (TryParseRefRange(item.RefText, out float lo, out float hi) &&
            TryParseLeadingNumber(item.ValueText, out float val) &&
            hi > lo)
            return Math.Clamp((val - lo) / (hi - lo), 0f, 1f);

        return 0.5f;
    }

    private static bool TryParseLeadingNumber(string text, out float value)
    {
        value = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var m = FirstNumber.Match(text);
        return m.Success &&
               float.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryParseRefRange(string text, out float lo, out float hi)
    {
        lo = hi = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var m = RefRange.Match(text);
        if (!m.Success) return false;
        return float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out lo)
               && float.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out hi);
    }
}
