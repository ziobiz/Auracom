using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 측정 화면용 차트 패널 (의사 3D).
/// Tag: BalanceRadar, EnergyLevel, Activity, Vigor, BalanceBar, WarmCoolDonut
/// </summary>
public class MeasureChartPanel : Panel
{
    private float[] _values = Array.Empty<float>();
    private readonly Color _chartColor = Color.FromArgb(0, 120, 190);
    private bool _useHolisticStyle = true;

    /// <summary>세션 색에 맞춘 차트/막대 액센트 (오행 축 색과는 별개).</summary>
    public Color? AccentColor { get; set; }

    /// <summary>홀리스틱뷰 테마: 의사 3D·오행 라벨. false면 평면 차트.</summary>
    public bool UseHolisticStyle
    {
        get => _useHolisticStyle;
        set
        {
            if (_useHolisticStyle == value) return;
            _useHolisticStyle = value;
            Invalidate();
        }
    }

    public MeasureChartPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void SetData(float[]? values)
    {
        _values = values ?? Array.Empty<float>();
        Invalidate();
    }

    public void SetData(int singleValue)
    {
        _values = new[] { (float)Math.Clamp(singleValue, 0, 100) };
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var r = ClientRectangle;
        if (r.Width <= 2 || r.Height <= 2) return;

        var tag = Tag?.ToString() ?? "";
        if (_useHolisticStyle)
        {
            switch (tag)
            {
                case "BalanceRadar" when _values.Length >= 3:
                    DrawRadar3D(g, r);
                    break;
                case "EnergyLevel":
                case "Activity":
                    if (_values.Length >= 1)
                        DrawTubeGauge(g, r, GetBarColor());
                    break;
                case "Vigor" when _values.Length >= 1:
                    DrawVigorSlab3D(g, r);
                    break;
                case "BalanceBar" when _values.Length >= 3:
                    DrawBalanceBars3D(g, r);
                    break;
                case "WarmCoolDonut" when _values.Length >= 3:
                    DrawWarmCoolDonut3D(g, r);
                    break;
            }
        }
        else
        {
            switch (tag)
            {
                case "BalanceRadar" when _values.Length >= 3:
                    DrawRadarFlat(g, r);
                    break;
                case "EnergyLevel":
                case "Activity":
                    if (_values.Length >= 1)
                        DrawBarFlat(g, r, horizontal: true);
                    break;
                case "Vigor" when _values.Length >= 1:
                    DrawBarFlat(g, r, horizontal: false);
                    break;
                case "BalanceBar" when _values.Length >= 3:
                    DrawBalanceBarsFlat(g, r);
                    break;
            }
        }
    }

    private Color GetBarColor()
    {
        var c = AccentColor ?? _chartColor;
        return c;
    }

    private Color GetBarColorTransparent(int alpha)
    {
        var c = AccentColor ?? _chartColor;
        return Color.FromArgb(alpha, c.R, c.G, c.B);
    }

    // ---------- Flat (비-홀리스틱) ----------

