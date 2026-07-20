using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard;

namespace AuraComNext.Analysis;

/// <summary>분석 보고서용 오라 카드 — 홀리스틱뷰와 같은 베젤·글로우(의사 3D).</summary>
public sealed class AnalysisAuraCardPanel : Panel
{
    private Image? _aura;
    private string _title = "RECENT AURA";
    private string _subtitle = "";
    private string _meta = "—";
    private string _emptyMessage = "";
    private bool _showEmpty;

    public AnalysisAuraCardPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Margin = new Padding(3);
    }

    public void Bind(string title, string subtitle, string meta, Image? image, string? emptyMessage = null)
    {
        _title = title ?? "";
        _subtitle = subtitle ?? "";
        _meta = string.IsNullOrWhiteSpace(meta) ? "—" : meta;
        _showEmpty = image == null && !string.IsNullOrWhiteSpace(emptyMessage);
        _emptyMessage = emptyMessage ?? "";
        SetImage(image);
        Invalidate();
    }

    private void SetImage(Image? image)
    {
        if (ReferenceEquals(_aura, image)) return;
        var prev = _aura;
        _aura = image;
        if (prev != null && !ReferenceEquals(prev, image))
        {
            try { prev.Dispose(); } catch { }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var outer = ClientRectangle;
        if (outer.Width < 20 || outer.Height < 20) return;
        outer.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, outer, 16f);

        using var titleFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString(_title, titleFont, titleBrush, outer.X + 12, outer.Y + 8);
        using var subFont = new Font("Segoe UI", 7.5f);
        using var subBrush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString(_subtitle, subFont, subBrush, outer.X + 12, outer.Y + 26);

        float metaH = 36f;
        float availX = outer.X + 12;
        float availY = outer.Y + 46;
        float availW = outer.Width - 24;
        float availH = outer.Bottom - availY - metaH - 8;
        if (availW < 8 || availH < 8) return;

        float side = Math.Min(availW, availH);
        var frame = new RectangleF(
            availX + (availW - side) / 2f,
            availY + (availH - side) / 2f,
            side, side);

        // 바닥 글로우(3D 받침)
        var pedestal = new RectangleF(frame.X - 6, frame.Bottom - 10, frame.Width + 12, 18);
        using (var glow = new SolidBrush(Color.FromArgb(50, 80, 140, 180)))
            g.FillEllipse(glow, pedestal);

        DrawBevelFrame(g, frame);

        var imgRect = frame;
        imgRect.Inflate(-7, -7);
        using (var clip = DashDraw.RoundRect(imgRect, 10f))
        {
            var state = g.Save();
            g.SetClip(clip);
            if (_showEmpty)
            {
                using var emptyBg = new LinearGradientBrush(imgRect,
                    Color.FromArgb(255, 252, 245), Color.FromArgb(255, 240, 220), LinearGradientMode.Vertical);
                g.FillRectangle(emptyBg, imgRect);
                using var emptyFont = new Font("Segoe UI Semibold", 9.5f);
                using var emptyBrush = new SolidBrush(Color.FromArgb(150, 110, 60));
                using var fmt = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(_emptyMessage, emptyFont, emptyBrush, imgRect, fmt);
            }
            else if (_aura != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_aura, CoverDest(imgRect, _aura.Width, _aura.Height));
            }
            else
            {
                using var empty = new LinearGradientBrush(imgRect,
                    Color.FromArgb(245, 250, 255), Color.FromArgb(220, 230, 240), LinearGradientMode.Vertical);
                g.FillRectangle(empty, imgRect);
            }
            g.Restore(state);
        }

        // 메타 칩
        var metaBox = new RectangleF(outer.X + 12, outer.Bottom - metaH - 4, outer.Width - 24, metaH);
        using (var path = DashDraw.RoundRect(metaBox, 8f))
        using (var fill = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            g.FillPath(fill, path);
        using var metaFont = new Font("Segoe UI", 7.5f);
        using var metaBrush = new SolidBrush(DashDraw.TextDark);
        using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(_meta.Replace("\r\n", "  ·  "), metaFont, metaBrush,
                new RectangleF(metaBox.X + 8, metaBox.Y + 4, metaBox.Width - 16, metaBox.Height - 6), fmt);
    }

    private static void DrawBevelFrame(Graphics g, RectangleF frame)
    {
        // 외곽 그림자
        using (var sh = new SolidBrush(Color.FromArgb(40, 40, 60, 90)))
        using (var path = DashDraw.RoundRect(new RectangleF(frame.X + 3, frame.Y + 4, frame.Width, frame.Height), 14f))
            g.FillPath(sh, path);

        using (var path = DashDraw.RoundRect(frame, 14f))
        using (var face = new LinearGradientBrush(frame,
                   Color.FromArgb(255, 255, 255),
                   Color.FromArgb(220, 230, 240),
                   LinearGradientMode.Vertical))
            g.FillPath(face, path);

        using (var hi = new Pen(Color.FromArgb(220, 255, 255, 255), 2f))
        using (var path = DashDraw.RoundRect(new RectangleF(frame.X + 2, frame.Y + 2, frame.Width - 4, frame.Height - 4), 12f))
            g.DrawPath(hi, path);
        using (var edge = new Pen(Color.FromArgb(120, 140, 170, 200), 1.5f))
        using (var path = DashDraw.RoundRect(frame, 14f))
            g.DrawPath(edge, path);
    }

    private static RectangleF CoverDest(RectangleF box, int imgW, int imgH)
    {
        if (imgW <= 0 || imgH <= 0) return box;
        float scale = Math.Max(box.Width / imgW, box.Height / imgH);
        float w = imgW * scale, h = imgH * scale;
        return new RectangleF(box.X + (box.Width - w) / 2f, box.Y + (box.Height - h) / 2f, w, h);
    }
}
