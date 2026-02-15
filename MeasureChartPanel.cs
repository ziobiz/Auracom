using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 측정 화면용 차트 패널. Tag로 종류 구분: BalanceRadar, EnergyLevel, Activity, Vigor, BalanceBar
/// 오라컴과 동일하게 Balance Diagram(원형), Energy Level, Activity~Relaxation, Vigor % Stability, Balance(막대) 표현.
/// </summary>
public class MeasureChartPanel : Panel
{
    private float[] _values = Array.Empty<float>();
    private readonly Color _chartColor = Color.FromArgb(0, 120, 190);
    private readonly Color _gridColor = Color.FromArgb(220, 225, 230);

    /// <summary>세션 색에 맞춘 차트/막대 색. 설정 시 Activity·Energy·Balance 등이 이 색으로 표시됨.</summary>
    public Color? AccentColor { get; set; }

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
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var r = ClientRectangle;
        if (r.Width <= 0 || r.Height <= 0) return;

        var tag = Tag?.ToString() ?? "";

        if (tag == "BalanceRadar" && _values.Length >= 3)
        {
            DrawRadar(g, r);
        }
        else if (tag == "EnergyLevel" && _values.Length >= 1)
        {
            DrawEnergyBar(g, r);
        }
        else if (tag == "Activity" && _values.Length >= 1)
        {
            DrawActivityBar(g, r);
        }
        else if (tag == "Vigor" && _values.Length >= 1)
        {
            DrawVigorBar(g, r);
        }
        else if (tag == "BalanceBar" && _values.Length >= 3)
        {
            DrawBalanceBars(g, r);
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

    private void DrawRadar(Graphics g, Rectangle r)
    {
        int n = Math.Min(_values.Length, 6);
        if (n < 3) return;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float radius = Math.Min(r.Width, r.Height) / 2f * 0.85f;
        var barColor = GetBarColor();
        using var pen = new Pen(barColor, 2f);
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

    private void DrawEnergyBar(Graphics g, Rectangle r)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        int barW = (int)(r.Width * v);
        if (barW > 0)
        {
            using var b = new SolidBrush(GetBarColor());
            g.FillRectangle(b, r.X, r.Y, barW, r.Height);
        }
        g.DrawRectangle(Pens.LightGray, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    private void DrawActivityBar(Graphics g, Rectangle r)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        int barW = (int)(r.Width * v);
        if (barW > 0)
        {
            using var b = new SolidBrush(GetBarColor());
            g.FillRectangle(b, r.X, r.Y, barW, r.Height);
        }
        g.DrawRectangle(Pens.LightGray, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    private void DrawVigorBar(Graphics g, Rectangle r)
    {
        float v = _values.Length >= 1 ? Math.Clamp(_values[0], 0, 100) / 100f : 0;
        int barH = (int)(r.Height * v);
        if (barH > 0)
        {
            using var b = new SolidBrush(Color.FromArgb(180, 100, 0));
            g.FillRectangle(b, r.X, r.Y + r.Height - barH, r.Width, barH);
        }
        g.DrawRectangle(Pens.LightGray, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    private void DrawBalanceBars(Graphics g, Rectangle r)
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
}
