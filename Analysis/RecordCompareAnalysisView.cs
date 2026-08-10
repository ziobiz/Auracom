using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.Analysis;

/// <summary>
/// 기록분석 — 스펙트럼 선택 2~3건을 날짜 정렬(기본) 또는 기준 지정으로 비교.
/// 선택 번호(1·2·3)는 클릭 순서이며, 분석 기준은 날짜/지정으로 별도 결정.
/// </summary>
public sealed class RecordCompareAnalysisView : Panel
{
    private readonly Label _hintLabel;
    private readonly Label _summaryLabel;
    private readonly Panel _toolbar;
    private readonly RadioButton _radioDateSort;
    private readonly RadioButton _radioManual;
    private readonly ComboBox _baselineCombo;
    private readonly Button _btnRefresh;
    private readonly Panel _scrollHost;
    private readonly TableLayoutPanel _body;

    private List<RecordCompareSlot> _slots = new();
    private bool _suppress;

    public RecordCompareAnalysisView()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        BackColor = DashDraw.Bg;
        Padding = new Padding(0);

        _hintLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11f),
            ForeColor = Color.FromArgb(100, 120, 140),
            Text = "스펙트럼기록에서 측정 2~3건을 선택한 뒤\n[비교 분석]을 누르면 여기에 결과가 표시됩니다.\n\n선택 번호(1·2·3)는 클릭 순서이며, 최신 여부와 무관합니다."
        };

        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = Color.FromArgb(236, 244, 252),
            Visible = false
        };

        _summaryLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(35, 70, 110),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(4, 0, 4, 0)
        };

        var modeRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        _radioDateSort = new RadioButton
        {
            Text = "날짜 정렬 분석 (최신 = 기준)",
            AutoSize = true,
            Checked = true,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 4, 16, 0)
        };
        _radioManual = new RadioButton
        {
            Text = "기준 지정",
            AutoSize = true,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 4, 8, 0)
        };
        _baselineCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 280,
            Enabled = false,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 0, 12, 0)
        };
        _btnRefresh = new Button
        {
            Text = "다시 분석",
            Width = 90,
            Height = 28,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            BackColor = Color.FromArgb(70, 120, 180),
            ForeColor = Color.White,
            Margin = new Padding(8, 0, 0, 0)
        };

        _radioDateSort.CheckedChanged += (_, _) =>
        {
            if (_suppress) return;
            _baselineCombo.Enabled = _radioManual.Checked;
            if (_radioDateSort.Checked) RebuildReport();
        };
        _radioManual.CheckedChanged += (_, _) =>
        {
            if (_suppress) return;
            _baselineCombo.Enabled = _radioManual.Checked;
            if (_radioManual.Checked) RebuildReport();
        };
        _baselineCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_suppress || !_radioManual.Checked) return;
            RebuildReport();
        };
        _btnRefresh.Click += (_, _) => RebuildReport();

        modeRow.Controls.Add(_radioDateSort);
        modeRow.Controls.Add(_radioManual);
        modeRow.Controls.Add(_baselineCombo);
        modeRow.Controls.Add(_btnRefresh);

        _toolbar.Controls.Add(modeRow);
        _toolbar.Controls.Add(_summaryLabel);

        _scrollHost = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Visible = false,
            Padding = new Padding(8)
        };
        _body = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(2)
        };
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _scrollHost.Controls.Add(_body);

        Controls.Add(_scrollHost);
        Controls.Add(_toolbar);
        Controls.Add(_hintLabel);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        DashDraw.EnableQuality(e.Graphics);
        DashDraw.FillDashboardBackground(e.Graphics, ClientRectangle);
    }

    public void Clear()
    {
        DisposeOwnedImages();
        _slots.Clear();
        _hintLabel.Visible = true;
        _toolbar.Visible = false;
        _scrollHost.Visible = false;
        ClearBody();
    }

    /// <summary>스펙트럼에서 고른 2~3건을 바인딩합니다.</summary>
    public void BindSlots(IReadOnlyList<RecordCompareSlot> slots)
    {
        DisposeOwnedImages();
        _slots = slots?.Where(s => s != null).Take(3).ToList() ?? new List<RecordCompareSlot>();

        if (_slots.Count < 2)
        {
            Clear();
            _hintLabel.Text = _slots.Count == 0
                ? "스펙트럼기록에서 측정 2~3건을 선택한 뒤\n[비교 분석]을 누르세요.\n\n선택 번호(1·2·3)는 클릭 순서이며, 최신 여부와 무관합니다."
                : "비교하려면 최소 2건을 선택하세요. (최대 3건)";
            _hintLabel.Visible = true;
            return;
        }

        _hintLabel.Visible = false;
        _toolbar.Visible = true;
        _scrollHost.Visible = true;

        _suppress = true;
        try
        {
            _baselineCombo.Items.Clear();
            foreach (var s in _slots.OrderBy(x => x.SelectionNumber))
                _baselineCombo.Items.Add(new BaselineItem(s));

            // 기본: 날짜상 최신을 콤보에도 선택해 둠 (지정 모드 전환 시 참고)
            var newest = ResolveBaselineByDate(_slots);
            int idx = 0;
            for (int i = 0; i < _baselineCombo.Items.Count; i++)
            {
                if (_baselineCombo.Items[i] is BaselineItem bi &&
                    bi.Slot.SelectionNumber == newest.SelectionNumber)
                {
                    idx = i;
                    break;
                }
            }
            _baselineCombo.SelectedIndex = idx;
            _radioDateSort.Checked = true;
            _baselineCombo.Enabled = false;
        }
        finally
        {
            _suppress = false;
        }

        RebuildReport();
    }

    private void RebuildReport()
    {
        if (_slots.Count < 2) return;

        var baseline = _radioManual.Checked && _baselineCombo.SelectedItem is BaselineItem bi
            ? bi.Slot
            : ResolveBaselineByDate(_slots);

        var others = _slots
            .Where(s => s.SelectionNumber != baseline.SelectionNumber)
            .OrderByDescending(s => s.MeasuredAt ?? DateTime.MinValue)
            .ThenBy(s => s.SelectionNumber)
            .ToList();

        var modeNote = _radioManual.Checked
            ? "기준 지정 모드"
            : "날짜 정렬 모드 (측정 시각이 가장 늦은 세션 = 기준)";

        _summaryLabel.Text =
            $"【{modeNote}】  기준: {FormatSlot(baseline)}   ·   비교: " +
            string.Join("  |  ", others.Select(FormatSlot)) +
            "   ※ 선택 번호 ≠ 자동 최신";

        ClearBody();
        int row = 0;
        void Add(Control c, int h)
        {
            _body.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            c.Dock = DockStyle.Fill;
            c.Margin = new Padding(2, 2, 2, 8);
            _body.Controls.Add(c, 0, row++);
        }

        Add(MakeHeaderPanel(
            "RECORD COMPARE ANALYSIS",
            "선택 순번과 무관하게, 위 기준 세션을 중심으로 과거·다른 측정과 비교합니다."), 46);

        // 종합 요약
        Add(MakeNarrativePanel(BuildOverallNarrative(baseline, others)), 72);

        // 기준 vs 각 비교
        foreach (var other in others)
        {
            Add(MakeHeaderPanel(
                $"기준(선택 {baseline.SelectionNumber})  ↔  선택 {other.SelectionNumber}",
                $"{FormatWhen(baseline)}  vs  {FormatWhen(other)}"), 40);

            Add(MakeDualAura(baseline, other), 260);
            Add(MakePairReport(baseline, other), 340);
        }

        // 3건일 때 비기준끼리 1쌍
        if (others.Count >= 2)
        {
            var a = others[0];
            var b = others[1];
            Add(MakeHeaderPanel(
                $"선택 {a.SelectionNumber}  ↔  선택 {b.SelectionNumber}",
                $"비기준 서로 비교 · {FormatWhen(a)}  vs  {FormatWhen(b)}"), 40);
            Add(MakeDualAura(a, b, leftIsBaselineStyle: false), 260);
            Add(MakePairReport(a, b, leftAsRecent: true), 340);
        }

        _body.Height = _body.RowStyles.Cast<RowStyle>().Sum(r => (int)r.Height) + 24;
        _scrollHost.PerformLayout();
    }

    private static RecordCompareSlot ResolveBaselineByDate(IReadOnlyList<RecordCompareSlot> slots)
    {
        return slots
            .OrderByDescending(s => s.MeasuredAt ?? DateTime.MinValue)
            .ThenByDescending(s => s.SelectionNumber)
            .First();
    }

    private static string FormatSlot(RecordCompareSlot s) =>
        $"선택 {s.SelectionNumber}번 ({FormatWhen(s)})";

    private static string FormatWhen(RecordCompareSlot s) =>
        s.MeasuredAt?.ToString("yyyy-MM-dd HH:mm") ?? s.FileName;

    private static string BuildOverallNarrative(RecordCompareSlot baseline, List<RecordCompareSlot> others)
    {
        var parts = new List<string>
        {
            $"【기준】 선택 {baseline.SelectionNumber}번 · Energy {baseline.Snapshot.EnergyLevel} · {FormatWhen(baseline)}"
        };
        foreach (var o in others)
        {
            var dE = baseline.Snapshot.EnergyLevel - o.Snapshot.EnergyLevel;
            var dAve = Ave(baseline.Snapshot) - Ave(o.Snapshot);
            parts.Add(
                $"【vs 선택 {o.SelectionNumber}】 Energy {FmtDelta(dE)}, 오행 Ave {FmtDelta(dAve)} · {FormatWhen(o)}");
        }
        if (others.Count >= 2)
        {
            var a = others[0];
            var b = others[1];
            parts.Add(
                $"【선택 {a.SelectionNumber} vs {b.SelectionNumber}】 Energy {FmtDelta(a.Snapshot.EnergyLevel - b.Snapshot.EnergyLevel)}, " +
                $"오행 Ave {FmtDelta(Ave(a.Snapshot) - Ave(b.Snapshot))}");
        }
        return string.Join("    ", parts);
    }

    private static float Ave(HolisticDashboardModels.DashboardSnapshot s)
    {
        var b = s.Balance;
        return b.Ave > 0 ? b.Ave : (b.A + b.B + b.C + b.D + b.E) / 5f;
    }

    private static string FmtDelta(float d)
    {
        if (Math.Abs(d) < 0.5f) return "유사 (±0)";
        return d > 0 ? $"상승 {d:0}" : $"하락 {Math.Abs(d):0}";
    }

    private static string BuildPairNarrative(RecordCompareSlot left, RecordCompareSlot right)
    {
        var lTopics = SessionStateCardPanel.BuildTopics(left.Snapshot);
        var rTopics = SessionStateCardPanel.BuildTopics(right.Snapshot);
        return
            $"【선택 {left.SelectionNumber} · {FormatWhen(left)}】 " +
            string.Join(" · ", lTopics.Select(t => $"{t.Title} {t.Value}")) +
            "   " +
            $"【선택 {right.SelectionNumber} · {FormatWhen(right)}】 " +
            string.Join(" · ", rTopics.Select(t => $"{t.Title} {t.Value}")) +
            "   " +
            $"【비교】 Energy {FmtDelta(left.Snapshot.EnergyLevel - right.Snapshot.EnergyLevel)}, " +
            $"오행 Ave {FmtDelta(Ave(left.Snapshot) - Ave(right.Snapshot))}.";
    }

    private Control MakeDualAura(RecordCompareSlot left, RecordCompareSlot right, bool leftIsBaselineStyle = true)
    {
        var dual = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        dual.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        var leftCard = new AnalysisAuraCardPanel { Dock = DockStyle.Fill };
        var rightCard = new AnalysisAuraCardPanel { Dock = DockStyle.Fill };

        leftCard.Bind(
            leftIsBaselineStyle ? "① BASELINE (기준)" : $"① 선택 {left.SelectionNumber}",
            left.ShortLabel,
            left.DisplayMeta,
            CloneImage(left.AuraImage));

        rightCard.Bind(
            leftIsBaselineStyle ? "② COMPARE (비교)" : $"② 선택 {right.SelectionNumber}",
            right.ShortLabel,
            right.DisplayMeta,
            CloneImage(right.AuraImage));

        dual.Controls.Add(leftCard, 0, 0);
        dual.Controls.Add(rightCard, 1, 0);
        return dual;
    }

    private Control MakePairReport(RecordCompareSlot left, RecordCompareSlot right, bool leftAsRecent = true)
    {
        var panel = new AnalysisCompareReportPanel { Dock = DockStyle.Fill };
        var recent = leftAsRecent ? left : right;
        var past = leftAsRecent ? right : left;
        panel.Bind(
            recent.Snapshot,
            past.Snapshot,
            BuildPairNarrative(left, right),
            recentLegend: $"선택 {recent.SelectionNumber}",
            pastLegend: $"선택 {past.SelectionNumber}");
        return panel;
    }

    private static Panel MakeHeaderPanel(string title, string subtitle)
    {
        var p = new Panel { BackColor = Color.Transparent };
        p.Paint += (_, e) =>
        {
            var g = e.Graphics;
            DashDraw.EnableQuality(g);
            using var titleFont = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            using var titleBrush = new SolidBrush(Color.FromArgb(30, 90, 120));
            g.DrawString(title, titleFont, titleBrush, 8, 6);
            using var subFont = new Font("Segoe UI", 8f);
            using var subBrush = new SolidBrush(DashDraw.TextMuted);
            g.DrawString(subtitle, subFont, subBrush, 8, 26);
        };
        return p;
    }

    private static Panel MakeNarrativePanel(string text)
    {
        var lbl = new Label
        {
            Dock = DockStyle.Fill,
            Text = text,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(40, 70, 100),
            BackColor = Color.FromArgb(220, 236, 246, 252),
            Padding = new Padding(10, 8, 10, 8),
            AutoSize = false
        };
        var wrap = new Panel { BackColor = Color.Transparent };
        wrap.Controls.Add(lbl);
        return wrap;
    }

    private static Image? CloneImage(Image? src)
    {
        if (src == null) return null;
        try { return new Bitmap(src); }
        catch { return null; }
    }

    private void ClearBody()
    {
        foreach (Control c in _body.Controls)
            DisposeControlTree(c);
        _body.Controls.Clear();
        _body.RowStyles.Clear();
    }

    private void DisposeOwnedImages()
    {
        foreach (var s in _slots)
        {
            try { s.AuraImage?.Dispose(); } catch { }
        }
    }

    private static void DisposeControlTree(Control c)
    {
        foreach (Control child in c.Controls)
            DisposeControlTree(child);
        c.Dispose();
    }

    private sealed class BaselineItem
    {
        public RecordCompareSlot Slot { get; }
        public BaselineItem(RecordCompareSlot slot) => Slot = slot;
        public override string ToString() => Slot.ShortLabel;
    }
}
