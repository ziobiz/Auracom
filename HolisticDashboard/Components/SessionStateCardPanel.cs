using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AuraComNext.HolisticDashboard.Components;

/// <summary>Session State 와이드 밴드 — 파스텔 톤.</summary>
public class SessionStateCardPanel : Panel
{
    public sealed class Topic
    {
        public string Title { get; set; } = "";
        public string Value { get; set; } = "";
        public string Hint { get; set; } = "";
        public Color Accent { get; set; } = Color.FromArgb(70, 160, 190);
    }

    private string _zone = "HOMEOST ZONE";
    private int _energy = 63;
    private List<Topic> _topics = new();

    public SessionStateCardPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        MinimumSize = new Size(120, 88);
    }

    public void SetState(string text)
    {
        _zone = NormalizeZone(text);
        Invalidate();
    }

    public void SetState(string title, string summation)
    {
        _zone = NormalizeZone(title);
        Invalidate();
    }

    public void Bind(string zone, int energy, string summation, IReadOnlyList<Topic> topics)
    {
        _zone = NormalizeZone(zone);
        _energy = Math.Clamp(energy, 0, 100);
        _topics = topics?.Count > 0 ? topics.ToList() : new List<Topic>();
        Invalidate();
    }

    private static string NormalizeZone(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "HOMEOST ZONE";
        var t = text.Trim();
        int open = t.IndexOf('(');
        int close = t.IndexOf(')');
        if (open >= 0 && close > open)
            t = t.Substring(open + 1, close - open - 1).Trim();
        if (t.StartsWith("Session State:", StringComparison.OrdinalIgnoreCase))
            t = t["Session State:".Length..].Trim().Trim('(', ')');
        if (t.Contains("Homeost", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("Homeostas", StringComparison.OrdinalIgnoreCase))
            return "HOMEOST ZONE";
        return t.ToUpperInvariant();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        DashDraw.EnableQuality(g);
        var r = ClientRectangle;
        r.Inflate(-3, -3);
        if (r.Width < 40 || r.Height < 40) return;

        DashDraw.FillGlassCardDeep(g, r, 16f);

        using (var glow = new Pen(Color.FromArgb(90, 140, 175, 210), 1.4f))
        using (var path = DashDraw.RoundRect(r, 16f))
            g.DrawPath(glow, path);

        float headerY = r.Y + 8;
        using var headFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var headBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        const string head = "SESSION STATE";
        g.DrawString(head, headFont, headBrush, r.X + 12, headerY);
        var headSz = g.MeasureString(head, headFont);

        float heroW = Math.Min(140f, r.Width * 0.17f);
        float contentLeft = r.X + 12 + heroW + 10;
        float contentW = r.Right - contentLeft - 10;

        using var subFont = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold);
        using var subBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
        const string sub = "주제별 요약 · 수치로 읽는 세션  /  Session at a glance";
        using (var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        })
            g.DrawString(sub, subFont, subBrush, new RectangleF(contentLeft, headerY + 2, contentW, 16), fmt);

        float bodyTop = headerY + Math.Max(headSz.Height, 16f) + 6;
        float bodyH = r.Bottom - bodyTop - 8;

        DrawHero(g, new RectangleF(r.X + 12, bodyTop, heroW, bodyH));
        DrawTopics(g, new RectangleF(contentLeft, bodyTop, contentW, bodyH));
    }

    private void DrawHero(Graphics g, RectangleF box)
    {
        using (var chip = DashDraw.RoundRect(box, 12f))
        using (var fill = new LinearGradientBrush(box,
                   Color.FromArgb(235, 248, 255),
                   Color.FromArgb(210, 232, 248),
                   LinearGradientMode.Vertical))
        {
            g.FillPath(fill, chip);
            using var pen = new Pen(Color.FromArgb(140, 120, 180, 220), 1.2f);
            g.DrawPath(pen, chip);
        }

        float padX = 8f;
        float contentW = box.Width - padX * 2;
        float cx = box.X + box.Width / 2f;

        using var zoneFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        using var zoneBrush = new SolidBrush(DashDraw.TextDark);
        DashDraw.DrawTextMaxTwoLines(g, _zone, zoneFont, zoneBrush,
            new RectangleF(box.X + padX, box.Y + 10, contentW, 36),
            StringAlignment.Center);

        using var numFont = new Font("Segoe UI", Math.Max(20f, box.Height * 0.34f), FontStyle.Bold);
        using var numBrush = new SolidBrush(Color.FromArgb(25, 125, 155));
        string num = _energy.ToString();
        var nsz = g.MeasureString(num, numFont);
        g.DrawString(num, numFont, numBrush, cx - nsz.Width / 2f, box.Bottom - nsz.Height - 22);

        using var unitFont = new Font("Segoe UI Semibold", 7.25f, FontStyle.Bold);
        using var unitBrush = new SolidBrush(DashDraw.TextMuted);
        const string bio = "Bio-Potential";
        var bsz = g.MeasureString(bio, unitFont);
        g.DrawString(bio, unitFont, unitBrush, cx - bsz.Width / 2f, box.Bottom - 16);
    }

    private void DrawTopics(Graphics g, RectangleF area)
    {
        if (_topics.Count == 0) return;

        float gap = 8f;
        float cardW = (area.Width - gap * (_topics.Count - 1)) / _topics.Count;
        cardW = Math.Max(84f, cardW);
        float h = area.Height;

        using var tFont = new Font("Segoe UI Semibold", 7.25f, FontStyle.Bold);
        using var vFont = new Font("Segoe UI", 12f, FontStyle.Bold);
        using var hFont = new Font("Segoe UI", 6.75f);

        for (int i = 0; i < _topics.Count; i++)
        {
            var t = _topics[i];
            var card = new RectangleF(area.X + i * (cardW + gap), area.Y, cardW, h);
            if (card.Right > area.Right + 2) break;

            using (var path = DashDraw.RoundRect(card, 10f))
            using (var fill = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                g.FillPath(fill, path);

            var strip = new RectangleF(card.X + 8, card.Y + 6, card.Width - 16, 3.5f);
            using (var sp = DashDraw.RoundRect(strip, 2f))
            using (var sb = new SolidBrush(t.Accent))
                g.FillPath(sb, sp);

            float textX = card.X + 10;
            float textW = card.Width - 18;
            float titleTop = card.Y + 12;
            float titleH;
            using (var tb = new SolidBrush(DashDraw.TextMuted))
                titleH = DashDraw.DrawTextMaxTwoLines(g, t.Title, tFont, tb,
                    new RectangleF(textX, titleTop, textW, card.Height * 0.4f));

            float valueTop = titleTop + titleH + 2;
            using (var vb = new SolidBrush(DashDraw.TextDark))
                g.DrawString(t.Value, vFont, vb, textX, valueTop);

            float hintTop = valueTop + vFont.GetHeight(g) + 2;
            // Ave 아래 설명 — 남색
            using (var hb = new SolidBrush(Color.FromArgb(25, 45, 110)))
            {
                var hintRect = new RectangleF(textX, hintTop, textW, Math.Max(10f, card.Bottom - hintTop - 6));
                DashDraw.DrawTextMaxTwoLines(g, t.Hint, hFont, hb, hintRect);
            }
        }
    }

    public static List<Topic> BuildTopics(HolisticDashboardModels.DashboardSnapshot snap)
    {
        var b = snap.Balance;
        float ave = b.Ave > 0 ? b.Ave : (b.A + b.B + b.C + b.D + b.E) / 5f;
        int balGap = (int)Math.Round((double)Math.Abs(snap.Sympathetic - snap.Parasympathetic));
        string autoHint = balGap <= 8 ? "균형에 가깝습니다" : balGap <= 18 ? "약간의 편차가 있습니다" : "편차가 큽니다";

        return new List<Topic>
        {
            new()
            {
                Title = "오행 Balance",
                Value = $"Ave {ave:0}",
                Hint = $"A{b.A:0} · B{b.B:0} · C{b.C:0} · D{b.D:0} · E{b.E:0}",
                Accent = Color.FromArgb(55, 175, 145)
            },
            new()
            {
                Title = "Energy",
                Value = $"{snap.EnergyLevel}",
                Hint = snap.EnergyLevel >= 50 ? "기준(>50) 충족" : "기준(>50) 미달 · 관찰",
                Accent = Color.FromArgb(50, 150, 200)
            },
            new()
            {
                Title = "Autonomic",
                Value = $"S{snap.Sympathetic} / P{snap.Parasympathetic}",
                Hint = autoHint,
                Accent = Color.FromArgb(90, 175, 120)
            },
            new()
            {
                Title = "Stability",
                Value = $"C{snap.CognitiveStability} · E{snap.EmotionalStability}",
                Hint = "인지 · 정서 안정성 %",
                Accent = Color.FromArgb(100, 130, 210)
            },
            new()
            {
                Title = "Neuro",
                Value = $"D{snap.Dopamine} S{snap.Serotonin}",
                Hint = $"GABA {snap.Gaba} · Cyto {snap.Cytokines}",
                Accent = Color.FromArgb(180, 130, 70)
            }
        };
    }
}
