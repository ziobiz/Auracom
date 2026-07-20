using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.Analysis;

/// <summary>
/// 분석대시보드 — 그래프·3D 스타일 오라가 가득한 홀리스틱 보고서.
/// </summary>
public sealed class AnalysisDashboardView : Panel
{
    private readonly AnalysisAuraCardPanel _recentAura;
    private readonly AnalysisAuraCardPanel _pastAura;
    private readonly AnalysisCompareReportPanel _compareReport;
    private readonly CpaHolisticCardPanel _cpaCard;

    public AnalysisDashboardView()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = DashDraw.Bg;
        Padding = new Padding(10, 8, 10, 10);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(2),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        int row = 0;
        void AddSection(Control c, int h)
        {
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            c.Dock = DockStyle.Fill;
            c.Margin = new Padding(2, 2, 2, 6);
            root.Controls.Add(c, 0, row++);
        }

        AddSection(new SectionHeaderPanel(
            "ANALYSIS REPORT",
            "오라 이미지 · Session 그래프 · CPA — 홀리스틱뷰 스타일 종합 보고서"), 46);

        var dual = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _recentAura = new AnalysisAuraCardPanel { Dock = DockStyle.Fill };
        _pastAura = new AnalysisAuraCardPanel { Dock = DockStyle.Fill };
        dual.Controls.Add(_recentAura, 0, 0);
        dual.Controls.Add(_pastAura, 1, 0);
        AddSection(dual, 280);

        AddSection(new SectionHeaderPanel(
            "SESSION COMPARE CHARTS",
            "오행 레이더 오버레이 · Energy / Autonomic / Stability / Neuro 비교 그래프"), 42);

        _compareReport = new AnalysisCompareReportPanel { Dock = DockStyle.Fill };
        AddSection(_compareReport, 360);

        AddSection(new SectionHeaderPanel(
            "CPA ANALYSIS",
            "Temperament · Intellection · Behavior · Foreknowledge — 종합 해석"), 42);

        _cpaCard = new CpaHolisticCardPanel { Dock = DockStyle.Fill, Margin = new Padding(2) };
        AddSection(_cpaCard, 260);

        root.Height = 46 + 280 + 42 + 360 + 42 + 260 + 40;
        Controls.Add(root);

        ClearSessions();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        DashDraw.EnableQuality(e.Graphics);
        DashDraw.FillDashboardBackground(e.Graphics, ClientRectangle);
    }

    public void ClearSessions()
    {
        _recentAura.Bind("① RECENT AURA", "최근 오라 촬영", "촬영 기록이 없습니다.", null);
        _pastAura.Bind("② PAST AURA · 7일+", "오늘 기준 7일 이전 촬영", "", null,
            "7일 이전의 자료가 없습니다.");
        _compareReport.Clear();
    }

    public void BindSessions(
        string? recentFile,
        string recentMeta,
        Image? recentImage,
        HolisticDashboardModels.DashboardSnapshot? recentSnap,
        string? pastFile,
        string pastMeta,
        Image? pastImage,
        HolisticDashboardModels.DashboardSnapshot? pastSnap,
        bool pastMissing)
    {
        _recentAura.Bind(
            "① RECENT AURA",
            "최근 오라 촬영",
            string.IsNullOrWhiteSpace(recentMeta) ? "—" : recentMeta,
            recentImage);

        if (pastMissing || pastSnap == null)
        {
            _pastAura.Bind(
                "② PAST AURA · 7일+",
                "오늘 기준 7일 이전 촬영",
                "",
                null,
                "7일 이전의 자료가 없습니다.");
        }
        else
        {
            _pastAura.Bind(
                "② PAST AURA · 7일+",
                "오늘 기준 7일 이전 촬영",
                string.IsNullOrWhiteSpace(pastMeta) ? "—" : pastMeta,
                pastImage);
        }

        _compareReport.Bind(recentSnap, pastMissing ? null : pastSnap,
            BuildNarrative(recentSnap, pastMissing ? null : pastSnap, pastMissing));
    }

    public void ClearCpa() => _cpaCard.Clear();

    public void BindCpa(
        string status,
        string name,
        string birth,
        string tendency,
        string firstKo, string firstEn, Color firstRgb,
        string secondKo, string secondEn, Color secondRgb,
        string thirdKo, string thirdEn, Color thirdRgb)
    {
        _cpaCard.Bind(status, name, birth, tendency,
            firstKo, firstEn, firstRgb,
            secondKo, secondEn, secondRgb,
            thirdKo, thirdEn, thirdRgb);
    }

    private static float Ave(HolisticDashboardModels.DashboardSnapshot s)
    {
        var b = s.Balance;
        return b.Ave > 0 ? b.Ave : (b.A + b.B + b.C + b.D + b.E) / 5f;
    }

    private static string FormatDelta(float d)
    {
        if (Math.Abs(d) < 0.5f) return "유사 (±0)";
        return d > 0 ? $"상승 {d:0}" : $"하락 {Math.Abs(d):0}";
    }

    private static string BuildNarrative(
        HolisticDashboardModels.DashboardSnapshot? recent,
        HolisticDashboardModels.DashboardSnapshot? past,
        bool pastMissing)
    {
        if (recent == null)
            return "최근 오라 촬영 기록이 없습니다. 측정·저장 후 다시 확인해 주세요.";

        var rTopics = SessionStateCardPanel.BuildTopics(recent);
        var parts = new List<string>
        {
            "【최근】 " + string.Join(" · ", rTopics.Select(t => $"{t.Title} {t.Value}"))
        };

        if (pastMissing || past == null)
        {
            parts.Add("【과거】 7일+ 자료 없음 — 레이더는 최근만 표시됩니다.");
            parts.Add("【요약】 차트와 CPA를 함께 종합 해석하세요.");
        }
        else
        {
            var pTopics = SessionStateCardPanel.BuildTopics(past);
            parts.Add("【과거】 " + string.Join(" · ", pTopics.Select(t => $"{t.Title} {t.Value}")));
            parts.Add(
                $"【비교】 Energy {FormatDelta(recent.EnergyLevel - past.EnergyLevel)}, " +
                $"오행 Ave {FormatDelta(Ave(recent) - Ave(past))}.");
        }

        return string.Join("   ", parts);
    }

    private sealed class SectionHeaderPanel : Panel
    {
        private readonly string _title;
        private readonly string _sub;

        public SectionHeaderPanel(string title, string sub)
        {
            _title = title;
            _sub = sub;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Dock = DockStyle.Fill;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DashDraw.EnableQuality(g);
            using var titleFont = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            using var titleBrush = new SolidBrush(Color.FromArgb(35, 95, 125));
            g.DrawString(_title, titleFont, titleBrush, 4, 4);
            using var subFont = new Font("Segoe UI", 7.5f);
            using var subBrush = new SolidBrush(DashDraw.TextMuted);
            g.DrawString(_sub, subFont, subBrush, 4, 24);
        }
    }
}
