using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>메인 오라 — 정사각 프레임, cover-fit.</summary>
public class AuraMapPanel : Panel
{
    public PictureBox AuraView { get; }

    private Image? _aura;
    private readonly string _title = "Bio-electro-physiological Mapping (Aura-Derived)";

    public AuraMapPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Margin = new Padding(0);

        AuraView = new PictureBox { Visible = false, Size = new Size(1, 1) };
        Controls.Add(AuraView);
    }

    public void SetAuraImage(Image? image)
    {
        if (ReferenceEquals(_aura, image)) { Invalidate(); return; }
        var prev = _aura;
        _aura = image;
        AuraView.Image = image;
        if (prev != null && !ReferenceEquals(prev, image))
        {
            try { prev.Dispose(); } catch { }
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var outer = ClientRectangle;
        if (outer.Width < 10 || outer.Height < 10) return;
        outer.Inflate(-2, -2);
        DashDraw.FillGlassCardDeep(g, outer, 16f);

        using var titleFont = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(DashDraw.TextDark);
        float titleH = DashDraw.DrawTextMaxTwoLines(g, _title, titleFont, titleBrush,
            new RectangleF(outer.X + 12, outer.Y + 8, outer.Width - 24, 32));

        float availX = outer.X + 10;
        float availY = outer.Y + 8 + titleH + 4;
        float availW = outer.Width - 20;
        float availH = outer.Bottom - availY - 10;
        if (availW < 8 || availH < 8) return;

        float side = Math.Min(availW, availH);
        var frame = new RectangleF(
            availX + (availW - side) / 2f,
            availY + (availH - side) / 2f,
            side, side);

        DrawWhiteBevelFrame(g, frame);

        var imgRect = frame;
        imgRect.Inflate(-6, -6);
        using (var clip = DashDraw.RoundRect(imgRect, 10f))
        {
            var state = g.Save();
            g.SetClip(clip);
            if (_aura != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_aura, CoverDestRect(imgRect, _aura.Width, _aura.Height));
            }
            else
            {
                using var empty = new LinearGradientBrush(imgRect,
                    Color.FromArgb(40, 55, 75), Color.FromArgb(18, 26, 40), LinearGradientMode.Vertical);
                g.FillRectangle(empty, imgRect);
            }
            g.Restore(state);
        }

        using (var vigPath = DashDraw.RoundRect(imgRect, 10f))
        using (var vig = new PathGradientBrush(vigPath)
        {
            CenterColor = Color.FromArgb(0, 0, 0, 0),
            SurroundColors = new[] { Color.FromArgb(30, 0, 10, 20) }
        })
            g.FillPath(vig, vigPath);
    }

    private static void DrawWhiteBevelFrame(Graphics g, RectangleF frame)
    {
        using (var outerPath = DashDraw.RoundRect(frame, 14f))
        using (var outerBrush = new LinearGradientBrush(frame,
                   Color.FromArgb(255, 255, 255), Color.FromArgb(220, 228, 236), LinearGradientMode.Vertical))
            g.FillPath(outerBrush, outerPath);

        using (var hi = new Pen(Color.FromArgb(230, 255, 255, 255), 2.2f))
        using (var sh = new Pen(Color.FromArgb(90, 140, 155, 175), 2f))
        using (var path = DashDraw.RoundRect(frame, 14f))
        {
            g.DrawPath(hi, path);
            var inset = frame;
            inset.Inflate(-1.5f, -1.5f);
            using var path2 = DashDraw.RoundRect(inset, 12f);
            g.DrawPath(sh, path2);
        }

        var lip = frame;
        lip.Inflate(-5f, -5f);
        using (var lipPath = DashDraw.RoundRect(lip, 11f))
        using (var lipBrush = new SolidBrush(Color.FromArgb(255, 28, 36, 48)))
            g.FillPath(lipBrush, lipPath);
    }

    private static RectangleF CoverDestRect(RectangleF frame, int imgW, int imgH)
    {
        if (imgW <= 0 || imgH <= 0) return frame;
        float scale = Math.Max(frame.Width / imgW, frame.Height / imgH);
        float w = imgW * scale;
        float h = imgH * scale;
        return new RectangleF(
            frame.X + (frame.Width - w) / 2f,
            frame.Y + (frame.Height - h) / 2f,
            w, h);
    }
}
