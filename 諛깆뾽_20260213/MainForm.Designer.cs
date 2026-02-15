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
    private Label _analysisTitle = null!;
    private Button _btnEmailReport = null!;
    private Label _colorSummaryLabel = null!;
    private ProgressBar _energyLevelBar = null!;
    private Label _energyLabel = null!;
    private Label _interpretationLabel = null!;
    private Label _historyLabel = null!;
    private GroupBox _customerGroup = null!;
    private TextBox _customerNameText = null!;
    private ComboBox _customerGenderCombo = null!;
    private DateTimePicker _customerBirthPicker = null!;
    private ComboBox _customerBirthCalCombo = null!;
    private TextBox _customerEmailText = null!;
    private ComboBox _customerCountryCombo = null!;
    private Button _btnCustomerSave = null!;
    private GroupBox _navigatorGroup = null!;
    private TreeView _navigatorTree = null!;
    private TabControl _mainTabs = null!;
    private Panel _tabMeasure = null!;
    private Panel _tabHistory = null!;
    private Panel _tabAnalysis = null!;
    private FlowLayoutPanel _historyThumbnails = null!;
    private TextBox _customerTemperamentText = null!;
    private TextBox _customerNoteText = null!;
    /// <summary>첫 화면(홈): NEW 클릭 시 및 시작 시 표시.</summary>
    private Panel _measureWelcomePanel = null!;
    private PictureBox _measureWelcomeImage = null!;
    private MeasureChartPanel _balanceRadarChart = null!;
    private MeasureChartPanel _energyLevelChart = null!;
    private MeasureChartPanel _activityChart = null!;
    private MeasureChartPanel _vigorChart = null!;
    private MeasureChartPanel _balanceBarChart = null!;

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
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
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
            Dock = DockStyle.Right,
            Width = 280,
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
        _btnExit = new Button { Text = "종료", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8f), Margin = new Padding(1) };
        foreach (var b in new[] { _btnNew, _btnFind, _btnSetup, _btnPrint, _btnAura, _btnSelf, _btnSave, _btnExit })
        { b.FlatAppearance.BorderSize = 0; b.BackColor = Color.FromArgb(230, 235, 242); b.ForeColor = Color.FromArgb(70, 95, 125); }
        menuGrid.Controls.Add(_btnNew, 0, 0); menuGrid.Controls.Add(_btnFind, 1, 0); menuGrid.Controls.Add(_btnSetup, 2, 0); menuGrid.Controls.Add(_btnPrint, 3, 0);
        menuGrid.Controls.Add(_btnAura, 0, 1); menuGrid.Controls.Add(_btnSelf, 1, 1); menuGrid.Controls.Add(_btnSave, 2, 1); menuGrid.Controls.Add(_btnExit, 3, 1);

        _sessionList = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(244, 247, 251),
            ForeColor = Color.FromArgb(70, 95, 125),
            BorderStyle = BorderStyle.None
        };

        _sessionList.Items.Add("샘플 세션 1");
        _sessionList.Items.Add("샘플 세션 2");

        // 네비게이터 (촬영 히스토리: 이름 + 날짜 트리)
        _navigatorGroup = new GroupBox
        {
            Text = "네비게이터",
            Dock = DockStyle.Bottom,
            Height = 220,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 90, 120)
        };
        _navigatorTree = new TreeView
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(244, 247, 251),
            ForeColor = Color.FromArgb(70, 95, 125),
            BorderStyle = BorderStyle.None,
            HideSelection = false
        };
        _navigatorGroup.Controls.Add(_navigatorTree);

        // 고객 정보 그룹 (사이드바 하단)
        _customerGroup = new GroupBox
        {
            Text = "고객정보",
            Dock = DockStyle.Bottom,
            Height = 320,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 90, 120)
        };

        var custLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 9,
            Padding = new Padding(8, 4, 8, 8)
        };
        custLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        custLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 7; i++)
            custLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        custLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        custLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _customerNameText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };
        _customerGenderCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _customerGenderCombo.Items.AddRange(new object[] { "", "남", "녀" });
        _customerGenderCombo.SelectedIndex = 0;
        _customerBirthPicker = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            Format = DateTimePickerFormat.Short,
            ShowCheckBox = true,
            Checked = false
        };
        _customerBirthCalCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _customerBirthCalCombo.Items.AddRange(new object[] { "양력", "음력" });
        _customerBirthCalCombo.SelectedIndex = 0;
        _customerEmailText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };
        _customerCountryCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _customerCountryCombo.Items.AddRange(CountryList.GetCountries());
        _customerCountryCombo.SelectedIndex = 0;
        _btnCustomerSave = new Button
        {
            Text = "저장",
            Height = 28,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(0, 120, 190)
        };
        _btnCustomerSave.FlatAppearance.BorderSize = 0;
        _customerTemperamentText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };
        _customerNoteText = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), Multiline = true, Height = 44 };

        custLayout.Controls.Add(new Label { Text = "이름", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        custLayout.Controls.Add(_customerNameText, 1, 0);
        custLayout.Controls.Add(new Label { Text = "성별", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        custLayout.Controls.Add(_customerGenderCombo, 1, 1);
        custLayout.Controls.Add(new Label { Text = "생년월일", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        custLayout.Controls.Add(_customerBirthPicker, 1, 2);
        custLayout.Controls.Add(new Label { Text = "양/음력", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        custLayout.Controls.Add(_customerBirthCalCombo, 1, 3);
        custLayout.Controls.Add(new Label { Text = "이메일", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        custLayout.Controls.Add(_customerEmailText, 1, 4);
        custLayout.Controls.Add(new Label { Text = "국가", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        custLayout.Controls.Add(_customerCountryCombo, 1, 5);
        custLayout.Controls.Add(new Label { Text = "기질", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
        custLayout.Controls.Add(_customerTemperamentText, 1, 6);
        custLayout.Controls.Add(new Label { Text = "메모", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 7);
        custLayout.Controls.Add(_customerNoteText, 1, 7);
        custLayout.Controls.Add(_btnCustomerSave, 0, 8);
        custLayout.SetColumnSpan(_btnCustomerSave, 2);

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
        _historyThumbnails = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        _tabHistory.Controls.Add(_historyThumbnails);
        _tabAnalysis = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(250, 252, 255) };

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

        _btnEmailReport = new Button
        {
            Text = "이메일 전송",
            Dock = DockStyle.Top,
            Height = 28,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(4)
        };
        _btnEmailReport.FlatAppearance.BorderSize = 0;

        var vigorLabel = new Label { Text = "Vigor % Stability", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _vigorChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 50, Tag = "Vigor", BackColor = Color.White };
        var balanceBarLabel = new Label { Text = "Balance Diagram (bar)", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _balanceBarChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 80, Tag = "BalanceBar", BackColor = Color.White };
        var activityLabel = new Label { Text = "Activity ~ Relaxation", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _activityChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 50, Tag = "Activity", BackColor = Color.White };
        var energyChartLabel = new Label { Text = "Energy Level", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _energyLevelChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 60, Tag = "EnergyLevel", BackColor = Color.White };
        var balanceRadarLabel = new Label { Text = "Balance Diagram (radar)", Dock = DockStyle.Top, Height = 22, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120), Padding = new Padding(8, 4, 0, 0) };
        _balanceRadarChart = new MeasureChartPanel { Dock = DockStyle.Top, Height = 120, Tag = "BalanceRadar", BackColor = Color.White };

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
            Padding = new Padding(8, 4, 8, 4)
        };

        _hintLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(120, 140, 160),
            Text = "좌측에서 세션을 선택하면 이미지를 표시할 예정입니다."
        };

        _analysisPanel.Padding = new Padding(4, 8, 8, 8);
        _analysisPanel.Controls.Add(_interpretationLabel);
        _analysisPanel.Controls.Add(_historyLabel);
        _analysisPanel.Controls.Add(_energyLevelBar);
        _analysisPanel.Controls.Add(_energyLabel);
        _analysisPanel.Controls.Add(_colorSummaryLabel);
        _analysisPanel.Controls.Add(_balanceRadarChart);
        _analysisPanel.Controls.Add(balanceRadarLabel);
        _analysisPanel.Controls.Add(_energyLevelChart);
        _analysisPanel.Controls.Add(energyChartLabel);
        _analysisPanel.Controls.Add(_activityChart);
        _analysisPanel.Controls.Add(activityLabel);
        _analysisPanel.Controls.Add(_balanceBarChart);
        _analysisPanel.Controls.Add(balanceBarLabel);
        _analysisPanel.Controls.Add(_vigorChart);
        _analysisPanel.Controls.Add(vigorLabel);
        _analysisPanel.Controls.Add(_btnEmailReport);
        _analysisPanel.Controls.Add(_analysisTitle);

        _tabMeasure.Controls.Add(_imageView);
        _tabMeasure.Controls.Add(_analysisPanel);
        _tabMeasure.Controls.Add(_measureWelcomePanel);
        var pageMeasure = new TabPage("홀리스틱뷰") { Controls = { _tabMeasure } };
        var pageHistory = new TabPage("스펙트럼기록") { Controls = { _tabHistory } };
        var pageAnalysis = new TabPage("분석대시보드") { Controls = { _tabAnalysis } };
        _tabAnalysis.Controls.Add(new Label { Text = "분석대시보드 (홀리스틱뷰 탭과 동일한 분석)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 11f), ForeColor = Color.FromArgb(100, 120, 140) });
        _mainTabs.TabPages.Add(pageMeasure);
        _mainTabs.TabPages.Add(pageHistory);
        _mainTabs.TabPages.Add(pageAnalysis);

        _content.Padding = new Padding(12, 0, 12, 12);
        _content.Controls.Add(_mainTabs);
        _content.Controls.Add(_hintLabel);
        _content.Controls.Add(_header);

        _sidebar.Padding = new Padding(12, 12, 12, 12);
        _sessionList.Visible = false;
        _sidebar.Controls.Add(_sessionList);
        _sidebar.Controls.Add(_navigatorGroup);
        _sidebar.Controls.Add(_customerGroup);
        _sidebar.Controls.Add(menuGrid);
        _sidebar.Controls.Add(_sidebarTitle);

        _rootLayout.Controls.Add(_sidebar, 0, 0);
        _rootLayout.Controls.Add(_content, 1, 0);

        Controls.Add(_rootLayout);

        ResumeLayout(false);
    }
}

