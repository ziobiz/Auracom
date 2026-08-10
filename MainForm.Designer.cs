using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

public partial class MainForm
{
    private TableLayoutPanel _rootLayout = null!;
    private Panel _sidebar = null!;
    private Panel _content = null!;
    private Panel _header = null!;
    private PictureBox _logoBox = null!;
    private Label _titleLabel = null!;
    private Label _sidebarTitle = null!;
    private Button _btnNew = null!;
    private Button _btnFind = null!;
    private Button _btnSetup = null!;
    private Button _btnPrint = null!;
    private Button _btnAura = null!;
    private Button _btnSelf = null!;
    private Button _btnSave = null!;
    private Button _btnExit = null!;
    private ListBox _sessionList = null!;
    private PictureBox _imageView = null!;
    private Label _hintLabel = null!;
    private Panel _analysisPanel = null!;
    private TableLayoutPanel _classicMeasureGrid = null!;
    private HolisticDashboard.HolisticDashboardHost _holisticDashboardHost = null!;
    private Label _analysisTitle = null!;
    private Label _sessionHeaderLabel = null!;
    private Label _colorSummaryLabel = null!;
    private ProgressBar _energyLevelBar = null!;
    private Label _energyLabel = null!;
    private Label _interpretationLabel = null!;
    private RecentSessionEnergyPanel _historyCards = null!;
    private Label _historyLabel = null!;
    private GroupBox _customerGroup = null!;
    private TextBox _customerNameText = null!;
    private TextBox _customerGenderText = null!;
    private Button _btnSearchCustomer = null!;
    private TextBox _customerBirthText = null!;
    private TextBox _customerEmailText = null!;
    private TextBox _customerPhoneText = null!;
    private GroupBox _navigatorGroup = null!;
    private TreeView _navigatorTree = null!;
    private ImageList _navigatorImageList = null!;
    private GroupBox _recentSpectrumGroup = null!;
    private ListBox _recentSpectrumList = null!;
    private TabControl _mainTabs = null!;
    private Panel _tabMeasure = null!;
    private Panel _tabHistory = null!;
    private Panel _tabRecordAnalysis = null!;
    private Panel _tabAnalysis = null!;
    private Panel _tabAiAnalysis = null!;
    private Panel _tabIntelligentAnalysis = null!;
    private FlowLayoutPanel _historyThumbnails = null!;
    private Panel _historyFilterBar = null!;
    private ComboBox _spectrumFilterCombo = null!;
    private ComboBox _spectrumMonthCombo = null!;
    private DateTimePicker _spectrumDateFrom = null!;
    private DateTimePicker _spectrumDateTo = null!;
    private Button _spectrumCalendarBtn = null!;
    private Button _spectrumResetFilterBtn = null!;
    private Panel _spectrumCompareBar = null!;
    private Label _spectrumCompareLabel = null!;
    private Button _spectrumCompareBtn = null!;
    private Button _spectrumCompareClearBtn = null!;
    private Button _btnCustomerRegister = null!;
    /// <summary>첫 화면(홈): NEW 클릭 시 및 시작 시 표시.</summary>
    private Panel _measureWelcomePanel = null!;
    private PictureBox _measureWelcomeImage = null!;
    private Analysis.AnalysisDashboardView _analysisDashboard = null!;
    private Analysis.RecordCompareAnalysisView _recordCompareView = null!;
    private Label _aiAnalysisStatusLabel = null!;
    private Label _intelligentAnalysisStatusLabel = null!;
    private Label _balanceValuesLabel = null!;
    private MeasureChartPanel _balanceRadarChart = null!;
    private MeasureChartPanel _energyLevelChart = null!;
    private MeasureChartPanel _activityChart = null!;
    private MeasureChartPanel _vigorChart = null!;
    private MeasureChartPanel _balanceBarChart = null!;
    private MeasureChartPanel _warmCoolDonut = null!;

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "AURIC – The Science of Inner Light";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1200, 800);

        _rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
        };
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 사이드바: 실제 의료용 장비에서 많이 쓰는
        // 차분한 라이트 그레이 + 미드 블루 포인트 톤
        _sidebar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(238, 241, 245) // 뉴트럴 라이트 그레이
        };

        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(250, 252, 255) // 거의 흰색 메인 영역
        };

        _analysisPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(244, 247, 251),
            AutoScroll = true
        };
        // 로고 영역: 상단 헤더 (로고 + 타이틀)
        _header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(16, 10, 24, 10)
        };
        _logoBox = new PictureBox
        {
            Dock = DockStyle.Left,
            Width = 40,
            Height = 36,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent
        };
        _titleLabel = new Label
        {
            Text = "AURIC – The Science of Inner Light",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 14f, FontStyle.Regular),
            ForeColor = Color.FromArgb(0, 120, 190),
            Padding = new Padding(12, 0, 0, 0),
            AutoSize = false
        };
        _header.Controls.Add(_titleLabel);
        _header.Controls.Add(_logoBox);

        _sidebarTitle = new Label
        {
            Text = "메뉴",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(60, 90, 120),
            Padding = new Padding(4, 0, 0, 0)
        };

        var menuGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 100, ColumnCount = 4, RowCount = 2, Padding = new Padding(0) };
        for (int c = 0; c < 4; c++) menuGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        for (int r = 0; r < 2; r++) menuGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _btnNew = new Button { Text = "신규", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnFind = new Button { Text = "고객", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnSetup = new Button { Text = "설정", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnPrint = new Button { Text = "인쇄", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnAura = new Button { Text = "측정", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnSelf = new Button { Text = "타이머", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnSave = new Button { Text = "저장", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnCustomerRegister = new Button { Text = "등록", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        _btnExit = new Button { Text = "서비스종료", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(4, 4, 0, 4), Width = 90, Dock = DockStyle.Right };
        foreach (var b in new[] { _btnNew, _btnFind, _btnSetup, _btnPrint, _btnAura, _btnSelf, _btnSave, _btnCustomerRegister })
        { b.FlatAppearance.BorderSize = 0; b.BackColor = Color.FromArgb(230, 235, 242); b.ForeColor = Color.FromArgb(70, 95, 125); }
        menuGrid.Controls.Add(_btnNew, 0, 0); menuGrid.Controls.Add(_btnFind, 1, 0); menuGrid.Controls.Add(_btnSetup, 2, 0); menuGrid.Controls.Add(_btnPrint, 3, 0);
        menuGrid.Controls.Add(_btnAura, 0, 1); menuGrid.Controls.Add(_btnSelf, 1, 1); menuGrid.Controls.Add(_btnSave, 2, 1); menuGrid.Controls.Add(_btnCustomerRegister, 3, 1);

        // 헤더 우측에 서비스 종료 버튼 배치
        _header.Controls.Add(_btnExit);

        _sessionList = new ListBox
        {
            Dock = DockStyle.None,
            Visible = false,
            Width = 0,
            Height = 0,
            BackColor = Color.FromArgb(244, 247, 251),
            ForeColor = Color.FromArgb(70, 95, 125),
            BorderStyle = BorderStyle.None
        };

        _sessionList.Items.Add("샘플 세션 1");
        _sessionList.Items.Add("샘플 세션 2");

        // 네비게이터 — 고객정보(검색) 아래, 남은 세로 공간 전체 사용
        _navigatorGroup = new GroupBox
        {
            Text = "네비게이터",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 90, 120),
            Padding = new Padding(8, 8, 8, 8)
        };
        _navigatorImageList = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
        _navigatorTree = new TreeView
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(244, 247, 251),
            ForeColor = Color.FromArgb(70, 95, 125),
            BorderStyle = BorderStyle.None,
            HideSelection = false,
            ShowLines = true,
            ShowPlusMinus = true,
            ShowRootLines = true,
            Indent = 19,
            ItemHeight = 18,
            ImageList = _navigatorImageList
        };
        _navigatorGroup.Controls.Add(_navigatorTree);

        // 최근 스펙트럼 — UI에서 제거(내부 리스트만 유지, 화면 미표시)
        _recentSpectrumGroup = new GroupBox
        {
            Text = "최근 스펙트럼",
            Visible = false,
            Width = 0,
            Height = 0
        };
        _recentSpectrumList = new ListBox
        {
            Visible = false,
            IntegralHeight = false
        };
        _recentSpectrumGroup.Controls.Add(_recentSpectrumList);

        // 고객 정보 그룹 — 메뉴 아래 (검색 포함) → 그 아래 네비게이터
        _customerGroup = new GroupBox
        {
            Text = "고객정보",
            Dock = DockStyle.Top,
            Height = 200,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 90, 120)
        };

        var custLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 6,
            Padding = new Padding(8, 4, 8, 6)
        };
        custLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        custLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++)
            custLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        custLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _customerNameText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };
        _customerGenderText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), ReadOnly = true, BackColor = Color.FromArgb(240, 242, 245) };
        _customerBirthText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), ReadOnly = true, BackColor = Color.FromArgb(240, 242, 245) };
        _customerEmailText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), ReadOnly = true, BackColor = Color.FromArgb(240, 242, 245) };
        _customerPhoneText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), ReadOnly = true, BackColor = Color.FromArgb(240, 242, 245) };
        _btnSearchCustomer = new Button { Text = "검색", Width = 70, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Right };

        custLayout.Controls.Add(new Label { Text = "이름", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        custLayout.Controls.Add(_customerNameText, 1, 0);
        custLayout.Controls.Add(new Label { Text = "성별", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        custLayout.Controls.Add(_customerGenderText, 1, 1);
        custLayout.Controls.Add(new Label { Text = "생년월일", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        custLayout.Controls.Add(_customerBirthText, 1, 2);
        custLayout.Controls.Add(new Label { Text = "이메일", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        custLayout.Controls.Add(_customerEmailText, 1, 3);
        custLayout.Controls.Add(new Label { Text = "전화번호", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        custLayout.Controls.Add(_customerPhoneText, 1, 4);
        _btnSearchCustomer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        custLayout.Controls.Add(_btnSearchCustomer, 1, 5);

        _customerGroup.Controls.Add(custLayout);

        // 상단 탭: 측정(메인) | 히스토리 | 분석
        _mainTabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f)
        };
        _tabMeasure = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };
        _measureWelcomePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252) };
        _measureWelcomeImage = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill, BackColor = Color.FromArgb(240, 242, 248) };
        var welcomeLabel = new Label
        {
            Text = "네비게이터에서 기록을 선택하거나, 스펙트럼기록에서 이미지를 더블클릭하세요. 측정 / 타이머로 촬영할 수 있습니다.",
            Dock = DockStyle.Bottom,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(70, 90, 120),
            Padding = new Padding(16, 0, 0, 0)
        };
        _measureWelcomePanel.Controls.Add(welcomeLabel);
        _measureWelcomePanel.Controls.Add(_measureWelcomeImage);
        _tabHistory = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };
        _historyFilterBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            Padding = new Padding(10, 6, 10, 4),
            BackColor = Color.FromArgb(248, 250, 252)
        };

        var filterLbl = new Label
        {
            Text = "구분",
            AutoSize = true,
            Location = new Point(10, 10),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 80, 110)
        };
        _spectrumFilterCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(44, 6),
            Width = 110,
            Font = new Font("Segoe UI", 9f)
        };
        _spectrumFilterCombo.Items.Add(AuraComUiMessages.SpectrumFilterAll);
        _spectrumFilterCombo.Items.Add(AuraComUiMessages.SpectrumFilterNormal);
        _spectrumFilterCombo.Items.Add(AuraComUiMessages.SpectrumFilterCertified);
        _spectrumFilterCombo.SelectedIndex = 0;

        var monthLbl = new Label
        {
            Text = "월",
            AutoSize = true,
            Location = new Point(168, 10),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 80, 110)
        };
        _spectrumMonthCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(190, 6),
            Width = 130,
            Font = new Font("Segoe UI", 9f)
        };
        _spectrumMonthCombo.Items.Add("전체 월");
        _spectrumMonthCombo.SelectedIndex = 0;

        var periodLbl = new Label
        {
            Text = "기간",
            AutoSize = true,
            Location = new Point(330, 10),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 80, 110)
        };
        _spectrumDateFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Location = new Point(364, 6),
            Width = 100,
            Font = new Font("Segoe UI", 9f),
            ShowCheckBox = true,
            Checked = false
        };
        var tilde = new Label
        {
            Text = "~",
            AutoSize = true,
            Location = new Point(468, 10),
            Font = new Font("Segoe UI", 9f)
        };
        _spectrumDateTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Location = new Point(484, 6),
            Width = 100,
            Font = new Font("Segoe UI", 9f),
            ShowCheckBox = true,
            Checked = false
        };
        _spectrumCalendarBtn = new Button
        {
            Text = "달력",
            Location = new Point(594, 5),
            Size = new Size(56, 26),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f)
        };
        _spectrumResetFilterBtn = new Button
        {
            Text = "초기화",
            Location = new Point(656, 5),
            Size = new Size(56, 26),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f)
        };

        var hint = new Label
        {
            Text = "월별·최신순 정렬 · 클릭=비교선택(최대 3건) · 더블클릭=열기 · 1년 전·현재도 함께 선택 가능",
            AutoSize = true,
            Location = new Point(10, 42),
            Font = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(100, 120, 145)
        };

        _historyFilterBar.Controls.Add(filterLbl);
        _historyFilterBar.Controls.Add(_spectrumFilterCombo);
        _historyFilterBar.Controls.Add(monthLbl);
        _historyFilterBar.Controls.Add(_spectrumMonthCombo);
        _historyFilterBar.Controls.Add(periodLbl);
        _historyFilterBar.Controls.Add(_spectrumDateFrom);
        _historyFilterBar.Controls.Add(tilde);
        _historyFilterBar.Controls.Add(_spectrumDateTo);
        _historyFilterBar.Controls.Add(_spectrumCalendarBtn);
        _historyFilterBar.Controls.Add(_spectrumResetFilterBtn);
        _historyFilterBar.Controls.Add(hint);

        _spectrumCompareBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            Padding = new Padding(10, 6, 10, 6),
            BackColor = Color.FromArgb(236, 242, 250)
        };
        _spectrumCompareLabel = new Label
        {
            Text = "비교 선택: 없음 (최대 3건)",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(40, 70, 110)
        };
        _spectrumCompareClearBtn = new Button
        {
            Text = "선택 해제",
            Dock = DockStyle.Right,
            Width = 80,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f)
        };
        _spectrumCompareBtn = new Button
        {
            Text = "비교 분석",
            Dock = DockStyle.Right,
            Width = 90,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(70, 120, 180),
            ForeColor = Color.White
        };
        _spectrumCompareBar.Controls.Add(_spectrumCompareLabel);
        _spectrumCompareBar.Controls.Add(_spectrumCompareClearBtn);
        _spectrumCompareBar.Controls.Add(_spectrumCompareBtn);

        _historyThumbnails = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(248, 250, 252),
            WrapContents = true
        };
        _tabHistory.Controls.Add(_historyThumbnails);
        _tabHistory.Controls.Add(_spectrumCompareBar);
        _tabHistory.Controls.Add(_historyFilterBar);
        _tabRecordAnalysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };
        _tabAnalysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };
        _tabAiAnalysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };
        _tabIntelligentAnalysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };

        _imageView = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(8, 16, 32) // 손 이미지를 살리기 위한 어두운 캔버스
        };

        _analysisTitle = new Label
        {
            Text = "세션 분석",
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(60, 90, 120),
            Padding = new Padding(8, 0, 0, 0)
        };

        var vigorLabel = new Label { Text = "Vigor % Stability", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _vigorChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 50, Tag = "Vigor", BackColor = Color.White };
        var balanceBarLabel = new Label { Text = "Balance Diagram (bar)", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _balanceBarChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 80, Tag = "BalanceBar", BackColor = Color.White };
        var activityLabel = new Label { Text = "Activity ~ Relaxation", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _activityChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 50, Tag = "Activity", BackColor = Color.White };
        var energyChartLabel = new Label { Text = "Energy Level", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _energyLevelChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 60, Tag = "EnergyLevel", BackColor = Color.White };
        var balanceRadarLabel = new Label { Text = "Balance Diagram (radar) — A~E", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _balanceRadarChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 120, Tag = "BalanceRadar", BackColor = Color.White };
        _balanceValuesLabel = new Label
        {
            Text = "A~E: —",
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(8, 0, 0, 0)
        };

        _colorSummaryLabel = new Label
        {
            Text = "색상 분포: 준비 중...",
            Dock = DockStyle.Top,
            Height = 70,
            TextAlign = ContentAlignment.TopLeft,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(8, 8, 8, 0)
        };

        _energyLabel = new Label
        {
            Text = "에너지 레벨",
            Dock = DockStyle.Top,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(8, 0, 8, 0)
        };

        _energyLevelBar = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = 20,
            Minimum = 0,
            Maximum = 100,
            Value = 60
        };

        _interpretationLabel = new Label
        {
            Text = "세션 해석: 준비 중...",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(8, 8, 8, 0)
        };

        _historyLabel = new Label
        {
            Text = "최근 세션 에너지: 준비 중...",
            Dock = DockStyle.Bottom,
            Height = 70,
            TextAlign = ContentAlignment.TopLeft,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(8, 4, 8, 4),
            Visible = false
        };
        _historyCards = new RecentSessionEnergyPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };
        _warmCoolDonut = new MeasureChartPanel
        {
            Dock = DockStyle.Fill,
            Tag = "WarmCoolDonut",
            BackColor = Color.White
        };

        _hintLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(120, 140, 160),
            Text = BrandConfig.DefaultFooter
        };

        // 홀리스틱뷰: 오라 이미지를 크게 (2행 span), 차트는 아래
        _analysisPanel.Padding = new Padding(8, 8, 8, 8);
        _classicMeasureGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        var measureGrid = _classicMeasureGrid;
        measureGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
        measureGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
        measureGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 28f));
        measureGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 22f));
        measureGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
        measureGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

        Panel CellPanel() => new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };

        var cell00 = CellPanel(); // 오라 사진 (2행 span)
        var cell01 = CellPanel(); // 최근 세션 에너지
        var cell11 = CellPanel(); // Energy / Activity 묶음
        var cell20 = CellPanel(); // Balance radar
        var cell21 = CellPanel(); // Balance bar
        var cell30 = CellPanel(); // 색상·해석 (하단 좌)
        var cell31 = CellPanel(); // Vigor (하단 우로 이동)

        _imageView.Dock = DockStyle.Fill;
        _imageView.SizeMode = PictureBoxSizeMode.Zoom;
        _imageView.BackColor = Color.Black;
        cell00.Controls.Add(_imageView);

        _historyCards.Dock = DockStyle.Fill;
        _historyLabel.Dock = DockStyle.Fill;
        _historyLabel.Visible = false;
        cell01.Controls.Add(_historyLabel);
        cell01.Controls.Add(_historyCards);

        // 우측 2행: Activity + Energy 세로 배치
        var rightMid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        rightMid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        rightMid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        rightMid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        rightMid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        activityLabel.Dock = DockStyle.Fill;
        _activityChart.Dock = DockStyle.Fill;
        energyChartLabel.Dock = DockStyle.Fill;
        _energyLevelChart.Dock = DockStyle.Fill;
        rightMid.Controls.Add(activityLabel, 0, 0);
        rightMid.Controls.Add(_activityChart, 0, 1);
        rightMid.Controls.Add(energyChartLabel, 0, 2);
        rightMid.Controls.Add(_energyLevelChart, 0, 3);
        cell11.Controls.Add(rightMid);

        balanceRadarLabel.Dock = DockStyle.Top;
        _balanceValuesLabel.Dock = DockStyle.Top;
        cell20.Controls.Add(_balanceRadarChart);
        cell20.Controls.Add(_balanceValuesLabel);
        cell20.Controls.Add(balanceRadarLabel);

        balanceBarLabel.Dock = DockStyle.Top;
        _balanceBarChart.Dock = DockStyle.Fill;
        cell21.Controls.Add(_balanceBarChart);
        cell21.Controls.Add(balanceBarLabel);

        // 하단 좌: 색상 요약·해석 / 하단 우: Vigor % Stability
        _colorSummaryLabel.Dock = DockStyle.Fill;
        _interpretationLabel.Dock = DockStyle.Fill;
        var sessionLeftBottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        sessionLeftBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        sessionLeftBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sessionLeftBottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        sessionLeftBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sessionLeftBottom.Controls.Add(_warmCoolDonut, 0, 0);
        sessionLeftBottom.Controls.Add(_colorSummaryLabel, 1, 0);
        sessionLeftBottom.SetColumnSpan(_interpretationLabel, 2);
        sessionLeftBottom.Controls.Add(_interpretationLabel, 0, 1);
        cell30.Controls.Add(sessionLeftBottom);

        vigorLabel.Dock = DockStyle.Top;
        _vigorChart.Dock = DockStyle.Fill;
        cell31.Controls.Add(_vigorChart);
        cell31.Controls.Add(vigorLabel);

        measureGrid.Controls.Add(cell00, 0, 0);
        measureGrid.SetRowSpan(cell00, 2);
        measureGrid.Controls.Add(cell01, 1, 0);
        measureGrid.Controls.Add(cell11, 1, 1);
        measureGrid.Controls.Add(cell20, 0, 2);
        measureGrid.Controls.Add(cell21, 1, 2);
        measureGrid.Controls.Add(cell30, 0, 3);
        measureGrid.Controls.Add(cell31, 1, 3);

        _analysisPanel.Controls.Add(measureGrid);

        _holisticDashboardHost = new HolisticDashboard.HolisticDashboardHost
        {
            Dock = DockStyle.Fill,
            Visible = false
        };
        _analysisPanel.Controls.Add(_holisticDashboardHost);

        // 홀리스틱뷰 상단: 오라컴과 동일 "YYYY/MM/DD HH:mm:ss Color" (마지막에 추가해 상단에 표시)
        _sessionHeaderLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(60, 90, 120),
            Padding = new Padding(8, 0, 0, 0),
            AutoSize = false
        };
        _analysisPanel.Controls.Add(_sessionHeaderLabel);

        _tabMeasure.Controls.Add(_analysisPanel);
        _tabMeasure.Controls.Add(_measureWelcomePanel);
        var pageMeasure = new TabPage("홀리스틱뷰") { Controls = { _tabMeasure } };
        var pageHistory = new TabPage("스펙트럼기록") { Controls = { _tabHistory } };
        var pageRecordAnalysis = new TabPage("기록분석") { Controls = { _tabRecordAnalysis } };
        var pageAnalysis = new TabPage("간편분석") { Controls = { _tabAnalysis } };
        var pageAiAnalysis = new TabPage("AI분석") { Controls = { _tabAiAnalysis } };
        var pageIntelligent = new TabPage("인텔리전트분석") { Controls = { _tabIntelligentAnalysis } };
        BuildRecordCompareAnalysis();
        BuildCpaAnalysisDashboard();
        BuildAiAnalysisDashboard();
        BuildIntelligentAnalysisDashboard();
        _mainTabs.TabPages.Add(pageMeasure);
        _mainTabs.TabPages.Add(pageHistory);
        _mainTabs.TabPages.Add(pageRecordAnalysis);
        _mainTabs.TabPages.Add(pageAnalysis);
        _mainTabs.TabPages.Add(pageAiAnalysis);
        _mainTabs.TabPages.Add(pageIntelligent);

        _content.Padding = new Padding(12, 0, 8, 12);
        var contentBody = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0)
        };
        contentBody.Controls.Add(_mainTabs); // 전체 폭 사용 (최근 스펙트럼 제거)
        _content.Controls.Add(contentBody);             // Fill
        _content.Controls.Add(_hintLabel);              // Bottom
        _content.Controls.Add(_header);                 // Top

        _sidebar.Padding = new Padding(12, 12, 12, 12);
        _sessionList.Visible = false;
        // 사이드바: 제목 → 메뉴 → 고객정보(검색) → 네비게이터(Fill, 세로 확장)
        _sidebar.Controls.Add(_navigatorGroup);
        _sidebar.Controls.Add(_sessionList);
        _sidebar.Controls.Add(_customerGroup);
        _sidebar.Controls.Add(menuGrid);
        _sidebar.Controls.Add(_sidebarTitle);

        _rootLayout.Controls.Add(_sidebar, 0, 0);
        _rootLayout.Controls.Add(_content, 1, 0);

        Controls.Add(_rootLayout);

        ResumeLayout(false);
    }
}