    private void DrawRadarFlat(Graphics g, Rectangle r)
    {
        int n = Math.Min(_values.Length, 6);
        if (n < 3) return;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float radius = Math.Min(r.Width, r.Height) / 2f * 0.85f;
        using var pen = new Pen(GetBarColor(), 2f);
        using var brush = new SolidBrush(GetBarColorTransparent(60));
        var points = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            float angle = (float)(Math.PI * 2 * i / n - Math.PI / 2);
            float v = Math.Clamp(_values[i], 0, 100) / 100f * radius;
            points[i] = new PointF(cx + v * (float)Math.Cos(angle), cy + v * (float)Math.Sin(angle));
        }
        g.DrawPolygon(Pens.LightGray, points);
        g.FillPolygon(brush, points);
        g.DrawPolygon(pen, points);
    }

    private void DrawBarFlat(Graphics g, Rectangle r, bool horizontal)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        if (horizontal)
        {
            int barW = (int)(r.Width * v);
            if (barW > 0)
            {
                using var b = new SolidBrush(GetBarColor());
                g.FillRectangle(b, r.X, r.Y, barW, r.Height);
            }
        }
        else
        {
            int barH = (int)(r.Height * v);
            if (barH > 0)
            {
                using var b = new SolidBrush(Color.FromArgb(180, 100, 0));
                g.FillRectangle(b, r.X, r.Y + r.Height - barH, r.Width, barH);
            }
        }
        g.DrawRectangle(Pens.LightGray, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    private void DrawBalanceBarsFlat(Graphics g, Rectangle r)
    {
        int n = Math.Min(_values.Length, 6);
        int barW = Math.Max(4, (r.Width - (n + 1) * 4) / n);
        for (int i = 0; i < n; i++)
        {
            float val = Math.Clamp(_values[i], 0, 100) / 100f;
            int h = (int)(r.Height * val);
            int x = r.X + 4 + i * (barW + 4);
            if (h > 0)
            {
                using var b = new SolidBrush(GetBarColor());
                g.FillRectangle(b, x, r.Y + r.Height - h, barW, h);
            }
            g.DrawRectangle(Pens.LightGray, x, r.Y, barW, r.Height - 1);
        }
    }

    // ---------- Balance Radar (오행 Balance Diagram) ----------

    private void DrawRadar3D(Graphics g, Rectangle r)
    {
        int n = Math.Min(_values.Length, 5);
        if (n < 3) return;

        // Legend strip at bottom
        float legendH = Math.Min(42f, r.Height * 0.28f);
        var plot = new RectangleF(r.X + 4, r.Y + 2, r.Width - 8, r.Height - legendH - 4);
        float cx = plot.X + plot.Width / 2f;
        float cy = plot.Y + plot.Height / 2f;
        float radius = Math.Min(plot.Width, plot.Height) / 2f * 0.72f;

        // Outer circular bezel (pseudo-3D ring)
        float bezelOuter = radius + 10f;
        var bezelRect = new RectangleF(cx - bezelOuter, cy - bezelOuter, bezelOuter * 2, bezelOuter * 2);
        using (var rim = new LinearGradientBrush(bezelRect,
                   Color.FromArgb(245, 248, 252), Color.FromArgb(170, 180, 195), LinearGradientMode.ForwardDiagonal))
            g.FillEllipse(rim, bezelRect);
        using (var dark = new Pen(Color.FromArgb(140, 150, 165), 2.2f))
            g.DrawEllipse(dark, bezelRect);
        using (var hi = new Pen(Color.FromArgb(255, 255, 255), 1.5f))
            g.DrawArc(hi, bezelRect, 200, 100);

        // Inner face
        var face = new RectangleF(cx - radius - 2, cy - radius - 2, (radius + 2) * 2, (radius + 2) * 2);
        using (var faceBrush = new SolidBrush(Color.FromArgb(252, 253, 255)))
            g.FillEllipse(faceBrush, face);
        using (var faceEdge = new Pen(Color.FromArgb(200, 210, 220), 1f))
            g.DrawEllipse(faceEdge, face);

        // Concentric pentagon grids (3 levels)
        using (var gridPen = new Pen(Color.FromArgb(210, 218, 228), 1f))
        {
            for (int ring = 1; ring <= 3; ring++)
            {
                float rr = radius * ring / 3f;
                g.DrawPolygon(gridPen, RegularPolygon(cx, cy, rr, n, -Math.PI / 2));
            }
        }

        // Axis spokes + endpoint markers
        for (int i = 0; i < n; i++)
        {
            float angle = (float)(Math.PI * 2 * i / n - Math.PI / 2);
            var tip = new PointF(cx + radius * (float)Math.Cos(angle), cy + radius * (float)Math.Sin(angle));
            using (var spoke = new Pen(Color.FromArgb(190, 200, 210), 1f))
                g.DrawLine(spoke, cx, cy, tip.X, tip.Y);

            var el = AuraComFiveElements.Get(i);
            float mx = cx + (radius + 16f) * (float)Math.Cos(angle);
            float my = cy + (radius + 16f) * (float)Math.Sin(angle);

            // Color chip
            float chip = 7f;
            using (var cb = new SolidBrush(el.Color))
                g.FillEllipse(cb, mx - chip / 2, my - chip / 2 - 8, chip, chip);
            using (var cp = new Pen(Color.FromArgb(80, 80, 80), 0.8f))
                g.DrawEllipse(cp, mx - chip / 2, my - chip / 2 - 8, chip, chip);

            using var font = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.FromArgb(40, 50, 65));
            string label = $"{el.Letter}:{el.Hanja}";
            var sz = g.MeasureString(label, font);
            g.DrawString(label, font, brush, mx - sz.Width / 2f, my - 2);
        }

        // Ave ring (red) — constant Ave radius
        float ave = 0;
        for (int i = 0; i < n; i++) ave += Math.Clamp(_values[i], 0, 100);
        ave /= n;
        float aveR = ave / 100f * radius;
        var avePts = RegularPolygon(cx, cy, aveR, n, -Math.PI / 2);
        using (var avePen = new Pen(AuraComFiveElements.AveStroke, 1.8f) { DashStyle = DashStyle.Dash })
            g.DrawPolygon(avePen, avePts);

        // Data polygon
        var dataPts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            float angle = (float)(Math.PI * 2 * i / n - Math.PI / 2);
            float v = Math.Clamp(_values[i], 0, 100) / 100f * radius;
            dataPts[i] = new PointF(cx + v * (float)Math.Cos(angle), cy + v * (float)Math.Sin(angle));
        }

        // Soft shadow under data
        var shadowPts = new PointF[n];
        for (int i = 0; i < n; i++)
            shadowPts[i] = new PointF(dataPts[i].X + 2.5f, dataPts[i].Y + 3f);
        using (var sh = new SolidBrush(Color.FromArgb(35, 0, 40, 60)))
            g.FillPolygon(sh, shadowPts);

        using (var fill = new SolidBrush(AuraComFiveElements.DataFill))
            g.FillPolygon(fill, dataPts);
        using (var stroke = new Pen(AuraComFiveElements.DataStroke, 2.2f))
            g.DrawPolygon(stroke, dataPts);

        // Vertex dots with element color
        for (int i = 0; i < n; i++)
        {
            var el = AuraComFiveElements.Get(i);
            using var b = new SolidBrush(el.Color);
            g.FillEllipse(b, dataPts[i].X - 3.5f, dataPts[i].Y - 3.5f, 7f, 7f);
            using var p = new Pen(Color.White, 1.2f);
            g.DrawEllipse(p, dataPts[i].X - 3.5f, dataPts[i].Y - 3.5f, 7f, 7f);
        }

        // Legend
        DrawRadarLegend(g, new RectangleF(r.X + 4, r.Bottom - legendH, r.Width - 8, legendH - 2), n);
    }

    private static void DrawRadarLegend(Graphics g, RectangleF area, int n)
    {
        using var font = new Font("Segoe UI", 6.5f);
        float colW = area.Width / Math.Max(1, n);
        for (int i = 0; i < n; i++)
        {
            var el = AuraComFiveElements.Get(i);
            float x = area.X + i * colW;
            using var chip = new SolidBrush(el.Color);
            g.FillRectangle(chip, x + 2, area.Y + 2, 8, 8);
            using var tb = new SolidBrush(Color.FromArgb(70, 85, 105));
            g.DrawString($"{el.Letter}:{el.Hanja}", font, tb, x + 12, area.Y);
            g.DrawString(el.OrgansEn, font, tb, x + 2, area.Y + 12);
        }
    }

    private static PointF[] RegularPolygon(float cx, float cy, float radius, int n, double startAngle)
    {
        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double a = startAngle + Math.PI * 2 * i / n;
            pts[i] = new PointF(cx + radius * (float)Math.Cos(a), cy + radius * (float)Math.Sin(a));
        }
        return pts;
    }

    // ---------- Tube gauges (Energy / Activity) ----------

    private void DrawTubeGauge(Graphics g, Rectangle r, Color accent)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        float pad = 6f;
        float h = Math.Max(14f, r.Height - pad * 2);
        float y = r.Y + (r.Height - h) / 2f;
        float x = r.X + pad;
        float w = r.Width - pad * 2;
        float cap = h * 0.55f;

        // Track body (cylinder)
        var track = new RectangleF(x + cap / 2, y, Math.Max(1, w - cap), h);
        using (var trackBrush = new LinearGradientBrush(track,
                   Color.FromArgb(230, 235, 240), Color.FromArgb(200, 208, 218), LinearGradientMode.Vertical))
            g.FillRectangle(trackBrush, track);

        // Left / right caps
        DrawTubeCap(g, x, y, cap, h, Color.FromArgb(210, 218, 228), Color.FromArgb(180, 190, 200));
        DrawTubeCap(g, x + w - cap, y, cap, h, Color.FromArgb(210, 218, 228), Color.FromArgb(180, 190, 200));

        // Fill
        float fillW = track.Width * v;
        if (fillW > 1)
        {
            var fill = new RectangleF(track.X, track.Y, fillW, track.Height);
            using (var fb = new LinearGradientBrush(fill,
                       ControlPaint.Light(accent), accent, LinearGradientMode.Vertical))
                g.FillRectangle(fb, fill);
            // Specular highlight
            var hi = new RectangleF(fill.X, fill.Y + 2, fill.Width, fill.Height * 0.35f);
            using (var hb = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                g.FillRectangle(hb, hi);
            // Moving cap at fill end
            float fx = track.X + fillW - cap / 2f;
            DrawTubeCap(g, Math.Max(x, fx), y, cap, h, ControlPaint.Light(accent), accent);
        }

        using (var edge = new Pen(Color.FromArgb(160, 170, 185), 1f))
        {
            g.DrawRectangle(edge, track.X, track.Y, track.Width, track.Height);
        }

        using var font = new Font("Segoe UI", 8f, FontStyle.Bold);
        using var tb = new SolidBrush(Color.FromArgb(50, 60, 75));
        string txt = $"{(int)Math.Round(v * 100)}";
        var sz = g.MeasureString(txt, font);
        g.DrawString(txt, font, tb, track.X + track.Width / 2 - sz.Width / 2, y + (h - sz.Height) / 2);
    }

    private static void DrawTubeCap(Graphics g, float x, float y, float w, float h, Color light, Color dark)
    {
        var ellipse = new RectangleF(x, y, w, h);
        using var b = new LinearGradientBrush(ellipse, light, dark, LinearGradientMode.ForwardDiagonal);
        g.FillEllipse(b, ellipse);
        using var p = new Pen(Color.FromArgb(120, 130, 145), 1f);
        g.DrawEllipse(p, ellipse);
        using var hi = new Pen(Color.FromArgb(160, 255, 255, 255), 1.2f);
        g.DrawArc(hi, ellipse, 200, 90);
    }

    // ---------- Vigor 3D slab ----------

    private void DrawVigorSlab3D(Graphics g, Rectangle r)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        float pad = 8f;
        float depth = Math.Min(12f, r.Height * 0.25f);
        float maxW = r.Width - pad * 2 - depth;
        float bodyH = Math.Max(16f, r.Height - pad * 2 - depth);
        float y = r.Y + pad + depth * 0.3f;
        float x = r.X + pad;

        // Floor plane
        var floor = new PointF[]
        {
            new(x, y + bodyH),
            new(x + maxW, y + bodyH),
            new(x + maxW + depth, y + bodyH + depth * 0.55f),
            new(x + depth, y + bodyH + depth * 0.55f)
        };
        using (var fb = new SolidBrush(Color.FromArgb(235, 238, 242)))
            g.FillPolygon(fb, floor);
        using (var fp = new Pen(Color.FromArgb(200, 205, 215), 1f))
            g.DrawPolygon(fp, floor);

        float slabW = Math.Max(4f, maxW * v);
        Color baseC = Color.FromArgb(180, 100, 30);
        Color lightC = Color.FromArgb(220, 150, 70);
        Color darkC = Color.FromArgb(130, 70, 20);

        // Front face
        var front = new RectangleF(x, y, slabW, bodyH);
        using (var frontB = new LinearGradientBrush(front, lightC, baseC, LinearGradientMode.Vertical))
            g.FillRectangle(frontB, front);

        // Top face
        var top = new PointF[]
        {
            new(x, y),
            new(x + slabW, y),
            new(x + slabW + depth * 0.7f, y - depth * 0.55f),
            new(x + depth * 0.7f, y - depth * 0.55f)
        };
        using (var topB = new SolidBrush(ControlPaint.Light(lightC)))
            g.FillPolygon(topB, top);

        // Right face
        var right = new PointF[]
        {
            new(x + slabW, y),
            new(x + slabW + depth * 0.7f, y - depth * 0.55f),
            new(x + slabW + depth * 0.7f, y + bodyH - depth * 0.55f),
            new(x + slabW, y + bodyH)
        };
        using (var rightB = new SolidBrush(darkC))
            g.FillPolygon(rightB, right);

        using (var edge = new Pen(Color.FromArgb(90, 50, 15), 1f))
        {
            g.DrawRectangle(edge, front.X, front.Y, front.Width, front.Height);
            g.DrawPolygon(edge, top);
            g.DrawPolygon(edge, right);
        }

        using var font = new Font("Segoe UI", 9f, FontStyle.Bold);
        using var tb = new SolidBrush(Color.White);
        string txt = $"{(int)Math.Round(v * 100)}%";
        var sz = g.MeasureString(txt, font);
        if (slabW > sz.Width + 8)
            g.DrawString(txt, font, tb, x + (slabW - sz.Width) / 2, y + (bodyH - sz.Height) / 2);
        else
        {
            using var darkText = new SolidBrush(Color.FromArgb(80, 50, 20));
            g.DrawString(txt, font, darkText, x + slabW + depth + 4, y + (bodyH - sz.Height) / 2);
        }
    }

    // ---------- Balance bars (extruded columns) ----------

    private void DrawBalanceBars3D(Graphics g, Rectangle r)
    {
        int n = Math.Min(_values.Length, 5);
        if (n < 1) return;

        float padL = 10f, padR = 8f, padT = 14f, padB = 22f;
        float depth = 8f;
        float usableW = r.Width - padL - padR - depth;
        float gap = 8f;
        float barW = Math.Max(10f, (usableW - gap * (n - 1)) / n);
        float maxH = r.Height - padT - padB - depth;

        // Floor
        float floorY = r.Y + padT + maxH;
        var floor = new PointF[]
        {
            new(r.X + padL, floorY),
            new(r.X + padL + usableW, floorY),
            new(r.X + padL + usableW + depth, floorY + depth * 0.6f),
            new(r.X + padL + depth, floorY + depth * 0.6f)
        };
        using (var fb = new SolidBrush(Color.FromArgb(238, 242, 246)))
            g.FillPolygon(fb, floor);

        using var labelFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var numFont = new Font("Segoe UI", 7f);

        for (int i = 0; i < n; i++)
        {
            float val = Math.Clamp(_values[i], 0, 100);
            float h = Math.Max(2f, maxH * (val / 100f));
            float x = r.X + padL + i * (barW + gap);
            float y = floorY - h;
            var el = AuraComFiveElements.Get(i);
            // Prefer element color for columns; blend with accent slightly
            Color face = el.Color;
            if (face.GetBrightness() > 0.85f)
                face = Color.FromArgb(180, 185, 195); // 金 readable
            Color topC = ControlPaint.Light(face);
            Color sideC = ControlPaint.Dark(face);

            var front = new RectangleF(x, y, barW, h);
            using (var frontB = new LinearGradientBrush(front, topC, face, LinearGradientMode.Vertical))
                g.FillRectangle(frontB, front);

            var top = new PointF[]
            {
                new(x, y),
                new(x + barW, y),
                new(x + barW + depth * 0.75f, y - depth * 0.55f),
                new(x + depth * 0.75f, y - depth * 0.55f)
            };
            using (var tb = new SolidBrush(topC))
                g.FillPolygon(tb, top);

            var right = new PointF[]
            {
                new(x + barW, y),
                new(x + barW + depth * 0.75f, y - depth * 0.55f),
                new(x + barW + depth * 0.75f, y + h - depth * 0.55f),
                new(x + barW, y + h)
            };
            using (var rb = new SolidBrush(sideC))
                g.FillPolygon(rb, right);

            using (var edge = new Pen(Color.FromArgb(60, 0, 0, 0), 1f))
            {
                g.DrawRectangle(edge, front.X, front.Y, front.Width, front.Height);
                g.DrawPolygon(edge, top);
            }

            using var textBrush = new SolidBrush(Color.FromArgb(50, 60, 75));
            string num = $"{val:0}";
            var nsz = g.MeasureString(num, numFont);
            g.DrawString(num, numFont, textBrush, x + (barW - nsz.Width) / 2, y - depth * 0.55f - nsz.Height - 1);

            string lab = $"{el.Letter}";
            var lsz = g.MeasureString(lab, labelFont);
            g.DrawString(lab, labelFont, textBrush, x + (barW - lsz.Width) / 2, floorY + depth * 0.15f);

            // Element color dot under label
            using var chip = new SolidBrush(el.Color);
            g.FillEllipse(chip, x + barW / 2 - 3, floorY + depth * 0.15f + 12, 6, 6);
        }
    }

    // ---------- Warm / Cool / Neutral donut ----------

    private void DrawWarmCoolDonut3D(Graphics g, Rectangle r)
    {
        float w = Math.Clamp(_values.Length > 0 ? _values[0] : 0, 0, 100);
        float c = Math.Clamp(_values.Length > 1 ? _values[1] : 0, 0, 100);
        float n = Math.Clamp(_values.Length > 2 ? _values[2] : 0, 0, 100);
        float sum = w + c + n;
        if (sum < 0.01f) { w = c = n = 1; sum = 3; }

        float size = Math.Min(r.Width, r.Height) - 8f;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f - 2;
        var outer = new RectangleF(cx - size / 2, cy - size / 2, size, size);

        // Shadow disc
        using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
            g.FillEllipse(sh, outer.X + 2, outer.Y + 3, outer.Width, outer.Height);

        float start = -90f;
        void Slice(float pct, Color color)
        {
            float sweep = (float)(360.0 * (pct / sum));
            if (sweep <= 0.1f) return;
            using var b = new SolidBrush(color);
            g.FillPie(b, outer, start, sweep);
            start += sweep;
        }

        Slice(w, Color.FromArgb(230, 90, 60));
        Slice(c, Color.FromArgb(60, 130, 210));
        Slice(n, Color.FromArgb(160, 170, 180));

        // Hole + bevel
        float hole = size * 0.48f;
        var inner = new RectangleF(cx - hole / 2, cy - hole / 2, hole, hole);
        using (var ib = new SolidBrush(Color.White))
            g.FillEllipse(ib, inner);
        using (var ip = new Pen(Color.FromArgb(200, 210, 220), 1.5f))
            g.DrawEllipse(ip, inner);
        using (var op = new Pen(Color.FromArgb(255, 255, 255), 1.5f))
            g.DrawArc(op, outer, 200, 100);
    }
}
