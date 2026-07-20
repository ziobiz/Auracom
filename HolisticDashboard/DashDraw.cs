using System.Drawing;
using System.Drawing.Drawing2D;

namespace AuraComNext.HolisticDashboard;

/// <summary>대시보드 공통 의사 3D / 글래스 드로잉 헬퍼 (프로 의료 UI).</summary>
internal static class DashDraw
{
    public static readonly Color BgTop = Color.FromArgb(214, 226, 240);
    public static readonly Color BgBottom = Color.FromArgb(236, 242, 250);
    public static readonly Color Bg = Color.FromArgb(226, 234, 244);
    public static readonly Color Mint = Color.FromArgb(70, 195, 175);
    public static readonly Color TextDark = Color.FromArgb(38, 62, 88);
    public static readonly Color TextMuted = Color.FromArgb(95, 120, 145);

    public static void EnableQuality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
    }

    public static void FillDashboardBackground(Graphics g, Rectangle r)
    {
        using var bg = new LinearGradientBrush(r, BgTop, BgBottom, LinearGradientMode.Vertical);
        g.FillRectangle(bg, r);
        // Soft floor glow
        using var floor = new LinearGradientBrush(
            new Rectangle(r.X, r.Bottom - r.Height / 3, r.Width, r.Height / 3),
            Color.FromArgb(0, 255, 255, 255),
            Color.FromArgb(50, 180, 200, 220),
            LinearGradientMode.Vertical);
        g.FillRectangle(floor, r.X, r.Bottom - r.Height / 3, r.Width, r.Height / 3);
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = Math.Max(1, radius * 2);
        var p = new GraphicsPath();
        if (r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
        d = Math.Min(d, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillGlassCard(Graphics g, RectangleF r, float radius = 12f) =>
        FillGlassCardDeep(g, r, radius);

    public static void FillGlassCardDeep(Graphics g, RectangleF r, float radius = 14f)
    {
        // 가벼운 그림자 (전체 톤 정리)
        for (int i = 2; i >= 1; i--)
        {
            using var sh = new SolidBrush(Color.FromArgb(10 + i * 5, 40, 60, 90));
            using var path = RoundRect(new RectangleF(r.X + i, r.Y + i + 1, r.Width, r.Height), radius);
            g.FillPath(sh, path);
        }

        using (var path = RoundRect(r, radius))
        using (var face = new LinearGradientBrush(r,
                   Color.FromArgb(248, 255, 255, 255),
                   Color.FromArgb(210, 232, 242, 252),
                   LinearGradientMode.Vertical))
        {
            g.FillPath(face, path);
            using var border = new Pen(Color.FromArgb(200, 255, 255, 255), 1.4f);
            g.DrawPath(border, path);
            using var edge = new Pen(Color.FromArgb(70, 150, 175, 200), 1f);
            g.DrawPath(edge, path);
        }

        var gloss = new RectangleF(r.X + 3, r.Y + 2, r.Width - 6, r.Height * 0.32f);
        using (var glossPath = RoundRect(gloss, radius * 0.65f))
        using (var glossBrush = new LinearGradientBrush(gloss,
                   Color.FromArgb(70, 255, 255, 255),
                   Color.FromArgb(0, 255, 255, 255),
                   LinearGradientMode.Vertical))
            g.FillPath(glossBrush, glossPath);
    }

    public static void DrawGem(Graphics g, RectangleF box, Color color)
    {
        float cx = box.X + box.Width / 2f;
        float cy = box.Y + box.Height / 2f;
        float w = box.Width * 0.4f;
        float h = box.Height * 0.46f;
        var pts = new[]
        {
            new PointF(cx, cy - h),
            new PointF(cx + w, cy - h * 0.2f),
            new PointF(cx + w * 0.55f, cy + h),
            new PointF(cx - w * 0.55f, cy + h),
            new PointF(cx - w, cy - h * 0.2f)
        };
        using (var sh = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            var shadow = pts.Select(p => new PointF(p.X + 2f, p.Y + 2.5f)).ToArray();
            g.FillPolygon(sh, shadow);
        }
        using (var b = new LinearGradientBrush(box, ControlPaint.Light(color, 0.3f), color, LinearGradientMode.ForwardDiagonal))
            g.FillPolygon(b, pts);
        using (var p = new Pen(ControlPaint.Dark(color), 1.1f))
            g.DrawPolygon(p, pts);
        using (var hi = new SolidBrush(Color.FromArgb(160, 255, 255, 255)))
            g.FillPolygon(hi, new[] { pts[0], pts[1], new PointF(cx + w * 0.1f, cy - h * 0.05f) });
    }

    public static void DrawRingGauge(Graphics g, RectangleF box, float pct, Color ringColor, string label)
    {
        pct = Math.Clamp(pct, 0, 100);
        float thick = Math.Max(8f, box.Width * 0.11f);
        var track = box;
        track.Inflate(-3, -3);

        // Soft disc behind
        using (var disc = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            g.FillEllipse(disc, track);

        using (var trackPen = new Pen(Color.FromArgb(230, 236, 242), thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(trackPen, track, 0, 360);

        float sweep = 360f * (pct / 100f);
        using (var ringPen = new Pen(ringColor, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(ringPen, track, -90, sweep);

        // Inner glow arc
        var inner = track;
        inner.Inflate(-thick * 0.15f, -thick * 0.15f);
        using (var glow = new Pen(Color.FromArgb(70, ringColor), thick * 0.35f))
            g.DrawArc(glow, inner, -90, sweep);

        using var font = new Font("Segoe UI", Math.Max(9f, box.Width * 0.17f), FontStyle.Bold);
        using var brush = new SolidBrush(TextDark);
        string val = $"{pct:0}%";
        var sz = g.MeasureString(val, font);
        g.DrawString(val, font, brush, box.X + (box.Width - sz.Width) / 2, box.Y + (box.Height - sz.Height) / 2 - 6);

        using var small = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var muted = new SolidBrush(TextMuted);
        var lsz = g.MeasureString(label, small);
        g.DrawString(label, small, muted, box.X + (box.Width - lsz.Width) / 2, box.Bottom - 1);
    }

    public static PointF[] RegularPolygon(float cx, float cy, float radius, int n, double startAngle)
    {
        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double a = startAngle + Math.PI * 2 * i / n;
            pts[i] = new PointF(cx + radius * (float)Math.Cos(a), cy + radius * (float)Math.Sin(a));
        }
        return pts;
    }

    /// <summary>
    /// 카드 제목용: 너비를 넘으면 최대 2줄로 줄바꿈. 넘치면 말줄임.
    /// 반환: 실제 사용한 텍스트 높이.
    /// </summary>
    public static float DrawTextMaxTwoLines(
        Graphics g, string? text, Font font, Brush brush,
        RectangleF bounds, StringAlignment align = StringAlignment.Near)
    {
        if (string.IsNullOrEmpty(text) || bounds.Width < 4 || bounds.Height < 4)
            return 0f;

        float lineH = font.GetHeight(g);
        float maxH = Math.Min(bounds.Height, lineH * 2f + 2f);
        var box = new RectangleF(bounds.X, bounds.Y, bounds.Width, maxH);

        using var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = align,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisWord,
            FormatFlags = StringFormatFlags.LineLimit
        };

        // 한 줄에 들어가면 한 줄만
        var oneLine = g.MeasureString(text, font, new SizeF(float.MaxValue, lineH * 1.2f), fmt);
        if (oneLine.Width <= bounds.Width + 0.5f)
        {
            g.DrawString(text, font, brush, new RectangleF(bounds.X, bounds.Y, bounds.Width, lineH + 1), fmt);
            return lineH;
        }

        g.DrawString(text, font, brush, box, fmt);
        var used = g.MeasureString(text, font, new SizeF(bounds.Width, maxH), fmt);
        return Math.Min(maxH, Math.Max(lineH, used.Height));
    }
}
