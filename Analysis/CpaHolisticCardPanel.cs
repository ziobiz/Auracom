using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard;

namespace AuraComNext.Analysis;

/// <summary>CPA — 홀리스틱뷰와 동일한 글래스 카드 패턴.</summary>
public sealed class CpaHolisticCardPanel : Panel
{
    private string _status = "고객을 선택하면 CPA 결과가 표시됩니다.";
    private string _name = "—";
    private string _birth = "—";
    private string _tendency = "—";
    private string _c1 = "—", _c1En = "";
    private string _c2 = "—", _c2En = "";
    private string _c3 = "—", _c3En = "";
    private Color _rgb1 = Color.Silver, _rgb2 = Color.Silver, _rgb3 = Color.Silver;
    private bool _hasResult;

    public CpaHolisticCardPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        MinimumSize = new Size(200, 220);
    }

    public void Clear()
    {
        _status = "생년월일이 없으면 CPA 분석을 할 수 없습니다. 고객 등록에서 생년월일·양/음력을 입력하세요.";
        _name = "—";
        _birth = "—";
        _tendency = "—";
        _c1 = _c2 = _c3 = "—";
        _c1En = _c2En = _c3En = "";
        _rgb1 = _rgb2 = _rgb3 = Color.FromArgb(200, 210, 220);
        _hasResult = false;
        Invalidate();
    }

    public void Bind(
        string status,
        string name,
        string birth,
        string tendency,
        string firstKo, string firstEn, Color firstRgb,
        string secondKo, string secondEn, Color secondRgb,
        string thirdKo, string thirdEn, Color thirdRgb)
    {
        _status = status ?? "";
        _name = string.IsNullOrWhiteSpace(name) ? "—" : name;
        _birth = string.IsNullOrWhiteSpace(birth) ? "—" : birth;
        _tendency = string.IsNullOrWhiteSpace(tendency) ? "—" : tendency;
        _c1 = string.IsNullOrWhiteSpace(firstKo) ? firstEn : firstKo;
        _c1En = firstEn ?? "";
        _c2 = string.IsNullOrWhiteSpace(secondKo) ? secondEn : secondKo;
        _c2En = secondEn ?? "";
        _c3 = string.IsNullOrWhiteSpace(thirdKo) ? thirdEn : thirdKo;
        _c3En = thirdEn ?? "";
        _rgb1 = firstRgb.IsEmpty ? Color.Silver : firstRgb;
        _rgb2 = secondRgb.IsEmpty ? Color.Silver : secondRgb;
        _rgb3 = thirdRgb.IsEmpty ? Color.Silver : thirdRgb;
        _hasResult = !string.IsNullOrWhiteSpace(tendency) && tendency != "—";
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        DashDraw.EnableQuality(e.Graphics);
        // 부모 대시보드 배경이 비치도록 투명 유지
        e.Graphics.Clear(Color.Transparent);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var bounds = ClientRectangle;
        bounds.Inflate(-2, -2);
        if (bounds.Width < 40 || bounds.Height < 40) return;

        DashDraw.FillGlassCardDeep(g, bounds, 16f);

        using var titleFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString("CPA ANALYSIS", titleFont, titleBrush, bounds.X + 14, bounds.Y + 10);
        using var subFont = new Font("Segoe UI", 7.5f);
        using var subBrush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString("성명 · 생년월일 기반 · Temperament / 3 Colors", subFont, subBrush,
            bounds.X + 14, bounds.Y + 28);

        // 프로필 밴드
        float profileTop = bounds.Y + 48;
        var profile = new RectangleF(bounds.X + 12, profileTop, bounds.Width - 24, 52);
        using (var path = DashDraw.RoundRect(profile, 10f))
        using (var fill = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
            g.FillPath(fill, path);

        using var nameFont = new Font("Segoe UI Semibold", 12f, FontStyle.Bold);
        using var nameBrush = new SolidBrush(DashDraw.TextDark);
        g.DrawString(_name, nameFont, nameBrush, profile.X + 12, profile.Y + 6);

        using var birthFont = new Font("Segoe UI", 8f);
        using var birthBrush = new SolidBrush(DashDraw.TextMuted);
        var birthRect = new RectangleF(profile.X + 12, profile.Y + 28, profile.Width - 24, 22);
        using (var fmt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(_birth, birthFont, birthBrush, birthRect, fmt);

        // 카드 4열: Temperament + 3 Colors
        float cardsTop = profile.Bottom + 10;
        float cardsBottom = bounds.Bottom - 28;
        float cardsH = Math.Max(90f, cardsBottom - cardsTop);
        float gap = 8f;
        float cardW = (bounds.Width - 24 - gap * 3) / 4f;
        float x = bounds.X + 12;

        DrawTendencyCard(g, new RectangleF(x, cardsTop, cardW, cardsH), _tendency);
        x += cardW + gap;
        DrawColorCard(g, new RectangleF(x, cardsTop, cardW, cardsH),
            "FIRST COLOR", "Intellection", _c1, _c1En, _rgb1);
        x += cardW + gap;
        DrawColorCard(g, new RectangleF(x, cardsTop, cardW, cardsH),
            "SECOND COLOR", "Behavior", _c2, _c2En, _rgb2);
        x += cardW + gap;
        DrawColorCard(g, new RectangleF(x, cardsTop, cardW, cardsH),
            "THIRD COLOR", "Foreknowledge", _c3, _c3En, _rgb3);

        using var footFont = new Font("Segoe UI", 7f);
        using var footBrush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString(_status, footFont, footBrush, bounds.X + 14, bounds.Bottom - 20);
    }

    private static void DrawTendencyCard(Graphics g, RectangleF card, string tendency)
    {
        using (var path = DashDraw.RoundRect(card, 12f))
        using (var fill = new LinearGradientBrush(card,
                   Color.FromArgb(245, 255, 255, 255),
                   Color.FromArgb(220, 230, 242, 255),
                   LinearGradientMode.Vertical))
            g.FillPath(fill, path);

        using (var strip = DashDraw.RoundRect(
                   new RectangleF(card.X + 6, card.Y + 8, 4, card.Height - 16), 2f))
        using (var sb = new SolidBrush(Color.FromArgb(70, 150, 200)))
            g.FillPath(sb, strip);

        using var capFont = new Font("Segoe UI Semibold", 7f, FontStyle.Bold);
        using var capBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        g.DrawString("TEMPERAMENT", capFont, capBrush, card.X + 16, card.Y + 10);
        using var roleFont = new Font("Segoe UI", 6.5f);
        using var roleBrush = new SolidBrush(DashDraw.TextMuted);
        g.DrawString("Tendency", roleFont, roleBrush, card.X + 16, card.Y + 24);

        using var valFont = new Font("Segoe UI Semibold",
            Math.Max(14f, card.Height * 0.22f), FontStyle.Bold);
        using var valBrush = new SolidBrush(DashDraw.TextDark);
        var valSz = g.MeasureString(tendency, valFont);
        g.DrawString(tendency, valFont, valBrush,
            card.X + (card.Width - valSz.Width) / 2f,
            card.Y + (card.Height - valSz.Height) / 2f + 8);
    }

    private static void DrawColorCard(
        Graphics g, RectangleF card,
        string title, string role, string ko, string en, Color rgb)
    {
        using (var path = DashDraw.RoundRect(card, 12f))
        using (var fill = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            g.FillPath(fill, path);

        // 상단 컬러 밴드
        var band = new RectangleF(card.X + 6, card.Y + 6, card.Width - 12, Math.Max(28f, card.Height * 0.28f));
        using (var path = DashDraw.RoundRect(band, 8f))
        using (var brush = new LinearGradientBrush(band,
                   ControlPaint.Light(rgb, 0.15f), rgb, LinearGradientMode.Vertical))
            g.FillPath(brush, path);

        // 젬
        float gemSize = Math.Min(band.Height * 0.7f, 22f);
        DashDraw.DrawGem(g,
            new RectangleF(band.Right - gemSize - 8, band.Y + (band.Height - gemSize) / 2f, gemSize, gemSize),
            rgb);

        int luma = (int)(0.299 * rgb.R + 0.587 * rgb.G + 0.114 * rgb.B);
        using var bandFont = new Font("Segoe UI Semibold", 6.5f, FontStyle.Bold);
        using var bandBrush = new SolidBrush(luma > 140 ? Color.FromArgb(40, 50, 60) : Color.White);
        g.DrawString(title, bandFont, bandBrush, band.X + 8, band.Y + 6);
        using var roleFont = new Font("Segoe UI", 6.5f);
        g.DrawString(role, roleFont, bandBrush, band.X + 8, band.Y + 18);

        using var nameFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var nameBrush = new SolidBrush(DashDraw.TextDark);
        string main = string.IsNullOrWhiteSpace(ko) ? en : ko;
        var mainRect = new RectangleF(card.X + 10, band.Bottom + 8, card.Width - 20, 36);
        using (var fmt = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisWord
        })
            g.DrawString(main, nameFont, nameBrush, mainRect, fmt);

        if (!string.IsNullOrWhiteSpace(en) &&
            !string.Equals(main, en, StringComparison.OrdinalIgnoreCase))
        {
            using var enFont = new Font("Segoe UI", 7.5f);
            using var enBrush = new SolidBrush(DashDraw.TextMuted);
            g.DrawString(en, enFont, enBrush,
                card.X + (card.Width - g.MeasureString(en, enFont).Width) / 2f,
                card.Bottom - 22);
        }
    }
}
