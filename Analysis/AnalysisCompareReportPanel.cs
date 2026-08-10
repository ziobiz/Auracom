using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.Analysis;

/// <summary>
/// 세션 비교 보고서 — 이중 오행 레이더 + Energy/Autonomic/Stability/Neuro 막대·링.
/// </summary>
public sealed class AnalysisCompareReportPanel : Panel
{
    private HolisticDashboardModels.DashboardSnapshot? _recent;
    private HolisticDashboardModels.DashboardSnapshot? _past;
    private string _narrative = "";
    private string _recentLegend = "Recent";
    private string _pastLegend = "Past 7d+";
    private string _subtitle = "최근(실선) · 과거 7일+(점선) — 홀리스틱 Session State 기준";

    public AnalysisCompareReportPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        MinimumSize = new Size(200, 280);
    }

    public void Clear()
    {
        _recent = null;
        _past = null;
        _narrative = "고객을 선택하면 그래프 보고서가 표시됩니다.";
        _recentLegend = "Recent";
        _pastLegend = "Past 7d+";
        _subtitle = "최근(실선) · 과거 7일+(점선) — 홀리스틱 Session State 기준";
        Invalidate();
    }

    public void Bind(
        HolisticDashboardModels.DashboardSnapshot? recent,
        HolisticDashboardModels.DashboardSnapshot? past,
        string narrative,
        string? recentLegend = null,
        string? pastLegend = null,
        string? subtitle = null)
    {
        _recent = recent;
        _past = past;
        _narrative = narrative ?? "";
        if (!string.IsNullOrWhiteSpace(recentLegend))
            _recentLegend = recentLegend;
        if (!string.IsNullOrWhiteSpace(pastLegend))
            _pastLegend = pastLegend;
        if (!string.IsNullOrWhiteSpace(subtitle))
            _subtitle = subtitle;
        else if (!string.IsNullOrWhiteSpace(recentLegend) || !string.IsNullOrWhiteSpace(pastLegend))
            _subtitle = $"{_recentLegend}(실선) · {_pastLegend}(점선) — 홀리스틱 Session State 기준";
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        if (bounds.Width < 40 || bounds.Height < 40) return;

        DashDraw.FillGlassCardDeep(g, bounds, 16f);

        using var titleFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString("SESSION COMPARE REPORT", titleFont, titleBrush, bounds.X + 14, bounds.Y + 10);
        using var subFont = new Font("Segoe UI", 7.5f);
        using var subBrush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString(_subtitle, subFont, subBrush,
            bounds.X + 14, bounds.Y + 28);

        float top = bounds.Y + 48;
        float bottomPad = 58;
        float contentH = bounds.Bottom - top - bottomPad;
        float leftW = bounds.Width * 0.42f;
        float rightX = bounds.X + leftW + 8;
        float rightW = bounds.Right - rightX - 12;

        // 좌: 이중 레이더
        var radarBox = new RectangleF(bounds.X + 10, top, leftW - 6, contentH);
        DrawDualRadar(g, radarBox);

        // 우: 비교 바/링
        var metricsBox = new RectangleF(rightX, top, rightW, contentH);
        DrawMetricCharts(g, metricsBox);

        // 하단 내러티브
        var nar = new RectangleF(bounds.X + 12, bounds.Bottom - bottomPad + 4, bounds.Width - 24, bottomPad - 10);
        using (var path = DashDraw.RoundRect(nar, 8f))
        using (var fill = new SolidBrush(Color.FromArgb(210, 236, 244, 252)))
            g.FillPath(fill, path);
        using var narFont = new Font("Segoe UI", 7.5f);
        using var narBrush = new SolidBrush(DashDraw.TextDark);
        using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(_narrative.Replace("\r\n", "  "), narFont, narBrush,
                new RectangleF(nar.X + 8, nar.Y + 6, nar.Width - 16, nar.Height - 10), fmt);
    }

    private void DrawDualRadar(Graphics g, RectangleF box)
    {
        using (var path = DashDraw.RoundRect(box, 12f))
        using (var fill = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
            g.FillPath(fill, path);

        using var capFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var capBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString("Five Elements Balance", capFont, capBrush, box.X + 10, box.Y + 8);

        float cx = box.X + box.Width / 2f;
        float cy = box.Y + box.Height * 0.55f;
        float radius = Math.Min(box.Width, box.Height) * 0.32f;
        int n = 5;

        var disc = new RectangleF(cx - radius - 16, cy - radius - 16, (radius + 16) * 2, (radius + 16) * 2);
        using (var glow = new SolidBrush(Color.FromArgb(40, 100, 200, 175)))
            g.FillEllipse(glow, disc);

        using (var gridPen = new Pen(Color.FromArgb(150, 195, 210), 1f))
        {
            for (int ring = 1; ring <= 4; ring++)
                g.DrawPolygon(gridPen, DashDraw.RegularPolygon(cx, cy, radius * ring / 4f, n, -Math.PI / 2));
        }

        string[] labels = { "A", "B", "C", "D", "E" };
        using var labFont = new Font("Segoe UI", 7f, FontStyle.Bold);
        using var labBrush = new SolidBrush(DashDraw.TextDark);
        for (int i = 0; i < n; i++)
        {
            double a = -Math.PI / 2 + Math.PI * 2 * i / n;
            float lx = cx + (radius + 14) * (float)Math.Cos(a);
            float ly = cy + (radius + 14) * (float)Math.Sin(a);
            var sz = g.MeasureString(labels[i], labFont);
            g.DrawString(labels[i], labFont, labBrush, lx - sz.Width / 2f, ly - sz.Height / 2f);
        }

        if (_past != null)
            DrawRadarPolygon(g, cx, cy, radius, ValuesFrom(_past),
                Color.FromArgb(90, 120, 150, 200), Color.FromArgb(180, 90, 130, 190), dashed: true);
        if (_recent != null)
            DrawRadarPolygon(g, cx, cy, radius, ValuesFrom(_recent),
                Color.FromArgb(110, 55, 185, 150), Color.FromArgb(220, 40, 150, 130), dashed: false);

        // 범례
        float ly0 = box.Bottom - 22;
        DrawLegendSwatch(g, box.X + 12, ly0, Color.FromArgb(220, 40, 150, 130), _recentLegend, false);
        using var measureFont = new Font("Segoe UI", 7f);
        float secondX = box.X + 12 + 22 + g.MeasureString(_recentLegend, measureFont).Width + 16;
        DrawLegendSwatch(g, secondX, ly0, Color.FromArgb(180, 90, 130, 190), _pastLegend, true);
        if (_recent == null)
        {
            using var emptyFont = new Font("Segoe UI", 8.5f);
            using var emptyBrush = new SolidBrush(DashDraw.TextMuted);
            g.DrawString("최근 데이터 없음", emptyFont, emptyBrush, cx - 40, cy - 8);
        }
    }

    private static float[] ValuesFrom(HolisticDashboardModels.DashboardSnapshot s) =>
        new[]
        {
            Math.Clamp(s.Balance.A, 0, 100),
            Math.Clamp(s.Balance.B, 0, 100),
            Math.Clamp(s.Balance.C, 0, 100),
            Math.Clamp(s.Balance.D, 0, 100),
            Math.Clamp(s.Balance.E, 0, 100)
        };

    private static void DrawRadarPolygon(
        Graphics g, float cx, float cy, float radius, float[] values,
        Color fill, Color stroke, bool dashed)
    {
        int n = values.Length;
        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double a = -Math.PI / 2 + Math.PI * 2 * i / n;
            float r = radius * (values[i] / 100f);
            pts[i] = new PointF(cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a));
        }
        using (var b = new SolidBrush(fill))
            g.FillPolygon(b, pts);
        using var pen = new Pen(stroke, dashed ? 1.6f : 2.2f);
        if (dashed) pen.DashStyle = DashStyle.Dash;
        g.DrawPolygon(pen, pts);
        foreach (var p in pts)
        {
            using var dot = new SolidBrush(stroke);
            g.FillEllipse(dot, p.X - 3, p.Y - 3, 6, 6);
        }
    }

    private static void DrawLegendSwatch(Graphics g, float x, float y, Color c, string text, bool dashed)
    {
        using var pen = new Pen(c, 2f);
        if (dashed) pen.DashStyle = DashStyle.Dash;
        g.DrawLine(pen, x, y + 6, x + 18, y + 6);
        using var font = new Font("Segoe UI", 7f);
        using var brush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString(text, font, brush, x + 22, y);
    }

    private void DrawMetricCharts(Graphics g, RectangleF box)
    {
        using (var path = DashDraw.RoundRect(box, 12f))
        using (var fill = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
            g.FillPath(fill, path);

        using var capFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var capBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString("Metrics · Recent vs Past", capFont, capBrush, box.X + 10, box.Y + 8);

        if (_recent == null)
        {
            using var f = new Font("Segoe UI", 8.5f);
            using var b = new SolidBrush(DashDraw.TextMuted);
            g.DrawString("표시할 수치가 없습니다.", f, b, box.X + 16, box.Y + 40);
            return;
        }

        float y = box.Y + 28;
        float rowH = (box.Height - 36) / 5f;
        float barAreaW = box.Width - 24;

        // Energy
        DrawCompareBar(g, box.X + 12, y, barAreaW, rowH - 6, "Energy",
            _recent.EnergyLevel, _past?.EnergyLevel,
            Color.FromArgb(50, 150, 200));
        y += rowH;

        // Autonomic as twin mini bars
        DrawTwinBars(g, box.X + 12, y, barAreaW, rowH - 6, "Autonomic",
            "S", _recent.Sympathetic, _past?.Sympathetic, Color.FromArgb(90, 175, 120),
            "P", _recent.Parasympathetic, _past?.Parasympathetic, Color.FromArgb(70, 160, 200));
        y += rowH;

        // Stability rings row
        DrawTwinRings(g, box.X + 12, y, barAreaW, rowH - 4,
            "Stability",
            "Cog", _recent.CognitiveStability, _past?.CognitiveStability, Color.FromArgb(55, 185, 150),
            "Emo", _recent.EmotionalStability, _past?.EmotionalStability, Color.FromArgb(70, 150, 220));
        y += rowH;

        // Neuro
        DrawTwinBars(g, box.X + 12, y, barAreaW, rowH - 6, "Neuro",
            "D", _recent.Dopamine, _past?.Dopamine, Color.FromArgb(200, 140, 60),
            "S", _recent.Serotonin, _past?.Serotonin, Color.FromArgb(160, 100, 180));
        y += rowH;

        // Balance Ave
        float rAve = Ave(_recent);
        float? pAve = _past != null ? Ave(_past) : null;
        DrawCompareBar(g, box.X + 12, y, barAreaW, rowH - 6, "오행 Ave",
            rAve, pAve, Color.FromArgb(55, 175, 145));
    }

    private static float Ave(HolisticDashboardModels.DashboardSnapshot s)
    {
        var b = s.Balance;
        return b.Ave > 0 ? b.Ave : (b.A + b.B + b.C + b.D + b.E) / 5f;
    }

    private static void DrawCompareBar(
        Graphics g, float x, float y, float w, float h,
        string label, float recent, float? past, Color color)
    {
        using var labFont = new Font("Segoe UI Semibold", 7f, FontStyle.Bold);
        using var labBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString(label, labFont, labBrush, x, y);

        float trackY = y + 14;
        float trackH = Math.Max(8f, h - 18);
        var track = new RectangleF(x, trackY, w, trackH);
        using (var path = DashDraw.RoundRect(track, trackH / 2f))
        using (var tb = new SolidBrush(Color.FromArgb(235, 240, 246)))
            g.FillPath(tb, path);

        if (past.HasValue)
        {
            float pw = Math.Max(trackH, w * Math.Clamp(past.Value, 0, 100) / 100f);
            var pastRect = new RectangleF(x, trackY, pw, trackH);
            using (var path = DashDraw.RoundRect(pastRect, trackH / 2f))
            using (var pb = new HatchBrush(HatchStyle.ForwardDiagonal,
                       Color.FromArgb(160, color), Color.FromArgb(80, color)))
                g.FillPath(pb, path);
        }

        float rw = Math.Max(trackH, w * Math.Clamp(recent, 0, 100) / 100f);
        var recentRect = new RectangleF(x, trackY, rw, trackH);
        using (var path = DashDraw.RoundRect(recentRect, trackH / 2f))
        using (var rb = new LinearGradientBrush(recentRect, ControlPaint.Light(color), color, LinearGradientMode.Horizontal))
            g.FillPath(rb, path);

        using var valFont = new Font("Segoe UI", 7f, FontStyle.Bold);
        using var valBrush = new SolidBrush(DashDraw.TextMuted);
        string val = past.HasValue ? $"{recent:0} ← {past.Value:0}" : $"{recent:0}";
        var sz = g.MeasureString(val, valFont);
        g.DrawString(val, valFont, valBrush, x + w - sz.Width, y);
    }

    private static void DrawTwinBars(
        Graphics g, float x, float y, float w, float h,
        string title,
        string aLabel, float aRecent, float? aPast, Color aColor,
        string bLabel, float bRecent, float? bPast, Color bColor)
    {
        using var labFont = new Font("Segoe UI Semibold", 7f, FontStyle.Bold);
        using var labBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString(title, labFont, labBrush, x, y);

        float half = (w - 8) / 2f;
        float barY = y + 14;
        float barH = Math.Max(8f, h - 18);
        DrawMiniBar(g, x, barY, half, barH, aLabel, aRecent, aPast, aColor);
        DrawMiniBar(g, x + half + 8, barY, half, barH, bLabel, bRecent, bPast, bColor);
    }

    private static void DrawMiniBar(
        Graphics g, float x, float y, float w, float h,
        string label, float recent, float? past, Color color)
    {
        using var f = new Font("Segoe UI", 6.5f);
        using var b = new SolidBrush(DashDraw.TextMuted);
        g.DrawString($"{label} {recent:0}", f, b, x, y - 12);

        var track = new RectangleF(x, y, w, h);
        using (var path = DashDraw.RoundRect(track, h / 2f))
        using (var tb = new SolidBrush(Color.FromArgb(235, 240, 246)))
            g.FillPath(tb, path);
        if (past.HasValue)
        {
            float pw = Math.Max(h, w * Math.Clamp(past.Value, 0, 100) / 100f);
            using (var path = DashDraw.RoundRect(new RectangleF(x, y, pw, h), h / 2f))
            using (var pb = new SolidBrush(Color.FromArgb(100, color)))
                g.FillPath(pb, path);
        }
        float rw = Math.Max(h, w * Math.Clamp(recent, 0, 100) / 100f);
        using (var path = DashDraw.RoundRect(new RectangleF(x, y, rw, h), h / 2f))
        using (var rb = new SolidBrush(color))
            g.FillPath(rb, path);
    }

    private static void DrawTwinRings(
        Graphics g, float x, float y, float w, float h,
        string title,
        string aLabel, float aRecent, float? aPast, Color aColor,
        string bLabel, float bRecent, float? bPast, Color bColor)
    {
        using var labFont = new Font("Segoe UI Semibold", 7f, FontStyle.Bold);
        using var labBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString(title, labFont, labBrush, x, y);

        float size = Math.Min(h - 4, w * 0.22f);
        float cy = y + h * 0.55f;
        float ax = x + w * 0.28f;
        float bx = x + w * 0.72f;
        DrawRing(g, ax, cy, size, aRecent, aPast, aColor, aLabel);
        DrawRing(g, bx, cy, size, bRecent, bPast, bColor, bLabel);
    }

    private static void DrawRing(
        Graphics g, float cx, float cy, float size,
        float recent, float? past, Color color, string label)
    {
        var box = new RectangleF(cx - size / 2f, cy - size / 2f, size, size);
        float thick = Math.Max(3.5f, size * 0.14f);
        using (var track = new Pen(Color.FromArgb(220, 230, 238), thick))
            g.DrawArc(track, box, 0, 360);
        if (past.HasValue)
        {
            using var pastPen = new Pen(Color.FromArgb(100, color), thick * 0.7f)
            {
                DashStyle = DashStyle.Dot,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawArc(pastPen, box, -90, 360f * (Math.Clamp(past.Value, 0, 100) / 100f));
        }
        using var ring = new Pen(color, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(ring, box, -90, 360f * (Math.Clamp(recent, 0, 100) / 100f));

        using var vf = new Font("Segoe UI", Math.Max(7f, size * 0.22f), FontStyle.Bold);
        using var vb = new SolidBrush(DashDraw.TextDark);
        string t = $"{recent:0}";
        var sz = g.MeasureString(t, vf);
        g.DrawString(t, vf, vb, cx - sz.Width / 2f, cy - sz.Height / 2f - 2);
        using var lf = new Font("Segoe UI", 6f);
        using var lb = new SolidBrush(DashDraw.TextMuted);
        var lsz = g.MeasureString(label, lf);
        g.DrawString(label, lf, lb, cx - lsz.Width / 2f, cy + size / 2f - 2);
    }
}
