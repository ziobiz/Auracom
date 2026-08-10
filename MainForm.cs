using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Ports;
using System.Windows.Forms;

namespace AuraComNext;

public partial class MainForm : Form
{
    private string? _dataDirectory;
    private readonly Dictionary<string, int> _energyBySession = new();
    /// <summary>?????????????0~100 (?????? ?? coolPct: 0=??????, 100=??????).</summary>
    private readonly Dictionary<string, int> _sessionColorValue = new();
    private readonly Dictionary<string, string> _sessionPathCache = new(StringComparer.OrdinalIgnoreCase);
    private int _historyLoadVersion;
    private int _analyzeVersion;
    private int _imageLoadVersion;
    private int _recentOpenVersion;
    private bool _suppressRecentOpen;
    private bool _suppressSessionListOpen;
    private string? _dbPath;
    private string? _cachedConnectionString;
    /// <summary>CUSTOMERS \uD504\uB9C8\uB9AC \uD0A4 \uCEEC\uB7FC\uBA85 (CUSTNU \uB610\uB294 CUSTNUM).</summary>
    private string? _customersPkColumn;
    /// <summary>CUSTOMERS \ud14c\uc774\ubc8c \uc774\ub984 \uceec\ub7fc \uc801\uc744 \uc0ac\uc6a9 (DB \uc2a4\ud0a4\ub9c8\uc5d0\uc11c \ucc3e\uc74c).</summary>
    private string? _customersNameColumn;
    private readonly Dictionary<string, int> _sessionToCustomerIndex = new();
    /// <summary>??????? ?? (??????????????).</summary>
    private readonly Dictionary<int, List<string>> _customerToSessions = new();
    /// <summary>????? ????????????????????(??????????????? ???).</summary>
    private readonly Dictionary<string, (string Date, string Time, int? CustNu, string Color)> _sessionDisplayMap = new();
    /// <summary>이미지 분석으로 확정된 세션 색 이름 (덮어쓰기 아님).</summary>
    private readonly Dictionary<string, string> _sessionAnalyzedColor = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>레거시 ColorOverride — 런타임 표시에는 사용하지 않음 (분석기 결과만 사용).</summary>
    private readonly Dictionary<string, string> _colorOverride = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>파일 prefix → 고객표시명 (CustomerPrefix.txt). 예: J000110=test03</summary>
    private readonly Dictionary<string, string> _customerPrefixMap = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>prefix/이름 → 성별 F|M (CustomerGender.txt). 내비 여/남 아이콘.</summary>
    private readonly Dictionary<string, string> _customerGenderMap = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>??? ???????(1-based). ????1~7?? D1~D7 ??V,G,B,G,G,B,V) ????</summary>
    private readonly Dictionary<string, int> _sessionListOrder = new();
    /// <summary>AURADATA INDF (??? ??? ?? ?? ?? ?? ??).</summary>
    private readonly Dictionary<string, int> _sessionToIndf = new();
    /// <summary>??? ????????????????? ??(?????????).</summary>
    private int? _currentCustomerNu;
    /// <summary>현재 선택된 고객 생일이 음력인지 (MEMO/등록 정보).</summary>
    private bool _currentCustomerBirthIsLunar;
    /// <summary>현재 고객 윤달 여부 (미저장 시 false).</summary>
    private bool _currentCustomerLeapMonth;
    /// <summary>미저장 측정 ADATA (Balance A~E 차트용).</summary>
    private byte[]? _pendingADataForCharts;
    /// <summary>\uace0\uac1d \ub4f1\ub85d \ud6c4 \ub0b4\ubc84\ud2b8\uc5d0 \uc774\ub984 \ud45c\uc2dc\uc6a9 (\uace0\uac1d\uc815\ubcf4\uc740 \uba54\ubaa8\ub9ac, \ub0b4\ubc84\ud2b8\ub294 DB \uc77d\uae30 \ub418\ub294 \ud2b9\uc131 \ub300\ucf1c).</summary>
    private readonly Dictionary<int, string> _customerDisplayNameCache = new();
    /// <summary>센서 통신 COM 포트.</summary>
    private string _portName = "COM1";
    /// <summary>Self 측정 타이머(초). 기본 5.</summary>
    private int _selfTimerSeconds = 5;
    /// <summary>??? ??? ??? ???????? (?????.</summary>
    private SerialPort? _serialPort;
    /// <summary>??? ??? ?? ??? ????? ??? ?? (??????????.</summary>
    private string? _currentAuraImagePath;
    /// <summary>신규→측정 후 아직 저장하지 않은 센서 결과 (오라컴과 동일 흐름).</summary>
    private AuraComSensorProtocol.MeasureResult? _pendingMeasure;
    /// <summary>오라컴과 동일: VfW 캡처 프레임 (뱅크 렌더 아님).</summary>
    private Bitmap? _pendingCaptureBitmap;
    /// <summary>인증모드: 얼굴·오라 분리 보관 (관상 등 추후용).</summary>
    private Bitmap? _pendingFaceBitmap;
    private Bitmap? _pendingAuraOnlyBitmap;
    /// <summary>다음/현재 측정의 일반·인증 구분. 기본=일반.</summary>
    private AuraComMeasureKind _activeMeasureKind = AuraComMeasureKind.Normal;
    private AuraComMeasureKind _pendingMeasureKind = AuraComMeasureKind.Normal;
    /// <summary>스펙트럼기록 필터 캐시.</summary>
    private Dictionary<string, AuraComMeasureKind>? _measureKindCache;
    /// <summary>인증모드: 실루엣 맞춤 후 미리 촬영한 얼굴.</summary>
    private Bitmap? _certifiedPreFace;
    /// <summary>스펙트럼 비교 선택 (최대 3건, 기록분석용).</summary>
    private readonly List<string> _spectrumCompareSelection = new();
    private const int SpectrumCompareMax = 3;
    private const int TabIndexHolistic = 0;
    private const int TabIndexSpectrum = 1;
    private const int TabIndexRecordAnalysis = 2;
    private const int TabIndexSimpleAnalysis = 3;
    private bool _suppressSpectrumRefresh;
    /// <summary>미저장 측정 미리보기 이미지 경로 (임시).</summary>
    private string? _pendingMeasureImagePath;
    private DateTime? _pendingMeasureAt;
    /// <summary>
    /// 현재 세션에 고객이 묶여 있으면(등록·저장 완료 또는 내비에서 선택)
    /// 측정 후 3선택 없이 동일 고객으로 자동 저장.
    /// [신규] 시 해제.
    /// </summary>
    private string? _boundCustomerPrefix;
    /// <summary>네비게이터 고객 폴더 펼침 상태 (접기/펼치기 유지).</summary>
    private readonly HashSet<string> _navigatorExpandedKeys = new(StringComparer.OrdinalIgnoreCase);
    private bool _navigatorExpandStateReady;
    /// <summary>DB STATE='Delete' 고객 — 네비게이터에서 숨김 (되살리기로 복구).</summary>
    private HashSet<int>? _softDeletedCustomerIds;

    /// <summary>
    /// 네비에서 고객이 묶였는지. prefix(J000106 등)만 있어도 측정모드 자동 저장 대상.
    /// </summary>
    private bool IsBoundCustomerSession() =>
        !string.IsNullOrWhiteSpace(_boundCustomerPrefix) ||
        (_currentCustomerNu.HasValue && !string.IsNullOrWhiteSpace(_customerNameText.Text));

    /// <summary>
    /// Deprecated: exact times come from SessionDisplay.txt / corrected file timestamps.
    /// </summary>
    private const int AuraComFileTimeOffsetSeconds = 0;

    /// <summary>????? ????????????? ?? ?????? 1.0 = ??? ????? ????????????? ????????D1????????? ????0.72 ??? (docs ?9, AuraCom_??????_??).</summary>
    private const double AuraDisplaySaturation = 0.72;
    /// <summary>??? ???????????true. ??? ????? ?????? ???????????????????.</summary>
    private bool _startupDone;

    public MainForm()
    {
        InitializeComponent();

        // Wire events first — keep constructor light so the window appears immediately
        _sessionList.SelectedIndexChanged += SessionListOnSelectedIndexChanged;
        _navigatorTree.AfterSelect += NavigatorTreeOnAfterSelect;
        _navigatorTree.NodeMouseClick += NavigatorTreeOnNodeMouseClick;
        _navigatorTree.MouseDown += NavigatorTreeOnMouseDown;
        _navigatorTree.AfterExpand += NavigatorTreeOnAfterExpand;
        _navigatorTree.AfterCollapse += NavigatorTreeOnAfterCollapse;
        _navigatorTree.BeforeCollapse += NavigatorTreeOnBeforeCollapse;
        InitNavigatorContextMenu();
        _recentSpectrumList.DoubleClick += RecentSpectrumListOnDoubleClick;
        _recentSpectrumList.SelectedIndexChanged += RecentSpectrumListOnSelectedIndexChanged;
        _recentSpectrumList.DrawMode = DrawMode.OwnerDrawFixed;
        _recentSpectrumList.ItemHeight = 20;
        _recentSpectrumList.DrawItem += RecentSpectrumListDrawItem;
        _mainTabs.SelectedIndexChanged += MainTabsOnSelectedIndexChanged;
        void RefreshSpectrumUi()
        {
            if (_suppressSpectrumRefresh) return;
            if (_mainTabs.SelectedIndex == 1)
                RefreshHistoryThumbnails();
        }
        _spectrumFilterCombo.SelectedIndexChanged += (_, _) => RefreshSpectrumUi();
        _spectrumMonthCombo.SelectedIndexChanged += (_, _) => RefreshSpectrumUi();
        _spectrumDateFrom.ValueChanged += (_, _) => { if (_spectrumDateFrom.Checked) RefreshSpectrumUi(); };
        _spectrumDateTo.ValueChanged += (_, _) => { if (_spectrumDateTo.Checked) RefreshSpectrumUi(); };
        _spectrumDateFrom.MouseUp += (_, _) => RefreshSpectrumUi();
        _spectrumDateTo.MouseUp += (_, _) => RefreshSpectrumUi();
        _spectrumCalendarBtn.Click += SpectrumCalendarBtnOnClick;
        _spectrumResetFilterBtn.Click += (_, _) => ResetSpectrumFilters();
        _spectrumCompareClearBtn.Click += (_, _) =>
        {
            _spectrumCompareSelection.Clear();
            UpdateSpectrumCompareBar();
            RefreshHistoryThumbnails();
        };
        _spectrumCompareBtn.Click += SpectrumCompareBtnOnClick;
        _btnCustomerRegister.Click += BtnCustomerRegisterOnClick;
        _btnSearchCustomer.Click += BtnSearchCustomerOnClick;
        _customerNameText.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BtnSearchCustomerOnClick(s, e); } };
        _btnNew.Click += BtnNewOnClick;
        _btnFind.Click += BtnFindOnClick;
        _btnSetup.Click += BtnSetupOnClick;
        _btnPrint.Click += BtnPrintOnClick;
        _btnAura.Click += BtnAuraOnClick;
        _btnSelf.Click += BtnSelfOnClick;
        _btnSave.Click += BtnSaveOnClick;
        _btnExit.Click += BtnExitOnClick;

        try { ShowFirstScreen(); } catch { }

        Shown += MainFormOnShown;
    }

    private void MainFormOnShown(object? sender, EventArgs e)
    {
        Shown -= MainFormOnShown;
        EnsureMainWindowOnScreen();
        // Paint empty UI first, then load data without blocking the message pump longer than needed
        BeginInvoke(new Action(StartupLoadUi));
    }

    /// <summary>
    /// 다중 모니터 해제 등으로 창이 화면 밖·최소화되면 "실행 안 됨"처럼 보이므로 복구.
    /// </summary>
    private void EnsureMainWindowOnScreen()
    {
        try
        {
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;

            var wa = Screen.FromControl(this).WorkingArea;
            if (wa.Width <= 0 || wa.Height <= 0)
                wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);

            int w = Math.Min(Math.Max(Width, MinimumSize.Width), wa.Width);
            int h = Math.Min(Math.Max(Height, MinimumSize.Height), wa.Height);
            int x = Left;
            int y = Top;

            // 창의 상단 일부가 작업 영역에 안 보이면 중앙으로
            bool offScreen =
                Right < wa.Left + 80 ||
                Bottom < wa.Top + 80 ||
                Left > wa.Right - 80 ||
                Top > wa.Bottom - 80 ||
                Left < wa.Left - 200 ||
                Top < wa.Top - 200;

            if (offScreen)
            {
                x = wa.Left + Math.Max(0, (wa.Width - w) / 2);
                y = wa.Top + Math.Max(0, (wa.Height - h) / 2);
            }
            else
            {
                x = Math.Min(Math.Max(x, wa.Left), wa.Right - w);
                y = Math.Min(Math.Max(y, wa.Top), wa.Bottom - h);
            }

            Bounds = new Rectangle(x, y, w, h);
            Activate();
        }
        catch
        {
            // ignore — startup must not fail here
        }
    }

    private void StartupLoadUi()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            try { InitDatabasePath(); } catch (Exception ex) { LogStartupError("InitDatabasePath", ex); }
            try { LoadLogo(); } catch (Exception ex) { LogStartupError("LoadLogo", ex); }
            try { LoadFirstScreenImage(); } catch (Exception ex) { LogStartupError("LoadFirstScreenImage", ex); }
            try { LoadSessionList(); } catch (Exception ex) { LogStartupError("LoadSessionList", ex); }
            try { InitNavigatorImageList(); } catch (Exception ex) { LogStartupError("InitNavigatorImageList", ex); }
            try { LoadNavigatorTree(); } catch (Exception ex) { LogStartupError("LoadNavigatorTree", ex); }
            try { LoadRecentSpectrum(); } catch (Exception ex) { LogStartupError("LoadRecentSpectrum", ex); }
            try { ApplyCurrentTheme(); } catch (Exception ex) { LogStartupError("ApplyCurrentTheme", ex); }
            try
            {
                var serial = SerialSettings.Load();
                _portName = serial.PortName;
                _selfTimerSeconds = serial.TimerSeconds;
            }
            catch (Exception ex) { LogStartupError("LoadSerialSettings", ex); }
            try { ShowFirstScreen(); } catch { }
        }
        finally
        {
            _startupDone = true;
            LogStartupError("StartupLoadUi ms=" + sw.ElapsedMilliseconds, new Exception("timing"));
            try { Task.Run(BuildSessionPathIndex); } catch { }
            // Fill navigator session dots without waiting for click
            try { StartBackgroundColorPrecompute(); } catch { }
        }
    }

    private static void LogStartupError(string step, Exception ex)
    {
        try
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AuraComNext_error.log");
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {step}: {ex.Message}\r\n{ex.StackTrace}\r\n\r\n";
            File.AppendAllText(path, line);
        }
        catch { /* ignore */ }
    }

    /// <summary>?????? ???????????????. ??? ????? ??? ??????? ??? ???????</summary>
    public void RefreshTheme()
    {
        ApplyCurrentTheme();
        RefreshBrandFooter();
    }

    /// <summary>하단 브랜드/저작권 문구 갱신.</summary>
    public void RefreshBrandFooter()
    {
        if (_hintLabel == null) return;
        _hintLabel.Text = BrandConfig.GetFooterText();
    }

    private void ApplyCurrentTheme()
    {
        var theme = ThemeConfig.GetCurrentTheme();
        var c = ThemeConfig.GetColors(theme);
        var holistic = ThemeConfig.UsesHolisticCharts(theme);

        _sidebar.BackColor = c.SidebarBackColor;
        _content.BackColor = c.ContentBackColor;
        _header.BackColor = c.HeaderBackColor;
        _titleLabel.ForeColor = c.AccentColor;
        _sidebarTitle.ForeColor = c.SidebarTitleForeColor;
        _analysisPanel.BackColor = c.AnalysisPanelBackColor;
        _sessionList.BackColor = c.ListBackColor;
        _sessionList.ForeColor = c.ListForeColor;
        _recentSpectrumList.BackColor = c.ListBackColor;
        _recentSpectrumList.ForeColor = c.ListForeColor;
        _recentSpectrumGroup.ForeColor = c.GroupBoxForeColor;
        _navigatorGroup.ForeColor = c.GroupBoxForeColor;
        _navigatorTree.BackColor = c.ListBackColor;
        _navigatorTree.ForeColor = c.ListForeColor;
        _customerGroup.ForeColor = c.GroupBoxForeColor;
        _tabMeasure.BackColor = c.ContentBackColor;
        _tabHistory.BackColor = c.ContentBackColor;
        _tabRecordAnalysis.BackColor = c.ContentBackColor;
        _tabAnalysis.BackColor = c.ContentBackColor;
        _tabAiAnalysis.BackColor = c.ContentBackColor;
        _tabIntelligentAnalysis.BackColor = c.ContentBackColor;
        _measureWelcomePanel.BackColor = c.WelcomePanelBackColor;
        _analysisTitle.ForeColor = c.SidebarTitleForeColor;
        _colorSummaryLabel.ForeColor = c.LabelForeColor;
        _energyLabel.ForeColor = c.LabelForeColor;
        _interpretationLabel.ForeColor = c.LabelForeColor;
        _historyLabel.ForeColor = c.LabelForeColor;
        if (_historyCards != null)
            _historyCards.BackColor = c.ChartBackColor;
        _hintLabel.ForeColor = c.HintForeColor;
        foreach (var b in new[] { _btnNew, _btnFind, _btnSetup, _btnPrint, _btnAura, _btnSelf, _btnSave, _btnExit })
        {
            b.BackColor = c.ButtonMenuBackColor;
            b.ForeColor = c.ButtonMenuForeColor;
        }
        _historyThumbnails.BackColor = c.WelcomePanelBackColor;

        ApplyHolisticChartLayout(holistic, c.ChartBackColor);
        ApplyHolisticDashboardLayout(ThemeConfig.UsesHolisticDashboard(theme));

        foreach (Control control in _analysisPanel.Controls)
        {
            if (control is Label lbl && control != _analysisTitle && control != _colorSummaryLabel && control != _energyLabel && control != _interpretationLabel && control != _historyLabel)
                lbl.ForeColor = c.LabelForeColor;
        }

        RefreshBrandFooter();
    }

    /// <summary>홀리스틱뷰 대시보드(샘플 4열) ↔ 기존 분석 그리드 전환.</summary>
    private void ApplyHolisticDashboardLayout(bool useDashboard)
    {
        if (_classicMeasureGrid != null)
            _classicMeasureGrid.Visible = !useDashboard;
        if (_holisticDashboardHost != null)
        {
            _holisticDashboardHost.Visible = useDashboard;
            if (useDashboard)
            {
                _holisticDashboardHost.BringToFront();
                try { _holisticDashboardHost.SyncAuraFrom(_imageView); } catch { }
                try { RefreshHolisticDashboardFromCurrentSession(); } catch { }
            }
        }
        if (_sessionHeaderLabel != null)
            _sessionHeaderLabel.Visible = !useDashboard; // 대시보드는 자체 헤더 사용
        if (useDashboard && _hintLabel != null)
            RefreshBrandFooter(); // 하단: 브랜드 저작권 문구
    }

    /// <summary>현재 세션 수치를 대시보드 스켈레톤에 바인딩 (2단계에서 확장).</summary>
    private void RefreshHolisticDashboardFromCurrentSession()
    {
        if (_holisticDashboardHost == null || !_holisticDashboardHost.Visible) return;
        var fileName = Path.GetFileName(_currentAuraImagePath ?? "");
        var balance = TryGetBalanceAtoE(fileName);
        int energy = 63;
        if (!string.IsNullOrEmpty(fileName) && _energyBySession.TryGetValue(fileName, out var e))
            energy = e;
        else if (_energyLevelBar != null)
            energy = _energyLevelBar.Value;

        var snap = new HolisticDashboard.HolisticDashboardModels.DashboardSnapshot
        {
            EnergyLevel = energy,
            CognitiveStability = Math.Clamp(energy + 17, 0, 100),
            EmotionalStability = Math.Clamp(energy + 12, 0, 100),
            Sympathetic = Math.Clamp(55 + (100 - energy) / 4, 0, 100),
            Parasympathetic = Math.Clamp(energy - 1, 0, 100),
            Dopamine = 40,
            Serotonin = 30,
            Gaba = 10,
            Cytokines = 20,
            SessionStateText = "Session State: (Homeost Zone)",
            Biomarkers = HolisticDashboard.Components.BiomarkerCardListPanel.DefaultItems()
        };
        if (balance is { Length: >= 5 })
        {
            snap.Balance.A = balance[0];
            snap.Balance.B = balance[1];
            snap.Balance.C = balance[2];
            snap.Balance.D = balance[3];
            snap.Balance.E = balance[4];
            var aData = TryLoadSessionADataBytes(fileName);
            if (aData != null)
                snap.Balance.Ave = AuraComBalanceFromAData.EnergyAva(aData);
        }
        else
        {
            // 샘플 기본값 (ANN 13:37:23 계열)
            snap.Balance.A = 76; snap.Balance.B = 83; snap.Balance.C = 64;
            snap.Balance.D = 64; snap.Balance.E = 65; snap.Balance.Ave = 80;
        }
        _holisticDashboardHost.SyncAuraFrom(_imageView);
        try
        {
            var header = !string.IsNullOrEmpty(fileName)
                ? GetSessionHeaderText(fileName)
                : (_sessionHeaderLabel?.Text ?? "");
            if (!string.IsNullOrWhiteSpace(header))
                _holisticDashboardHost.SetSessionHeader(header);
        }
        catch { }
        _holisticDashboardHost.BindSnapshot(snap);
    }

    /// <summary>홀리스틱뷰 테마 ↔ 평면 테마에 따라 차트/카드/도넛 전환.</summary>
    private void ApplyHolisticChartLayout(bool holistic, Color chartBack)
    {
        if (_historyCards != null)
            _historyCards.Visible = holistic;
        if (_historyLabel != null)
            _historyLabel.Visible = !holistic;

        if (_warmCoolDonut != null)
            _warmCoolDonut.Visible = holistic;

        void Walk(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is MeasureChartPanel chart)
                {
                    chart.UseHolisticStyle = holistic;
                    chart.BackColor = chartBack;
                    chart.Invalidate();
                }
                if (child.HasChildren)
                    Walk(child);
            }
        }

        if (_analysisPanel != null)
            Walk(_analysisPanel);

        try { UpdateHistoryLabel(); } catch { }
    }

    private bool EnsureSerialConfigured()
    {
        if (string.IsNullOrWhiteSpace(_portName))
        {
            MessageBox.Show(this, AuraComUiMessages.SetupPortAgain, AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        return true;
    }

    /// <summary>????? ????? ??? ????????????? ?????? ??? ??? ???????????.</summary>
    public void ReleaseFirstScreenImage()
    {
        try
        {
            var oldImage = _measureWelcomeImage.Image;
            _measureWelcomeImage.Image = null;
            _measureWelcomeImage.ImageLocation = null;
            oldImage?.Dispose();
        }
        catch { }
    }

    /// <summary>
    /// SETUP ??Screen??? ?????????? ?????(Picture1~4) ??? ?? initial.jpg?????????
    /// </summary>
    private void LoadFirstScreenImage()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var defaultPath = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Image", "initial.jpg"));
            var path = FirstScreenImageConfig.GetPath();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                var slot = FirstScreenImageConfig.GetCurrentSlot();
                var slotPath = FirstScreenImageConfig.GetSlotPath(slot);
                if (File.Exists(slotPath))
                    path = slotPath;
            }
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                path = File.Exists(defaultPath) ? defaultPath : "";

            var oldImage = _measureWelcomeImage.Image;
            _measureWelcomeImage.Image = null;
            _measureWelcomeImage.ImageLocation = null;
            oldImage?.Dispose();

            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                // Never Clone full JPEG on UI thread — causes "Not Responding"
                _measureWelcomeImage.ImageLocation = path;
            }
        }
        catch { }
    }

    /// <summary>
    /// ?????(???????????? NEW ??? ??????? ?????.
    /// </summary>
    private void ShowFirstScreen()
    {
        _measureWelcomePanel.Visible = true;
        _measureWelcomePanel.BringToFront();
        _measureWelcomePanel.Refresh();
        _analysisPanel.Visible = false;
        _mainTabs.SelectedIndex = 0;
    }

    /// <summary>
    /// ?? ???(??? ????? + ??)?????????? ????????????? ???, ???/???? ?? ?????.
    /// </summary>
    private void ShowMeasureContent()
    {
        _measureWelcomePanel.Visible = false;
        _analysisPanel.Visible = true;
    }

    /// <summary>??? AuraCom ?? ??. DB?Data ???????????????????????</summary>
    private static readonly string AuraComBasePath = @"D:\Delopment\AuraCom 4.0 (1)";

    private static string GetDbPathConfigPath()
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AuraComNext_dbpath.txt");
    }

    private static void SaveDbPathToConfig(string? dbPath)
    {
        try
        {
            var path = GetDbPathConfigPath();
            if (string.IsNullOrWhiteSpace(dbPath))
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            var dir = Path.GetDirectoryName(dbPath);
            var fullPath = Path.GetFullPath(dbPath);
            if (File.Exists(fullPath))
                File.WriteAllText(path, fullPath);
        }
        catch { /* ignore */ }
    }

    private static string? LoadDbPathFromConfig()
    {
        try
        {
            var path = GetDbPathConfigPath();
            if (!File.Exists(path)) return null;
            var s = File.ReadAllText(path).Trim();
            if (string.IsNullOrEmpty(s)) return null;
            var fullPath = Path.GetFullPath(s);
            return File.Exists(fullPath) ? fullPath : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// AuraComDB.mdb ??? ?????????.
    /// ??? ??(AuraComBasePath)????? ???? ?? AuraCom, AuraComInstalled, ??? ??? ????????????.
    /// ???????? ??? ??? AuraCom\AuraComDB.mdb ????? ????????
    /// </summary>
    private void InitDatabasePath()
    {
        try
        {
            // 오라컴 실행 시 실제 기록이 쌓이는 VirtualStore DB를 최우선
            var virtualStoreDb = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VirtualStore", "Program Files (x86)", "BR System", "AuraCom 4.0", "AuraComDB.mdb");
            if (File.Exists(virtualStoreDb))
            {
                _dbPath = virtualStoreDb;
                SaveDbPathToConfig(_dbPath);
                return;
            }

            var saved = LoadDbPathFromConfig();
            if (!string.IsNullOrEmpty(saved) && File.Exists(saved))
            {
                // 오래된 C:\AuraCom\AuraComDB.mdb(거의 비어 있음)는 VirtualStore보다 후순위
                var isStaleInstallCopy = saved.Equals(@"C:\AuraCom\AuraComDB.mdb", StringComparison.OrdinalIgnoreCase);
                if (!isStaleInstallCopy)
                {
                    _dbPath = saved;
                    return;
                }
            }

            var baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var candidates = new List<string>();

            if (File.Exists(@"C:\AuraCom\AuraComDB.mdb"))
                candidates.Add(@"C:\AuraCom\AuraComDB.mdb");

            if (!string.IsNullOrEmpty(AuraComBasePath) && Directory.Exists(AuraComBasePath))
            {
                var root = AuraComBasePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var auraComNextKr = Path.Combine(root, "AuraComNext", "AuraCom_kr", "AuraComDB.mdb");
                if (File.Exists(auraComNextKr))
                    candidates.Insert(0, Path.GetFullPath(auraComNextKr));
                var auraComKr = Path.Combine(root, "AuraCom_kr", "AuraComDB.mdb");
                if (File.Exists(auraComKr))
                    candidates.Insert(0, Path.GetFullPath(auraComKr));
                foreach (var folderName in new[] { "AuraCom", "AuraComInstalled", "AuraCom_eng" })
                {
                    var dir = Path.Combine(root, folderName);
                    var dbInDir = Path.Combine(dir, "AuraComDB.mdb");
                    if (File.Exists(dbInDir))
                        candidates.Add(Path.GetFullPath(dbInDir));
                    var auraComSub = Path.Combine(dir, "AuraCom");
                    var dbInSub = Path.Combine(auraComSub, "AuraComDB.mdb");
                    if (File.Exists(dbInSub))
                        candidates.Add(Path.GetFullPath(dbInSub));
                }
                var dbInRoot = Path.Combine(root, "AuraComDB.mdb");
                if (File.Exists(dbInRoot))
                    candidates.Add(Path.GetFullPath(dbInRoot));
            }

            for (int up = 0; up <= 5; up++)
            {
                var root = baseDir;
                for (int i = 0; i < up; i++)
                    root = Path.GetDirectoryName(root) ?? root;
                if (string.IsNullOrEmpty(root)) continue;

                var auraComKrDir = Path.Combine(root, "AuraCom_kr", "AuraComDB.mdb");
                if (File.Exists(auraComKrDir))
                    candidates.Add(Path.GetFullPath(auraComKrDir));
                foreach (var folderName in new[] { "AuraCom", "AuraComInstalled", "AuraCom_eng" })
                {
                    var dir = Path.Combine(root, folderName);
                    var dbInDir = Path.Combine(dir, "AuraComDB.mdb");
                    if (File.Exists(dbInDir))
                        candidates.Add(Path.GetFullPath(dbInDir));
                    var auraComSub = Path.Combine(dir, "AuraCom");
                    var dbInSub = Path.Combine(auraComSub, "AuraComDB.mdb");
                    if (File.Exists(dbInSub))
                        candidates.Add(Path.GetFullPath(dbInSub));
                }
                var dbInRoot = Path.Combine(root, "AuraComDB.mdb");
                if (File.Exists(dbInRoot))
                    candidates.Add(Path.GetFullPath(dbInRoot));
            }

            if (candidates.Count > 0)
            {
                var preferred = candidates.FirstOrDefault(c => Directory.Exists(Path.Combine(Path.GetDirectoryName(c) ?? "", "Data")));
                _dbPath = preferred ?? candidates[0];
                SaveDbPathToConfig(_dbPath);
                return;
            }

            var createRoot = (!string.IsNullOrEmpty(AuraComBasePath) && Directory.Exists(AuraComBasePath))
                ? AuraComBasePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                : baseDir;
            _dbPath = TryCreateDefaultDatabase(createRoot);
            if (!string.IsNullOrEmpty(_dbPath))
                SaveDbPathToConfig(_dbPath);
        }
        catch
        {
            _dbPath = null;
        }
    }

    /// <summary>??? ??? ??? AuraCom\AuraComDB.mdb ?? CUSTOMERS ????? ???????? Jet/ADOX ???.</summary>
    private static string? TryCreateDefaultDatabase(string baseDir)
    {
        try
        {
            var auraComDir = Path.Combine(baseDir, "AuraCom");
            var dbPath = Path.Combine(auraComDir, "AuraComDB.mdb");
            if (File.Exists(dbPath))
                return Path.GetFullPath(dbPath);

            Directory.CreateDirectory(auraComDir);
            Directory.CreateDirectory(Path.Combine(auraComDir, "Data"));
            var jetConnStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={dbPath};";
            try
            {
                CreateJetDatabase(dbPath);
            }
            catch
            {
                try
                {
                    CreateJetDatabaseWithDao(dbPath);
                }
                catch
                {
                    return null;
                }
            }

            // ??? DB ?? ??? ??. ??? ??/ALTER ?? ??.
            return Path.GetFullPath(dbPath);
        }
        catch
        {
            return null;
        }
    }

    private static void CreateJetDatabase(string fullPath)
    {
        var connStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={fullPath};";
        var catType = Type.GetTypeFromProgID("ADOX.Catalog");
        if (catType == null) throw new InvalidOperationException("ADOX.Catalog\uB97C \uC0AC\uC6A9\uD560 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.");
        var cat = Activator.CreateInstance(catType);
        try
        {
            catType.InvokeMember("Create", System.Reflection.BindingFlags.InvokeMethod, null, cat!, new object[] { connStr });
        }
        finally
        {
            if (cat is IDisposable d) d.Dispose();
        }
    }

    /// <summary>ADOX ??? ??DAO????MDB ??? (Office ??? Jet????? ??.</summary>
    private static void CreateJetDatabaseWithDao(string fullPath)
    {
        var locale = ";LANGID=0x0409;CP=1252;COUNTRY=0";
        foreach (var progId in new[] { "DAO.DBEngine.120", "DAO.DBEngine.36" })
        {
            var engineType = Type.GetTypeFromProgID(progId);
            if (engineType == null) continue;
            try
            {
                var engine = Activator.CreateInstance(engineType);
                try
                {
                    engineType.InvokeMember("CreateDatabase", System.Reflection.BindingFlags.InvokeMethod, null, engine!, new object[] { fullPath, locale });
                    return;
                }
                finally
                {
                    if (engine is IDisposable d) d.Dispose();
                }
            }
            catch { }
        }
        throw new InvalidOperationException("DAO.DBEngine\uC744 \uC0AC\uC6A9\uD560 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.");
    }

    /// <summary>
    /// DB ????? 20260215 ??? DateTime)????? ????? ???????.
    /// </summary>
    private static string FormatDateFromDb(object? val)
    {
        if (val == null || val is DBNull) return "";
        if (val is DateTime dt) return dt.ToString("yyyy-MM-dd");
        var s = Convert.ToString(val)?.Trim() ?? "";
        if (s.Length == 8 && long.TryParse(s, out _))
            return $"{s.Substring(0, 4)}-{s.Substring(4, 2)}-{s.Substring(6, 2)}";
        return s;
    }

    /// <summary>
    /// DB ????? 143052 ??? DateTime)????? ????? ???????.
    /// </summary>
    private static string FormatTimeFromDb(object? val)
    {
        if (val == null || val is DBNull) return "";
        if (val is DateTime dt) return dt.ToString("HH:mm:ss");
        var s = Convert.ToString(val)?.Trim() ?? "";
        if (string.IsNullOrEmpty(s)) return "";
        if (long.TryParse(s, out var n))
        {
            if (n >= 100000) return $"{n / 10000:D2}:{(n / 100) % 100:D2}:{n % 100:D2}";
            if (n >= 10000) return $"{n / 10000:D2}:{(n / 100) % 100:D2}";
            if (n >= 100) return $"{n / 100:D2}:{n % 100:D2}";
            return $"{n:D2}:00";
        }
        return s;
    }

    // AURADATA DB ?? ???(????????: ??????????????
    // - FILENAME: ?? ??? ???????    // - CUSTNU: ???????) ?? ??CUSTOMERS.NAME??? ???/????
    // - INDATE: ??? (??? 20260215 ??? DateTime) ????????    // - INTIME: ??? (??? 143052 ??? DateTime) ????????    // - INCOLOR: ????? (?????"Blue" ??????? ???? ???????? ????? ??)
    // - STATE, INDF: ???/?????
    //
    // ?????????? ?? (?? ??):
    // - ??? ???: "2025/03/03 18:42:37 Blue" ?????/???/??    // - ???(0~100)????????(0%)~??????(100%)??? ??. ?? 52 ??Green/Blue ??.
    // - ??????? 5???????= ?? ??? ????(????? ??100). ?????????? ???
    // - ????? ??: AuraComColorMapping.ValueToColorName(value). ????AuraComColorMapping.Boundaries ??.
    // - DB??INCOLOR? ?????????????, ?????warm/green/blue ????0~100 ?? ????.

    /// <summary>테이블 연동 없음: 세션은 Data 폴더 파일 스캔으로만 로드.</summary>
    private bool TryLoadSessionsFromDatabase()
    {
        return false;
    }

    private void LoadLogo()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var logoPath = Path.Combine(
                baseDir,
                "..",
                "..",
                "..",
                "..",
                "Image",
                "auric_logo.png");

            logoPath = Path.GetFullPath(logoPath);

            if (File.Exists(logoPath))
                _logoBox.ImageLocation = logoPath;
        }
        catch
        {
            // ??????? ????????????????
        }
    }

    /// <summary>
    /// AuraComDB.mdb ??? Data ?????? ??? ??????? ????? ?????.
    /// </summary>
    private void LoadSessionList()
    {
        _sessionList.Items.Clear();
        _sessionListOrder.Clear();
        _sessionToCustomerIndex.Clear();
        _customerToSessions.Clear();
        _sessionDisplayMap.Clear();
        _sessionColorValue.Clear();
        _sessionToIndf.Clear();
        _sessionPathCache.Clear();

        if (TryLoadSessionsFromDatabase())
        {
            ApplySessionListOrder();
            LoadColorOverrides();
            return;
        }

        try
        {
            if (string.IsNullOrEmpty(_dataDirectory))
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", ".."));
                // Prefer live AuraCom install Data (same files the English app uses)
                var candidates = new[]
                {
                    @"C:\AuraCom\Data",
                    Path.Combine(projectRoot, "Data"),
                    Path.Combine(projectRoot, "AuraCom", "Data")
                };
                _dataDirectory = candidates.FirstOrDefault(Directory.Exists)
                    ?? Path.GetFullPath(Path.Combine(projectRoot, "Data"));
            }

            if (!Directory.Exists(_dataDirectory))
            {
                _sessionList.Items.Add("\uB370\uC774\uD130(Data) \uD3F4\uB354\uAC00 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return;
            }

            var deleted = LoadDeletedSessionNames();
            var files = Directory.GetFiles(_dataDirectory, "*", SearchOption.AllDirectories);
            Array.Sort(files, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));

            if (files.Length == 0)
            {
                _sessionList.Items.Add("\uC138\uC158 \uD30C\uC77C\uC774 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return;
            }

            foreach (var file in files)
            {
                var name = file.Length > _dataDirectory!.Length
                    ? file.Substring(_dataDirectory.Length).TrimStart(Path.DirectorySeparatorChar)
                    : Path.GetFileName(file);
                if (string.IsNullOrEmpty(name)) continue;
                if (!IsSessionFileName(name)) continue;
                var shortName = Path.GetFileName(name) ?? name;
                // 삭제 목록에 있어도 Data에 파일이 있으면 복구(재측정 저장이 삭제 번호로 가려지던 버그)
                if (deleted.Contains(shortName))
                {
                    ForgetDeletedSession(shortName);
                    deleted.Remove(shortName);
                }
                if (name.EndsWith(".adata", StringComparison.OrdinalIgnoreCase)) continue;

                _sessionList.Items.Add(name);
                // Match AuraCom navigator time (measure time), not file-save time
                var displayTime = File.GetLastWriteTime(file).AddSeconds(AuraComFileTimeOffsetSeconds);
                _sessionDisplayMap[name] = (displayTime.ToString("yyyy-MM-dd"), displayTime.ToString("HH:mm:ss"), null, "");
                _sessionPathCache[name] = file;
                _sessionPathCache[Path.GetFileName(name)] = file;
            }

            ApplySessionDisplayOverrides();
            TryEnrichSessionMappingFromDatabase();
            ApplySessionListOrder();
            LoadColorOverrides();
            ApplySessionDisplayOverrides(); // SessionDisplay.txt wins over ColorOverride for AuraCom match
            LoadCustomerPrefixMap();
            LoadCustomerGenderMap();
            RebuildCustomerSessionsFromPrefixes();
        }
        catch (Exception ex)
        {
            _sessionList.Items.Add($"\uC138\uC158 \uB85C\uB4DC \uC911 \uC624\uB958: {ex.Message}");
        }
    }

    /// <summary>
    /// 파일 prefix(J000106 등) → 고객 번호 맵. DB enrichment가 없어도 네비·저장이 같은 ID를 쓰게 함.
    /// </summary>
    private void RebuildCustomerSessionsFromPrefixes()
    {
        foreach (var item in _sessionList.Items)
        {
            if (item is not string fn || !IsSessionFileName(fn)) continue;
            var shortName = Path.GetFileName(fn) ?? fn;
            var prefix = GetFilePrefix(shortName);
            var custNu = TryGetCustNuForFileName(shortName) ?? TryParsePrefixCustNu(prefix);
            if (!custNu.HasValue) continue;

            _sessionToCustomerIndex[shortName] = custNu.Value;
            if (!_sessionToCustomerIndex.ContainsKey(fn))
                _sessionToCustomerIndex[fn] = custNu.Value;

            if (!_customerToSessions.TryGetValue(custNu.Value, out var list) || list == null)
            {
                list = new List<string>();
                _customerToSessions[custNu.Value] = list;
            }
            if (!list.Contains(shortName, StringComparer.OrdinalIgnoreCase))
                list.Add(shortName);

            if (_customerPrefixMap.TryGetValue(prefix, out var display) &&
                !string.IsNullOrWhiteSpace(display) &&
                !_customerDisplayNameCache.ContainsKey(custNu.Value))
                _customerDisplayNameCache[custNu.Value] = display;
        }
    }

    /// <summary>J000106 → 106. 라이브러리/AURIC prefix에서 안정적인 CustNu.</summary>
    private static int? TryParsePrefixCustNu(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return null;
        var p = prefix.Trim();
        if (p.Length < 2 || (p[0] != 'J' && p[0] != 'j')) return null;
        if (int.TryParse(p.AsSpan(1), out var n) && n > 0) return n;
        return null;
    }

    /// <summary>
    /// Data/SessionDisplay.txt — AuraCom navigator ground truth.
    /// Format: filename=yyyy-MM-dd|HH:mm:ss|Color
    /// </summary>
    private void ApplySessionDisplayOverrides()
    {
        // C:\AuraCom\Data 정답을 최우선
        foreach (var dir in new[] { @"C:\AuraCom\Data", _dataDirectory })
        {
            if (string.IsNullOrEmpty(dir)) continue;
            var path = Path.Combine(dir, "SessionDisplay.txt");
            if (!File.Exists(path)) continue;
            try
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var fileName = line.Substring(0, eq).Trim();
                    var parts = line.Substring(eq + 1).Split('|');
                    if (parts.Length < 2) continue;
                    var date = parts[0].Trim();
                    var time = parts[1].Trim();
                    var color = parts.Length >= 3 ? parts[2].Trim() : "";
                    if (string.IsNullOrEmpty(fileName)) continue;

                    void Apply(string key)
                    {
                        if (_sessionDisplayMap.TryGetValue(key, out var existing))
                            _sessionDisplayMap[key] = (date, time, existing.CustNu, string.IsNullOrEmpty(color) ? existing.Color : color);
                        else
                            _sessionDisplayMap[key] = (date, time, null, color);
                    }

                    Apply(fileName);
                    var shortName = Path.GetFileName(fileName);
                    if (!string.IsNullOrEmpty(shortName) && !string.Equals(shortName, fileName, StringComparison.OrdinalIgnoreCase))
                        Apply(shortName);
                }
                return; // first found (AuraCom) wins
            }
            catch (Exception ex)
            {
                LogStartupError("ApplySessionDisplayOverrides", ex);
            }
        }
    }

    /// <summary>세션 파일명에서 고객 prefix (경로 무시). J000112_00000001 → J000112</summary>
    private static string GetFilePrefix(string fileName)
    {
        var baseName = Path.GetFileName(fileName ?? "") ?? "";
        if (string.IsNullOrEmpty(baseName)) return fileName ?? "";
        var idx = baseName.IndexOf('_');
        return idx > 0 ? baseName.Substring(0, idx) : baseName;
    }

    private void LoadCustomerPrefixMap()
    {
        _customerPrefixMap.Clear();
        // Built-in defaults (AuraCom customer names for current Data)
        _customerPrefixMap["J000108"] = "Test01";
        _customerPrefixMap["J000109"] = "Test02";
        _customerPrefixMap["J000110"] = "test03";
        _customerPrefixMap["J000111"] = "test04";
        _customerPrefixMap["J000112"] = "COM01";
        _customerPrefixMap["J000113"] = "COM02";
        _customerPrefixMap["J000114"] = "COM03";
        _customerPrefixMap["J000115"] = "COM04";
        _customerPrefixMap["J000116"] = "COM05";
        _customerPrefixMap["J000117"] = "COM06";
        _customerPrefixMap["J000118"] = "COM07";
        _customerPrefixMap["J000119"] = "COM08";
        _customerPrefixMap["J000106"] = "TESTCOM01";
        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data" })
        {
            if (string.IsNullOrEmpty(dir)) continue;
            var path = Path.Combine(dir, "CustomerPrefix.txt");
            if (!File.Exists(path)) continue;
            try
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var prefix = line.Substring(0, eq).Trim();
                    var name = line.Substring(eq + 1).Trim();
                    if (!string.IsNullOrEmpty(prefix) && !string.IsNullOrEmpty(name))
                        _customerPrefixMap[prefix] = name;
                }
                break;
            }
            catch (Exception ex)
            {
                LogStartupError("LoadCustomerPrefixMap", ex);
            }
        }
    }

    private string GetPrefixDisplayName(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return prefix ?? "";
        if (_customerPrefixMap.TryGetValue(prefix, out var name) && !string.IsNullOrWhiteSpace(name))
            return name;
        // Also try if caller passed a full filename
        var p = GetFilePrefix(prefix);
        if (_customerPrefixMap.TryGetValue(p, out name) && !string.IsNullOrWhiteSpace(name))
            return name;
        return prefix;
    }

    /// <summary>Data/CustomerGender.txt — J000111=M / test03=F (AuraCom 여·남 아이콘)</summary>
    private void LoadCustomerGenderMap()
    {
        _customerGenderMap.Clear();
        // Defaults from AuraCom navigator (screenshot + test set)
        _customerGenderMap["J000108"] = "F"; // Test01
        _customerGenderMap["J000109"] = "M"; // Test02
        _customerGenderMap["J000110"] = "F"; // test03
        _customerGenderMap["J000111"] = "M"; // test04
        _customerGenderMap["J000112"] = "F"; // COM01
        _customerGenderMap["J000113"] = "F"; // COM02
        _customerGenderMap["J000114"] = "M"; // COM03
        _customerGenderMap["J000115"] = "F"; // COM04
        _customerGenderMap["J000116"] = "M"; // COM05
        _customerGenderMap["Test01"] = "F";
        _customerGenderMap["Test02"] = "M";
        _customerGenderMap["test03"] = "F";
        _customerGenderMap["test04"] = "M";
        _customerGenderMap["COM01"] = "F";
        _customerGenderMap["COM02"] = "F";
        _customerGenderMap["COM03"] = "M";
        _customerGenderMap["COM04"] = "F";
        _customerGenderMap["COM05"] = "M";
        _customerGenderMap["SON"] = "M";
        _customerGenderMap["gil"] = "M";

        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data" })
        {
            if (string.IsNullOrEmpty(dir)) continue;
            var path = Path.Combine(dir, "CustomerGender.txt");
            if (!File.Exists(path)) continue;
            try
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var key = line.Substring(0, eq).Trim();
                    var gender = line.Substring(eq + 1).Trim();
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(gender))
                        _customerGenderMap[key] = gender;
                }
                break;
            }
            catch (Exception ex)
            {
                LogStartupError("LoadCustomerGenderMap", ex);
            }
        }
    }

    private static bool IsMaleGender(string? gender)
    {
        if (string.IsNullOrWhiteSpace(gender)) return false;
        var g = gender.Trim();
        if (g.Equals("M", StringComparison.OrdinalIgnoreCase) ||
            g.Equals("Male", StringComparison.OrdinalIgnoreCase) ||
            g.Equals("Man", StringComparison.OrdinalIgnoreCase) ||
            g.Equals("Boy", StringComparison.OrdinalIgnoreCase))
            return true;
        if (g.StartsWith("\uB0A8", StringComparison.Ordinal)) // 남…
            return true;
        return false;
    }

    /// <summary>1=여(빨강), 2=남(파랑). AuraCom 사람 실루엣 아이콘.</summary>
    private int GetCustomerGenderImageIndex(string? displayName, string? sampleFileName, int? custNu)
    {
        string? Resolve(string? key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            return _customerGenderMap.TryGetValue(key.Trim(), out var g) ? g : null;
        }

        var gender = Resolve(displayName);
        if (gender == null && !string.IsNullOrEmpty(sampleFileName))
            gender = Resolve(GetFilePrefix(sampleFileName));
        if (gender == null && custNu.HasValue)
            gender = Resolve("J" + custNu.Value.ToString("D6"));
        return IsMaleGender(gender) ? 2 : 1;
    }

    /// <summary>내비게이터 고객노드 표시명 — AuraCom과 동일하게 COM01/test03 (J000112 코드 대신).</summary>
    private string ResolveCustomerNodeName(string? sampleFileName, int? custNu)
    {
        // 1) 파일 prefix 매핑 (CustomerPrefix.txt / built-in)
        if (!string.IsNullOrEmpty(sampleFileName))
        {
            var prefix = GetFilePrefix(sampleFileName);
            var mapped = GetPrefixDisplayName(prefix);
            if (!string.IsNullOrEmpty(mapped) &&
                !string.Equals(mapped, prefix, StringComparison.OrdinalIgnoreCase))
                return mapped;
        }

        // 2) CustNu → J000xxx 형태 추정 후 매핑 (예: 112 → J000112 → COM01)
        if (custNu.HasValue)
        {
            var jPrefix = "J" + custNu.Value.ToString("D6");
            var mapped = GetPrefixDisplayName(jPrefix);
            if (!string.IsNullOrEmpty(mapped) &&
                !string.Equals(mapped, jPrefix, StringComparison.OrdinalIgnoreCase))
                return mapped;

            var dbName = GetCustomerDisplayName(custNu.Value);
            if (!string.IsNullOrWhiteSpace(dbName) &&
                !dbName.StartsWith("\uACE0\uAC1D ", StringComparison.Ordinal) &&
                !string.Equals(dbName.Trim(), "Noname", StringComparison.OrdinalIgnoreCase) &&
                !dbName.StartsWith("J000", StringComparison.OrdinalIgnoreCase))
                return dbName;
        }

        if (!string.IsNullOrEmpty(sampleFileName))
            return GetPrefixDisplayName(GetFilePrefix(sampleFileName));
        return custNu.HasValue ? GetCustomerDisplayName(custNu.Value) : "(unknown)";
    }

    /// <summary>DB 연결 문자열. 실패도 캐시해서 반복 Open hang 방지.</summary>
    private string? GetDbConnectionString()
    {
        if (string.IsNullOrEmpty(_dbPath)) return _cachedConnectionString = null;
        if (_cachedConnectionString != null)
            return _cachedConnectionString == "__none__" ? null : _cachedConnectionString;

        var jetStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={_dbPath};Persist Security Info=False;";
        var aceStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";
        var isMdb = _dbPath.EndsWith(".mdb", StringComparison.OrdinalIgnoreCase);
        var order = isMdb ? new[] { jetStr, aceStr } : new[] { aceStr, jetStr };

        foreach (var cs in order)
        {
            try
            {
                using var conn = new OleDbConnection(cs);
                conn.Open();
                return _cachedConnectionString = cs;
            }
            catch { }
        }
        _cachedConnectionString = "__none__";
        return null;
    }

    /// <summary>
    /// ??? ???????? ???????????
    /// Data ??????? Data\???\ ????? ???????????????(?????Data ?? ???.
    /// </summary>
    private string? GetSessionFilePath(string fileName)
    {
        if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(_dataDirectory)) return null;
        if (_sessionPathCache.TryGetValue(fileName, out var cached))
            return File.Exists(cached) ? cached : null;

        var path = Path.Combine(_dataDirectory, fileName);
        if (File.Exists(path))
        {
            _sessionPathCache[fileName] = path;
            return path;
        }

        var nameOnly = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(nameOnly)) return null;
        try
        {
            // EnumerateFiles is cheaper than GetFiles for early exit
            foreach (var fullPath in Directory.EnumerateFiles(_dataDirectory, nameOnly, SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFileName(fullPath), nameOnly, StringComparison.OrdinalIgnoreCase))
                {
                    _sessionPathCache[fileName] = fullPath;
                    return fullPath;
                }
            }
        }
        catch { }
        return null;
    }

    /// <summary>
    /// Data 폴더의 파일 경로를 한 번만 인덱싱해, 이후 세션 열기/썸네일에서 재귀 검색을 하지 않음.
    /// </summary>
    private void BuildSessionPathIndex()
    {
        var dataDir = _dataDirectory;
        if (string.IsNullOrEmpty(dataDir) || !Directory.Exists(dataDir)) return;
        try
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var fullPath in Directory.EnumerateFiles(dataDir, "*", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(fullPath);
                if (string.IsNullOrEmpty(name)) continue;
                if (!map.ContainsKey(name))
                    map[name] = fullPath;
                var rel = fullPath.Length > dataDir.Length
                    ? fullPath.Substring(dataDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    : name;
                if (!string.IsNullOrEmpty(rel) && !map.ContainsKey(rel))
                    map[rel] = fullPath;
            }

            if (IsDisposed) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    foreach (var kv in map)
                    {
                        if (!_sessionPathCache.ContainsKey(kv.Key))
                            _sessionPathCache[kv.Key] = kv.Value;
                    }
                }));
            }
            catch
            {
                foreach (var kv in map)
                {
                    lock (_sessionPathCache)
                    {
                        if (!_sessionPathCache.ContainsKey(kv.Key))
                            _sessionPathCache[kv.Key] = kv.Value;
                    }
                }
            }
        }
        catch { /* ignore */ }
    }

    /// <summary>네비게이터 고객(폴더) 노드 태그. 세션 파일명(string)과 구분.</summary>
    private sealed class CustomerNavTag
    {
        public string Prefix { get; init; } = "";
        public int? CustNu { get; init; }
    }

    /// <summary>세션 파일명 여부. J000114_00000001 형태만 (txt/메타 파일 제외).</summary>
    private static bool IsSessionFileName(string s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length < 8) return false;
        var name = Path.GetFileName(s) ?? s;
        if (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".db", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".mdb", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".adata", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            return false;
        if (name.StartsWith("Th", StringComparison.Ordinal) ||
            name.StartsWith("Desktop", StringComparison.Ordinal) ||
            name.StartsWith("\uC0C8 \uD3F4\uB354", StringComparison.Ordinal)) return false;
        // AuraCom Data session: J######_########
        var baseName = Path.GetFileNameWithoutExtension(name);
        var us = baseName.IndexOf('_');
        if (us < 5) return false;
        return baseName[0] == 'J' || baseName[0] == 'j';
    }

    /// <summary>
    /// 세션 목록 순서만 기록. 색은 DB·이미지 분석 결과를 사용하며, 위치 고정색(D1~D7)은 쓰지 않음.
    /// </summary>
    private void ApplySessionListOrder()
    {
        _sessionListOrder.Clear();
        int pos = 1;
        foreach (var item in _sessionList.Items)
        {
            if (item is string fn && IsSessionFileName(fn))
            {
                _sessionListOrder[fn] = pos;
                pos++;
            }
        }
    }

    /// <summary>
    /// ColorOverride.txt is retained for offline calibration reference only.
    /// Runtime UI must use AuraComColorAnalyzer — do not load forced colors.
    /// </summary>
    private void LoadColorOverrides()
    {
        _colorOverride.Clear();
    }

    /// <summary>
    /// (Disabled) DB enrichment for file-based session lists.
    /// Sessions are loaded via TryLoadSessionsFromDatabase when MDB is available.
    /// </summary>
    private void TryEnrichSessionMappingFromDatabase()
    {
        // Intentionally no-op.
    }

    /// <summary>
    /// AuraCom navigator icons:
    /// 0=root, 1=female(red), 2=male(blue), 3=warning,
    /// 4..9=Violet/Green/Blue/Yellow/Orange/Red color rings, 10=unknown.
    /// </summary>
    private void InitNavigatorImageList()
    {
        _navigatorImageList.Images.Clear();
        const int size = 16;
        _navigatorImageList.ImageSize = new Size(size, size);
        _navigatorImageList.ColorDepth = ColorDepth.Depth32Bit;

        // 0 — root "A"
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(200, 220, 240));
            using var pen = new Pen(Color.FromArgb(0, 120, 190), 1f);
            g.DrawRectangle(pen, 0, 0, size - 1, size - 1);
            using var font = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var brush = new SolidBrush(Color.FromArgb(0, 120, 190));
            g.DrawString("A", font, brush, 2, 0);
            _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
        }

        // 1 — female (red dress silhouette, AuraCom style)
        _navigatorImageList.Images.Add(CreateGenderIcon(size, female: true));
        // 2 — male (blue pants silhouette)
        _navigatorImageList.Images.Add(CreateGenderIcon(size, female: false));

        // 3 — warning (Noname)
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.FromArgb(200, 60, 60));
            g.FillEllipse(brush, 4, 0, 7, 7);
            Point[] dress = { new(3, 7), new(12, 7), new(14, 15), new(1, 15) };
            g.FillPolygon(brush, dress);
            using var font = new Font("Segoe UI", 7f, FontStyle.Bold);
            g.DrawString("!", font, Brushes.White, 5, 5);
            _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
        }

        // 4..9 — AuraCom solid color dots (Violet/Green/Blue/Yellow/Orange/Red)
        foreach (var color in new[]
        {
            Color.FromArgb(150, 60, 200), // Violet
            Color.FromArgb(40, 180, 60),  // Green
            Color.FromArgb(40, 100, 220), // Blue (+ Indigo)
            Color.FromArgb(230, 210, 40), // Yellow
            Color.FromArgb(230, 140, 40), // Orange
            Color.FromArgb(200, 40, 40)   // Red
        })
        {
            _navigatorImageList.Images.Add(CreateColorDotIcon(size, color));
        }

        // 10 — unknown gray
        _navigatorImageList.Images.Add(CreateColorDotIcon(size, Color.FromArgb(140, 150, 160)));
        // 11 — Indigo (AuraCom English — distinct from Blue)
        _navigatorImageList.Images.Add(CreateColorDotIcon(size, Color.FromArgb(55, 55, 160)));

        // Re-bind so WinForms picks up rebuilt images
        _navigatorTree.ImageList = null;
        _navigatorTree.ImageList = _navigatorImageList;
    }

    /// <summary>
    /// 내비게이터 성별 아이콘 — 첨부 MEN/WOMEN 픽토그램과 동일 기하.
    /// 남: 원 + 역삼각형 / 여: 원 + 정삼각형(스커트). 캔버스·머리·몸통 바운드 동일.
    /// </summary>
    private static Bitmap CreateGenderIcon(int size, bool female)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;

        // Same vivid colors as restroom pictogram
        var color = female ? Color.FromArgb(220, 30, 30) : Color.FromArgb(30, 90, 220);
        using var brush = new SolidBrush(color);

        // Shared layout (identical size for M/F)
        float cx = size * 0.5f;
        float headD = size * 0.34f;
        float headTop = size * 0.02f;
        float gap = size * 0.06f;
        float bodyTop = headTop + headD + gap;
        float bodyBottom = size - 1.5f;
        float bodyHalfW = size * 0.42f; // same max width for both

        // Head (identical)
        g.FillEllipse(brush, cx - headD * 0.5f, headTop, headD, headD);

        if (female)
        {
            // WOMEN: upright triangle — point at neck, wide hem
            PointF[] dress =
            {
                new(cx, bodyTop),
                new(cx + bodyHalfW, bodyBottom),
                new(cx - bodyHalfW, bodyBottom)
            };
            g.FillPolygon(brush, dress);
        }
        else
        {
            // MEN: inverted triangle — wide shoulders, point at feet
            PointF[] torso =
            {
                new(cx - bodyHalfW, bodyTop),
                new(cx + bodyHalfW, bodyTop),
                new(cx, bodyBottom)
            };
            g.FillPolygon(brush, torso);
        }

        return bmp;
    }

    /// <summary>AuraCom session icon: solid colored circle.</summary>
    private static Bitmap CreateColorDotIcon(int size, Color color)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, 2, 2, size - 5, size - 5);
        using var pen = new Pen(Color.FromArgb(160, Color.White), 1f);
        g.DrawEllipse(pen, 2, 2, size - 5, size - 5);
        return bmp;
    }

    private static int GetSessionColorImageIndex(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName)) return 10;
        var n = colorName.Trim();
        return n switch
        {
            "Violet" => 4,
            "Green" => 5,
            "Blue" => 6,
            "Indigo" => 11,
            "Yellow" => 7,
            "Orange" => 8,
            "Red" => 9,
            _ => 10
        };
    }

    private string GetSessionSortKey(string fileName)
    {
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v)) return fileName ?? "";
        var (date, time, _, _) = v;
        return $"{date ?? ""}_{time ?? ""}_{fileName}";
    }

    private DateTime? TryGetSessionDate(string fileName)
    {
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v))
            return null;
        var (date, time, _, _) = v;
        if (string.IsNullOrWhiteSpace(date)) return null;
        var raw = $"{date} {time}".Trim();
        if (DateTime.TryParse(raw, out var dt)) return dt;
        if (DateTime.TryParse(date, out dt)) return dt;
        return null;
    }

    private string FormatSessionMonthKey(DateTime dt) => $"{dt:yyyy-MM}";

    private string FormatSessionMonthLabel(DateTime dt) => $"{dt.Year}년 {dt.Month}월";

    private void RebuildSpectrumMonthCombo(List<string> files)
    {
        if (_spectrumMonthCombo == null) return;
        var prevKey = (_spectrumMonthCombo.SelectedItem as MonthFilterItem)?.Key ?? "";

        var months = files
            .Select(TryGetSessionDate)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .GroupBy(d => FormatSessionMonthKey(d))
            .OrderByDescending(g => g.Key)
            .Select(g => new MonthFilterItem
            {
                Key = g.Key,
                Label = FormatSessionMonthLabel(g.First()) + $" ({g.Count()})"
            })
            .ToList();

        _suppressSpectrumRefresh = true;
        _spectrumMonthCombo.BeginUpdate();
        try
        {
            _spectrumMonthCombo.Items.Clear();
            _spectrumMonthCombo.Items.Add(new MonthFilterItem { Key = "", Label = "전체 월" });
            foreach (var m in months)
                _spectrumMonthCombo.Items.Add(m);

            int sel = 0;
            if (!string.IsNullOrEmpty(prevKey))
            {
                for (int i = 0; i < _spectrumMonthCombo.Items.Count; i++)
                {
                    if (_spectrumMonthCombo.Items[i] is MonthFilterItem mi && mi.Key == prevKey)
                    {
                        sel = i;
                        break;
                    }
                }
            }
            _spectrumMonthCombo.SelectedIndex = sel;
        }
        finally
        {
            _spectrumMonthCombo.EndUpdate();
            _suppressSpectrumRefresh = false;
        }
    }

    /// <summary>세션이 DB에서 로드되지 않았으면(파일 스캔만) 고객 매핑을 DB로 채우지 않음.</summary>
    private void EnsureAllCustomersInSessionMap()
    {
        if (string.IsNullOrEmpty(_dbPath)) return;
        if (_sessionList.Items.Count > 0 && _customerToSessions.Count == 0) return;
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return;
        using var conn = new OleDbConnection(connStr);
        conn.Open();
        using var cmd = conn.CreateCommand();

        cmd.CommandText = "SELECT [INDEX], [NAME] FROM CUSTOMERS WHERE [STATE]='Nor.' OR [STATE] IS NULL ORDER BY [INDEX]";
        try
        {
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (r.IsDBNull(0)) continue;
                if (!int.TryParse(Convert.ToString(r.GetValue(0)), out var custNu)) continue;
                if (!_customerToSessions.ContainsKey(custNu))
                    _customerToSessions[custNu] = new List<string>();
                if (!r.IsDBNull(1))
                {
                    var name = r.GetValue(1)?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name))
                        _customerDisplayNameCache[custNu] = name;
                }
            }
            MergeCacheIntoCustomerMap();
            return;
        }
        catch
        {
            // STATE 없는 DB: 전체 로드
            try
            {
                cmd.CommandText = "SELECT [INDEX], [NAME] FROM CUSTOMERS ORDER BY [INDEX]";
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    if (r.IsDBNull(0)) continue;
                    if (!int.TryParse(Convert.ToString(r.GetValue(0)), out var custNu)) continue;
                    if (!_customerToSessions.ContainsKey(custNu))
                        _customerToSessions[custNu] = new List<string>();
                    if (!r.IsDBNull(1))
                    {
                        var name = r.GetValue(1)?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(name))
                            _customerDisplayNameCache[custNu] = name;
                    }
                }
                MergeCacheIntoCustomerMap();
                return;
            }
            catch { }
        }

        foreach (var pkCol in new[] { "CUSTNUM", "CUSTNU", GetCustomersPkColumnName() }.Distinct())
        {
            try
            {
                cmd.CommandText = "SELECT [" + pkCol + "], [NAME] FROM CUSTOMERS WHERE [STATE]='Nor.' OR [STATE] IS NULL ORDER BY [" + pkCol + "]";
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    if (r.IsDBNull(0)) continue;
                    if (!int.TryParse(Convert.ToString(r.GetValue(0)), out var custNu)) continue;
                    if (!_customerToSessions.ContainsKey(custNu))
                        _customerToSessions[custNu] = new List<string>();
                    if (!r.IsDBNull(1))
                    {
                        var name = r.GetValue(1)?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(name))
                            _customerDisplayNameCache[custNu] = name;
                    }
                }
                break;
            }
            catch
            {
                try
                {
                    cmd.CommandText = "SELECT [" + pkCol + "], [NAME] FROM CUSTOMERS ORDER BY [" + pkCol + "]";
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        if (r.IsDBNull(0)) continue;
                        if (!int.TryParse(Convert.ToString(r.GetValue(0)), out var custNu)) continue;
                        if (!_customerToSessions.ContainsKey(custNu))
                            _customerToSessions[custNu] = new List<string>();
                        if (!r.IsDBNull(1))
                        {
                            var name = r.GetValue(1)?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(name))
                                _customerDisplayNameCache[custNu] = name;
                        }
                    }
                    break;
                }
                catch (Exception ex)
                {
                    LogDbError("EnsureAllCustomersInSessionMap [" + pkCol + "]: " + ex.Message);
                }
            }
        }
        MergeCacheIntoCustomerMap();
    }

    private void MergeCacheIntoCustomerMap()
    {
        foreach (var kv in _customerDisplayNameCache)
        {
            if (!_customerToSessions.ContainsKey(kv.Key))
                _customerToSessions[kv.Key] = new List<string>();
        }
    }

    private void LoadNavigatorTree()
    {
        // Skip OleDb during tree build when we already have file sessions
        // EnsureAllCustomersInSessionMap();
        CaptureNavigatorExpandState();
        var selectedKey = GetNavigatorNodeKey(_navigatorTree.SelectedNode);
        _navigatorTree.BeginUpdate();
        try
        {
            _navigatorTree.Nodes.Clear();
            var root = new TreeNode("AURIC") { ImageIndex = 0, SelectedImageIndex = 0, Tag = "AURICRoot" };
            _navigatorTree.Nodes.Add(root);

            if (_customerToSessions.Count > 0)
            {
                var deleted = GetSoftDeletedCustomerIds();
                // 최신 세션이 있는 고객을 위에 (CustNu 오름차순이면 오래된 고객이 상단)
                foreach (var kv in _customerToSessions
                             .OrderByDescending(x => x.Value.Count == 0
                                 ? ""
                                 : x.Value.Max(GetSessionSortKey))
                             .ThenByDescending(x => x.Key))
                {
                    var custNu = kv.Key;
                    if (deleted.Contains(custNu)) continue;
                    var sample = kv.Value.OrderByDescending(GetSessionSortKey).FirstOrDefault();
                    var name = ResolveCustomerNodeName(sample, custNu);
                    var isWarning = string.Equals(name?.Trim(), "Noname", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(name);
                    var genderIdx = isWarning ? 3 : GetCustomerGenderImageIndex(name, sample, custNu);
                    var prefix = !string.IsNullOrEmpty(sample) ? GetFilePrefix(sample) : ("J" + custNu.ToString("D6"));
                    var parentNode = new TreeNode(name)
                    {
                        Tag = new CustomerNavTag { Prefix = prefix, CustNu = custNu },
                        ImageIndex = genderIdx,
                        SelectedImageIndex = genderIdx
                    };
                    foreach (var fileName in kv.Value.OrderByDescending(f => GetSessionSortKey(f)))
                    {
                        var display = GetSessionDisplayText(fileName);
                        var colorName = GetSessionColorNameCached(fileName);
                        var iconIdx = GetSessionColorImageIndex(colorName);
                        parentNode.Nodes.Add(new TreeNode(display) { Tag = fileName, ImageIndex = iconIdx, SelectedImageIndex = iconIdx });
                    }
                    root.Nodes.Add(parentNode);
                    ApplyNavigatorExpandState(parentNode);
                }
            }
            else
            {
                var allFileNames = new List<string>();
                foreach (var item in _sessionList.Items)
                    if (item is string fn && IsSessionFileName(fn)) allFileNames.Add(fn);
                var byPrefix = allFileNames.GroupBy(GetFilePrefix)
                    .OrderByDescending(g => g.Max(GetSessionSortKey));
                foreach (var grp in byPrefix)
                {
                    var firstFile = grp.OrderByDescending(GetSessionSortKey).FirstOrDefault();
                    var custNu = !string.IsNullOrEmpty(firstFile) ? TryGetCustNuForFileName(firstFile) : null;
                    var displayName = ResolveCustomerNodeName(firstFile, custNu);
                    var isWarning = string.Equals(displayName?.Trim(), "Noname", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(displayName);
                    var genderIdx = isWarning ? 3 : GetCustomerGenderImageIndex(displayName, firstFile, custNu);
                    var parentNode = new TreeNode(displayName)
                    {
                        Tag = new CustomerNavTag { Prefix = grp.Key, CustNu = custNu },
                        ImageIndex = genderIdx,
                        SelectedImageIndex = genderIdx
                    };
                    foreach (var fileName in grp.OrderByDescending(f => GetSessionSortKey(f)))
                    {
                        var display = GetSessionDisplayText(fileName);
                        var colorName = GetSessionColorNameCached(fileName);
                        var iconIdx = GetSessionColorImageIndex(colorName);
                        parentNode.Nodes.Add(new TreeNode(display) { Tag = fileName, ImageIndex = iconIdx, SelectedImageIndex = iconIdx });
                    }
                    root.Nodes.Add(parentNode);
                    ApplyNavigatorExpandState(parentNode);
                }
            }

            if (root.Nodes.Count == 0)
                root.Nodes.Add(new TreeNode("(고객 없음)") { ImageIndex = 10, SelectedImageIndex = 10 });

            // 루트만 펼침 — 고객 폴더는 사용자가 접은 상태 유지
            root.Expand();
            _navigatorExpandStateReady = true;

            // 이전 선택 복원 (강제 자식 선택으로 펼치지 않음)
            if (!string.IsNullOrEmpty(selectedKey))
                TryReselectNavigatorKey(selectedKey);
        }
        finally
        {
            _navigatorTree.EndUpdate();
        }
    }

    private static string? GetNavigatorNodeKey(TreeNode? node)
    {
        if (node == null) return null;
        if (node.Tag is CustomerNavTag t)
            return "C:" + (t.CustNu?.ToString() ?? t.Prefix ?? "");
        if (node.Tag is string fn && IsSessionFileName(fn))
            return "S:" + fn;
        if (node.Tag is int nu)
            return "C:" + nu;
        if (node.Tag is string root && (root == "AURICRoot" || root == "AuraComRoot"))
            return "ROOT";
        return null;
    }

    private void CaptureNavigatorExpandState()
    {
        if (_navigatorTree.Nodes.Count == 0) return;
        foreach (TreeNode root in _navigatorTree.Nodes)
        {
            foreach (TreeNode cust in root.Nodes)
            {
                var key = GetNavigatorNodeKey(cust);
                if (string.IsNullOrEmpty(key)) continue;
                if (cust.IsExpanded) _navigatorExpandedKeys.Add(key);
                else _navigatorExpandedKeys.Remove(key);
            }
        }
    }

    private void ApplyNavigatorExpandState(TreeNode parentNode)
    {
        var key = GetNavigatorNodeKey(parentNode);
        if (string.IsNullOrEmpty(key)) return;
        // 첫 로드: 기본 펼침. 이후: 사용자가 접은 상태 유지
        bool expand = !_navigatorExpandStateReady || _navigatorExpandedKeys.Contains(key);
        if (expand) parentNode.Expand();
        else parentNode.Collapse();
    }

    private void TryReselectNavigatorKey(string key)
    {
        TreeNode? Find(TreeNodeCollection nodes)
        {
            foreach (TreeNode n in nodes)
            {
                if (string.Equals(GetNavigatorNodeKey(n), key, StringComparison.OrdinalIgnoreCase))
                    return n;
                var child = Find(n.Nodes);
                if (child != null) return child;
            }
            return null;
        }
        var node = Find(_navigatorTree.Nodes);
        if (node == null) return;
        _suppressNavigatorSelectSideEffects = true;
        try { _navigatorTree.SelectedNode = node; }
        finally { _suppressNavigatorSelectSideEffects = false; }
    }

    private void NavigatorTreeOnAfterExpand(object? sender, TreeViewEventArgs e)
    {
        var key = GetNavigatorNodeKey(e.Node);
        if (!string.IsNullOrEmpty(key) && key.StartsWith("C:", StringComparison.Ordinal))
            _navigatorExpandedKeys.Add(key);
    }

    private void NavigatorTreeOnAfterCollapse(object? sender, TreeViewEventArgs e)
    {
        var key = GetNavigatorNodeKey(e.Node);
        if (!string.IsNullOrEmpty(key) && key.StartsWith("C:", StringComparison.Ordinal))
            _navigatorExpandedKeys.Remove(key);
    }

    /// <summary>+/- 클릭 시 선택이 바뀌어도 접기가 취소되지 않도록 함.</summary>
    private void NavigatorTreeOnBeforeCollapse(object? sender, TreeViewCancelEventArgs e)
    {
        // 접기 허용 — AfterSelect에서 자식 강제 선택을 하지 않음
    }

    private bool _suppressNavigatorSelectSideEffects;

    /// <summary>
    /// ?????????? ?????????????? "??? ???" (DB ??? ??? ??????).
    /// </summary>
    private string GetSessionDisplayText(string fileName)
    {
        string baseText;
        if (_sessionDisplayMap.TryGetValue(fileName, out var v))
        {
            var (date, time, _, _) = v;
            if (!string.IsNullOrEmpty(date) || !string.IsNullOrEmpty(time))
            {
                // AuraCom format: yyyy/MM/dd HH:mm:ss
                var d = (date ?? "").Replace("-", "/");
                if (d.Length == 10 && d[4] == '/' && d[7] == '/')
                    baseText = $"{d} {time}".Trim();
                else if (DateTime.TryParse(date, out var dt))
                    baseText = $"{dt:yyyy/MM/dd} {time}".Trim();
                else
                    baseText = $"{d} {time}".Trim();
            }
            else
                baseText = fileName;
        }
        else
            baseText = fileName;

        if (GetSessionMeasureKind(fileName) == AuraComMeasureKind.Certified)
            return baseText + " · 인증";
        return baseText;
    }

    private void EnsureMeasureKindCache()
    {
        if (_measureKindCache != null) return;
        _measureKindCache = string.IsNullOrEmpty(_dataDirectory)
            ? new Dictionary<string, AuraComMeasureKind>(StringComparer.OrdinalIgnoreCase)
            : AuraComMeasureKindStore.LoadAll(_dataDirectory);
    }

    private AuraComMeasureKind GetSessionMeasureKind(string fileName)
    {
        EnsureMeasureKindCache();
        var key = Path.GetFileName(fileName);
        if (_measureKindCache!.TryGetValue(key, out var k))
            return k;
        // sidecar 존재만으로도 인증으로 간주
        if (!string.IsNullOrEmpty(_dataDirectory))
        {
            var p = Path.Combine(_dataDirectory, key);
            if (File.Exists(AuraComMeasureKindStore.FaceSidePath(p)) ||
                File.Exists(AuraComMeasureKindStore.AuraSidePath(p)))
                return AuraComMeasureKind.Certified;
        }
        return AuraComMeasureKind.Normal;
    }

    /// <summary>
    /// ?? ??????/???????????? ??? ?????_sessionDisplayMap???????DB ??? ??? ?????????????.
    /// </summary>
    private void TryEnsureSessionDisplayInfo(string? fileName)
    {
        // Cache/map only — never OleDb or recursive file search from DrawItem/paint
        if (fileName is null || string.IsNullOrEmpty(fileName) || _sessionDisplayMap.ContainsKey(fileName))
            return;
    }
    private string GetSurname(int? custNu)
    {
        if (!custNu.HasValue) return "";
        if (_customerDisplayNameCache.TryGetValue(custNu.Value, out var cached) && !string.IsNullOrWhiteSpace(cached))
        {
            var t = cached.Trim();
            return t.Length > 0 ? t.Substring(0, 1) : "";
        }
        return "";
    }
    private string GetRecentSpectrumDisplayText(string fileName)
    {
        TryEnsureSessionDisplayInfo(fileName);
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v))
            return fileName;
        var (date, time, custNu, _) = v;
        // DrawItem: cache only (no DB)
        var color = GetSessionColorNameCached(fileName);
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(date)) parts.Add(date);
        if (!string.IsNullOrEmpty(time)) parts.Add(time);
        if (!string.IsNullOrEmpty(color)) parts.Add(color);
        return parts.Count > 0 ? string.Join(" ", parts) : fileName;
    }

    private string GetCustomerDisplayName(int custNu)
    {
        // Never open OleDb while building/painting the navigator — that freezes the UI.
        if (_customerDisplayNameCache.TryGetValue(custNu, out var cached) && !string.IsNullOrWhiteSpace(cached))
            return cached;
        return "\uACE0\uAC1D " + custNu;
    }

    /// <summary>CUSTOMERS 테이블 프라이머리 키 컬럼명 (CUSTNU / CUSTNUM / INDEX).</summary>
    private string GetCustomersPkColumnName()
    {
        if (!string.IsNullOrEmpty(_customersPkColumn)) return _customersPkColumn;
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return "CUSTNU";
        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            var schema = conn.GetSchema("Columns", new[] { null, null, "CUSTOMERS", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(c)) continue;
                var cu = c.ToUpperInvariant();
                if (cu == "CUSTNU" || cu == "CUSTNUM" || cu == "INDEX")
                {
                    _customersPkColumn = c;
                    return c;
                }
            }
        }
        catch { /* ignore */ }
        _customersPkColumn = "CUSTNU";
        return "CUSTNU";
    }

    /// <summary>CUSTOMERS \ud14c\uc774\ubc8c\uc758 \uc774\ub984 \uceec\ub7fc\uc744 \uc2a4\ud0a4\ub9c8\uc5d0\uc11c \ucc3e\uc544 \ubc18\ud658 (NAME/Name/CUSTNAME \ub4f1).</summary>
    private string GetCustomersNameColumnName()
    {
        if (!string.IsNullOrEmpty(_customersNameColumn)) return _customersNameColumn;
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return "NAME";
        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            var schema = conn.GetSchema("Columns", new[] { null, null, "CUSTOMERS", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            var nameCandidates = new[] { "NAME", "Name", "CUSTNAME", "CustomerName", "MEMBER_NAME" };
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(c)) continue;
                var cu = c.ToUpperInvariant();
                if (cu == "NAME" || cu == "CUSTNAME" || cu == "CUSTOMERNAME" || cu == "MEMBER_NAME")
                {
                    _customersNameColumn = c;
                    return c;
                }
            }
            foreach (var cand in nameCandidates)
            {
                foreach (DataRow row in schema.Rows)
                {
                    var c = row[colKey]?.ToString()?.Trim();
                    if (string.IsNullOrEmpty(c)) continue;
                    if (string.Equals(c, cand, StringComparison.OrdinalIgnoreCase))
                    {
                        _customersNameColumn = c;
                        return c;
                    }
                }
            }
        }
        catch (Exception ex) { LogDbError("GetCustomersNameColumnName: " + ex.Message); }
        _customersNameColumn = "NAME";
        return "NAME";
    }

    /// <summary>캐시만 조회. 네비게이터 빌드 중 DB Open 금지(세션마다 OleDb하면 UI 정지).</summary>
    private int? TryGetCustNuForFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        if (_sessionToCustomerIndex.TryGetValue(fileName, out var idx)) return idx;
        var nameOnly = Path.GetFileName(fileName);
        if (!string.IsNullOrEmpty(nameOnly))
            foreach (var kv in _sessionToCustomerIndex)
                if (string.Equals(Path.GetFileName(kv.Key), nameOnly, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
        return null;
    }

    /// <summary>네비게이터 우클릭: 오라컴과 동일(삭제 / 측정모드 / 정보수정 / 오라기록보기 / 되살리기).</summary>
    private ContextMenuStrip? _navigatorContextMenu;

    private sealed class NavMenuTag
    {
        public string Action { get; init; } = "";
        public int? CustNu { get; init; }
        public string? Prefix { get; init; }
        public string? SessionFile { get; init; }
    }

    private void InitNavigatorContextMenu()
    {
        _navigatorContextMenu = new ContextMenuStrip();
        _navigatorContextMenu.Opening += NavigatorContextMenuOnOpening;
        _navigatorContextMenu.ItemClicked += NavigatorContextMenuOnItemClicked;
        _navigatorTree.ContextMenuStrip = _navigatorContextMenu;
    }

    /// <summary>우클릭 시 해당 노드를 선택해 메뉴가 올바른 대상에 뜨도록 함.</summary>
    private void NavigatorTreeOnNodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node == null) return;
        if (e.Button == MouseButtons.Right)
            _navigatorTree.SelectedNode = e.Node;
    }

    private void NavigatorTreeOnMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        var node = _navigatorTree.GetNodeAt(e.X, e.Y);
        if (node != null)
            _navigatorTree.SelectedNode = node;
    }

    private void NavigatorContextMenuOnOpening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _navigatorContextMenu?.Items.Clear();
        var node = _navigatorTree.SelectedNode;
        if (node == null)
        {
            e.Cancel = true;
            return;
        }

        // 루트: 고객추가 / 고객 Data 되살리기
        if (node.Tag is string tag &&
            (tag == "AURICRoot" || tag == "AuraComRoot"))
        {
            _navigatorContextMenu!.Items.Add(new ToolStripMenuItem(AuraComUiMessages.NavAddCustomer)
            {
                Tag = new NavMenuTag { Action = "NavAddCustomer" }
            });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem(AuraComUiMessages.NavRevivalOfCustomerData)
            {
                Tag = new NavMenuTag { Action = "NavRestoreCustomerData" }
            });
            return;
        }

        // 세션(측정 기록) 노드: 삭제만
        if (node.Tag is string sessionFn && IsSessionFileName(sessionFn))
        {
            int? custNu = null;
            string? prefix = null;
            if (node.Parent?.Tag is CustomerNavTag pt)
            {
                custNu = pt.CustNu;
                prefix = pt.Prefix;
            }
            else if (node.Parent?.Tag is int nu)
                custNu = nu;

            _navigatorContextMenu!.Items.Add(new ToolStripMenuItem(AuraComUiMessages.NavDelete)
            {
                Tag = new NavMenuTag
                {
                    Action = "NavSessionDelete",
                    CustNu = custNu,
                    Prefix = prefix,
                    SessionFile = sessionFn
                }
            });
            return;
        }

        // 고객(아이디) 노드 — 오라컴 영문 메뉴와 동일 5항목
        if (node.Tag is CustomerNavTag custTag)
        {
            AddCustomerNavigatorMenuItems(custTag.CustNu, custTag.Prefix);
            return;
        }
        if (node.Tag is int custNuLegacy)
        {
            AddCustomerNavigatorMenuItems(custNuLegacy, null);
            return;
        }

        e.Cancel = true;
    }

    private void AddCustomerNavigatorMenuItems(int? custNu, string? prefix)
    {
        void Add(string text, string action) =>
            _navigatorContextMenu!.Items.Add(new ToolStripMenuItem(text)
            {
                Tag = new NavMenuTag { Action = action, CustNu = custNu, Prefix = prefix }
            });

        Add(AuraComUiMessages.NavDelete, "NavCustomerDelete");
        Add(AuraComUiMessages.NavMeasureModeNormal, "NavMeasureModeNormal");
        Add(AuraComUiMessages.NavMeasureModeCertified, "NavMeasureModeCertified");
        Add(AuraComUiMessages.NavAdjustInformation, "NavEditCustomer");
        Add(AuraComUiMessages.NavCpaAnalysis, "NavCpaAnalysis");
        Add(AuraComUiMessages.NavShowAuraRecords, "NavSpectrumRecord");
        Add(AuraComUiMessages.NavRevivalOfAuraData, "NavRestoreAuraData");
    }

    private void NavigatorContextMenuOnItemClicked(object? sender, ToolStripItemClickedEventArgs e)
    {
        if (e.ClickedItem?.Tag is not NavMenuTag tag) return;

        switch (tag.Action)
        {
            case "NavAddCustomer":
                BtnCustomerRegisterOnClick(null, EventArgs.Empty);
                break;
            case "NavRestoreCustomerData":
                NavigatorMenuReviveCustomers();
                break;
            case "NavCustomerDelete":
                NavigatorMenuDeleteCustomer(tag.CustNu, tag.Prefix);
                break;
            case "NavMeasureMode":
            case "NavMeasureModeNormal":
                NavigatorMenuMeasureMode(tag.CustNu, tag.Prefix, AuraComMeasureKind.Normal);
                break;
            case "NavMeasureModeCertified":
                NavigatorMenuMeasureMode(tag.CustNu, tag.Prefix, AuraComMeasureKind.Certified);
                break;
            case "NavEditCustomer":
                NavigatorMenuEditCustomer(tag.CustNu, tag.Prefix);
                break;
            case "NavCpaAnalysis":
                NavigatorMenuCpaAnalysis(tag.CustNu, tag.Prefix);
                break;
            case "NavSpectrumRecord":
                NavigatorMenuSpectrumRecord(tag.CustNu, tag.Prefix);
                break;
            case "NavRestoreAuraData":
                NavigatorMenuReviveAuraData(tag.CustNu);
                break;
            case "NavSessionDelete":
                if (!string.IsNullOrEmpty(tag.SessionFile))
                    NavigatorMenuDeleteSession(tag.SessionFile, tag.CustNu);
                break;
        }
    }

    private void BindNavigatorCustomer(int? custNu, string? prefix)
    {
        if (!string.IsNullOrWhiteSpace(prefix))
            _boundCustomerPrefix = prefix.Trim();
        else
            _boundCustomerPrefix = null;

        if (custNu is > 0)
            _currentCustomerNu = custNu;
        else if (!string.IsNullOrWhiteSpace(_boundCustomerPrefix))
            _currentCustomerNu = FindCustNuByPrefix(_boundCustomerPrefix) ?? TryParsePrefixCustNu(_boundCustomerPrefix);
        else
            _currentCustomerNu = null;

        if (string.IsNullOrWhiteSpace(_boundCustomerPrefix) && _currentCustomerNu is int nu)
            _boundCustomerPrefix = "J" + nu.ToString("D6");

        // 측정모드 자동 저장에 이름 필수 — DB/세션/prefix 순으로 UI 채움
        CustomerInfo? info = null;
        if (_currentCustomerNu is int cnu)
        {
            info = TryLoadCustomerFromDatabase(cnu);
            if ((info == null || string.IsNullOrWhiteSpace(info.Name) ||
                 info.Name.StartsWith("J000", StringComparison.OrdinalIgnoreCase)) &&
                _customerToSessions.TryGetValue(cnu, out var sess) && sess.Count > 0)
            {
                var sample = sess.OrderByDescending(GetSessionSortKey).First();
                info = TryBuildCustomerInfoFromPrefix(sample) ??
                       new CustomerInfo { Name = ResolveCustomerNodeName(sample, cnu) };
            }
        }

        if (info == null || string.IsNullOrWhiteSpace(info.Name) ||
            info.Name.StartsWith("J000", StringComparison.OrdinalIgnoreCase))
        {
            info = TryBuildCustomerInfoFromPrefix(_boundCustomerPrefix) ??
                   new CustomerInfo
                   {
                       Name = !string.IsNullOrWhiteSpace(_boundCustomerPrefix)
                           ? GetPrefixDisplayName(_boundCustomerPrefix)
                           : ""
                   };
        }

        if (!string.IsNullOrWhiteSpace(info.Name))
            ApplyCustomerToUI(info);
    }

    private void NavigatorMenuDeleteCustomer(int? custNu, string? prefix)
    {
        var resolved = custNu is > 0 ? custNu : FindCustNuByPrefix(prefix ?? "");
        var name = resolved is int n ? GetCustomerDisplayName(n) : (prefix ?? "?");
        if (MessageBox.Show(this, AuraComUiMessages.DeleteCustomerData,
                AuraComUiMessages.NavigatorTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            if (resolved is int id && id > 0)
            {
                SoftDeleteCustomerInDb(id);
                _customerToSessions.Remove(id);
                _customerDisplayNameCache.Remove(id);
                if (_currentCustomerNu == id)
                {
                    _currentCustomerNu = null;
                    _boundCustomerPrefix = null;
                    ApplyCustomerToUI(new CustomerInfo());
                }
            }
            else if (!string.IsNullOrWhiteSpace(prefix))
            {
                // DB에 없는 파일-only 고객: 트리에서만 제거
                RemoveSessionsByPrefix(prefix!);
                if (string.Equals(_boundCustomerPrefix, prefix, StringComparison.OrdinalIgnoreCase))
                {
                    _boundCustomerPrefix = null;
                    _currentCustomerNu = null;
                    ApplyCustomerToUI(new CustomerInfo());
                }
            }

            LoadNavigatorTree();
            MessageBox.Show(this, AuraComUiMessages.DeletedOk, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, AuraComUiMessages.DeleteFailed + "\n" + ex.Message,
                AuraComUiMessages.NavigatorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void InvalidateSoftDeletedCustomerCache() => _softDeletedCustomerIds = null;

    private HashSet<int> GetSoftDeletedCustomerIds()
    {
        if (_softDeletedCustomerIds != null) return _softDeletedCustomerIds;
        var set = new HashSet<int>();
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr))
        {
            _softDeletedCustomerIds = set;
            return set;
        }
        try
        {
            var pkCol = GetCustomersPkColumnName();
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT [" + pkCol + "] FROM CUSTOMERS WHERE [STATE]='Delete' OR [STATE]='Delete#'";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (r.IsDBNull(0)) continue;
                if (int.TryParse(Convert.ToString(r.GetValue(0)), out var id))
                    set.Add(id);
            }
        }
        catch { }
        _softDeletedCustomerIds = set;
        return set;
    }

    private void SoftDeleteCustomerInDb(int custNu)
    {
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return;
        var pkCol = GetCustomersPkColumnName();
        using var conn = new OleDbConnection(connStr);
        conn.Open();
        // 오라컴: UPDATE CUSTOMERS SET STATE='Delete' WHERE INDEX = %d
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE CUSTOMERS SET [STATE]='Delete' WHERE [" + pkCol + "]=" + custNu;
            cmd.ExecuteNonQuery();
        }
        catch
        {
            // STATE 컬럼 없는 구형 DB면 hard delete
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM CUSTOMERS WHERE [" + pkCol + "]=" + custNu;
            cmd.ExecuteNonQuery();
            InvalidateSoftDeletedCustomerCache();
            return;
        }

        // 해당 고객 오라 기록도 soft-delete (표시·복구 일관성)
        try
        {
            foreach (var col in new[] { "CUSTNUM", "CUSTNU" })
            {
                try
                {
                    using var cmdA = conn.CreateCommand();
                    cmdA.CommandText = "UPDATE AURADATA SET [STATE]='Delete' WHERE [" + col + "]=" + custNu + " AND [STATE]='Nor.'";
                    cmdA.ExecuteNonQuery();
                    break;
                }
                catch { }
            }
        }
        catch { }

        InvalidateSoftDeletedCustomerCache();
    }

    private void RemoveSessionsByPrefix(string prefix)
    {
        var keys = _customerToSessions.Where(kv =>
            kv.Value.Any(f => string.Equals(GetFilePrefix(f), prefix, StringComparison.OrdinalIgnoreCase)))
            .Select(kv => kv.Key).ToList();
        foreach (var k in keys)
            _customerToSessions.Remove(k);

        for (int i = _sessionList.Items.Count - 1; i >= 0; i--)
        {
            if (_sessionList.Items[i] is string fn &&
                string.Equals(GetFilePrefix(fn), prefix, StringComparison.OrdinalIgnoreCase))
                _sessionList.Items.RemoveAt(i);
        }
    }

    private void NavigatorMenuDeleteSession(string fileName, int? custNu)
    {
        if (MessageBox.Show(this, AuraComUiMessages.DeleteAuraData,
                AuraComUiMessages.NavigatorTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            PermanentlyDeleteSession(fileName, custNu);
            LoadNavigatorTree();
            MessageBox.Show(this, AuraComUiMessages.DeletedOk, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, AuraComUiMessages.DeleteFailed + "\n" + ex.Message,
                AuraComUiMessages.NavigatorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 측정 기록 완전 삭제 — 파일·SessionDisplay·DB·캐시.
    /// (soft-delete만 하면 Data 폴더 재스캔 시 다시 나타남)
    /// </summary>
    private void PermanentlyDeleteSession(string fileName, int? custNu)
    {
        var shortName = Path.GetFileName(fileName) ?? fileName;

        SoftDeleteAuraSessionInDb(shortName);

        // 물리 파일 + sidecar 삭제
        foreach (var key in new[] { fileName, shortName })
        {
            if (_sessionPathCache.TryGetValue(key, out var cached) && File.Exists(cached))
            {
                TryDeleteFile(cached);
                TryDeleteFile(cached + ".adata");
                TryDeleteFile(AuraComMeasureKindStore.FaceSidePath(cached));
                TryDeleteFile(AuraComMeasureKindStore.AuraSidePath(cached));
            }
        }
        if (!string.IsNullOrEmpty(_dataDirectory))
        {
            var basePath = Path.Combine(_dataDirectory, shortName);
            TryDeleteFile(basePath);
            TryDeleteFile(basePath + ".adata");
            TryDeleteFile(AuraComMeasureKindStore.FaceSidePath(basePath));
            TryDeleteFile(AuraComMeasureKindStore.AuraSidePath(basePath));
            AuraComMeasureKindStore.Remove(_dataDirectory, shortName);
            _measureKindCache = null;
            // 하위 폴더에도 있을 수 있음
            try
            {
                foreach (var full in Directory.EnumerateFiles(_dataDirectory, shortName, SearchOption.AllDirectories))
                {
                    TryDeleteFile(full);
                    TryDeleteFile(full + ".adata");
                    TryDeleteFile(AuraComMeasureKindStore.FaceSidePath(full));
                    TryDeleteFile(AuraComMeasureKindStore.AuraSidePath(full));
                }
            }
            catch { }
        }

        RemoveSessionDisplayLines(shortName);
        RememberDeletedSession(shortName);

        if (custNu is int id && _customerToSessions.TryGetValue(id, out var list))
            list.RemoveAll(f => string.Equals(Path.GetFileName(f), shortName, StringComparison.OrdinalIgnoreCase));

        for (int i = _sessionList.Items.Count - 1; i >= 0; i--)
        {
            if (_sessionList.Items[i] is string fn &&
                string.Equals(Path.GetFileName(fn), shortName, StringComparison.OrdinalIgnoreCase))
                _sessionList.Items.RemoveAt(i);
        }

        _sessionDisplayMap.Remove(fileName);
        _sessionDisplayMap.Remove(shortName);
        _sessionPathCache.Remove(fileName);
        _sessionPathCache.Remove(shortName);
        _sessionAnalyzedColor.Remove(fileName);
        _sessionAnalyzedColor.Remove(shortName);
        _sessionColorValue.Remove(fileName);
        _sessionColorValue.Remove(shortName);
        _energyBySession.Remove(fileName);
        _energyBySession.Remove(shortName);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch { }
    }

    private void RemoveSessionDisplayLines(string fileName)
    {
        var shortName = Path.GetFileName(fileName) ?? fileName;
        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data", Path.Combine(AuraComBasePath, "Data") }.Distinct())
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            var path = Path.Combine(dir, "SessionDisplay.txt");
            if (!File.Exists(path)) continue;
            try
            {
                var lines = File.ReadAllLines(path).Where(raw =>
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal))
                        return true;
                    var eq = line.IndexOf('=');
                    if (eq <= 0) return true;
                    var key = Path.GetFileName(line.Substring(0, eq).Trim());
                    return !string.Equals(key, shortName, StringComparison.OrdinalIgnoreCase);
                }).ToArray();
                File.WriteAllLines(path, lines);
            }
            catch { }
        }
    }

    private static string GetDeletedSessionsPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AURIC");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "DeletedSessions.txt");
    }

    private void RememberDeletedSession(string fileName)
    {
        var shortName = Path.GetFileName(fileName) ?? fileName;
        try
        {
            var path = GetDeletedSessionsPath();
            var existing = File.Exists(path)
                ? new HashSet<string>(File.ReadAllLines(path), StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            existing.Add(shortName);
            File.WriteAllLines(path, existing.OrderBy(x => x));
        }
        catch { }
    }

    /// <summary>재측정으로 같은/새 세션을 저장하면 삭제 목록에서 빼 네비에 다시 보이게 함.</summary>
    private void ForgetDeletedSession(string fileName)
    {
        var shortName = Path.GetFileName(fileName) ?? fileName;
        if (string.IsNullOrWhiteSpace(shortName)) return;
        try
        {
            var path = GetDeletedSessionsPath();
            if (!File.Exists(path)) return;
            var existing = new HashSet<string>(File.ReadAllLines(path), StringComparer.OrdinalIgnoreCase);
            if (!existing.Remove(shortName)) return;
            File.WriteAllLines(path, existing.OrderBy(x => x));
        }
        catch { }
    }

    private HashSet<string> LoadDeletedSessionNames()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var path = GetDeletedSessionsPath();
            if (!File.Exists(path)) return set;
            foreach (var line in File.ReadAllLines(path))
            {
                var n = Path.GetFileName(line.Trim());
                if (!string.IsNullOrEmpty(n)) set.Add(n);
            }
        }
        catch { }
        return set;
    }

    private void SoftDeleteAuraSessionInDb(string fileName)
    {
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return;
        var nameOnly = Path.GetFileName(fileName).Replace("'", "''");
        using var conn = new OleDbConnection(connStr);
        conn.Open();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE AURADATA SET [STATE]='Delete' WHERE [FILENAME]='" + nameOnly + "'";
            cmd.ExecuteNonQuery();
        }
        catch { }
    }

    private void NavigatorMenuMeasureMode(int? custNu, string? prefix, AuraComMeasureKind kind = AuraComMeasureKind.Normal)
    {
        BindNavigatorCustomer(custNu, prefix);
        // Bind 직후 prefix/이름이 비면 측정해도 자동 저장이 안 됨
        if (string.IsNullOrWhiteSpace(_boundCustomerPrefix) && !string.IsNullOrWhiteSpace(prefix))
            _boundCustomerPrefix = prefix.Trim();
        if (string.IsNullOrWhiteSpace(_customerNameText.Text) && !string.IsNullOrWhiteSpace(_boundCustomerPrefix))
            ApplyCustomerToUI(new CustomerInfo { Name = GetPrefixDisplayName(_boundCustomerPrefix) });

        _activeMeasureKind = kind;
        _mainTabs.SelectedIndex = 0;
        BtnAuraOnClick(null, EventArgs.Empty);
    }

    private void NavigatorMenuEditCustomer(int? custNu, string? prefix)
    {
        BindNavigatorCustomer(custNu, prefix);
        var id = _currentCustomerNu;
        CustomerInfo? info = id is int n ? TryLoadCustomerFromDatabase(n) : null;
        info ??= GetCustomerFromUI();
        if (string.IsNullOrWhiteSpace(info.Name) && !string.IsNullOrWhiteSpace(prefix))
        {
            var dn = GetPrefixDisplayName(prefix);
            info.Name = !string.IsNullOrWhiteSpace(dn) ? dn : prefix!;
        }

        using var f = new CustomerRegisterForm(info);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return;
        var updated = f.Result;
        ApplyCustomerToUI(updated);

        if (id is int custId && custId > 0)
        {
            var existing = TryLoadCustomerFromDatabase(custId);
            bool saved;
            if (existing != null)
                saved = TryUpdateCustomerInDatabase(custId, updated);
            else
            {
                // DB에 없으면 INSERT 후 고객 메뉴에도 나타나도록
                saved = TryInsertCustomerInDatabase(updated, out var newId, out var errMsg);
                if (saved)
                {
                    _currentCustomerNu = newId;
                    custId = newId;
                    if (!string.IsNullOrWhiteSpace(_boundCustomerPrefix))
                        TryAppendCustomerPrefix(_boundCustomerPrefix, updated.Name ?? "");
                }
                else if (!string.IsNullOrWhiteSpace(errMsg))
                {
                    MessageBox.Show(this, errMsg, AuraComUiMessages.NavigatorTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (saved)
            {
                _customerDisplayNameCache[custId] = updated.Name ?? "";
                if (!_customerToSessions.ContainsKey(custId))
                    _customerToSessions[custId] = new List<string>();
                LoadNavigatorTree();
            }
            else
            {
                MessageBox.Show(this,
                    AppUiLanguage.T("고객 정보 저장에 실패했습니다.", "Failed to save customer information."),
                    AuraComUiMessages.NavigatorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else if (!string.IsNullOrWhiteSpace(updated.Name))
        {
            // CustNu 없이 이름만 있는 경우 — DB 등록
            if (TryInsertCustomerInDatabase(updated, out var newId, out var errMsg))
            {
                _currentCustomerNu = newId;
                _customerDisplayNameCache[newId] = updated.Name ?? "";
                _customerToSessions[newId] = new List<string>();
                if (!string.IsNullOrWhiteSpace(prefix))
                    TryAppendCustomerPrefix(prefix!, updated.Name ?? "");
                LoadNavigatorTree();
            }
            else
            {
                MessageBox.Show(this,
                    AppUiLanguage.T("고객 정보 저장에 실패했습니다.", "Failed to save customer information.") +
                    (string.IsNullOrWhiteSpace(errMsg) ? "" : "\r\n" + errMsg),
                    AuraComUiMessages.NavigatorTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    /// <summary>네비게이터 → CPA분석: 고객 바인딩 후 간편분석 표시.</summary>
    private void NavigatorMenuCpaAnalysis(int? custNu, string? prefix)
    {
        BindNavigatorCustomer(custNu, prefix);

        // DB에서 생년월일 등 전체 정보 재로드 (UI에 이름만 있고 생일 누락되는 경우 보강)
        CustomerInfo? info = null;
        if (_currentCustomerNu is int id)
            info = TryLoadCustomerFromDatabase(id);
        info ??= GetCustomerFromUI();
        if (string.IsNullOrWhiteSpace(info.BirthDate) &&
            !string.IsNullOrWhiteSpace(_customerBirthText.Text))
            info.BirthDate = _customerBirthText.Text.Trim();

        info.BirthDate = NormalizeBirthDateString(info.BirthDate) ?? info.BirthDate;
        ApplyCustomerToUI(info);
        RefreshCpaDashboard(info);

        // 간편분석 탭 (홀리스틱=0, 스펙트럼=1, 기록분석=2, 간편분석=3)
        if (_mainTabs.TabPages.Count > TabIndexSimpleAnalysis)
            _mainTabs.SelectedIndex = TabIndexSimpleAnalysis;
        else
            _mainTabs.SelectedIndex = Math.Min(TabIndexSimpleAnalysis, _mainTabs.TabPages.Count - 1);

        if (string.IsNullOrWhiteSpace(info.BirthDate))
        {
            MessageBox.Show(this,
                AppUiLanguage.T(
                    "생년월일이 없어 CPA 분석을 할 수 없습니다.\r\n[정보수정]에서 생년월일·양/음력을 입력해 주세요.",
                    "Birth date is missing for CPA analysis.\r\nPlease enter birthday in Adjust Information."),
                AuraComUiMessages.NavCpaAnalysis,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void NavigatorMenuSpectrumRecord(int? custNu, string? prefix)
    {
        BindNavigatorCustomer(custNu, prefix);
        var id = _currentCustomerNu;
        if (id is int cnu &&
            _customerToSessions.TryGetValue(cnu, out var list) && list.Count > 0 && _dataDirectory != null)
        {
            var latestFile = list.OrderByDescending(f => GetSessionSortKey(f)).First();
            var path = GetSessionFilePath(latestFile);
            if (path != null)
            {
                UpdateAuraDisplay(path);
                AddToRecentSpectrum(latestFile);
                SelectSessionInList(latestFile);
            }
        }
        // 스펙트럼기록 탭 (홀리스틱=0, 스펙트럼=1)
        _mainTabs.SelectedIndex = 1;
        RefreshHistoryThumbnails();
    }

    private void NavigatorMenuReviveAuraData(int? custNu)
    {
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr))
        {
            MessageBox.Show(this, AuraComUiMessages.NoAuraDataToRevive, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            int affected = 0;
            if (custNu is int id && id > 0)
            {
                foreach (var col in new[] { "CUSTNUM", "CUSTNU" })
                {
                    try
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText =
                            "UPDATE AURADATA SET [STATE]='Nor.' WHERE [" + col + "]=" + id +
                            " AND ([STATE]='Delete' OR [STATE]='Delete#')";
                        affected = cmd.ExecuteNonQuery();
                        break;
                    }
                    catch { }
                }
            }
            else
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE AURADATA SET [STATE]='Nor.' WHERE [STATE]='Delete' OR [STATE]='Delete#'";
                affected = cmd.ExecuteNonQuery();
            }

            if (affected <= 0)
            {
                MessageBox.Show(this, AuraComUiMessages.NoAuraDataToRevive, AuraComUiMessages.NavigatorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 세션 목록 재스캔으로 복구 반영
            try { LoadSessionList(); } catch { }
            try { LoadNavigatorTree(); } catch { }
            MessageBox.Show(this, AuraComUiMessages.RevivedOk, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void NavigatorMenuReviveCustomers()
    {
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr))
        {
            MessageBox.Show(this, AuraComUiMessages.NoCustomerDataToRevive, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            int affected = 0;
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "UPDATE CUSTOMERS SET [STATE]='Nor.' WHERE [STATE]='Delete' OR [STATE]='Delete#'";
                affected = cmd.ExecuteNonQuery();
            }

            if (affected <= 0)
            {
                MessageBox.Show(this, AuraComUiMessages.NoCustomerDataToRevive, AuraComUiMessages.NavigatorTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            EnsureAllCustomersInSessionMap();
            InvalidateSoftDeletedCustomerCache();
            LoadNavigatorTree();
            MessageBox.Show(this, AuraComUiMessages.RevivedOk, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, AuraComUiMessages.NavigatorTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void NavigatorTreeOnAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (!_startupDone) return;
        if (_suppressNavigatorSelectSideEffects) return;
        var node = e.Node;
        if (node == null) return;

        if (node.Tag is string fileName && IsSessionFileName(fileName) && _dataDirectory != null)
        {
            AddToRecentSpectrum(fileName);
            OpenSessionByFileName(fileName, showErrors: false);
            LoadCustomerForSession(fileName);
            if (_mainTabs.SelectedIndex == 1)
                RefreshHistoryThumbnails();
            return;
        }

        if (node.Tag is CustomerNavTag custTag)
        {
            _currentCustomerNu = custTag.CustNu;
            _boundCustomerPrefix = custTag.Prefix;
            // prefix만 있고 CustNu가 없으면 세션 맵에서 복원
            if (!_currentCustomerNu.HasValue && !string.IsNullOrWhiteSpace(custTag.Prefix))
                _currentCustomerNu = FindCustNuByPrefix(custTag.Prefix);

            var info = _currentCustomerNu.HasValue ? TryLoadCustomerFromDatabase(_currentCustomerNu.Value) : null;
            if (info != null && !string.IsNullOrWhiteSpace(info.Name) &&
                !info.Name.StartsWith("J000", StringComparison.OrdinalIgnoreCase))
                ApplyCustomerToUI(info);
            else
            {
                string? sample = null;
                if (_currentCustomerNu.HasValue &&
                    _customerToSessions.TryGetValue(_currentCustomerNu.Value, out var sess) && sess.Count > 0)
                    sample = sess.OrderByDescending(GetSessionSortKey).First();
                else
                {
                    foreach (var item in _sessionList.Items)
                    {
                        if (item is string fn && IsSessionFileName(fn) &&
                            string.Equals(GetFilePrefix(fn), custTag.Prefix, StringComparison.OrdinalIgnoreCase))
                        {
                            if (sample == null || string.Compare(GetSessionSortKey(fn), GetSessionSortKey(sample), StringComparison.Ordinal) > 0)
                                sample = fn;
                        }
                    }
                }
                ApplyCustomerToUI(TryBuildCustomerInfoFromPrefix(sample) ??
                    new CustomerInfo { Name = ResolveCustomerNodeName(sample, _currentCustomerNu) });
            }

            // 고객 폴더만 선택 — 최신 세션 미리보기만 갱신.
            // SelectSessionInNavigator는 EnsureVisible로 폴더를 다시 펼치므로 호출하지 않음.
            string? latestFile = null;
            if (_currentCustomerNu.HasValue &&
                _customerToSessions.TryGetValue(_currentCustomerNu.Value, out var list) && list.Count > 0)
                latestFile = list.OrderByDescending(f => GetSessionSortKey(f)).First();
            else
            {
                foreach (TreeNode child in node.Nodes)
                {
                    if (child.Tag is string fn && IsSessionFileName(fn))
                    {
                        latestFile = fn;
                        break; // nodes already newest-first
                    }
                }
            }
            if (latestFile != null && _dataDirectory != null)
            {
                var path = GetSessionFilePath(latestFile);
                if (path != null)
                {
                    UpdateAuraDisplay(path);
                    SelectSessionInList(latestFile);
                }
            }
            // 스펙트럼기록 탭이면 이 고객 세션만 다시 채움
            if (_mainTabs.SelectedIndex == 1)
                RefreshHistoryThumbnails();
            return;
        }

        if (node.Parent != null && node.Parent == _navigatorTree.Nodes[0] && node.Tag is int custNu)
        {
            _currentCustomerNu = custNu;
            _boundCustomerPrefix = "J" + custNu.ToString("D6");
            var info = TryLoadCustomerFromDatabase(custNu);
            if (info != null && !string.IsNullOrWhiteSpace(info.Name) &&
                !info.Name.StartsWith("J000", StringComparison.OrdinalIgnoreCase))
                ApplyCustomerToUI(info);
            else if (_customerToSessions.TryGetValue(custNu, out var sess) && sess.Count > 0)
            {
                var sample = sess.OrderByDescending(GetSessionSortKey).First();
                ApplyCustomerToUI(TryBuildCustomerInfoFromPrefix(sample) ?? new CustomerInfo { Name = ResolveCustomerNodeName(sample, custNu) });
            }
            else
                ApplyCustomerToUI(new CustomerInfo());
            if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0 && _dataDirectory != null)
            {
                var latestFile = list.OrderByDescending(f => GetSessionSortKey(f)).First();
                var path = GetSessionFilePath(latestFile);
                if (path != null)
                {
                    UpdateAuraDisplay(path);
                    SelectSessionInList(latestFile);
                }
            }
            if (_mainTabs.SelectedIndex == 1)
                RefreshHistoryThumbnails();
        }
    }

    private static string GetRecentSpectrumConfigPath()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AURIC");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return Path.Combine(dir, "recent_spectrum.txt");
    }

    private void LoadRecentSpectrum()
    {
        try
        {
            var path = GetRecentSpectrumConfigPath();
            if (!File.Exists(path)) return;
            _recentSpectrumList.Items.Clear();
            foreach (var line in File.ReadAllLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (_recentSpectrumList.Items.Count >= 5) break;
                _recentSpectrumList.Items.Add(line.Trim());
            }
        }
        catch { }
    }

    private void SaveRecentSpectrum()
    {
        try
        {
            var path = GetRecentSpectrumConfigPath();
            var lines = new List<string>();
            foreach (var item in _recentSpectrumList.Items)
                if (item is string s && !string.IsNullOrWhiteSpace(s)) lines.Add(s);
            File.WriteAllLines(path, lines.Take(5));
        }
        catch { }
    }

    private void AddToRecentSpectrum(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;
        var list = new List<string> { fileName };
        foreach (var item in _recentSpectrumList.Items)
            if (item is string s && s != fileName) list.Add(s);
        _suppressRecentOpen = true;
        try
        {
            _recentSpectrumList.Items.Clear();
            foreach (var s in list.Take(5))
                _recentSpectrumList.Items.Add(s);
            if (_recentSpectrumList.Items.Count > 0)
                _recentSpectrumList.SelectedIndex = 0;
        }
        finally
        {
            _suppressRecentOpen = false;
        }
        SaveRecentSpectrum();
    }

    private void RecentSpectrumListDrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;
        if (_recentSpectrumList.Items[e.Index] is not string fileName) return;
        var text = GetRecentSpectrumDisplayText(fileName);
        var brush = (e.State & DrawItemState.Selected) != 0
            ? SystemBrushes.HighlightText
            : new SolidBrush(_recentSpectrumList.ForeColor);
        try
        {
            e.Graphics.DrawString(text, _recentSpectrumList.Font, brush, e.Bounds);
        }
        finally
        {
            if (brush != SystemBrushes.HighlightText) brush.Dispose();
        }
        e.DrawFocusRectangle();
    }

    private void RecentSpectrumListOnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_startupDone || _suppressRecentOpen) return;
        if (_recentSpectrumList.SelectedItem is not string fileName) return;
        OpenSessionByFileName(fileName, showErrors: false);
    }

    private void RecentSpectrumListOnDoubleClick(object? sender, EventArgs e)
    {
        if (_recentSpectrumList.SelectedItem is not string fileName) return;
        OpenSessionByFileName(fileName, showErrors: true);
    }

    private void OpenRecentSpectrumSelection(bool showErrors)
    {
        if (_recentSpectrumList.SelectedItem is not string fileName) return;
        OpenSessionByFileName(fileName, showErrors);
    }

    /// <summary>
    /// Resolve path and open session without blocking the UI thread.
    /// </summary>
    private void OpenSessionByFileName(string fileName, bool showErrors)
    {
        int ver = ++_recentOpenVersion;
        try
        {
            if (_dataDirectory == null) return;
            var nameCopy = fileName;
            var dataDir = _dataDirectory;
            Task.Run(() =>
            {
                string? path = null;
                try
                {
                    if (_sessionPathCache.TryGetValue(nameCopy, out var cached) && File.Exists(cached))
                        path = cached;
                    else
                    {
                        var direct = Path.Combine(dataDir!, nameCopy);
                        if (File.Exists(direct)) path = direct;
                        else
                        {
                            var nameOnly = Path.GetFileName(nameCopy);
                            foreach (var full in Directory.EnumerateFiles(dataDir!, nameOnly, SearchOption.AllDirectories))
                            {
                                if (string.Equals(Path.GetFileName(full), nameOnly, StringComparison.OrdinalIgnoreCase))
                                {
                                    path = full;
                                    break;
                                }
                            }
                        }
                    }
                }
                catch { }

                if (IsDisposed) return;
                BeginInvoke(new Action(() =>
                {
                    if (ver != _recentOpenVersion) return;
                    if (path == null)
                    {
                        if (showErrors)
                            MessageBox.Show(this, "Session file not found:\n" + nameCopy, "Recent Spectrum",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    try
                    {
                        _sessionPathCache[nameCopy] = path;
                        UpdateAuraDisplay(path);
                        _mainTabs.SelectedIndex = 0;
                        SelectSessionInList(nameCopy);
                        SelectSessionInNavigator(nameCopy);
                        // Customer DB lookup off UI thread
                        Task.Run(() =>
                        {
                            try
                            {
                                BeginInvoke(new Action(() => LoadCustomerForSession(nameCopy)));
                            }
                            catch { }
                        });
                    }
                    catch (Exception ex)
                    {
                        if (showErrors)
                            MessageBox.Show(this, "Failed to open session.\n" + ex.Message, "Session",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }));
            });
        }
        catch (Exception ex)
        {
            if (showErrors)
                MessageBox.Show(this, "Failed to open session.\n" + ex.Message, "Session",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelectSessionInList(string fileName)
    {
        for (int i = 0; i < _sessionList.Items.Count; i++)
        {
            if (_sessionList.Items[i] is string s && s == fileName)
            {
                if (_sessionList.SelectedIndex == i) return;
                _suppressSessionListOpen = true;
                try { _sessionList.SelectedIndex = i; }
                finally { _suppressSessionListOpen = false; }
                return;
            }
        }
    }

    /// <summary>????????????? ??? ???(????? ??????? ???????? Find ??? ???????</summary>
    private void SelectSessionInNavigator(string fileName)
    {
        if (_navigatorTree.Nodes.Count == 0) return;
        TreeNode? FindByTag(TreeNodeCollection nodes)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Tag is string s && string.Equals(s, fileName, StringComparison.OrdinalIgnoreCase))
                    return n;
                var found = FindByTag(n.Nodes);
                if (found != null) return found;
            }
            return null;
        }
        var node = FindByTag(_navigatorTree.Nodes);
        if (node != null)
        {
            node.EnsureVisible();
            _navigatorTree.SelectedNode = node;
        }
    }

    private void MainTabsOnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_mainTabs.SelectedIndex == TabIndexSpectrum)
            RefreshHistoryThumbnails();
        else if (_mainTabs.SelectedIndex == TabIndexSimpleAnalysis)
            RefreshCpaDashboardFromCurrentCustomer();
    }

    /// <summary>현재 선택 고객(UI/DB) 기준으로 CPA 대시보드 갱신.</summary>
    private void RefreshCpaDashboardFromCurrentCustomer()
    {
        CustomerInfo? info = null;
        if (_currentCustomerNu is int id)
            info = TryLoadCustomerFromDatabase(id);
        info ??= GetCustomerFromUI();
        if (string.IsNullOrWhiteSpace(info.Name) && !string.IsNullOrWhiteSpace(_customerNameText.Text))
            info.Name = _customerNameText.Text.Trim();
        if (string.IsNullOrWhiteSpace(info.BirthDate) && !string.IsNullOrWhiteSpace(_customerBirthText.Text))
            info.BirthDate = _customerBirthText.Text.Trim();
        info.BirthDate = NormalizeBirthDateString(info.BirthDate) ?? info.BirthDate;
        info.BirthIsLunar = _currentCustomerBirthIsLunar;
        RefreshCpaDashboard(info);
        try { RefreshAnalysisSessionCompare(); } catch { }
    }

    /// <summary>
    /// 현재 선택된 고객(네비 이름/prefix)의 측정 세션만. 다른 고객·최근스펙트럼 혼합 금지.
    /// </summary>
    private List<string> GetSessionsForBoundCustomer()
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? fn)
        {
            if (string.IsNullOrWhiteSpace(fn) || !IsSessionFileName(fn)) return;
            var shortName = Path.GetFileName(fn) ?? fn;
            if (seen.Add(shortName))
                result.Add(shortName);
        }

        if (_currentCustomerNu.HasValue &&
            _customerToSessions.TryGetValue(_currentCustomerNu.Value, out var byNu) &&
            byNu != null)
        {
            foreach (var f in byNu)
                Add(f);
        }

        var prefix = _boundCustomerPrefix;
        if (string.IsNullOrWhiteSpace(prefix) && _currentCustomerNu.HasValue)
            prefix = "J" + _currentCustomerNu.Value.ToString("D6");

        if (!string.IsNullOrWhiteSpace(prefix))
        {
            foreach (var item in _sessionList.Items)
            {
                if (item is string fn &&
                    string.Equals(GetFilePrefix(fn), prefix, StringComparison.OrdinalIgnoreCase))
                    Add(fn);
            }

            foreach (var key in _sessionPathCache.Keys)
            {
                if (string.Equals(GetFilePrefix(key), prefix, StringComparison.OrdinalIgnoreCase))
                    Add(key);
            }

            foreach (var key in _sessionDisplayMap.Keys)
            {
                if (string.Equals(GetFilePrefix(key), prefix, StringComparison.OrdinalIgnoreCase))
                    Add(key);
            }
        }

        return result;
    }

    private void ResetSpectrumFilters()
    {
        _spectrumFilterCombo.SelectedIndex = 0;
        if (_spectrumMonthCombo.Items.Count > 0)
            _spectrumMonthCombo.SelectedIndex = 0;
        _spectrumDateFrom.Checked = false;
        _spectrumDateTo.Checked = false;
        RefreshHistoryThumbnails();
    }

    private void SpectrumCalendarBtnOnClick(object? sender, EventArgs e)
    {
        using var f = new Form
        {
            Text = AppUiLanguage.T("날짜로 찾기", "Find by date"),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(280, 320),
            MaximizeBox = false,
            MinimizeBox = false
        };
        var cal = new MonthCalendar
        {
            Location = new Point(16, 12),
            MaxSelectionCount = 1
        };
        var ok = new Button
        {
            Text = "확인",
            DialogResult = DialogResult.OK,
            Location = new Point(50, 270),
            Size = new Size(80, 28)
        };
        var cancel = new Button
        {
            Text = "취소",
            DialogResult = DialogResult.Cancel,
            Location = new Point(150, 270),
            Size = new Size(80, 28)
        };
        f.Controls.Add(cal);
        f.Controls.Add(ok);
        f.Controls.Add(cancel);
        f.AcceptButton = ok;
        f.CancelButton = cancel;
        if (f.ShowDialog(this) != DialogResult.OK) return;

        var d = cal.SelectionStart.Date;
        _spectrumDateFrom.Value = d;
        _spectrumDateTo.Value = d;
        _spectrumDateFrom.Checked = true;
        _spectrumDateTo.Checked = true;
        // 월 콤보도 맞춤
        var key = FormatSessionMonthKey(d);
        for (int i = 0; i < _spectrumMonthCombo.Items.Count; i++)
        {
            if (_spectrumMonthCombo.Items[i] is MonthFilterItem m && m.Key == key)
            {
                _spectrumMonthCombo.SelectedIndex = i;
                break;
            }
        }
        RefreshHistoryThumbnails();
    }

    private void SpectrumCompareBtnOnClick(object? sender, EventArgs e)
    {
        OpenRecordCompareAnalysis(showErrors: true);
    }

    /// <summary>스펙트럼 선택 2~3건 → 기록분석 탭 바인딩.</summary>
    private void OpenRecordCompareAnalysis(bool showErrors)
    {
        if (_spectrumCompareSelection.Count < 2)
        {
            if (showErrors)
            {
                MessageBox.Show(this,
                    AppUiLanguage.T(
                        "비교 분석은 최소 2건, 최대 3건을 선택하세요.\n스펙트럼기록에서 썸네일을 클릭하면 ①②③ 순으로 선택됩니다.",
                        "Select 2–3 spectra to compare.\nClick thumbnails to assign slots ①②③."),
                    AppUiLanguage.T("기록분석", "Record analysis"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return;
        }

        if (_recordCompareView == null) return;

        var slots = new List<Analysis.RecordCompareSlot>();
        for (int i = 0; i < _spectrumCompareSelection.Count; i++)
        {
            var fn = Path.GetFileName(_spectrumCompareSelection[i]) ?? _spectrumCompareSelection[i];
            var dt = TryGetSessionDateTime(fn);
            var img = TryLoadSessionAuraImage(fn);
            slots.Add(new Analysis.RecordCompareSlot
            {
                SelectionNumber = i + 1,
                FileName = fn,
                MeasuredAt = dt,
                DisplayMeta = FormatAnalysisSessionMeta(fn, dt),
                Snapshot = BuildDashboardSnapshotFromSession(fn),
                AuraImage = img
            });
        }

        _recordCompareView.BindSlots(slots);
        if (_mainTabs.TabPages.Count > TabIndexRecordAnalysis)
            _mainTabs.SelectedIndex = TabIndexRecordAnalysis;
    }

    private void UpdateSpectrumCompareBar()
    {
        if (_spectrumCompareLabel == null) return;
        if (_spectrumCompareSelection.Count == 0)
        {
            _spectrumCompareLabel.Text = AppUiLanguage.T(
                "비교 선택: 없음 (클릭=①②③ 선택, 최대 3건 · 더블클릭=열기 · 비교분석→기록분석)",
                "Compare: none (click=①②③ · max 3 · double-click=open)");
            return;
        }

        var parts = _spectrumCompareSelection
            .Select((fn, i) =>
            {
                var mark = (i + 1) switch { 1 => "①", 2 => "②", 3 => "③", _ => $"{i + 1}." };
                return mark + " " + GetSessionDisplayText(fn);
            })
            .ToArray();
        _spectrumCompareLabel.Text =
            AppUiLanguage.T("비교 선택", "Compare") +
            $" ({_spectrumCompareSelection.Count}/{SpectrumCompareMax}): " +
            string.Join("  |  ", parts);
    }

    private void ToggleSpectrumCompareSelection(string fileName)
    {
        var key = Path.GetFileName(fileName);
        var idx = _spectrumCompareSelection.FindIndex(s =>
            string.Equals(Path.GetFileName(s), key, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
        {
            _spectrumCompareSelection.RemoveAt(idx);
        }
        else
        {
            if (_spectrumCompareSelection.Count >= SpectrumCompareMax)
            {
                MessageBox.Show(this,
                    AppUiLanguage.T(
                        "비교는 최대 3건까지 선택할 수 있습니다.\n기존 선택을 해제한 뒤 다시 골라 주세요.",
                        "You can select up to 3 spectra for compare."),
                    AppUiLanguage.T("비교 분석", "Compare"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _spectrumCompareSelection.Add(key);
        }
        UpdateSpectrumCompareBar();
        RefreshHistoryThumbnails();
    }

    private sealed class MonthFilterItem
    {
        public string Key { get; init; } = "";
        public string Label { get; init; } = "";
        public override string ToString() => Label;
    }

    /// <summary>
    /// 스펙트럼기록: 선택 고객의 측정 기록만 썸네일로 표시 (다른 고객 혼합 없음).
    /// </summary>
    private void RefreshHistoryThumbnails()
    {
        int loadVersion = ++_historyLoadVersion;

        foreach (Control c in _historyThumbnails.Controls)
        {
            foreach (Control child in c.Controls)
            {
                if (child is PictureBox pb)
                {
                    var old = pb.Image;
                    pb.Image = null;
                    old?.Dispose();
                }
            }
        }

        _historyThumbnails.SuspendLayout();
        _historyThumbnails.Controls.Clear();
        if (_dataDirectory == null)
        {
            _historyThumbnails.ResumeLayout();
            return;
        }

        var hasCustomer = _currentCustomerNu.HasValue || !string.IsNullOrWhiteSpace(_boundCustomerPrefix);
        if (!hasCustomer)
        {
            _historyThumbnails.Controls.Add(new Label
            {
                Text = "네비게이터에서 고객 이름을 선택하면 해당 고객의 측정 기록이 표시됩니다.",
                AutoSize = true,
                MaximumSize = new Size(520, 0),
                Padding = new Padding(8),
                ForeColor = Color.FromArgb(80, 100, 130)
            });
            _historyThumbnails.ResumeLayout();
            return;
        }

        var list = GetSessionsForBoundCustomer();
        if (list.Count == 0)
        {
            var name = (_customerNameText.Text ?? "").Trim();
            if (string.IsNullOrEmpty(name))
                name = _boundCustomerPrefix ?? ("J" + (_currentCustomerNu?.ToString("D6") ?? ""));
            _historyThumbnails.Controls.Add(new Label
            {
                Text = $"'{name}' 고객의 측정 기록이 없습니다.",
                AutoSize = true,
                Padding = new Padding(8),
                ForeColor = Color.FromArgb(80, 100, 130)
            });
            _historyThumbnails.ResumeLayout();
            return;
        }

        var files = list
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(f => GetSessionSortKey(f))
            .ToList();

        // 스펙트럼 필터: 종합 / 일반 / 인증
        EnsureMeasureKindCache();
        int filterIdx = _spectrumFilterCombo?.SelectedIndex ?? 0;
        if (filterIdx == 1)
            files = files.Where(f => GetSessionMeasureKind(f) == AuraComMeasureKind.Normal).ToList();
        else if (filterIdx == 2)
            files = files.Where(f => GetSessionMeasureKind(f) == AuraComMeasureKind.Certified).ToList();

        // 월 콤보 갱신 (전체 + 데이터가 있는 월)
        RebuildSpectrumMonthCombo(files);

        // 월 필터
        if (_spectrumMonthCombo.SelectedItem is MonthFilterItem mi && !string.IsNullOrEmpty(mi.Key))
        {
            files = files.Where(f =>
            {
                var d = TryGetSessionDate(f);
                return d.HasValue && FormatSessionMonthKey(d.Value) == mi.Key;
            }).ToList();
        }

        // 기간 필터 (달력/DateTimePicker)
        if (_spectrumDateFrom.Checked || _spectrumDateTo.Checked)
        {
            DateTime? from = _spectrumDateFrom.Checked ? _spectrumDateFrom.Value.Date : null;
            DateTime? to = _spectrumDateTo.Checked ? _spectrumDateTo.Value.Date : null;
            files = files.Where(f =>
            {
                var d = TryGetSessionDate(f)?.Date;
                if (!d.HasValue) return false;
                if (from.HasValue && d.Value < from.Value) return false;
                if (to.HasValue && d.Value > to.Value) return false;
                return true;
            }).ToList();
        }

        var groups = files
            .Select(f => new { File = f, Date = TryGetSessionDate(f) })
            .GroupBy(x => x.Date.HasValue ? FormatSessionMonthKey(x.Date.Value) : "unknown")
            .OrderByDescending(g => g.Key)
            .ToList();

        var panels = new List<(PictureBox Pic, string FileName)>();
        int thumbWidth = Math.Max(400, _historyThumbnails.ClientSize.Width - 40);

        foreach (var grp in groups)
        {
            var sampleDate = grp.Select(x => x.Date).FirstOrDefault(d => d.HasValue);
            var monthTitle = sampleDate.HasValue
                ? FormatSessionMonthLabel(sampleDate.Value) + $"  ({grp.Count()}건)"
                : AppUiLanguage.T("날짜 미상", "Unknown date") + $"  ({grp.Count()}건)";

            var header = new Label
            {
                Text = monthTitle,
                AutoSize = false,
                Width = thumbWidth,
                Height = 28,
                Margin = new Padding(4, 12, 4, 4),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 70, 110),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(230, 236, 245)
            };
            _historyThumbnails.Controls.Add(header);
            _historyThumbnails.SetFlowBreak(header, true);

            foreach (var item in grp.OrderByDescending(x => GetSessionSortKey(x.File)))
            {
                var fileName = item.File;
                var colorHint = GetSessionColorNameCached(fileName);
                var display = GetSessionDisplayText(fileName);
                var kind = GetSessionMeasureKind(fileName);
                bool selected = false;
                int selectOrd = -1;
                for (int si = 0; si < _spectrumCompareSelection.Count; si++)
                {
                    if (string.Equals(Path.GetFileName(_spectrumCompareSelection[si]), Path.GetFileName(fileName),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        selected = true;
                        selectOrd = si + 1;
                        break;
                    }
                }

                var pnl = new Panel
                {
                    Size = new Size(140, 168),
                    Margin = new Padding(6),
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = selected
                        ? Color.FromArgb(210, 230, 255)
                        : kind == AuraComMeasureKind.Certified
                            ? Color.FromArgb(245, 248, 255)
                            : Color.White,
                    Tag = fileName
                };
                if (selected)
                    pnl.Padding = new Padding(2);

                var pic = new PictureBox
                {
                    Size = new Size(128, 128),
                    Location = new Point(5, 5),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    BackColor = Color.FromArgb(8, 16, 32),
                    Cursor = Cursors.Hand
                };
                var lbl = new Label
                {
                    Text = string.IsNullOrWhiteSpace(display)
                        ? (string.IsNullOrEmpty(colorHint) ? fileName : colorHint)
                        : display,
                    AutoSize = false,
                    Size = new Size(128, 30),
                    Location = new Point(5, 134),
                    Font = new Font("Segoe UI", 7.5f),
                    ForeColor = Color.FromArgb(80, 100, 130)
                };
                pnl.Controls.Add(pic);
                pnl.Controls.Add(lbl);
                pnl.Cursor = Cursors.Hand;

                void OnOpen(string fn)
                {
                    AddToRecentSpectrum(fn);
                    OpenSessionByFileName(fn, showErrors: true);
                }
                void OnSelect(string fn) => ToggleSpectrumCompareSelection(fn);

                if (selected && selectOrd >= 1)
                {
                    var badge = new Label
                    {
                        Text = selectOrd switch { 1 => "①", 2 => "②", 3 => "③", _ => selectOrd.ToString() },
                        AutoSize = false,
                        Size = new Size(28, 28),
                        Location = new Point(8, 8),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                        ForeColor = Color.White,
                        BackColor = Color.FromArgb(50, 110, 190),
                        Cursor = Cursors.Hand
                    };
                    badge.Click += (_, _) => OnSelect(fileName);
                    badge.DoubleClick += (_, _) => OnOpen(fileName);
                    pnl.Controls.Add(badge);
                    badge.BringToFront();
                }

                pnl.Click += (_, _) => OnSelect(fileName);
                pic.Click += (_, _) => OnSelect(fileName);
                lbl.Click += (_, _) => OnSelect(fileName);
                pnl.DoubleClick += (_, _) => OnOpen(fileName);
                pic.DoubleClick += (_, _) => OnOpen(fileName);
                lbl.DoubleClick += (_, _) => OnOpen(fileName);

                _historyThumbnails.Controls.Add(pnl);
                panels.Add((pic, fileName));
            }

            // 월 그룹 줄바꿈
            if (_historyThumbnails.Controls.Count > 0)
            {
                var last = _historyThumbnails.Controls[_historyThumbnails.Controls.Count - 1];
                _historyThumbnails.SetFlowBreak(last, true);
            }
        }

        _historyThumbnails.Controls.Add(new Label
        {
            Text = filterIdx switch
            {
                1 => $"일반측정 {files.Count}건",
                2 => $"인증측정 {files.Count}건",
                _ => $"종합측정 {files.Count}건"
            } + AppUiLanguage.T(" · 월별 최신순", " · newest by month"),
            AutoSize = true,
            Padding = new Padding(8),
            ForeColor = Color.Gray
        });

        UpdateSpectrumCompareBar();
        _historyThumbnails.ResumeLayout(true);

        var dataDir = _dataDirectory;
        var cacheSnapshot = new Dictionary<string, string>(_sessionPathCache, StringComparer.OrdinalIgnoreCase);
        Task.Run(() =>
        {
            foreach (var item in panels)
            {
                if (loadVersion != _historyLoadVersion) return;

                string? path = null;
                if (cacheSnapshot.TryGetValue(item.FileName, out var c) && File.Exists(c))
                    path = c;
                else
                {
                    var direct = Path.Combine(dataDir!, item.FileName);
                    if (File.Exists(direct)) path = direct;
                    else
                    {
                        try
                        {
                            var nameOnly = Path.GetFileName(item.FileName);
                            foreach (var full in Directory.EnumerateFiles(dataDir!, nameOnly, SearchOption.AllDirectories))
                            {
                                if (string.Equals(Path.GetFileName(full), nameOnly, StringComparison.OrdinalIgnoreCase))
                                {
                                    path = full;
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                }

                if (path == null) continue;
                Bitmap? thumb = null;
                try { thumb = CreateThumbnail(path, 128); }
                catch { continue; }
                if (thumb == null) continue;

                var pathLocal = path;
                var thumbLocal = thumb;
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (loadVersion != _historyLoadVersion)
                        {
                            thumbLocal.Dispose();
                            return;
                        }
                        _sessionPathCache[item.FileName] = pathLocal;
                        var old = item.Pic.Image;
                        item.Pic.Image = thumbLocal;
                        item.Pic.Cursor = Cursors.Hand;
                        old?.Dispose();
                    }));
                }
                catch
                {
                    thumbLocal.Dispose();
                }
            }
        });
    }

    private static Bitmap? CreateThumbnail(string path, int maxSize)
    {
        // Stream + no-validate is much faster than Image.FromFile on large JPEGs
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var src = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
        int w = src.Width, h = src.Height;
        if (w <= 0 || h <= 0) return null;
        double scale = Math.Min((double)maxSize / w, (double)maxSize / h);
        int tw = Math.Max(1, (int)(w * scale));
        int th = Math.Max(1, (int)(h * scale));
        var bmp = new Bitmap(tw, th, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighSpeed;
        g.DrawImage(src, 0, 0, tw, th);
        return bmp;
    }

    private void SessionListOnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_startupDone || _suppressSessionListOpen || _dataDirectory is null) return;
        if (_sessionList.SelectedItem is not string selectedName) return;

        AddToRecentSpectrum(selectedName);
        OpenSessionByFileName(selectedName, showErrors: false);
        LoadCustomerForSession(selectedName);
    }

    /// <summary>
    /// 선택한 세션에 해당하는 고객 정보를 DB 또는 prefix 매핑으로 UI에 적용.
    /// 네비게이터에서 고른 회원(아이디)에 이후 측정이 붙도록 CustNu/Prefix를 유지합니다.
    /// </summary>
    private void LoadCustomerForSession(string selectedSessionName)
    {
        _currentCustomerNu = null;
        _boundCustomerPrefix = GetFilePrefix(selectedSessionName);

        if (!string.IsNullOrEmpty(selectedSessionName) &&
            _sessionToCustomerIndex.TryGetValue(selectedSessionName, out var custIndex))
        {
            _currentCustomerNu = custIndex;
        }
        else
        {
            _currentCustomerNu = TryGetCustNuForFileName(selectedSessionName)
                ?? FindCustNuByPrefix(_boundCustomerPrefix);
        }

        if (_currentCustomerNu.HasValue)
        {
            var info = TryLoadCustomerFromDatabase(_currentCustomerNu.Value);
            if (info != null && !string.IsNullOrWhiteSpace(info.Name) &&
                !info.Name.StartsWith("J000", StringComparison.OrdinalIgnoreCase))
            {
                ApplyCustomerToUI(info);
                return;
            }
        }

        // DB에 없으면 파일 prefix → 고객명/성별 (AuraCom COM02 등)
        var fromPrefix = TryBuildCustomerInfoFromPrefix(selectedSessionName);
        if (fromPrefix != null)
        {
            ApplyCustomerToUI(fromPrefix);
            return;
        }

        ApplyCustomerToUI(new CustomerInfo());
    }

    /// <summary>prefix(J000xxx 등)로 고객 INDEX 찾기.</summary>
    private int? FindCustNuByPrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return null;
        foreach (var kv in _customerToSessions)
        {
            if (kv.Value.Any(f =>
                    string.Equals(GetFilePrefix(f), prefix, StringComparison.OrdinalIgnoreCase)))
                return kv.Key;
        }
        // CustomerPrefix.txt 이름 매핑 → 캐시
        if (_customerPrefixMap.TryGetValue(prefix, out var displayName) &&
            !string.IsNullOrWhiteSpace(displayName))
        {
            foreach (var kv in _customerDisplayNameCache)
            {
                if (string.Equals(kv.Value, displayName, StringComparison.OrdinalIgnoreCase))
                    return kv.Key;
            }
        }
        // J000106 → 106 (파일만 있는 TESTCOM01 등)
        return TryParsePrefixCustNu(prefix);
    }

    private CustomerInfo? TryBuildCustomerInfoFromPrefix(string? sessionFileName)
    {
        if (string.IsNullOrWhiteSpace(sessionFileName)) return null;
        var prefix = GetFilePrefix(sessionFileName);
        var name = GetPrefixDisplayName(prefix);
        if (string.IsNullOrWhiteSpace(name) ||
            string.Equals(name, prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var gender = "F";
        if (_customerGenderMap.TryGetValue(prefix, out var g) ||
            _customerGenderMap.TryGetValue(name, out g))
            gender = IsMaleGender(g) ? "M" : "F";

        return new CustomerInfo
        {
            Name = name,
            Gender = gender,
            BirthDate = name switch
            {
                "COM04" => "1990-05-01",
                "COM05" => "1997-04-01",
                "COM06" => "1988-03-01",
                "COM08" => "1987-02-03",
                _ => "1988-01-01"
            }
        };
    }

    /// <summary>AURADATA.CUSTNUM/CUSTNU = CUSTOMERS.INDEX(또는 CUSTNU/CUSTNUM) 매칭 후 CUSTOMERS.NAME 표시.</summary>
    private CustomerInfo? TryLoadCustomerFromDatabase(int custNu)
    {
        if (string.IsNullOrEmpty(_dbPath)) return null;
        var connectionString = GetDbConnectionString();
        if (string.IsNullOrEmpty(connectionString)) return null;

        var info = TryLoadCustomerWithSql(connectionString, "CUSTNU", custNu);
        if (info != null && !string.IsNullOrWhiteSpace(info.Name)) return info;
        info = TryLoadCustomerWithSql(connectionString, "CUSTNUM", custNu);
        if (info != null && !string.IsNullOrWhiteSpace(info.Name)) return info;
        info = TryLoadCustomerWithSql(connectionString, "INDEX", custNu);
        if (info != null && !string.IsNullOrWhiteSpace(info.Name)) return info;
        info = TryLoadCustomerWithSql(connectionString, "CUSTNU", custNu);
        if (info != null) return info;
        info = TryLoadCustomerWithSql(connectionString, "CUSTNUM", custNu);
        if (info != null) return info;
        return TryLoadCustomerWithSql(connectionString, "INDEX", custNu);
    }

    private static CustomerInfo? TryLoadCustomerWithSql(string connectionString, string pkCol, int custNu)
    {
        // SELECT * 우선 — SEX/BIRTH 미존재 시 Jet 매개변수 오류 방지
        var sqlStar = "SELECT * FROM CUSTOMERS WHERE [" + pkCol + "] = " + custNu;
        var info = TryLoadCustomerWithSqlCore(connectionString, sqlStar, useCustName: false);
        if (info != null && !string.IsNullOrWhiteSpace(info.Name)) return info;
        var sqlAlias = "SELECT [" + pkCol + "], [NAME] AS CustName FROM CUSTOMERS WHERE [" + pkCol + "] = " + custNu;
        return TryLoadCustomerWithSqlCore(connectionString, sqlAlias, useCustName: true) ?? info;
    }

    private static CustomerInfo? TryLoadCustomerWithSqlCore(string connectionString, string sql, bool useCustName)
    {
        try
        {
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return null;
            var name = useCustName ? GetString(reader, "CustName") : GetCustomerNameFromReader(reader);
            if (string.IsNullOrWhiteSpace(name) && reader.FieldCount > 1 && !reader.IsDBNull(1))
                name = reader.GetValue(1)?.ToString()?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(name))
                name = GetCustomerNameFromReader(reader);
            var info = new CustomerInfo
            {
                Name = name ?? string.Empty,
                Gender = GetString(reader, "SEX"),
                BirthDate = GetBirthDateFromReader(reader),
                Email = GetString(reader, "EMAIL"),
                Phone = GetString(reader, "PHONE"),
                Mobile = GetString(reader, "MOBILE"),
                ZipCode = GetString(reader, "ZIPCODE"),
                Address = GetString(reader, "ADDRESS"),
                AddressDetail = GetString(reader, "ADDRESS2"),
                Country = GetString(reader, "COUNTRY"),
                Temperament = GetString(reader, "TEMPERAMENT"),
                Note = GetString(reader, "MEMO"),
                Height = GetString(reader, "HEIGHT"),
                Weight = GetString(reader, "WEIGHT"),
                BloodType = GetString(reader, "BLOODTYPE")
            };
            if (string.IsNullOrEmpty(info.AddressDetail)) info.AddressDetail = GetString(reader, "ADDRESS_DETAIL");
            if (string.IsNullOrEmpty(info.Note)) info.Note = GetString(reader, "NOTE");
            if (string.IsNullOrEmpty(info.BloodType)) info.BloodType = GetString(reader, "BLOOD");
            if (string.IsNullOrEmpty(info.Mobile)) info.Mobile = GetString(reader, "MOBILPH");
            if (string.IsNullOrEmpty(info.Country) && !string.IsNullOrEmpty(info.ZipCode))
                info.Country = info.ZipCode;
            // MEMO에 음력이 명시된 경우만 음력. 없으면(양력 표기·미설정) 양력 기본
            var memoText = info.Note ?? "";
            info.BirthIsLunar = memoText.Contains("음력", StringComparison.Ordinal) ||
                               memoText.Contains("Lunar", StringComparison.OrdinalIgnoreCase);
            // 윤달은 MEMO에 표기된 경우만
            // (ApplyCustomerToUI에서 _currentCustomerLeapMonth 로 전달)
            if (info.Gender?.Trim().StartsWith("?", StringComparison.Ordinal) == true ||
                string.Equals(info.Gender?.Trim(), "M", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(info.Gender?.Trim(), "Male", StringComparison.OrdinalIgnoreCase))
                info.Gender = "남";
            else if (string.Equals(info.Gender?.Trim(), "F", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(info.Gender?.Trim(), "Female", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(info.Gender?.Trim(), "녀", StringComparison.Ordinal) ||
                     string.Equals(info.Gender?.Trim(), "여", StringComparison.Ordinal))
                info.Gender = "녀";
            return info;
        }
        catch
        {
            return null;
        }
    }

    private static string NormalizeCalendar(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "\uBD80\uC815";
        var v = value.Trim();
        if (v.Contains("\uC74C\uB825") || v == "\uC74C\uB825(\uBD80\uC815)") return "\uC74C\uB825(\uBD80\uC815)";
        return v.Contains("\uC591\uB825") ? "\uC591\uB825" : "\uC74C\uB825";
    }

    private static string GetString(OleDbDataReader reader, string columnName)
    {
        try
        {
            var idx = GetColumnIndex(reader, columnName);
            if (idx < 0) return "";
            if (reader.IsDBNull(idx)) return "";
            var v = reader.GetValue(idx);
            return v?.ToString()?.Trim() ?? "";
        }
        catch
        {
            return "";
        }
    }

    /// <summary>BIRTH/BIRTHDAY 등에서 yyyy-MM-dd 로 정규화.</summary>
    private static string GetBirthDateFromReader(OleDbDataReader reader)
    {
        foreach (var col in new[] { "BIRTH", "BIRTHDAY", "BIRTHDATE", "Birth", "Birthday" })
        {
            try
            {
                var idx = GetColumnIndex(reader, col);
                if (idx < 0 || reader.IsDBNull(idx)) continue;
                var v = reader.GetValue(idx);
                if (v is DateTime dt)
                    return dt.ToString("yyyy-MM-dd");
                if (v is DateTimeOffset dto)
                    return dto.Date.ToString("yyyy-MM-dd");
                var raw = v?.ToString()?.Trim() ?? "";
                var normalized = NormalizeBirthDateString(raw);
                if (!string.IsNullOrEmpty(normalized))
                    return normalized;
            }
            catch { }
        }
        return "";
    }

    /// <summary>Access/UI 생년월일 문자열을 yyyy-MM-dd 로 맞춤.</summary>
    private static string? NormalizeBirthDateString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();

        // 이미 yyyy-MM-dd
        if (DateTime.TryParseExact(s, new[] { "yyyy-MM-dd", "yyyy/MM/dd", "yyyy.MM.dd" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var exact))
            return exact.ToString("yyyy-MM-dd");

        // yyyyMMdd
        if (s.Length >= 8 && s.Length <= 14)
        {
            var digits = new string(s.Where(char.IsDigit).ToArray());
            if (digits.Length >= 8 &&
                DateTime.TryParseExact(digits.AsSpan(0, 8), "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var compact))
                return compact.ToString("yyyy-MM-dd");
        }

        // 일반 파싱 (로컬/불변)
        if (DateTime.TryParse(s, System.Globalization.CultureInfo.CurrentCulture,
                System.Globalization.DateTimeStyles.AllowWhiteSpaces, out var local))
            return local.ToString("yyyy-MM-dd");
        if (DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AllowWhiteSpaces, out var inv))
            return inv.ToString("yyyy-MM-dd");

        return null;
    }

    /// <summary>Access \ub4dc\ub9ac\ubc84\uc5d0\uc11c \uc774\ub984 \uceec\ub7fc\uc740 NAME/Name/CUSTNAME \ub4f1 \uc5ec\ub7ec \ud615\ud0dc\ub85c \ub098\ud0c0\ub0b4 \uc218 \uc788\ub3c4\ub85d \ucc3e\uc740\ub2e4.</summary>
    private static string GetCustomerNameFromReader(OleDbDataReader reader)
    {
        var candidates = new[] { "NAME", "Name", "CUSTNAME", "CustomerName", "MEMBER_NAME" };
        foreach (var col in candidates)
        {
            var s = GetString(reader, col);
            if (!string.IsNullOrWhiteSpace(s)) return s;
        }
        for (var i = 0; i < reader.FieldCount; i++)
        {
            var name = reader.GetName(i);
            if (string.IsNullOrEmpty(name)) continue;
            if (name.IndexOf("name", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("NAME", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (reader.IsDBNull(i)) continue;
                var v = reader.GetValue(i)?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(v)) return v;
            }
        }
        return "";
    }

    /// <summary>\uB354\uD134\uC5B4 \uC774\uB984 \uB300\uC18C\uBB38\uC790 \uBB34\uC2DC \uCC3E\uAE30 (Access Name \uB4F1).</summary>
    private static int GetColumnIndex(OleDbDataReader reader, string columnName)
    {
        try
        {
            return reader.GetOrdinal(columnName);
        }
        catch
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (string.Equals(reader.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }
    }

    private void ApplyCustomerToUI(CustomerInfo info)
    {
        _customerNameText.Text = info.Name ?? "";
        _customerGenderText.Text = info.Gender ?? "";
        var birthNorm = NormalizeBirthDateString(info.BirthDate) ?? (info.BirthDate ?? "");
        info.BirthDate = birthNorm;
        _customerBirthText.Text = birthNorm;
        _customerEmailText.Text = info.Email ?? "";
        _currentCustomerBirthIsLunar = info.BirthIsLunar;
        var memo = info.Note ?? "";
        _currentCustomerLeapMonth = memo.Contains("윤달", StringComparison.Ordinal) ||
                                    memo.Contains("Leap", StringComparison.OrdinalIgnoreCase);
        var phoneDisplay = info.Phone ?? "";
        if (!string.IsNullOrWhiteSpace(info.Mobile))
            phoneDisplay = string.IsNullOrEmpty(phoneDisplay) ? info.Mobile : $"{phoneDisplay}  /  {info.Mobile}";
        _customerPhoneText.Text = phoneDisplay;
        RefreshCpaDashboard(info);
        try { RefreshAnalysisSessionCompare(); } catch { }
    }

    private CustomerInfo GetCustomerFromUI()
    {
        var info = new CustomerInfo
        {
            Name = _customerNameText.Text.Trim(),
            Gender = _customerGenderText.Text.Trim(),
            BirthDate = _customerBirthText.Text.Trim(),
            BirthIsLunar = _currentCustomerBirthIsLunar,
            Email = _customerEmailText.Text.Trim(),
            Phone = _customerPhoneText.Text.Trim(),
        };
        return info;
    }

    private void BtnCustomerSaveOnClick(object? sender, EventArgs e)
    {
        // AuraCom: 미저장 측정이 있으면 고객정보와 함께 세션 저장
        if (_pendingMeasure != null)
        {
            SavePendingMeasureWithCustomer();
            return;
        }

        MessageBox.Show(this, AuraComUiMessages.ThereIsNoDataToSave, "Save",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private bool TryUpdateCustomerInDatabase(int custNu, CustomerInfo info)
    {
        var connectionString = GetDbConnectionString();
        if (string.IsNullOrEmpty(connectionString)) return false;
        try
        {
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            return TryUpdateCustomerRow(conn, custNu, info);
        }
        catch (Exception ex)
        {
            LogDbError("TryUpdateCustomerInDatabase: " + ex.Message);
            return false;
        }
    }

    /// <summary>측정 저장 시 이름만 맞춤 (전체 UPDATE는 스키마/빈값 때문에 실패하기 쉬움).</summary>
    private bool TryUpdateCustomerNameOnly(int custNu, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return true;
        var connectionString = GetDbConnectionString();
        if (string.IsNullOrEmpty(connectionString)) return false;
        try
        {
            var pkCol = GetCustomersPkColumnName();
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE CUSTOMERS SET [NAME]=" + Esc(name.Trim()) + " WHERE [" + pkCol + "]=" + custNu;
            cmd.ExecuteNonQuery();
            _customerDisplayNameCache[custNu] = name.Trim();
            return true;
        }
        catch (Exception ex)
        {
            LogDbError("TryUpdateCustomerNameOnly: " + ex.Message);
            return false;
        }
    }

    /// <summary>OleDb ? 문자 바인딩 오류 방지: ? 는 매개변수로 인식되어 여분되는 ? 는 수정.</summary>
    private static string Esc(object? s)
    {
        var t = (s?.ToString() ?? "").Replace("'", "''").Replace("?", " "); // OleDb ? = 매개변수 패닉
        return "'" + t + "'";
    }

    /// <summary>CUSTOMERS 안전 UPDATE — 편집 가능 컬럼만. PK/STATE/REGDAY 등은 건드리지 않음.</summary>
    private static bool TryUpdateCustomerRow(OleDbConnection conn, int custNu, CustomerInfo info)
    {
        try
        {
            var phone = (info.Phone ?? "").Trim();
            if (!string.IsNullOrEmpty(info.Mobile?.Trim()))
                phone = string.IsNullOrEmpty(phone) ? info.Mobile.Trim() : phone + " / " + info.Mobile.Trim();
            var memo = BuildMemoForDb(info);
            var schema = conn.GetSchema("Columns", new[] { null, null, "CUSTOMERS", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            var typeKey = schema.Columns.Contains("DATA_TYPE") ? "DATA_TYPE" : "DataType";
            var valueByCol = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["NAME"] = info.Name ?? "",
                ["SEX"] = info.Gender ?? "",
                ["BIRTH"] = info.BirthDate ?? "",
                ["BIRTHDAY"] = info.BirthDate ?? "",
                ["EMAIL"] = info.Email ?? "",
                ["PHONE"] = phone,
                ["MOBILE"] = info.Mobile ?? "",
                ["MOBILPH"] = info.Mobile ?? "",
                ["COUNTRY"] = info.Country ?? "",
                ["ZIPCODE"] = info.ZipCode ?? "",
                ["ADDRESS"] = info.Address ?? "",
                ["ADDRESS2"] = info.AddressDetail ?? "",
                ["ADDRESS_DETAIL"] = info.AddressDetail ?? "",
                ["TEMPERAMENT"] = info.Temperament ?? "",
                ["MEMO"] = memo ?? "",
                ["NOTE"] = memo ?? "",
                ["SPECIALMEMO"] = memo ?? "",
                ["HEIGHT"] = info.Height ?? "",
                ["WEIGHT"] = info.Weight ?? "",
                ["BLOODTYPE"] = info.BloodType ?? "",
                ["BLOOD"] = info.BloodType ?? "",
            };

            // PK·시스템 컬럼은 UPDATE 대상에서 제외
            static bool IsProtectedCustomerColumn(string col)
            {
                var u = col.ToUpperInvariant();
                return u is "INDEX" or "CUSTNU" or "CUSTNUM" or "STATE" or "REGDAY" or "REGDATE";
            }

            var setParts = new List<string>();
            var schemaCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in schema.Rows)
            {
                var col = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(col)) continue;
                schemaCols.Add(col);
            }

            foreach (var kv in valueByCol)
            {
                if (!schemaCols.Contains(kv.Key)) continue;
                if (IsProtectedCustomerColumn(kv.Key)) continue;

                DataRow? schemaRow = null;
                foreach (DataRow row in schema.Rows)
                {
                    var c = row[colKey]?.ToString()?.Trim();
                    if (string.Equals(c, kv.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        schemaRow = row;
                        break;
                    }
                }
                if (schemaRow == null) continue;

                // 빈 생년월일은 기존 DB 값을 지우지 않음
                if ((string.Equals(kv.Key, "BIRTH", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(kv.Key, "BIRTHDAY", StringComparison.OrdinalIgnoreCase)) &&
                    string.IsNullOrWhiteSpace(kv.Value))
                    continue;

                var dbVal = ToDbValueByType(kv.Key, kv.Value, schemaRow, typeKey);
                setParts.Add("[" + kv.Key + "]=" + ToSqlLiteral(dbVal));
            }

            if (setParts.Count == 0) return true;

            var pkCol = "INDEX";
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(c)) continue;
                var cu = c.ToUpperInvariant();
                if (cu is "CUSTNU" or "CUSTNUM" or "INDEX") { pkCol = c; break; }
            }
            var sql = "UPDATE CUSTOMERS SET " + string.Join(", ", setParts) + " WHERE [" + pkCol + "]=" + custNu;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
            return true; // 0행이어도 스키마/ID 불일치일 수 있어 예외만 실패로 봄
        }
        catch (Exception ex)
        {
            LogDbError("TryUpdateCustomerRow: " + ex.Message);
            return false;
        }
    }

    private static string BuildMemoForDb(CustomerInfo info)
    {
        var memo = (info.Note ?? "").Trim();
        var extra = new List<string>();
        extra.Add(info.BirthIsLunar ? "음력" : "양력");
        if (!string.IsNullOrWhiteSpace(info.Country)) extra.Add("국가코드: " + info.Country);
        if (!string.IsNullOrWhiteSpace(info.Height)) extra.Add("키: " + info.Height + "cm");
        if (!string.IsNullOrWhiteSpace(info.Weight)) extra.Add("몸무게: " + info.Weight + "kg");
        if (!string.IsNullOrWhiteSpace(info.BloodType)) extra.Add("혈액형: " + info.BloodType);
        if (!string.IsNullOrWhiteSpace(info.Address)) extra.Add("주소: " + info.Address);
        if (!string.IsNullOrWhiteSpace(info.AddressDetail)) extra.Add(info.AddressDetail);
        if (extra.Count > 0)
            memo = string.IsNullOrEmpty(memo) ? string.Join(", ", extra) : memo + "\r\n" + string.Join(", ", extra);
        return memo;
    }

    private bool TryInsertCustomerInDatabase(CustomerInfo info, out int newCustNu, out string? errorMessage)
    {
        newCustNu = 0;
        errorMessage = null;
        var connectionString = GetDbConnectionString();
        if (string.IsNullOrEmpty(connectionString))
        {
            errorMessage = "DB \uC5F0\uACB0\uB97C \uC124\uC815\uD558\uC138\uC694. AuraComDB.mdb \uBC0F ACE/Jet \uD504\uB85C\uB354\uC774 \uC124\uC7A5\uB418\uC5B4 \uC788\uC74C\uC744 \uD655\uC778\uD558\uC138\uC694.";
            return false;
        }
        try
        {
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            if (TryInsertCustomerSimple(conn, info, out newCustNu, out errorMessage))
                return true;
            return false;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    /// <summary>CUSTOMERS INSERT: 스키마 DATA_TYPE에 맞춰 값 변환 (HEIGHT/WEIGHT=Int16 등).</summary>
    private static bool TryInsertCustomerSimple(OleDbConnection conn, CustomerInfo info, out int newCustNu, out string? errorMessage)
    {
        newCustNu = 0;
        errorMessage = null;
        var phone = (info.Phone ?? "").Trim();
        if (!string.IsNullOrEmpty(info.Mobile?.Trim()))
            phone = string.IsNullOrEmpty(phone) ? info.Mobile.Trim() : phone + " / " + info.Mobile.Trim();
        var memo = BuildMemoForDb(info);
        // AuraCom DB STATE 값: Nor. / Delete
        const string stateNormal = "Nor.";

        try
        {
            var schema = conn.GetSchema("Columns", new[] { null, null, "CUSTOMERS", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            var typeKey = schema.Columns.Contains("DATA_TYPE") ? "DATA_TYPE" : "DataType";

            var colType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var colNames = new List<string>();
            string? pkCol = null;
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(c)) continue;
                colNames.Add(c);
                try { colType[c] = Convert.ToInt32(row[typeKey]); } catch { colType[c] = 130; }
                var cu = c.ToUpperInvariant();
                if ((cu == "CUSTNU" || cu == "CUSTNUM" || cu == "INDEX") && pkCol == null)
                    pkCol = c;
            }

            int nextCustNu = 1;
            if (!string.IsNullOrEmpty(pkCol))
            {
                try
                {
                    using (var cmdMax = new OleDbCommand("SELECT MAX([" + pkCol + "]) FROM [CUSTOMERS]", conn))
                    {
                        using (var r = cmdMax.ExecuteReader(System.Data.CommandBehavior.SingleResult))
                        {
                            if (r.Read() && !r.IsDBNull(0))
                                nextCustNu = Convert.ToInt32(r.GetValue(0)) + 1;
                        }
                    }
                }
                catch (Exception exMax)
                {
                    LogDbError("SELECT MAX(" + pkCol + ") 오류: " + exMax.Message);
                }
            }

            DateTime? birth = null;
            if (!string.IsNullOrWhiteSpace(info.BirthDate) &&
                DateTime.TryParse(info.BirthDate.Trim(), out var bd))
                birth = bd.Date;

            // 원본 문자열/객체 — 타입 변환은 아래에서 일괄 처리
            var rawByCol = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["CUSTNU"] = nextCustNu,
                ["CUSTNUM"] = nextCustNu,
                ["INDEX"] = nextCustNu,
                ["NAME"] = info.Name ?? "",
                ["SEX"] = info.Gender ?? "",
                ["BIRTH"] = birth,
                ["BIRTHDAY"] = birth,
                ["PHONE"] = string.IsNullOrWhiteSpace(info.Mobile) ? phone : info.Mobile.Trim(),
                ["MOBILE"] = info.Mobile ?? "",
                ["MOBILPH"] = info.Mobile ?? "",
                ["EMAIL"] = info.Email ?? "",
                ["COUNTRY"] = info.Country ?? "",
                ["ZIPCODE"] = info.ZipCode ?? "",
                ["ADDRESS"] = info.Address ?? "",
                ["ADDRESS2"] = info.AddressDetail ?? "",
                ["ADDRESS_DETAIL"] = info.AddressDetail ?? "",
                ["HEIGHT"] = info.Height,
                ["WEIGHT"] = info.Weight,
                ["BLOODTYPE"] = info.BloodType ?? "",
                ["BLOOD"] = info.BloodType ?? "",
                ["MEMO"] = memo ?? "",
                ["NOTE"] = memo ?? "",
                ["SPECIALMEMO"] = memo ?? "",
                ["STATE"] = stateNormal,
                ["REGDAY"] = DateTime.Now.Date,
            };

            var insertCols = new List<string>();
            var parameters = new List<object>();
            foreach (var col in colNames)
            {
                if (!rawByCol.TryGetValue(col, out var raw)) continue;
                int dt = colType.TryGetValue(col, out var t) ? t : 130;
                var converted = CoerceForOleDb(col, raw, dt);
                insertCols.Add("[" + col + "]");
                parameters.Add(converted);
            }
            if (insertCols.Count == 0)
            {
                errorMessage = "CUSTOMERS 테이블에 사용 가능한 컬럼이 없습니다.";
                return false;
            }

            var placeholders = string.Join(",", parameters.Select(_ => "?"));
            var sql = "INSERT INTO CUSTOMERS (" + string.Join(",", insertCols) + ") VALUES (" + placeholders + ")";
            LogDbError("INSERT 시도 컬럼: " + string.Join(",", insertCols) +
                       "\r\n값타입: " + string.Join(", ", parameters.Select(p => p == DBNull.Value ? "null" : p.GetType().Name)));
            using (var cmd = new OleDbCommand(sql, conn))
            {
                cmd.Parameters.Clear();
                foreach (var p in parameters)
                {
                    if (p is DateTime)
                        cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = p });
                    else if (p is short)
                        cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.SmallInt, Value = p });
                    else if (p is int)
                        cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = p });
                    else if (p is decimal or double or float)
                        cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Double, Value = Convert.ToDouble(p) });
                    else
                        cmd.Parameters.AddWithValue("?", p ?? DBNull.Value);
                }
                cmd.ExecuteNonQuery();
            }
            newCustNu = nextCustNu;
            return true;
        }
        catch (Exception ex)
        {
            var detail = ex.Message;
            if (ex is System.Data.OleDb.OleDbException oleEx)
            {
                var errLines = new List<string>();
                foreach (System.Data.OleDb.OleDbError err in oleEx.Errors)
                    errLines.Add($"[OleDb] {err.NativeError} {err.Source}: {err.Message}");
                detail = string.Join("\r\n", errLines);
                LogDbError("OleDb 오류:\r\n" + detail + "\r\nStackTrace:\r\n" + (ex.StackTrace ?? ""));
            }
            else
            {
                LogDbError("Exception: " + ex.Message + "\r\nStackTrace:\r\n" + (ex.StackTrace ?? ""));
            }
            errorMessage = ex.Message + "\r\n\r\n(상세 내용은 프로그램 폴더의 AuraComNext_error.log 파일을 참조하세요.)";
            return false;
        }
    }

    /// <summary>
    /// Jet DATA_TYPE: 2=SmallInt, 3=Integer, 4=Single, 5=Double, 6=Currency, 7=Date, 11=Boolean, 130=WChar.
    /// </summary>
    private static object CoerceForOleDb(string colName, object? raw, int dataType)
    {
        var col = colName.ToUpperInvariant();

        // 날짜
        if (dataType == 7 || col is "BIRTH" or "BIRTHDAY" or "REGDAY")
        {
            if (raw is DateTime dt) return dt.Date;
            if (raw is string s && DateTime.TryParse(s, out var d)) return d.Date;
            return DBNull.Value;
        }

        // 정수 (HEIGHT/WEIGHT=SmallInt=2, INDEX=3)
        if (dataType is 2 or 3 || col is "HEIGHT" or "WEIGHT" or "INDEX" or "CUSTNU" or "CUSTNUM")
        {
            if (raw is short or int or long)
            {
                if (dataType == 2) return Convert.ToInt16(raw);
                return Convert.ToInt32(raw);
            }
            var s = raw?.ToString()?.Trim() ?? "";
            if (string.IsNullOrEmpty(s)) return DBNull.Value;
            if (int.TryParse(s, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var n))
            {
                if (dataType == 2)
                    return (short)Math.Clamp(n, short.MinValue, short.MaxValue);
                return n;
            }
            return DBNull.Value;
        }

        // 실수
        if (dataType is 4 or 5 or 6)
        {
            var s = raw?.ToString()?.Trim() ?? "";
            if (string.IsNullOrEmpty(s)) return DBNull.Value;
            if (double.TryParse(s, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var d))
                return d;
            return DBNull.Value;
        }

        // 문자열
        if (raw == null || raw == DBNull.Value) return "";
        return raw.ToString() ?? "";
    }

    private static void LogDbError(string message)
    {
        try
        {
            var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AuraComNext_error.log");
            File.AppendAllText(logPath, "---\r\n[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "]\r\n" + message + "\r\n\r\n");
        }
        catch { /* ignore */ }
    }

    private static string ToSqlLiteralDate(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "#1900-01-01#";
        if (DateTime.TryParse(s.Trim(), out var d)) return "#" + d.ToString("yyyy-MM-dd") + "#";
        return "#1900-01-01#";
    }

    private static string EscNum(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "0";
        if (decimal.TryParse(s.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var n)) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return "0";
    }

    /// <summary>Access INSERT/UPDATE용 리터럴. 숫자 빈값은 NULL.</summary>
    private static string ToSqlLiteral(object? val)
    {
        if (val == null || val == DBNull.Value) return "NULL";
        if (val is DateTime dt) return "#" + dt.ToString("yyyy-MM-dd") + "#";
        if (val is decimal d) return d.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (val is double dbl) return dbl.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (val is float fl) return fl.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (val is int i) return i.ToString();
        if (val is short sh) return sh.ToString();
        if (val is long l) return l.ToString();
        var s = (val.ToString() ?? "").Replace("'", "''");
        return "'" + s + "'";
    }

    /// <summary>Access/Jet: 스키마 타입에 맞게 변환. HEIGHT/WEIGHT=Int16.</summary>
    private static object ToDbValueByType(string colName, string strVal, DataRow schemaRow, string typeKey)
    {
        int dataType = 0;
        try
        {
            var v = schemaRow[typeKey];
            if (v != null && v != DBNull.Value)
                dataType = Convert.ToInt32(v);
        }
        catch { }
        return CoerceForOleDb(colName, strVal, dataType);
    }

    private static object DbValue(string? s)
    {
        return string.IsNullOrEmpty(s) ? (object)"" : s;
    }

    private void UpdateSessionHeaderLabel(string fileName)
    {
        if (_sessionHeaderLabel == null) return;
        _sessionHeaderLabel.Text = GetSessionHeaderText(fileName);
    }

    private void UpdateAuraDisplay(string auraImagePath, bool analyze = true)
    {
        try
        {
            ShowMeasureContent();
            var fileName = Path.GetFileName(auraImagePath) ?? "";

            // 오라컴과 동일: Data JPEG를 그대로 표시. ADATA로 다시 그리지 않음.
            // 단, 웹캠 블랙으로 저장된 세션만 ADATA로 InitPic 복구.
            var auraComPath = AuraComAuraRenderer.ResolveAuraComOriginalPath(fileName);
            if (!string.IsNullOrEmpty(auraComPath))
                auraImagePath = auraComPath;
            else
                TryRerenderSessionImageFromAData(auraImagePath, fileName);

            _currentAuraImagePath = auraImagePath;
            UpdateSessionHeaderLabel(fileName);

            int imgVer = ++_imageLoadVersion;
            _imageView.ImageLocation = null;
            var oldImage = _imageView.Image;
            _imageView.Image = null;
            oldImage?.Dispose();
            _hintLabel.Text = "Loading: " + fileName;

            var pathCopy = auraImagePath;
            var sessionColor = GetSessionColorNameCached(fileName);
            Task.Run(() =>
            {
                Bitmap? bmp = null;
                try
                {
                    bmp = LoadDisplayBitmap(pathCopy, maxEdge: 1280);
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (imgVer != _imageLoadVersion) return;
                        _hintLabel.Text = "Image error: " + ex.Message;
                    }));
                    return;
                }

                BeginInvoke(new Action(() =>
                {
                    if (imgVer != _imageLoadVersion)
                    {
                        bmp?.Dispose();
                        return;
                    }
                    var prev = _imageView.Image;
                    _imageView.Image = bmp;
                    prev?.Dispose();
                    _hintLabel.Text = BrandConfig.GetFooterText();

                    // 센서 COLOR가 있으면 Warm/Cool은 라벨 기준으로 (이미지 픽셀 분석 금지)
                    if (!string.IsNullOrWhiteSpace(sessionColor))
                        ApplySessionColorStatsToUi(fileName, sessionColor);
                }));
            });

            // 이미지 픽셀 분석으로 Warm/Cool·색을 덮지 않음 (센서 COLOR 우선)
            if (!string.IsNullOrWhiteSpace(sessionColor))
                return;

            if (!analyze || !File.Exists(auraImagePath))
                return;

            int ver = ++_analyzeVersion;
            Task.Run(() =>
            {
                try
                {
                    var result = AuraComColorAnalyzer.AnalyzeFile(pathCopy);
                    BeginInvoke(new Action(() =>
                    {
                        if (ver != _analyzeVersion) return;
                        ApplyAnalysisResultToUi(result, pathCopy);
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (ver != _analyzeVersion) return;
                        _colorSummaryLabel.Text = "Analyze error: " + ex.Message;
                    }));
                }
            });
        }
        catch (Exception ex)
        {
            _hintLabel.Text = "Image error: " + ex.Message;
        }
    }

    /// <summary>오라컴과 동일하게 Data JPEG를 그대로 쓰므로 ADATA 재렌더는 하지 않음.</summary>
    /// <summary>
    /// 저장된 JPEG가 거의 검정(웹캠 블랙 프레임 등)이고 .adata가 있으면
    /// 오라컴 InitPic과 같이 COLOR+ADATA로 아우라 뱅크에서 다시 그려 덮어씀.
    /// </summary>
    private void TryRerenderSessionImageFromAData(string auraImagePath, string fileName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(auraImagePath) || !File.Exists(auraImagePath))
                return;
            // 오라컴 원본 라이브러리 세션은 건드리지 않음
            if (AuraComAuraRenderer.IsAuraComOriginalSession(fileName))
                return;

            var aData = TryLoadSessionADataBytes(fileName);
            if (aData is not { Length: >= 50 })
            {
                var side = auraImagePath + ".adata";
                if (File.Exists(side))
                    aData = AuraComColorFromAData.ParseADataHex(File.ReadAllText(side).Trim());
            }
            if (aData is not { Length: >= 50 }) return;

            using (var probe = LoadDisplayBitmap(auraImagePath, maxEdge: 320))
            {
                if (!AuraComMeasureImage.IsNearlyBlank(probe))
                    return;
            }

            int color = AuraComColorFromAData.EstimateColor(aData);
            using var bmp = AuraComMeasureImage.RenderAuraFromSensor(color, aData);
            if (AuraComMeasureImage.IsNearlyBlank(bmp)) return;
            if (!AuraComMeasureImage.SaveCapturedFrame(auraImagePath, bmp, out _))
                return;
        }
        catch
        {
            // 표시용 복구 — 실패해도 세션 로드는 계속
        }
    }

    private void ApplySessionColorStatsToUi(string fileName, string colorName)
    {
        GetWarmCoolNeutralForColor(colorName, out var warm, out var cool, out var neutral);
        int energy = _energyBySession.TryGetValue(fileName, out var e) ? e : 50;
        _colorSummaryLabel.Text =
            $"Color\n- Warm: {warm:0}%\n- Cool: {cool:0}%\n- Neutral: {neutral:0}%\n- Session: {colorName}";
        _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
        _energyLabel.Text = $"Energy ({energy} / 100)";
        UpdateMeasureCharts(energy, warm, cool, neutral, fileName);
        _interpretationLabel.Text =
            $"Color\r\n- Session color: {colorName}\r\n- Energy: {energy}/100";
    }

    /// <summary>UI 표시용으로만 축소 로드. 원본 해상도 Bitmap은 할당하지 않음.</summary>
    private static Bitmap LoadDisplayBitmap(string path, int maxEdge)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var src = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
        int w = src.Width, h = src.Height;
        if (w <= 0 || h <= 0)
            throw new InvalidOperationException("Invalid image size");

        double scale = Math.Min(1.0, Math.Min((double)maxEdge / w, (double)maxEdge / h));
        int tw = Math.Max(1, (int)(w * scale));
        int th = Math.Max(1, (int)(h * scale));
        var bmp = new Bitmap(tw, th, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighSpeed;
        g.DrawImage(src, 0, 0, tw, th);
        return bmp;
    }

    private void ApplyAnalysisResultToUi(AuraComColorAnalyzer.AnalysisResult result, string imagePath)
    {
        double warmPct = result.WarmPct;
        double coolPct = result.CoolPct;
        double neutralPct = result.NeutralPct;
        int energy = result.Energy;
        string colorName = result.ColorName;

        var name = Path.GetFileName(imagePath) ?? "";
        // 센서·SessionDisplay에 이미 색이 있으면 이미지 분석으로 덮어쓰지 않음
        // (색 템플릿 JPEG를 분석하면 항상 같은 색으로 고정되는 문제)
        bool hasSensorColor = false;
        if (!string.IsNullOrEmpty(name))
        {
            if (_sessionDisplayMap.TryGetValue(name, out var disp) && !string.IsNullOrWhiteSpace(disp.Color))
            {
                colorName = disp.Color;
                hasSensorColor = true;
            }
            else if (_sessionAnalyzedColor.TryGetValue(name, out var existing) && !string.IsNullOrWhiteSpace(existing))
            {
                colorName = existing;
                hasSensorColor = true;
            }

            if (!hasSensorColor)
            {
                _sessionAnalyzedColor[name] = colorName;
                _sessionColorValue[name] = result.ColorValue;
            }
            if (!_energyBySession.ContainsKey(name))
                _energyBySession[name] = energy;
            else
                energy = _energyBySession[name];
        }

        // Resolved session color = AuraCom authoritative value when known, else analyzer.
        var shownColor = !string.IsNullOrEmpty(name) ? GetSessionColorNameCached(name) : "";
        if (string.IsNullOrWhiteSpace(shownColor)) shownColor = colorName;

        // 센서 COLOR가 있으면 Warm/Cool도 라벨 기준 (보라색 JPEG 픽셀 분석으로 Cool 100% 되는 오류 방지)
        if (hasSensorColor || !string.IsNullOrWhiteSpace(shownColor))
        {
            GetWarmCoolNeutralForColor(shownColor, out warmPct, out coolPct, out neutralPct);
        }

        _colorSummaryLabel.Text =
            $"Color\n- Warm: {warmPct:0}%\n- Cool: {coolPct:0}%\n- Neutral: {neutralPct:0}%\n- Session: {shownColor}";
        _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
        _energyLabel.Text = $"Energy ({energy} / 100)";
        UpdateMeasureCharts(energy, warmPct, coolPct, neutralPct, name);
        _interpretationLabel.Text =
            $"Color\r\n- Session color: {shownColor}\r\n- Energy: {energy}/100";

        if (string.IsNullOrEmpty(name)) return;

        if (_sessionDisplayMap.TryGetValue(name, out var v))
            // Preserve AuraCom authoritative color; only fill it from the analyzer when unknown.
            _sessionDisplayMap[name] = (v.Date, v.Time, v.CustNu, string.IsNullOrWhiteSpace(v.Color) ? colorName : v.Color);
        else if (_dataDirectory != null)
        {
            var pathFile = GetSessionFilePath(name);
            if (pathFile != null)
            {
                var displayTime = File.GetLastWriteTime(pathFile).AddSeconds(AuraComFileTimeOffsetSeconds);
                _sessionDisplayMap[name] = (displayTime.ToString("yyyy-MM-dd"), displayTime.ToString("HH:mm:ss"), null, colorName);
            }
        }
        UpdateHistoryLabel();
        UpdateSessionHeaderLabel(name);
        RefreshNavigatorColorIcons();
        _recentSpectrumList.Invalidate();
    }

    /// <summary>?? ??????? ????????? ??. ???????? ????? ??? ??AuraDisplaySaturation???????????.</summary>
    private static Bitmap? LoadAuraImageWithSaturation(string path, double saturationScale)
    {
        try
        {
            using var src = new Bitmap(path);
            var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            float s = (float)Math.Clamp(saturationScale, 0.1, 2.0);
            float lr = 0.3086f, lg = 0.6094f, lb = 0.0820f;
            var m = new ColorMatrix(new[]
            {
                new float[] { lr * (1 - s) + s, lr * (1 - s), lr * (1 - s), 0, 0 },
                new float[] { lg * (1 - s), lg * (1 - s) + s, lg * (1 - s), 0, 0 },
                new float[] { lb * (1 - s), lb * (1 - s), lb * (1 - s) + s, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            });
            using var attrs = new ImageAttributes();
            attrs.SetColorMatrix(m);
            g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attrs);
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void BtnEmailReportOnClick(object? sender, EventArgs e)
    {
        try
        {
            // ?? ????????
            var to = _customerEmailText.Text.Trim();
            if (string.IsNullOrWhiteSpace(to))
            {
                MessageBox.Show(this, "\uACE0\uAC1D \uC774\uBA54\uC77C\uC774 \uC5C6\uC2B5\uB2C8\uB2E4. \uC88C\uCE21 \uACE0\uAC1D\uC815\uBCF4\uC5D0\uC11C \uC774\uBA54\uC77C\uC744 \uC785\uB825\uD574 \uC8FC\uC138\uC694.", "\uC774\uBA54\uC77C \uC804\uC1A1", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var settings = EmailSettingsManager.Load();
            if (string.IsNullOrWhiteSpace(settings.SmtpHost) ||
                string.IsNullOrWhiteSpace(settings.FromAddress))
            {
                MessageBox.Show(this, "\uC774\uBA54\uC77C \uD658\uACBD \uC124\uC815\uC774 \uBE44\uC5B4 \uC788\uC2B5\uB2C8\uB2E4.\r\n[\uC124\uC815] \u2192 [\uC774\uBA54\uC77C] \uD0C0\uBD07\uC5D0\uC11C SMTP \uC815\uBCF4\uB97C \uC785\uB825\uD574 \uC8FC\uC138\uC694.", "\uC774\uBA54\uC77C \uC804\uC1A1", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Gmail ???? SMTP ??????? ?????? ???. @ ??????? ?????? ???
            var smtpUser = string.IsNullOrWhiteSpace(settings.Username)
                ? settings.FromAddress
                : (settings.SmtpHost.Contains("gmail.com", StringComparison.OrdinalIgnoreCase) && !settings.Username.Contains('@')
                    ? settings.FromAddress
                    : settings.Username);

            // ?? ??? ???????
            var customerName = _customerNameText.Text.Trim();
            var sessionInfo = _sessionHeaderLabel?.Text ?? "";
            if (string.IsNullOrWhiteSpace(sessionInfo))
                sessionInfo = GetSessionHeaderText(Path.GetFileName(_currentAuraImagePath ?? ""));
            var colorSummary = _colorSummaryLabel.Text;
            var energySummary = $"{_energyLabel.Text} : {_energyLevelBar.Value}";
            var interpretation = _interpretationLabel.Text;

            var body = $@"
<html>
<body>
  <h2>AURIC \uC624\uB77C \uC774\uBBF8\uC9C0 \uACB0\uACFC</h2>
  <p><b>\uACE0\uAC1D\uBA85</b> {System.Net.WebUtility.HtmlEncode(customerName)}</p>
  <p><b>\uCD9C\uC601 \uC815\uB357:</b> {System.Net.WebUtility.HtmlEncode(sessionInfo)}</p>
  <hr/>
  <p><b>\uC0C9\uC0C1 \uBD84\uD3EC</b><br/>{System.Net.WebUtility.HtmlEncode(colorSummary)}</p>
  <p><b>\uC5D0\uB108\uC9C0 \uC694\uC57D</b><br/>{System.Net.WebUtility.HtmlEncode(energySummary)}</p>
  <p><b>\uD574\uC11D \uC694\uC57D</b><br/>{System.Net.WebUtility.HtmlEncode(interpretation)}</p>
  <p>\uBCC4 \uBA54\uC77C\uC740 AuraCom\uC5D0\uC11C \uBC1C\uC1A1\uB418\uC5C8\uC2B5\uB2C8\uB2E4. \uBB38\uC758\uC0AC\uD56D\uC740 \uB2F9\uB2F9\uC790\uC5D0\uAC8C \uC5F0\uB77D\uD558\uC2ED\uC2DC\uC624.</p>
</body>
</html>";

            using var msg = new System.Net.Mail.MailMessage();
            msg.From = new System.Net.Mail.MailAddress(settings.FromAddress, string.IsNullOrWhiteSpace(settings.FromDisplayName) ? settings.FromAddress : settings.FromDisplayName);
            msg.To.Add(to);
            msg.Subject = $"[AURIC] {customerName} \uC624\uB77C \uACB0\uACFC \uBC1C\uC1A1";
            msg.Body = body;
            msg.IsBodyHtml = true;

            if (!string.IsNullOrWhiteSpace(_currentAuraImagePath) && File.Exists(_currentAuraImagePath))
            {
                try
                {
                    var attach = new System.Net.Mail.Attachment(_currentAuraImagePath);
                    msg.Attachments.Add(attach);
                }
                catch { /* \uCC44\uBD80 \uC2E4\uD328 \uC2DC \uBB34\uC2DC */ }
            }

            using var client = new System.Net.Mail.SmtpClient(settings.SmtpHost, settings.SmtpPort)
            {
                EnableSsl = settings.UseSsl,
                Credentials = new System.Net.NetworkCredential(smtpUser, settings.Password)
            };

            client.Send(msg);

            MessageBox.Show(this, "\uC774\uBA54\uC77C\uC744 \uC804\uC1A1\uD588\uC2B5\uB2C8\uB2E4.", "\uC774\uBA54\uC77C \uC804\uC1A1", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "\uC774\uBA54\uC77C \uC804\uC1A1 \uC911 \uC624\uB958\uAC00 \uBC1C\uC0DD\uD588\uC2B5\uB2C8\uB2E4.\r\n" + ex.Message, "\uC774\uBA54\uC77C \uC804\uC1A1", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ----- ????? ???: ????dominant) ?????? ??????? ????? ?????? ??? ????? -----
    /// <summary>
    /// ???????: ????? ??????? ??? ?????? 0~100 ?? ??. Green ?? ?????? Green ??(67), Blue ?? ??Blue/Violet ??.
    /// </summary>
    private static int ComputeColorValueFromDistribution(double warmPct, double greenPct, double bluePct, int energy = 50)
    {
        if (warmPct >= greenPct && warmPct >= bluePct)
        {
            if (warmPct >= 66) return 8;
            if (warmPct >= 33) return 23;
            return 38;
        }
        const int energyBlueThreshold = 43;
        const int energyGreenCeiling = 32;
        if (bluePct >= 70)
        {
            if (energy >= 28 && energy < 55)
                return (bluePct >= 76) ? 98 : 67;
            if (energy >= 56) return 98;
            if (bluePct >= 72 && energy >= 48) return 98;
            return 92;
        }
        if (energy >= energyBlueThreshold) return 92;
        if (energy <= energyGreenCeiling) return 67;
        const int middleHighStart = 38;
        const double greenBlueMargin = 6;
        if (energy >= middleHighStart)
            return (greenPct >= bluePct) ? 67 : 92;
        if (greenPct >= bluePct - greenBlueMargin) return 67;
        return 92;
    }

    /// <summary>
    /// 세션 색 이름. UI(네비/최근스펙트럼 그리기)에서는 캐시·DB만 사용.
    /// 이미지 분석은 세션을 열 때 또는 백그라운드 미리계산에서만 수행.
    /// </summary>
    private string GetSessionColorName(string fileName) => GetSessionColorNameCached(fileName);

    private string GetSessionColorNameCached(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return "";
        var shortName = Path.GetFileName(fileName) ?? fileName;

        // 1) AuraCom authoritative color (SessionDisplay = colors read directly from AuraCom's
        //    own navigator / stored measurement). AuraCom derives the session color from the
        //    sensor measurement (AURADATA.COLOR in its DB), NOT from the rendered image, so the
        //    image analyzer can only approximate. When AuraCom's value is known, it wins.
        if (_sessionDisplayMap.TryGetValue(fileName, out var disp) && !string.IsNullOrWhiteSpace(disp.Color))
            return disp.Color;
        if (!string.IsNullOrEmpty(shortName) &&
            _sessionDisplayMap.TryGetValue(shortName, out disp) && !string.IsNullOrWhiteSpace(disp.Color))
            return disp.Color;

        // 2) Analyzer result (image-based fallback when AuraCom value is unknown)
        if (_sessionAnalyzedColor.TryGetValue(fileName, out var analyzed) && !string.IsNullOrWhiteSpace(analyzed))
            return analyzed;
        if (!string.IsNullOrEmpty(shortName) &&
            _sessionAnalyzedColor.TryGetValue(shortName, out analyzed) &&
            !string.IsNullOrWhiteSpace(analyzed))
            return analyzed;

        // 3) Numeric color value from analyzer
        if (_sessionColorValue.TryGetValue(fileName, out var colorVal) ||
            (!string.IsNullOrEmpty(shortName) && _sessionColorValue.TryGetValue(shortName, out colorVal)))
            return AuraComColorMapping.ValueToColorName(colorVal);

        return "";
    }

    /// <summary>백그라운드에서 Data 세션 색을 미리 계산한 뒤 네비게이터 아이콘을 갱신.</summary>
    private void StartBackgroundColorPrecompute()
    {
        var files = new List<string>();
        foreach (var item in _sessionList.Items)
        {
            if (item is string fn && IsSessionFileName(fn) && !_sessionAnalyzedColor.ContainsKey(fn))
                files.Add(fn);
        }
        if (files.Count == 0) return;

        // Analyze current sample set (test03/04/COM01–COM05); keep a safety cap
        const int maxPrecompute = 80;
        if (files.Count > maxPrecompute)
            files = files.Take(maxPrecompute).ToList();

        var dataDir = _dataDirectory;
        Task.Run(() =>
        {
            var pending = new Dictionary<string, (string ColorName, int ColorValue, int Energy, string Path)>(StringComparer.OrdinalIgnoreCase);
            foreach (var fn in files)
            {
                try
                {
                    string? path = null;
                    if (_sessionPathCache.TryGetValue(fn, out var cached) && File.Exists(cached))
                        path = cached;
                    else if (!string.IsNullOrEmpty(dataDir))
                    {
                        var direct = Path.Combine(dataDir, fn);
                        if (File.Exists(direct)) path = direct;
                        else
                        {
                            try
                            {
                                path = Directory.EnumerateFiles(dataDir, Path.GetFileName(fn), SearchOption.AllDirectories).FirstOrDefault();
                            }
                            catch { }
                        }
                    }
                    if (path == null || !File.Exists(path)) continue;
                    var result = AuraComColorAnalyzer.AnalyzeFile(path);
                    pending[fn] = (result.ColorName, result.ColorValue, result.Energy, path);
                }
                catch { /* skip bad files */ }
            }

            if (pending.Count == 0 || IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                try
                {
                    foreach (var kv in pending)
                    {
                        // SessionDisplay(센서 색)가 있으면 이미지 분석으로 덮지 않음
                        if (_sessionDisplayMap.TryGetValue(kv.Key, out var disp) &&
                            !string.IsNullOrWhiteSpace(disp.Color))
                        {
                            _sessionAnalyzedColor[kv.Key] = disp.Color;
                            if (!_energyBySession.ContainsKey(kv.Key))
                                _energyBySession[kv.Key] = kv.Value.Energy;
                        }
                        else if (!_sessionAnalyzedColor.ContainsKey(kv.Key))
                        {
                            _sessionAnalyzedColor[kv.Key] = kv.Value.ColorName;
                            _sessionColorValue[kv.Key] = kv.Value.ColorValue;
                            _energyBySession[kv.Key] = kv.Value.Energy;
                        }
                        _sessionPathCache[kv.Key] = kv.Value.Path;
                    }
                    RefreshNavigatorColorIcons();
                    _recentSpectrumList.Invalidate();
                    UpdateHistoryLabel();
                }
                catch { }
            }));
        });
    }

    /// <summary>이미 만든 네비게이터 노드의 색 아이콘만 갱신 (고객 노드 표시명/성별 아이콘 유지).</summary>
    private void RefreshNavigatorColorIcons()
    {
        void Walk(TreeNodeCollection nodes)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Tag is CustomerNavTag cust)
                {
                    // Keep COM03 / gender icon — never treat customer nodes as sessions
                    var sample = n.Nodes.Count > 0 && n.Nodes[0].Tag is string sf ? sf : null;
                    var name = ResolveCustomerNodeName(sample, cust.CustNu);
                    if (!string.IsNullOrWhiteSpace(name))
                        n.Text = name;
                    var genderIdx = GetCustomerGenderImageIndex(name, sample ?? cust.Prefix, cust.CustNu);
                    n.ImageIndex = genderIdx;
                    n.SelectedImageIndex = genderIdx;
                }
                else if (n.Tag is string fileName && IsSessionFileName(fileName))
                {
                    var colorName = GetSessionColorNameCached(fileName);
                    var iconIdx = GetSessionColorImageIndex(colorName);
                    n.ImageIndex = iconIdx;
                    n.SelectedImageIndex = iconIdx;
                    var display = GetSessionDisplayText(fileName);
                    if (!string.IsNullOrEmpty(display))
                        n.Text = display;
                }
                if (n.Nodes.Count > 0)
                    Walk(n.Nodes);
            }
        }
        if (_navigatorTree.Nodes.Count > 0)
            Walk(_navigatorTree.Nodes);
        _navigatorTree.Invalidate();
    }

    /// <summary>상단 세션 헤더: Aura: 이름 성별 | 일시 | Zone</summary>
    private string GetSessionHeaderText(string fileName)
    {
        TryEnsureSessionDisplayInfo(fileName);
        var custNu = TryGetCustNuForFileName(fileName);
        var cust = ResolveCustomerNodeName(fileName, custNu);
        if (string.IsNullOrWhiteSpace(cust))
            cust = "—";
        var gender = GetCustomerGenderLetter(cust, fileName, custNu);

        string datePart = "";
        string timePart = "";
        if (_sessionDisplayMap.TryGetValue(fileName, out var v))
        {
            datePart = string.IsNullOrEmpty(v.Date) ? "" : v.Date.Replace("-", "/");
            timePart = v.Time ?? "";
        }
        var dateTime = string.Join(" ", new[] { datePart, timePart }.Where(s => !string.IsNullOrEmpty(s)));

        var color = GetSessionColorName(fileName);
        var zone = string.IsNullOrEmpty(color) ? "" : $"{color} Zone";

        var parts = new List<string> { $"Aura: {cust} {gender}" };
        if (!string.IsNullOrEmpty(dateTime)) parts.Add(dateTime);
        if (!string.IsNullOrEmpty(zone)) parts.Add(zone);
        return string.Join("  |  ", parts);
    }

    /// <summary>F/M — 내비 성별과 동일 규칙.</summary>
    private string GetCustomerGenderLetter(string? displayName, string? sampleFileName, int? custNu)
    {
        string? Resolve(string? key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            return _customerGenderMap.TryGetValue(key.Trim(), out var g) ? g : null;
        }

        var gender = Resolve(displayName);
        if (gender == null && !string.IsNullOrEmpty(sampleFileName))
            gender = Resolve(GetFilePrefix(sampleFileName));
        if (gender == null && custNu.HasValue)
            gender = Resolve("J" + custNu.Value.ToString("D6"));
        return IsMaleGender(gender) ? "M" : "F";
    }

    private void AnalyzeImageFromBitmap(Bitmap bmp, string imagePath) => AnalyzeImage(imagePath);

    private void AnalyzeImage(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath)) return;
        try
        {
            ApplyAnalysisResultToUi(AuraComColorAnalyzer.AnalyzeFile(imagePath), imagePath);
        }
        catch (Exception ex)
        {
            _colorSummaryLabel.Text = "Analyze error: " + ex.Message;
            UpdateMeasureCharts(0, 0, 0, 0);
        }
    }
    private void UpdateMeasureCharts(int energy, double warmPct, double coolPct, double neutralPct, string? sessionFileName = null)
    {
        try
        {
            float e = Math.Clamp(energy, 0, 100);
            // AuraCom Balance A~E (화면 실측 확정식)
            float[]? balanceFromAData = TryGetBalanceAtoE(sessionFileName);
            float[] balanceValues;
            if (balanceFromAData is { Length: >= 5 })
            {
                balanceValues = balanceFromAData;
                int ava = 0;
                var aData = TryLoadSessionADataBytes(sessionFileName);
                if (aData != null) ava = AuraComBalanceFromAData.EnergyAva(aData);
                if (_balanceValuesLabel != null)
                    _balanceValuesLabel.Text =
                        $"A~E: {balanceValues[0]:0} / {balanceValues[1]:0} / {balanceValues[2]:0} / {balanceValues[3]:0} / {balanceValues[4]:0}  ·  Ave {ava} (ADATA)";
            }
            else
            {
                // ADATA 없으면 기존 Warm/Cool/Neutral/Energy/Vigor (동일성 미확인 경로)
                float w = (float)Math.Clamp(warmPct, 0, 100);
                float c = (float)Math.Clamp(coolPct, 0, 100);
                float n = (float)Math.Clamp(neutralPct, 0, 100);
                float vigor = (float)(100 - Math.Abs(50 - energy));
                balanceValues = new[] { w, c, n, e, vigor };
                if (_balanceValuesLabel != null)
                    _balanceValuesLabel.Text =
                        $"A~E: {w:0}/{c:0}/{n:0}/{e:0}/{vigor:0} (fallback W/C/N — ADATA 없음)";
            }

            float vigorBar = balanceFromAData != null
                ? (float)(100 - Math.Abs(50 - energy))
                : (float)(100 - Math.Abs(50 - energy));

            var barColor = GetCurrentSessionDisplayColor();
            foreach (var panel in new[] { _energyLevelChart, _activityChart, _vigorChart, _balanceRadarChart, _balanceBarChart })
            {
                if (panel is MeasureChartPanel chart)
                    chart.AccentColor = barColor;
            }
            _energyLevelChart.SetData(energy);
            _activityChart.SetData(energy);
            _vigorChart.SetData((int)vigorBar);
            _balanceRadarChart.SetData(balanceValues);
            _balanceBarChart.SetData(balanceValues);
            _warmCoolDonut?.SetData(new[]
            {
                (float)Math.Clamp(warmPct, 0, 100),
                (float)Math.Clamp(coolPct, 0, 100),
                (float)Math.Clamp(neutralPct, 0, 100)
            });
            try
            {
                if (_holisticDashboardHost is { Visible: true })
                    RefreshHolisticDashboardFromCurrentSession();
            }
            catch { }
        }
        catch { }
    }

    /// <summary>세션 ADATA 5채널 → AuraCom Balance A~E.</summary>
    private float[]? TryGetBalanceAtoE(string? sessionFileName)
    {
        var aData = TryLoadSessionADataBytes(sessionFileName);
        if (aData is not { Length: >= 50 }) return null;
        return AuraComBalanceFromAData.BalanceAtoE(aData);
    }

    private byte[]? TryLoadSessionADataBytes(string? sessionFileName)
    {
        if (string.IsNullOrWhiteSpace(sessionFileName)) return null;
        if (sessionFileName == "__pending__" && _pendingADataForCharts is { Length: >= 50 })
            return _pendingADataForCharts;

        var name = Path.GetFileName(sessionFileName);

        // 1) sidecar .adata
        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data" })
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            var side = Path.Combine(dir, name + ".adata");
            if (!File.Exists(side))
            {
                var basePath = Path.Combine(dir, Path.GetFileNameWithoutExtension(name));
                side = basePath + ".adata";
            }
            if (File.Exists(side))
            {
                try
                {
                    var hex = File.ReadAllText(side).Trim();
                    var parsed = AuraComColorFromAData.ParseADataHex(hex);
                    if (parsed != null) return parsed;
                }
                catch { }
            }
        }

        // 2) DB AURADATA
        try
        {
            var connStr = GetDbConnectionString();
            if (string.IsNullOrEmpty(connStr)) return null;
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ADATA FROM AURADATA WHERE FILENAME='" + name.Replace("'", "''") + "' AND STATE='Nor.'";
            var o = cmd.ExecuteScalar();
            if (o == null || o == DBNull.Value) return null;
            return AuraComColorFromAData.ParseADataHex(o.ToString());
        }
        catch
        {
            return null;
        }
    }

    /// <summary>AI분석 탭 (분석대시보드 우측).</summary>
    private void BuildAiAnalysisDashboard()
    {
        _tabAiAnalysis.Controls.Clear();
        _tabAiAnalysis.Padding = new Padding(16);
        _tabAiAnalysis.AutoScroll = true;

        var title = new Label
        {
            Text = "AI 분석",
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Color.FromArgb(40, 70, 110),
            Padding = new Padding(4, 8, 0, 0)
        };
        _aiAnalysisStatusLabel = new Label
        {
            Text = "AI 분석 결과를 여기에 표시합니다. (준비 중)",
            Dock = DockStyle.Top,
            Height = 48,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(100, 120, 140),
            Padding = new Padding(4, 8, 0, 0)
        };
        _tabAiAnalysis.Controls.Add(_aiAnalysisStatusLabel);
        _tabAiAnalysis.Controls.Add(title);
    }

    /// <summary>인텔리전트분석 탭 (분석대시보드 우측).</summary>
    private void BuildIntelligentAnalysisDashboard()
    {
        _tabIntelligentAnalysis.Controls.Clear();
        _tabIntelligentAnalysis.Padding = new Padding(16);
        _tabIntelligentAnalysis.AutoScroll = true;

        var title = new Label
        {
            Text = "인텔리전트 분석",
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Color.FromArgb(40, 70, 110),
            Padding = new Padding(4, 8, 0, 0)
        };
        _intelligentAnalysisStatusLabel = new Label
        {
            Text = "인텔리전트 분석 결과를 여기에 표시합니다. (준비 중)",
            Dock = DockStyle.Top,
            Height = 48,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(100, 120, 140),
            Padding = new Padding(4, 8, 0, 0)
        };
        _tabIntelligentAnalysis.Controls.Add(_intelligentAnalysisStatusLabel);
        _tabIntelligentAnalysis.Controls.Add(title);
    }

    /// <summary>기록분석: 스펙트럼 선택 비교 보고서.</summary>
    private void BuildRecordCompareAnalysis()
    {
        _tabRecordAnalysis.Controls.Clear();
        _tabRecordAnalysis.Padding = new Padding(0);
        _tabRecordAnalysis.AutoScroll = false;
        _tabRecordAnalysis.BackColor = HolisticDashboard.DashDraw.Bg;

        _recordCompareView = new Analysis.RecordCompareAnalysisView { Dock = DockStyle.Fill };
        _tabRecordAnalysis.Controls.Add(_recordCompareView);
    }

    /// <summary>간편분석: 최근/과거 오라 비교 + CPA 종합 (홀리스틱뷰 패턴).</summary>
    private void BuildCpaAnalysisDashboard()
    {
        _tabAnalysis.Controls.Clear();
        _tabAnalysis.Padding = new Padding(0);
        _tabAnalysis.AutoScroll = false;
        _tabAnalysis.BackColor = HolisticDashboard.DashDraw.Bg;

        _analysisDashboard = new Analysis.AnalysisDashboardView { Dock = DockStyle.Fill };
        _tabAnalysis.Controls.Add(_analysisDashboard);
    }

    /// <summary>현재 고객의 최근·7일+ 과거 세션을 분석대시보드에 바인딩.</summary>
    private void RefreshAnalysisSessionCompare()
    {
        if (_analysisDashboard == null) return;

        var sessions = GetSessionsForBoundCustomer();
        if (sessions.Count == 0 && _currentCustomerNu == null && string.IsNullOrWhiteSpace(_boundCustomerPrefix))
        {
            _analysisDashboard.ClearSessions();
            return;
        }

        var dated = sessions
            .Select(f => (File: f, Dt: TryGetSessionDateTime(f)))
            .Where(x => x.Dt.HasValue)
            .OrderByDescending(x => x.Dt!.Value)
            .ToList();

        if (dated.Count == 0)
        {
            // 날짜 파싱 실패 시 정렬키만으로 최근 1건
            var fallback = sessions.OrderByDescending(GetSessionSortKey).ToList();
            if (fallback.Count == 0)
            {
                _analysisDashboard.ClearSessions();
                return;
            }
            var recentFile = fallback[0];
            var recentSnap = BuildDashboardSnapshotFromSession(recentFile);
            var recentImg = TryLoadSessionAuraImage(recentFile);
            _analysisDashboard.BindSessions(
                recentFile,
                FormatAnalysisSessionMeta(recentFile, null),
                recentImg,
                recentSnap,
                null, "", null, null,
                pastMissing: true);
            return;
        }

        var recent = dated[0];
        var cutoff = DateTime.Today.AddDays(-7);
        var past = dated.FirstOrDefault(x =>
            x.Dt!.Value.Date <= cutoff &&
            !string.Equals(x.File, recent.File, StringComparison.OrdinalIgnoreCase));

        var recentSnap2 = BuildDashboardSnapshotFromSession(recent.File);
        var recentImg2 = TryLoadSessionAuraImage(recent.File);
        bool pastMissing = string.IsNullOrEmpty(past.File);
        HolisticDashboard.HolisticDashboardModels.DashboardSnapshot? pastSnap = null;
        Image? pastImg = null;
        if (!pastMissing)
        {
            pastSnap = BuildDashboardSnapshotFromSession(past.File);
            pastImg = TryLoadSessionAuraImage(past.File);
        }

        _analysisDashboard.BindSessions(
            recent.File,
            FormatAnalysisSessionMeta(recent.File, recent.Dt),
            recentImg2,
            recentSnap2,
            pastMissing ? null : past.File,
            pastMissing ? "" : FormatAnalysisSessionMeta(past.File, past.Dt),
            pastImg,
            pastSnap,
            pastMissing);
    }

    private string FormatAnalysisSessionMeta(string fileName, DateTime? dt)
    {
        var color = GetSessionColorNameCached(fileName);
        var when = dt?.ToString("yyyy-MM-dd HH:mm:ss")
                   ?? (_sessionDisplayMap.TryGetValue(fileName, out var v)
                       ? $"{v.Date} {v.Time}"
                       : fileName);
        int energy = _energyBySession.TryGetValue(fileName, out var e) ? e : 0;
        return $"{when}\r\n색: {color}  ·  Energy: {energy}  ·  {fileName}";
    }

    private DateTime? TryGetSessionDateTime(string fileName)
    {
        var key = Path.GetFileName(fileName) ?? fileName;
        if (_sessionDisplayMap.TryGetValue(key, out var v) ||
            _sessionDisplayMap.TryGetValue(fileName, out v))
        {
            var ds = (v.Date ?? "").Trim();
            var ts = (v.Time ?? "").Trim();
            if (DateTime.TryParse($"{ds} {ts}", out var full))
                return full;
            if (DateTime.TryParse(ds, out var dOnly))
                return dOnly;
            var digits = new string(ds.Where(char.IsDigit).ToArray());
            if (digits.Length >= 8 &&
                DateTime.TryParseExact(digits.AsSpan(0, 8), "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var compact))
            {
                if (!string.IsNullOrEmpty(ts) && TimeSpan.TryParse(ts, out var tod))
                    return compact.Date + tod;
                return compact;
            }
        }

        // 파일 시간 폴백
        try
        {
            var path = GetSessionFilePath(key);
            if (path != null && File.Exists(path))
                return File.GetLastWriteTime(path);
        }
        catch { }
        return null;
    }

    private HolisticDashboard.HolisticDashboardModels.DashboardSnapshot BuildDashboardSnapshotFromSession(string fileName)
    {
        var name = Path.GetFileName(fileName) ?? fileName;
        var balance = TryGetBalanceAtoE(name);
        int energy = 63;
        if (_energyBySession.TryGetValue(name, out var e))
            energy = e;

        var snap = new HolisticDashboard.HolisticDashboardModels.DashboardSnapshot
        {
            EnergyLevel = Math.Clamp(energy, 0, 100),
            CognitiveStability = Math.Clamp(energy + 17, 0, 100),
            EmotionalStability = Math.Clamp(energy + 12, 0, 100),
            Sympathetic = Math.Clamp(55 + (100 - energy) / 4, 0, 100),
            Parasympathetic = Math.Clamp(energy - 1, 0, 100),
            Dopamine = 40,
            Serotonin = 30,
            Gaba = 10,
            Cytokines = 20,
            SessionStateText = "Session State: (Homeost Zone)",
            Biomarkers = HolisticDashboard.Components.BiomarkerCardListPanel.DefaultItems()
        };

        if (balance is { Length: >= 5 })
        {
            snap.Balance.A = balance[0];
            snap.Balance.B = balance[1];
            snap.Balance.C = balance[2];
            snap.Balance.D = balance[3];
            snap.Balance.E = balance[4];
            var aData = TryLoadSessionADataBytes(name);
            if (aData != null)
                snap.Balance.Ave = AuraComBalanceFromAData.EnergyAva(aData);
        }
        else
        {
            snap.Balance.A = 76; snap.Balance.B = 83; snap.Balance.C = 64;
            snap.Balance.D = 64; snap.Balance.E = 65; snap.Balance.Ave = 80;
        }

        var color = GetSessionColorNameCached(name);
        if (!string.IsNullOrWhiteSpace(color))
            snap.SessionStateText = $"Session State: ({color} Zone)";
        return snap;
    }

    private Image? TryLoadSessionAuraImage(string fileName)
    {
        try
        {
            var path = GetSessionFilePath(Path.GetFileName(fileName) ?? fileName);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var tmp = Image.FromStream(fs);
            return new Bitmap(tmp);
        }
        catch
        {
            return null;
        }
    }

    private void RefreshCpaDashboard(CustomerInfo? info)
    {
        if (_analysisDashboard == null) return;

        if (info != null && !string.IsNullOrWhiteSpace(info.BirthDate))
            info.BirthDate = NormalizeBirthDateString(info.BirthDate) ?? info.BirthDate;

        if (info == null || string.IsNullOrWhiteSpace(info.BirthDate))
        {
            if (info != null && !string.IsNullOrWhiteSpace(info.Name))
            {
                _analysisDashboard.BindCpa(
                    "생년월일이 없으면 CPA 분석을 할 수 없습니다. 고객 등록에서 생년월일·양/음력을 입력하세요.",
                    info.Name, "—", "—",
                    "—", "", Color.Silver,
                    "—", "", Color.Silver,
                    "—", "", Color.Silver);
            }
            else
            {
                _analysisDashboard.ClearCpa();
            }
            return;
        }

        var result = Cpa.CpaAnalyzer.AnalyzeCustomer(info, _currentCustomerLeapMonth);
        if (result == null)
        {
            _analysisDashboard.BindCpa(
                "CPA 분석 실패 — 생년월일 형식을 확인하세요. (" + info.BirthDate + ")",
                info.Name ?? "—", info.BirthDate, "—",
                "—", "", Color.Silver,
                "—", "", Color.Silver,
                "—", "", Color.Silver);
            return;
        }

        var cal = info.BirthIsLunar ? "음력" : "양력";
        var birthText =
            $"{info.BirthDate} ({cal})" +
            (info.BirthIsLunar ? $" → 양력 {result.BirthSolarText}" : $" · 음력 {result.BirthLunarText}") +
            $"  ·  {result.SexagenaryText}";

        _analysisDashboard.BindCpa(
            "CPA 결과 (고객 성명·생년월일 기준) · 종합 해석 기준",
            string.IsNullOrWhiteSpace(result.Name) ? "—" : result.Name,
            birthText,
            result.Tendency,
            result.FirstColor, result.FirstColorEn, result.FirstRgb,
            result.SecondColor, result.SecondColorEn, result.SecondRgb,
            result.ThirdColor, result.ThirdColorEn, result.ThirdRgb);
    }

    private Color GetCurrentSessionDisplayColor()
    {
        var fileName = Path.GetFileName(_currentAuraImagePath ?? "");
        var colorName = GetSessionColorName(fileName);
        return AuraComColorMapping.GetDisplayColor(colorName);
    }

    private string FormatSessionEnergyLabel(string fileName)
    {
        var cust = ResolveCustomerNodeName(fileName, TryGetCustNuForFileName(fileName));
        if (_sessionDisplayMap.TryGetValue(fileName, out var v) && !string.IsNullOrEmpty(v.Time))
            return $"{cust} {v.Time}";
        return cust;
    }

    private void UpdateHistoryLabel()
    {
        var holistic = ThemeConfig.UsesHolisticCharts();

        if (_energyBySession.Count == 0)
        {
            if (_historyCards != null)
                _historyCards.SetEntries(Array.Empty<RecentSessionEnergyPanel.Entry>());
            if (_historyLabel != null)
                _historyLabel.Text = "최근 세션 에너지: 기록 없음";
            return;
        }

        var currentFile = Path.GetFileName(_currentAuraImagePath ?? "");
        var ordered = _energyBySession
            .OrderByDescending(kv => GetSessionSortKey(kv.Key))
            .Take(5)
            .ToList();

        if (holistic && _historyCards != null)
        {
            int selected = -1;
            var entries = new List<RecentSessionEnergyPanel.Entry>();
            for (int i = 0; i < ordered.Count; i++)
            {
                var kv = ordered[i];
                var accent = AuraComColorMapping.GetDisplayColor(GetSessionColorName(kv.Key));
                entries.Add(new RecentSessionEnergyPanel.Entry(
                    FormatSessionEnergyLabel(kv.Key),
                    kv.Value,
                    accent));
                if (!string.IsNullOrEmpty(currentFile) &&
                    string.Equals(Path.GetFileName(kv.Key), currentFile, StringComparison.OrdinalIgnoreCase))
                    selected = i;
            }
            _historyCards.SetEntries(entries, selected);
        }

        if (_historyLabel != null)
        {
            var lines = ordered.Select(kv => $"- {FormatSessionEnergyLabel(kv.Key)}: {kv.Value} / 100");
            _historyLabel.Text = "최근 세션 에너지\r\n" + string.Join("\r\n", lines);
        }
    }

    // ----- ?? 8?? New, Find, Setup, Print, Aura, Self, Save, Exit (????????) -----
    /// <summary>NEW: AuraCom_English — To start new measurement (미저장 측정 있으면 확인).</summary>
    private void BtnNewOnClick(object? sender, EventArgs e)
    {
        if (_pendingMeasure != null)
        {
            var saveAsk = MessageBox.Show(
                this,
                AuraComUiMessages.SaveUnpreserved,
                AuraComUiMessages.ToStartNewMeasurement,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (saveAsk == DialogResult.Cancel) return;
            if (saveAsk == DialogResult.Yes)
            {
                SavePendingMeasureWithCustomer();
                if (_pendingMeasure != null) return; // save cancelled/failed
            }
        }

        ClearPendingMeasure();
        ApplyCustomerToUI(new CustomerInfo());
        _currentCustomerNu = null;
        _boundCustomerPrefix = null;
        _currentAuraImagePath = null;
        ShowFirstScreen();
        _hintLabel.Text = AuraComUiMessages.ToStartNewMeasurement;
        // 신규: 다음 측정부터 다시 회원등록/3선택 노출
    }

    private void BtnFindOnClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_dbPath))
        {
            MessageBox.Show(this, "데이터베이스를 설정하세요.", "고객", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 파일·prefix만 있는 고객도 CUSTOMERS에 맞춰 고객 메뉴에 보이도록 동기화
        try { EnsureSessionCustomersInDatabase(); } catch { }

        using var dlg = new SearchCustomersForm(_dbPath)
        {
            EditCustomer = TryEditCustomerByCustNu
        };
        if (dlg.ShowDialog(this) != DialogResult.OK || !dlg.SelectedCustNu.HasValue) return;
        LoadCustomerByCustNu(dlg.SelectedCustNu.Value);
    }

    /// <summary>고객검색 [수정] — 등록 정보 로드 후 보강·저장.</summary>
    private bool TryEditCustomerByCustNu(int custNu)
    {
        var info = TryLoadCustomerFromDatabase(custNu);
        if (info == null || string.IsNullOrWhiteSpace(info.Name))
        {
            info = new CustomerInfo
            {
                Name = _customerDisplayNameCache.TryGetValue(custNu, out var n) && !string.IsNullOrWhiteSpace(n)
                    ? n
                    : ResolveCustomerNodeName(null, custNu)
            };
        }

        using var f = new CustomerRegisterForm(info);
        if (f.ShowDialog(this) != DialogResult.OK || f.Result == null) return false;
        var updated = f.Result;
        if (string.IsNullOrWhiteSpace(updated.Name)) return false;

        bool ok;
        var existing = TryLoadCustomerFromDatabase(custNu);
        if (existing != null)
        {
            ok = TryUpdateCustomerInDatabase(custNu, updated);
        }
        else if (TryInsertCustomerInDatabase(updated, out var newId, out _))
        {
            custNu = newId;
            ok = true;
        }
        else
        {
            ok = false;
        }

        if (!ok)
        {
            MessageBox.Show(this,
                AppUiLanguage.T("고객 정보 저장에 실패했습니다.", "Failed to save customer information."),
                "고객", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        _currentCustomerNu = custNu;
        _customerDisplayNameCache[custNu] = updated.Name ?? "";
        ApplyCustomerToUI(updated);
        if (!_customerToSessions.ContainsKey(custNu))
            _customerToSessions[custNu] = new List<string>();
        try { LoadNavigatorTree(); } catch { }
        return true;
    }

    /// <summary>
    /// 네비·세션에만 있고 CUSTOMERS에 없는 고객을 DB에 넣어 [고객] 메뉴에 나타나게 함.
    /// </summary>
    private void EnsureSessionCustomersInDatabase()
    {
        if (string.IsNullOrEmpty(_dbPath)) return;
        var ids = _customerToSessions.Keys.ToList();
        foreach (var kv in _customerDisplayNameCache)
        {
            if (!ids.Contains(kv.Key)) ids.Add(kv.Key);
        }

        foreach (var custNu in ids)
        {
            if (custNu <= 0) continue;
            var existing = TryLoadCustomerFromDatabase(custNu);
            if (existing != null && !string.IsNullOrWhiteSpace(existing.Name)) continue;

            string name = "";
            if (_customerDisplayNameCache.TryGetValue(custNu, out var cached) && !string.IsNullOrWhiteSpace(cached))
                name = cached;
            else if (_customerToSessions.TryGetValue(custNu, out var sess) && sess.Count > 0)
                name = ResolveCustomerNodeName(sess.OrderByDescending(GetSessionSortKey).First(), custNu);
            else
                name = ResolveCustomerNodeName(null, custNu);

            if (string.IsNullOrWhiteSpace(name) ||
                name.StartsWith("J000", StringComparison.OrdinalIgnoreCase) ||
                name is "(unknown)" or "(고객 없음)")
                continue;

            // 이름만으로 이미 있으면 스킵 (중복 INSERT 방지)
            var byName = SearchCustomersByName(name.Trim());
            if (byName.Count > 0)
            {
                _customerDisplayNameCache[byName[0]] = name.Trim();
                continue;
            }

            var info = new CustomerInfo { Name = name.Trim() };
            if (_customerToSessions.TryGetValue(custNu, out var sampleList) && sampleList.Count > 0)
            {
                var fromPrefix = TryBuildCustomerInfoFromPrefix(sampleList[0]);
                if (fromPrefix != null)
                {
                    if (!string.IsNullOrWhiteSpace(fromPrefix.Name)) info.Name = fromPrefix.Name;
                    if (!string.IsNullOrWhiteSpace(fromPrefix.Gender)) info.Gender = fromPrefix.Gender;
                }
            }

            if (TryInsertCustomerInDatabase(info, out var newId, out _))
            {
                _customerDisplayNameCache[newId] = info.Name;
                if (!_customerToSessions.ContainsKey(newId) && _customerToSessions.TryGetValue(custNu, out var move))
                    _customerToSessions[newId] = move;
            }
        }
    }

    /// <summary>???? ???? ??. ??? ?????? ??.</summary>
    private void BtnSearchCustomerOnClick(object? sender, EventArgs e)
    {
        var name = _customerNameText.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "\uC774\uB984\uC744 \uC785\uB825\uD55C \uD6C4 \uAC80\uC0C9\uD558\uC2ED\uC2DC\uC624.", "\uACE0\uAC1D \uAC80\uC0C9", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (string.IsNullOrEmpty(_dbPath))
        {
            MessageBox.Show(this, "\uB370\uC774\uD130\uBCF4\uC2A4\uB97C \uC124\uC815\uD558\uC2ED\uC2DC\uC624.", "\uACE0\uAC1D \uAC80\uC0C9", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var custNuList = SearchCustomersByName(name);
        if (custNuList.Count == 0)
        {
            using var f = new CustomerRegisterForm(name);
            if (f.ShowDialog(this) == DialogResult.OK)
            {
                var info = f.Result;
                if (info is null || string.IsNullOrWhiteSpace(info.Name)) return;
                if (TryInsertCustomerInDatabase(info, out var newCustNu, out var errMsg))
                {
                    _currentCustomerNu = newCustNu;
                    _customerDisplayNameCache[newCustNu] = info.Name;
                    ApplyCustomerToUI(info);
                    _customerToSessions[newCustNu] = new List<string>();
                    LoadSessionList();
                    _customerToSessions[newCustNu] = new List<string>();
                    EnsureAllCustomersInSessionMap();
                    LoadNavigatorTree();
                    MessageBox.Show(this,
                        "고객이 등록되었습니다.\r\n[고객] 메뉴에서 검색·수정할 수 있습니다.",
                        "고객등록완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, "\uACE0\uAC1D \uB4F1\uB85D \uC2E4\uD328: " + (errMsg ?? ""), "\uACE0\uAC1D \uB4F1\uB85D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            return;
        }
        if (custNuList.Count == 1)
        {
            LoadCustomerByCustNu(custNuList[0]);
            return;
        }
        using var dlg = new SearchCustomersForm(_dbPath, name)
        {
            EditCustomer = TryEditCustomerByCustNu
        };
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedCustNu.HasValue)
            LoadCustomerByCustNu(dlg.SelectedCustNu.Value);
    }

    private void LoadCustomerByCustNu(int custNu)
    {
        _currentCustomerNu = custNu;
        var info = TryLoadCustomerFromDatabase(custNu);
        if (info != null) ApplyCustomerToUI(info);
        if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0 && _dataDirectory != null)
        {
            var firstFile = list.OrderByDescending(f => f).First();
            _boundCustomerPrefix = GetFilePrefix(firstFile);
            var path = GetSessionFilePath(firstFile);
            if (path != null)
            {
                UpdateAuraDisplay(path);
                AddToRecentSpectrum(firstFile);
                LoadCustomerForSession(firstFile);
                _mainTabs.SelectedIndex = 0;
                SelectSessionInList(firstFile);
                SelectSessionInNavigator(firstFile);
            }
        }
        else
        {
            _boundCustomerPrefix = "J" + custNu.ToString("D6");
        }
    }

    /// <summary>???? CUSTOMERS ??, CUSTNU ?? ??.</summary>
    private List<int> SearchCustomersByName(string name)
    {
        var list = new List<int>();
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return list;
        var escaped = (name ?? "").Replace("'", "''");
        try
        {
            var pkCol = GetCustomersPkColumnName();
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT [" + pkCol + "] FROM CUSTOMERS WHERE [NAME] LIKE '%" + escaped + "%'" +
                " AND ([STATE] IS NULL OR [STATE]='' OR [STATE]='Nor.' OR [STATE]='정상')";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                try { list.Add(Convert.ToInt32(r[pkCol])); } catch { }
            }
        }
        catch { /* ignore */ }
        return list;
    }

    private void BtnSetupOnClick(object? sender, EventArgs e)
    {
        using var dlg = new SetupForm(_portName, _selfTimerSeconds) { Owner = this };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            ApplySerialFromDialog(dlg.PortName, dlg.TimerSeconds);
    }

    /// <summary>설정 창 [적용]/[확인]에서 포트·타이머를 즉시 반영합니다.</summary>
    public void ApplySerialFromDialog(string portName, int timerSeconds)
    {
        if (!string.IsNullOrWhiteSpace(portName))
            _portName = portName.Trim();
        if (timerSeconds >= 1 && timerSeconds <= 60)
            _selfTimerSeconds = timerSeconds;
        SerialSettings.Save(_portName, _selfTimerSeconds);
    }

    /// <summary>
    /// ??? ????"???" ??? ?????. ?????????? ??????? ???????
    /// </summary>
    public void RefreshFirstScreenFromSlot(int slot)
    {
        FirstScreenImageConfig.SetCurrentSlot(slot);
        ShowFirstScreen();
        LoadFirstScreenImage();
        _measureWelcomePanel.BringToFront();
        _measureWelcomePanel.Refresh();
        _measureWelcomeImage.Refresh();
    }

    private void BtnCustomerRegisterOnClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_dbPath))
        {
            var msg = "\uB370\uC774\uD130\uBCF4\uC2A4(AuraComDB.mdb)\uAC00 \uC124\uC815\uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4.\r\n\r\n" +
                "\uC124\uC815 \uD654\uBA74\uC5D0\uC11C \uC124\uC815 \uD328\uC158\uC5D0 \uC788\uB294 AuraCom\\AuraComDB.mdb \uB97C \uC120\uD0DD\uD558\uC2ED\uC2DC\uC624.\r\n" +
                "\uB370\uC774\uD130\uBCF4\uC2A4\uB294 AuraCom \uD504\uB85C\uC81D\uD2B8\uC758 DB\uB97C \uC0AC\uC6A9\uD569\uB2C8\uB2E4(Access/ADOX \uC124\uCE58 \uD544\uC218).\r\n" +
                "\uC124\uC815\uB3C4: \uC124\uC815 \uD654\uBA74\uC5D0\uC11C AuraCom \uD504\uB85C\uC81D\uD2B8\uC758 \uB85C\uCEEC\uC5D0 \uC788\uB294 AuraComDB.mdb \uBC0F Data \uD3F4\uB354\uB97C \uC9C0\uC815\uD558\uC2ED\uC2DC\uC624.";
            MessageBox.Show(this, msg, "\uACE0\uAC1D \uB4F1\uB85D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var f = new CustomerRegisterForm();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            var info = f.Result;
            if (string.IsNullOrWhiteSpace(info?.Name))
                return;

            if (info is null) return;
            if (TryInsertCustomerInDatabase(info, out var newCustNu, out var errMsg))
            {
                _currentCustomerNu = newCustNu;
                _customerDisplayNameCache[newCustNu] = info.Name ?? "";
                ApplyCustomerToUI(info);
                _customerToSessions[newCustNu] = new List<string>();
                LoadSessionList();
                _customerToSessions[newCustNu] = new List<string>();
                EnsureAllCustomersInSessionMap();
                LoadNavigatorTree();
                MessageBox.Show(this,
                    "고객이 등록되었습니다.\r\n[고객] 메뉴에서 검색·수정할 수 있습니다.",
                    "고객등록완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                var msg = "\uACE0\uAC1D \uB4F1\uB85D\uC5D0 \uC2DC\uB3C4\uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4.\r\n\r\n\uC0AC\uC6A9: "
                    + (string.IsNullOrWhiteSpace(errMsg) ? "AuraComDB.mdb\uB97C \uC5F0\uACB0\uD558\uB294 \uC911 \uC624\uB958\uAC00 \uBC1C\uC0DD\uD588\uC2B5\uB2C8\uB2E4. CUSTOMERS \uD14C\uC774\uB294 \uC801\uC740 \uC0C1\uD0DC\uC5D0 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4." : errMsg);
                MessageBox.Show(this, msg, "\uACE0\uAC1D \uB4F1\uB85D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void BtnPrintOnClick(object? sender, EventArgs e)
    {
        MessageBox.Show("\uC778\uC1C4 \uAE30\uB2A5\uC740 \uC544\uC9C1 \uAD6C\uD604 \uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4.", "\uC778\uC1C4", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnAuraOnClick(object? sender, EventArgs e)
    {
        // 툴바 [측정]은 일반측정. 네비 인증모드는 _activeMeasureKind 유지.
        if (sender != null)
            _activeMeasureKind = AuraComMeasureKind.Normal;

        _mainTabs.SelectedIndex = 0;
        if (!EnsureSerialConfigured()) return;

        if (!AuraComSensorProtocol.TryCheckPortConnected(_portName, out var connErr))
        {
            MessageBox.Show(this, connErr ?? AuraComUiMessages.CheckCommCable, AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!ResolvePendingBeforeNewMeasure())
            return;

        // 인증측정: 얼굴 사진(촬영/첨부) 필수 → 없으면 경고 후 일반측정으로 전환해 진행
        if (_activeMeasureKind == AuraComMeasureKind.Certified)
            PrepareCertifiedFaceOrFallbackToNormal();

        TryOpenSerialPort();
    }

    /// <summary>
    /// 인증측정 앞단: 얼굴 사진 확보.
    /// 사진이 없으면 경고 후 <see cref="AuraComMeasureKind.Normal"/>로 바꾸고 측정은 계속한다.
    /// (나중에 사진 업로드하는 방식은 사용하지 않음)
    /// </summary>
    private void PrepareCertifiedFaceOrFallbackToNormal()
    {
        try { _certifiedPreFace?.Dispose(); } catch { }
        _certifiedPreFace = null;

        short camIdx = AuraComVideoCapture.ResolvePreferredDriverIndex(AuraComVideoCapture.LoadDriverIndex());
        bool hasCamera = camIdx >= 0;

        if (!hasCamera)
        {
            MessageBox.Show(
                this,
                AuraComUiMessages.CertifiedNeedsPhotoNoCamera,
                AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        using var dlg = new CertifiedFaceGuideForm { Owner = this };
        var result = dlg.ShowDialog(this);
        if (result == DialogResult.OK && dlg.CapturedFace != null)
        {
            _certifiedPreFace = (Bitmap)dlg.CapturedFace.Clone();
            return;
        }

        MessageBox.Show(
            this,
            AuraComUiMessages.CertifiedFallbackToNormal,
            AuraComUiMessages.MeasureTitle,
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
        _activeMeasureKind = AuraComMeasureKind.Normal;
        try { _certifiedPreFace?.Dispose(); } catch { }
        _certifiedPreFace = null;
    }

    /// <summary>하위 호환 — 네비 등에서 이름만 참조될 수 있음.</summary>
    private bool CaptureCertifiedFaceWithSilhouetteGuide()
    {
        PrepareCertifiedFaceOrFallbackToNormal();
        return true;
    }
    private void BtnSelfOnClick(object? sender, EventArgs e)
    {
        // 툴바 [타이머]도 일반측정
        if (sender != null)
            _activeMeasureKind = AuraComMeasureKind.Normal;

        _mainTabs.SelectedIndex = 0;
        if (!EnsureSerialConfigured()) return;

        if (!AuraComSensorProtocol.TryCheckPortConnected(_portName, out var connErr))
        {
            MessageBox.Show(this, connErr ?? AuraComUiMessages.CheckCommCable, AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!ResolvePendingBeforeNewMeasure())
            return;

        var f = new Form
        {
            Text = AuraComUiMessages.OnSelfPhotographing,
            Size = new Size(300, 120),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };
        var lbl = new Label
        {
            Text = AuraComUiMessages.PleaseWait,
            AutoSize = true,
            Location = new Point(70, 40)
        };
        f.Controls.Add(lbl);
        var t = new System.Windows.Forms.Timer { Interval = 1000 };
        int sec = _selfTimerSeconds;
        t.Tick += (_, _) =>
        {
            sec--;
            lbl.Text = $"{AuraComUiMessages.OnSelfPhotographing} ({sec})";
            if (sec <= 0)
            {
                t.Stop();
                f.Close();
                TryOpenSerialPort();
            }
        };
        t.Start();
        f.ShowDialog(this);
    }

    /// <summary>
    /// 새 측정 전 미저장 처리.
    /// 고객이 묶여 있으면 자동 저장(3선택 없음). 신규 세션이면 3선택.
    /// </summary>
    private bool ResolvePendingBeforeNewMeasure()
    {
        if (_pendingMeasure == null) return true;

        if (IsBoundCustomerSession())
            return SavePendingMeasureWithCustomer(silent: true);

        return HandlePhotographAgainChoice();
    }

    /// <summary>
    /// AuraCom 재촬영 3선택 — [신규] 직후·고객 미등록 세션에서만.
    /// 1) 저장 없이 다시 촬영  2) 회원등록·저장 후 다시 촬영  3) 취소
    /// </summary>
    private bool HandlePhotographAgainChoice()
    {
        using var dlg = new PhotographAgainForm { Owner = this };
        dlg.ShowDialog(this);

        switch (dlg.Choice)
        {
            case PhotographAgainChoice.NotSaveAndPhotographAgain:
                ClearPendingMeasure();
                _currentAuraImagePath = null;
                return true;

            case PhotographAgainChoice.SaveAndPhotographAgain:
                if (!SavePendingMeasureWithCustomer(silent: true))
                    return false;
                return true;

            default:
                return false;
        }
    }

    private void BtnSaveOnClick(object? sender, EventArgs e) => BtnCustomerSaveOnClick(sender, e);

    private void BtnExitOnClick(object? sender, EventArgs e) => Application.Exit();

    /// <summary>
    /// 오라컴 흐름: 양손 접촉 확인 → 측정 진행창(그래프) → 홀리스틱뷰(미저장).
    /// </summary>
    private bool TryOpenSerialPort()
    {
        try
        {
            if (!AuraComSensorProtocol.TryCheckPortConnected(_portName, out var connErr))
            {
                MessageBox.Show(this, connErr ?? AuraComUiMessages.CheckCommCable, AuraComUiMessages.MeasureTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            var result = RunMeasureWithProgressUi();

            if (result.Success)
            {
                ShowPendingMeasureOnHolisticView(result);
                return true;
            }

            if (result.Error?.Contains("취소", StringComparison.Ordinal) == true ||
                result.Error?.Contains("cancel", StringComparison.OrdinalIgnoreCase) == true)
                return false;

            // 손 미접촉(센서가 TIME-OUT/NO_CONTACT를 보낸 경우만)
            if (result.IsHandContactFailure)
            {
                MessageBox.Show(
                    this,
                    AuraComUiMessages.BothHandsRequired,
                    AuraComUiMessages.AppDialogTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            // LINK_SILENCE 등 — 실제 Error 문구 그대로 (USB/BT 구분됨)
            if (string.Equals(result.DeviceMessage, "LINK_SILENCE", StringComparison.OrdinalIgnoreCase) ||
                result.Error?.Contains("센서 응답이 없습니다", StringComparison.Ordinal) == true)
            {
                MessageBox.Show(
                    this,
                    result.Error ?? AuraComUiMessages.CheckCommCableNoSensorReplyFor(_portName),
                    AuraComUiMessages.MeasureTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(result.Error) ||
                result.Error.Contains("응답 없음", StringComparison.Ordinal) ||
                result.Error.Contains("샘플", StringComparison.Ordinal))
            {
                MessageBox.Show(
                    this,
                    string.IsNullOrWhiteSpace(result.Error) || result.Samples.Length == 0
                        ? AuraComUiMessages.NoInputData
                        : result.Error,
                    AuraComUiMessages.MeasureTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            MessageBox.Show(
                this,
                result.Error ?? AuraComUiMessages.CheckCommCable,
                AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                AuraComSensorProtocol.FormatPortOpenError(ex, _portName),
                AuraComUiMessages.MeasureTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return false;
        }
    }

    /// <summary>측정 진행창 1회 시도. 5초 내 미접촉이면 종료(재시도 루프 없음).</summary>
    private AuraComSensorProtocol.MeasureResult RunMeasureWithProgressUi()
    {
        using var dlg = new MeasureProgressForm { Owner = this };
        AuraComSensorProtocol.MeasureResult? result = null;
        Exception? fail = null;

        dlg.Shown += (_, _) =>
        {
            Task.Run(() =>
            {
                try
                {
                    try { dlg.SetWaitingForHands(); } catch { }

                    result = AuraComSensorProtocol.Measure(
                        _portName,
                        handContactTimeoutMs: AuraComSensorProtocol.HandContactTimeoutMs,
                        ct: dlg.CancellationToken,
                        onSample: (sample, count) =>
                        {
                            try { dlg.ReportSample(sample, count); } catch { }
                        },
                        onStatus: status =>
                        {
                            try { dlg.SetStatus(status); } catch { }
                        });

                    if (dlg.CancellationToken.IsCancellationRequested || dlg.UserCancelled)
                        result = new AuraComSensorProtocol.MeasureResult { Success = false, Error = "측정이 취소되었습니다." };
                }
                catch (OperationCanceledException)
                {
                    result = new AuraComSensorProtocol.MeasureResult { Success = false, Error = "측정이 취소되었습니다." };
                }
                catch (Exception ex)
                {
                    fail = ex;
                    result = new AuraComSensorProtocol.MeasureResult { Success = false, Error = ex.Message };
                }
                finally
                {
                    try
                    {
                        if (!dlg.IsDisposed)
                        {
                            dlg.BeginInvoke(new Action(() =>
                            {
                                if (dlg.IsDisposed) return;
                                dlg.MarkComplete(result?.Success == true);
                                dlg.DialogResult = result?.Success == true ? DialogResult.OK : DialogResult.Cancel;
                                dlg.Close();
                            }));
                        }
                    }
                    catch { }
                }
            });
        };

        dlg.ShowDialog(this);

        if (fail != null)
            return new AuraComSensorProtocol.MeasureResult { Success = false, Error = fail.Message };
        return result ?? new AuraComSensorProtocol.MeasureResult { Success = false, Error = "측정이 취소되었습니다." };
    }

    private void ClearPendingMeasure()
    {
        _pendingMeasure = null;
        _pendingMeasureAt = null;
        _pendingMeasureKind = AuraComMeasureKind.Normal;
        try { _pendingCaptureBitmap?.Dispose(); } catch { }
        _pendingCaptureBitmap = null;
        try { _pendingFaceBitmap?.Dispose(); } catch { }
        _pendingFaceBitmap = null;
        try { _pendingAuraOnlyBitmap?.Dispose(); } catch { }
        _pendingAuraOnlyBitmap = null;
        try { _certifiedPreFace?.Dispose(); } catch { }
        _certifiedPreFace = null;
        if (!string.IsNullOrEmpty(_pendingMeasureImagePath))
        {
            try
            {
                if (File.Exists(_pendingMeasureImagePath))
                    File.Delete(_pendingMeasureImagePath);
                var adata = _pendingMeasureImagePath + ".adata";
                if (File.Exists(adata)) File.Delete(adata);
                TryDeleteFile(AuraComMeasureKindStore.FaceSidePath(_pendingMeasureImagePath));
                TryDeleteFile(AuraComMeasureKindStore.AuraSidePath(_pendingMeasureImagePath));
            }
            catch { }
        }
        _pendingMeasureImagePath = null;
    }

    private static string GetPendingMeasureFolder()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AURIC", "Pending");
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>
    /// 손바닥 센서 측정 결과를 홀리스틱에 표시.
    /// 일반: InitPic 아우라 뱅크. 인증: 오라(실루엣 톤) + 얼굴 사진 분리 저장(합성 없음).
    /// </summary>
    private void ShowPendingMeasureOnHolisticView(AuraComSensorProtocol.MeasureResult result)
    {
        ClearPendingMeasure();
        _pendingMeasure = result;
        _pendingMeasureAt = DateTime.Now;
        _pendingMeasureKind = _activeMeasureKind;

        var colorName = AuraComSensorProtocol.ColorName(result.EstimatedColor);
        string imgNote;
        bool certifiedOk = false;

        if (_pendingMeasureKind == AuraComMeasureKind.Certified)
        {
            if (AuraComMeasureImage.TryBuildCertifiedComposite(
                    result.EstimatedColor, result.AData,
                    out var composite, out var facePlate, out var auraOnly, out var capErr,
                    preCapturedFace: _certifiedPreFace)
                && composite != null)
            {
                _pendingCaptureBitmap = composite;
                _pendingFaceBitmap = facePlate;
                _pendingAuraOnlyBitmap = auraOnly;
                certifiedOk = true;
                imgNote = "이미지: 인증측정 — 오라(실루엣 톤) + 얼굴 사진 분리(합성 없음)";
            }
            else
            {
                _pendingCaptureBitmap = AuraComMeasureImage.RenderAuraFromSensor(
                    result.EstimatedColor, result.AData);
                imgNote =
                    "이미지: 인증측정 얼굴 사진 없음 → 일반측정으로 저장\r\n" +
                    $"({capErr ?? "얼굴 사진 없음"})";
                _pendingMeasureKind = AuraComMeasureKind.Normal;
            }

            try { _certifiedPreFace?.Dispose(); } catch { }
            _certifiedPreFace = null;
        }
        else
        {
            _pendingCaptureBitmap = AuraComMeasureImage.RenderAuraFromSensor(
                result.EstimatedColor, result.AData);
            imgNote = "이미지: 일반측정 — 오라컴 아우라 뱅크 (InitPic)";
        }

        var tempPath = Path.Combine(GetPendingMeasureFolder(), $"pending_{DateTime.UtcNow.Ticks}.jpg");
        if (_pendingCaptureBitmap != null)
            AuraComMeasureImage.SaveCapturedFrame(tempPath, _pendingCaptureBitmap, out _);
        try { File.WriteAllText(tempPath + ".adata", result.ADataHex); } catch { }
        if (certifiedOk && _pendingFaceBitmap != null)
            AuraComMeasureImage.SaveCapturedFrame(AuraComMeasureKindStore.FaceSidePath(tempPath), _pendingFaceBitmap, out _);
        if (certifiedOk && _pendingAuraOnlyBitmap != null)
            AuraComMeasureImage.SaveCapturedFrame(AuraComMeasureKindStore.AuraSidePath(tempPath), _pendingAuraOnlyBitmap, out _);
        _pendingMeasureImagePath = tempPath;

        int energy = Math.Clamp((int)Math.Round(result.Mean), 0, 100);
        GetWarmCoolNeutralForColor(colorName, out var warm, out var cool, out var neutral);

        _currentAuraImagePath = tempPath;
        ShowMeasureContent();

        try
        {
            if (_pendingCaptureBitmap != null)
            {
                var preview = (Bitmap)_pendingCaptureBitmap.Clone();
                var prev = _imageView.Image;
                _imageView.Image = preview;
                prev?.Dispose();
            }
        }
        catch { }

        var kindLabel = AuraComMeasureKindStore.DisplayName(_pendingMeasureKind);
        _sessionHeaderLabel.Text = $"미저장 · {kindLabel} · {colorName} · {_pendingMeasureAt:HH:mm:ss}";

        _colorSummaryLabel.Text =
            $"Color\n- Warm: {warm:0}%\n- Cool: {cool:0}%\n- Neutral: {neutral:0}%\n- Session: {colorName} (sensor, unsaved)";
        _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
        _energyLabel.Text = $"Energy ({energy} / 100)";
        _pendingADataForCharts = result.AData;
        UpdateMeasureCharts(energy, warm, cool, neutral, "__pending__");
        _pendingADataForCharts = null;
        var ch = FormatChannelSummary(result.AData);
        _interpretationLabel.Text =
            "측정 완료 — 아직 저장되지 않았습니다.\r\n" +
            $"- 모드: {kindLabel}\r\n" +
            $"- 포트: {_portName}\r\n" +
            $"- COLOR: {result.EstimatedColor} ({colorName})\r\n" +
            $"- ADATA mean: {result.Mean:F1}\r\n" +
            $"- 채널: {ch}\r\n" +
            $"- {imgNote}\r\n\r\n" +
            "[저장]을 눌러 고객정보와 함께 저장하세요.";
        _hintLabel.Text = certifiedOk ? "미저장 — 인증측정(얼굴+오라)" : "미저장 — 일반측정";

        BeginInvoke(new Action(() =>
        {
            if (IsDisposed || _pendingMeasure == null) return;

            if (IsBoundCustomerSession())
            {
                SavePendingMeasureWithCustomer(silent: true);
                return;
            }

            if (!HandlePhotographAgainChoice()) return;
            TryOpenSerialPort();
        }));
    }

    private static string FormatChannelSummary(byte[] aData)
    {
        if (aData is not { Length: >= 50 }) return "-";
        var parts = new string[5];
        for (int ch = 0; ch < 5; ch++)
        {
            int sum = 0;
            for (int s = 0; s < 10; s++) sum += aData[s * 5 + ch];
            parts[ch] = (sum / 10).ToString();
        }
        return string.Join("/", parts);
    }

    /// <summary>미저장 측정 + 고객정보를 Data/네비게이터에 저장 (오라컴 [저장]과 동일).</summary>
    /// <returns>저장 성공 여부.</returns>
    private bool SavePendingMeasureWithCustomer(bool silent = false)
    {
        if (_pendingMeasure == null)
        {
            MessageBox.Show(this, AuraComUiMessages.ThereIsNoDataToSave, "Save", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        var info = GetCustomerFromUI();
        var fromRegisterDialog = false;
        // 측정모드로 묶인 고객: UI 이름이 비어도 prefix 표시명으로 저장
        if (string.IsNullOrWhiteSpace(info.Name) && !string.IsNullOrWhiteSpace(_boundCustomerPrefix))
        {
            info.Name = GetPrefixDisplayName(_boundCustomerPrefix);
            ApplyCustomerToUI(info);
        }
        if (string.IsNullOrWhiteSpace(info.Name))
        {
            using var reg = new CustomerRegisterForm();
            if (reg.ShowDialog(this) != DialogResult.OK || reg.Result == null ||
                string.IsNullOrWhiteSpace(reg.Result.Name))
            {
                MessageBox.Show(this, AuraComUiMessages.SaveAsNoName, "Save", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            info = reg.Result;
            fromRegisterDialog = true;
            ApplyCustomerToUI(info);
        }

        // 네비게이터에서 고른 회원: 이름/prefix로 CustNu 복원 (신규 등록 방지)
        if (!_currentCustomerNu.HasValue)
        {
            if (!string.IsNullOrWhiteSpace(_boundCustomerPrefix))
                _currentCustomerNu = FindCustNuByPrefix(_boundCustomerPrefix);
            if (!_currentCustomerNu.HasValue && !string.IsNullOrWhiteSpace(info.Name))
            {
                foreach (var kv in _customerDisplayNameCache)
                {
                    if (string.Equals(kv.Value, info.Name.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        _currentCustomerNu = kv.Key;
                        break;
                    }
                }
            }
        }

        // DB에 실제 CUSTOMERS 행이 있는지 확인 (prefix 숫자만으로는 부족)
        bool hasDbCustomer = false;
        if (_currentCustomerNu.HasValue)
        {
            var existing = TryLoadCustomerFromDatabase(_currentCustomerNu.Value);
            hasDbCustomer = existing != null && !string.IsNullOrWhiteSpace(existing.Name);
        }
        if (!hasDbCustomer && !string.IsNullOrWhiteSpace(info.Name))
        {
            var byName = SearchCustomersByName(info.Name.Trim());
            if (byName.Count > 0)
            {
                _currentCustomerNu = byName[0];
                hasDbCustomer = true;
            }
        }

        var boundPrefix = _boundCustomerPrefix;
        if (!hasDbCustomer)
        {
            // 측정 저장 시 입력한 고객정보는 CUSTOMERS에 넣어 [고객] 메뉴와 연동
            if (!TryInsertCustomerInDatabase(info, out var newCustNu, out var errMsg))
            {
                MessageBox.Show(this,
                    AppUiLanguage.T("고객 등록에 실패했습니다.", "Failed to register the customer.") +
                    "\n" + (errMsg ?? ""),
                    AppUiLanguage.T("저장 실패", "Save failed"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            _currentCustomerNu = newCustNu;
            _customerDisplayNameCache[newCustNu] = info.Name ?? "";
            try { _customerToSessions[newCustNu] = new List<string>(); } catch { }
            try { EnsureAllCustomersInSessionMap(); } catch { }
        }
        else if (_currentCustomerNu.HasValue)
        {
            // 기존 고객: 이름은 항상 맞춤. 전체 필드는 등록창에서 입력한 경우만 반영
            // (좌측 UI 일부 필드로 UPDATE 하면 생년월일 등이 비워질 수 있음)
            try { TryUpdateCustomerNameOnly(_currentCustomerNu.Value, info.Name ?? ""); }
            catch { /* ignore */ }
            if (fromRegisterDialog)
            {
                try { TryUpdateCustomerInDatabase(_currentCustomerNu.Value, info); }
                catch { /* ignore */ }
            }
            _customerDisplayNameCache[_currentCustomerNu.Value] = info.Name ?? "";
        }

        var custNu = _currentCustomerNu;
        string prefix;
        if (!string.IsNullOrWhiteSpace(boundPrefix))
            prefix = boundPrefix;
        else if (custNu.HasValue)
            prefix = ResolveOrCreateCustomerPrefix(custNu.Value, info.Name ?? "");
        else
        {
            MessageBox.Show(this, "저장할 고객 prefix를 찾을 수 없습니다.", "저장 실패",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        var saved = SaveNativeMeasureSession(prefix, custNu, _pendingMeasure, out var fileName, out var savePath, out var saveErr);
        if (!saved || string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(savePath))
        {
            MessageBox.Show(this, "세션 파일 저장 실패.\n" + (saveErr ?? ""), "저장 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        var colorName = AuraComSensorProtocol.ColorName(_pendingMeasure.EstimatedColor);
        ClearPendingMeasure();

        // 리로드 후에도 같은 고객에 이어서 측정·표시되도록 prefix 유지
        _boundCustomerPrefix = prefix;
        if (custNu.HasValue)
            _currentCustomerNu = custNu;

        try { LoadSessionList(); } catch { }
        try { LoadNavigatorTree(); } catch { }

        _boundCustomerPrefix = prefix;
        if (custNu.HasValue)
            _currentCustomerNu = custNu;
        else
            _currentCustomerNu = TryParsePrefixCustNu(prefix) ?? _currentCustomerNu;

        AddToRecentSpectrum(fileName);
        ApplyNativeMeasureToUi(fileName, savePath, colorName, _currentCustomerNu);
        // 새 세션이 보이도록 고객 폴더 펼침
        try
        {
            foreach (TreeNode root in _navigatorTree.Nodes)
            foreach (TreeNode cust in root.Nodes)
            {
                if (cust.Tag is CustomerNavTag t &&
                    (string.Equals(t.Prefix, prefix, StringComparison.OrdinalIgnoreCase) ||
                     (t.CustNu.HasValue && t.CustNu == _currentCustomerNu)))
                {
                    cust.Expand();
                    break;
                }
            }
        }
        catch { }

        if (!silent)
        {
            MessageBox.Show(
                this,
                $"저장 완료\n\n고객: {info.Name}\n세션: {fileName}\n색: {colorName}",
                "저장 완료",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        return true;
    }

    /// <summary>고객 INDEX → J000xxx prefix. CustomerPrefix.txt에 이름 매핑 유지.</summary>
    private string ResolveOrCreateCustomerPrefix(int custNu, string displayName)
    {
        var prefix = "J" + custNu.ToString("D6");

        // 기존 세션이 있으면 그 prefix 우선
        if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0)
        {
            var fromFile = GetFilePrefix(list[0]);
            if (!string.IsNullOrEmpty(fromFile)) prefix = fromFile;
        }
        else
        {
            foreach (var kv in _customerPrefixMap)
            {
                if (string.Equals(kv.Value, displayName, StringComparison.OrdinalIgnoreCase))
                {
                    prefix = kv.Key;
                    break;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            _customerPrefixMap[prefix] = displayName.Trim();
            TryAppendCustomerPrefix(prefix, displayName.Trim());
        }
        return prefix;
    }

    private void TryAppendCustomerPrefix(string prefix, string name)
    {
        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data", Path.Combine(AuraComBasePath, "Data") }.Distinct())
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            try
            {
                var path = Path.Combine(dir, "CustomerPrefix.txt");
                var line = $"{prefix}={name}";
                if (File.Exists(path))
                {
                    var existing = File.ReadAllText(path);
                    if (existing.Contains(prefix + "=", StringComparison.OrdinalIgnoreCase))
                        continue;
                    File.AppendAllText(path, Environment.NewLine + line);
                }
                else
                {
                    File.WriteAllText(path, line + Environment.NewLine);
                }
            }
            catch { }
        }
    }

    private bool SaveNativeMeasureSession(
        string prefix,
        int? custNu,
        AuraComSensorProtocol.MeasureResult result,
        out string fileName,
        out string savePath,
        out string? error)
    {
        fileName = "";
        savePath = "";
        error = null;

        try
        {
            if (string.IsNullOrEmpty(_dataDirectory))
            {
                var candidates = new[] { @"C:\AuraCom\Data", Path.Combine(AuraComBasePath, "Data") };
                _dataDirectory = candidates.FirstOrDefault(Directory.Exists);
            }
            if (string.IsNullOrEmpty(_dataDirectory) || !Directory.Exists(_dataDirectory))
            {
                error = "Data 폴더를 찾을 수 없습니다.";
                return false;
            }

            int next = GetNextSessionSequence(prefix);
            fileName = $"{prefix}_{next:D8}";
            savePath = Path.Combine(_dataDirectory, fileName);

            // 예전 삭제 목록에 같은 번호가 있으면 가려지므로 저장 전 해제
            ForgetDeletedSession(fileName);

            // 표시용 합성 JPEG + (인증 시) 얼굴/오라 분리 저장
            Bitmap? disposable = null;
            var frame = _pendingCaptureBitmap;
            if (frame == null || AuraComMeasureImage.IsNearlyBlank(frame))
            {
                frame = disposable = AuraComMeasureImage.RenderAuraFromSensor(
                    result.EstimatedColor, result.AData);
            }
            if (!AuraComMeasureImage.SaveCapturedFrame(savePath, frame, out var imgErr))
            {
                error = imgErr ?? "JPEG 저장 실패";
                disposable?.Dispose();
                return false;
            }
            disposable?.Dispose();

            if (_pendingMeasureKind == AuraComMeasureKind.Certified)
            {
                if (_pendingFaceBitmap != null)
                    AuraComMeasureImage.SaveCapturedFrame(
                        AuraComMeasureKindStore.FaceSidePath(savePath), _pendingFaceBitmap, out _);
                if (_pendingAuraOnlyBitmap != null)
                    AuraComMeasureImage.SaveCapturedFrame(
                        AuraComMeasureKindStore.AuraSidePath(savePath), _pendingAuraOnlyBitmap, out _);
                else
                    AuraComMeasureImage.SaveAuraSession(
                        AuraComMeasureKindStore.AuraSidePath(savePath),
                        result.EstimatedColor, result.AData, out _);
            }

            AuraComMeasureKindStore.Save(_dataDirectory, fileName, _pendingMeasureKind);
            _measureKindCache = null;

            _sessionPathCache[fileName] = savePath;
            try { File.WriteAllText(savePath + ".adata", result.ADataHex); } catch { }

            var colorName = AuraComSensorProtocol.ColorName(result.EstimatedColor);
            var colorCode = result.EstimatedColor;
            var now = _pendingMeasureAt ?? DateTime.Now;
            var date = now.ToString("yyyy-MM-dd");
            var time = now.ToString("HH:mm:ss");
            _sessionDisplayMap[fileName] = (date, time, custNu, colorName);
            _sessionAnalyzedColor[fileName] = colorName;
            _sessionColorValue[fileName] = colorCode;
            _energyBySession[fileName] = Math.Clamp((int)Math.Round(result.Mean), 0, 100);

            AppendSessionDisplayLine(fileName, date, time, colorName);
            TryInsertAuraDataRow(custNu, fileName, result.ADataHex, colorCode, date, time);

            if (custNu.HasValue)
            {
                if (!_customerToSessions.TryGetValue(custNu.Value, out var list) || list == null)
                {
                    list = new List<string>();
                    _customerToSessions[custNu.Value] = list;
                }
                if (!list.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                    list.Insert(0, fileName);
            }
            else
            {
                // prefix-only 고객(TESTCOM01 등): CustNu 파싱해 네비 맵에 바로 넣음
                var parsed = TryParsePrefixCustNu(prefix);
                if (parsed.HasValue)
                {
                    if (!_customerToSessions.TryGetValue(parsed.Value, out var list) || list == null)
                    {
                        list = new List<string>();
                        _customerToSessions[parsed.Value] = list;
                    }
                    if (!list.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                        list.Insert(0, fileName);
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>오라컴과 동일: AURADATA에 ADATA/COLOR/FILENAME INSERT.</summary>
    private void TryInsertAuraDataRow(int? custNu, string fileName, string aDataHex, int colorCode, string date, string time)
    {
        if (!custNu.HasValue || custNu.Value <= 0) return;
        var connStr = GetDbConnectionString();
        if (string.IsNullOrEmpty(connStr)) return;
        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            var schema = conn.GetSchema("Columns", new[] { null, null, "AURADATA", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(c)) cols.Add(c);
            }

            string? custCol = cols.Contains("CUSTNUM") ? "CUSTNUM" : cols.Contains("CUSTNU") ? "CUSTNU" : null;
            if (custCol == null || !cols.Contains("FILENAME")) return;

            int aindex = 0;
            try
            {
                using var cmdMax = conn.CreateCommand();
                cmdMax.CommandText = "SELECT MAX([AINDEX]) FROM [AURADATA] WHERE [" + custCol + "]=" + custNu.Value;
                var o = cmdMax.ExecuteScalar();
                if (o != null && o != DBNull.Value) aindex = Convert.ToInt32(o) + 1;
            }
            catch { }

            // AuraCom: INSERT INTO AURADATA (CUSTNUM,AINDEX,ADATA,AMEMO,ADATE,ATIME,COLOR,FILENAME,STATE)
            var names = new List<string>();
            var vals = new List<string>();
            void Add(string col, string sqlVal)
            {
                if (!cols.Contains(col)) return;
                names.Add("[" + col + "]");
                vals.Add(sqlVal);
            }

            Add(custCol, custNu.Value.ToString());
            Add("AINDEX", aindex.ToString());
            Add("ADATA", Esc(aDataHex));
            Add("AMEMO", "''");
            if (DateTime.TryParse(date, out var d))
                Add("ADATE", "#" + d.ToString("yyyy-MM-dd") + "#");
            Add("ATIME", Esc(time));
            Add("COLOR", colorCode.ToString());
            Add("FILENAME", Esc(Path.GetFileName(fileName)));
            Add("STATE", Esc("Nor."));

            if (names.Count < 4) return;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO [AURADATA] (" + string.Join(",", names) + ") VALUES (" + string.Join(",", vals) + ")";
            cmd.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            LogDbError("TryInsertAuraDataRow: " + ex.Message);
        }
    }

    private int GetNextSessionSequence(string prefix)
    {
        int max = 0;
        void Consider(string name)
        {
            if (!name.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase)) return;
            var tail = name.Substring(prefix.Length + 1);
            // ignore sidecars like .adata
            var us = tail.IndexOf('.');
            if (us > 0) tail = tail.Substring(0, us);
            if (int.TryParse(tail, out var n) && n > max) max = n;
        }

        if (!string.IsNullOrEmpty(_dataDirectory) && Directory.Exists(_dataDirectory))
        {
            foreach (var f in Directory.EnumerateFiles(_dataDirectory, prefix + "_*", SearchOption.TopDirectoryOnly))
                Consider(Path.GetFileName(f) ?? "");
        }

        foreach (var key in _sessionDisplayMap.Keys)
            Consider(key);

        foreach (var item in _sessionList.Items)
            if (item is string fn) Consider(Path.GetFileName(fn) ?? fn);

        // 삭제 목록 번호도 건너뜀 — 아니면 저장 직후 LoadSessionList에서 다시 숨겨짐
        foreach (var del in LoadDeletedSessionNames())
            Consider(del);

        return max + 1;
    }

    private void AppendSessionDisplayLine(string fileName, string date, string time, string colorName)
    {
        var line = $"{fileName}={date}|{time}|{colorName}";
        foreach (var dir in new[] { _dataDirectory, @"C:\AuraCom\Data", Path.Combine(AuraComBasePath, "Data") }.Distinct())
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            try
            {
                var path = Path.Combine(dir, "SessionDisplay.txt");
                File.AppendAllText(path, Environment.NewLine + line);
            }
            catch { }
        }
    }

    private void ApplyNativeMeasureToUi(string fileName, string imagePath, string colorName, int? custNu)
    {
        _currentCustomerNu = custNu ?? _currentCustomerNu;
        _currentAuraImagePath = imagePath;
        ShowMeasureContent();
        UpdateAuraDisplay(imagePath, analyze: false);
        UpdateSessionHeaderLabel(fileName);

        int energy = _energyBySession.TryGetValue(fileName, out var e) ? e : 50;
        GetWarmCoolNeutralForColor(colorName, out var warm, out var cool, out var neutral);
        _colorSummaryLabel.Text =
            $"Color\n- Warm: {warm:0}%\n- Cool: {cool:0}%\n- Neutral: {neutral:0}%\n- Session: {colorName}";
        _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
        _energyLabel.Text = $"Energy ({energy} / 100)";
        UpdateMeasureCharts(energy, warm, cool, neutral, fileName);
        _interpretationLabel.Text =
            $"저장됨\r\n- 세션: {fileName}\r\n- 색: {colorName}\r\n- Energy: {energy}/100";
        RefreshBrandFooter();
        SelectNavigatorSession(fileName);
        RefreshNavigatorColorIcons();
        _recentSpectrumList.Invalidate();
    }

    private static void GetWarmCoolNeutralForColor(string colorName, out double warm, out double cool, out double neutral)
    {
        switch ((colorName ?? "").Trim())
        {
            case "Red":
            case "Orange":
                warm = 70; cool = 15; neutral = 15; break;
            case "Yellow":
                warm = 55; cool = 20; neutral = 25; break;
            case "Green":
                warm = 30; cool = 30; neutral = 40; break;
            case "Blue":
            case "Indigo":
                warm = 15; cool = 65; neutral = 20; break;
            case "Violet":
                warm = 20; cool = 55; neutral = 25; break;
            default:
                warm = 33; cool = 33; neutral = 34; break;
        }
    }

    private void SelectNavigatorSession(string fileName)
    {
        try
        {
            foreach (TreeNode root in _navigatorTree.Nodes)
            {
                foreach (TreeNode cust in root.Nodes)
                {
                    foreach (TreeNode sess in cust.Nodes)
                    {
                        if (sess.Tag is string fn &&
                            string.Equals(Path.GetFileName(fn), fileName, StringComparison.OrdinalIgnoreCase))
                        {
                            _navigatorTree.SelectedNode = sess;
                            sess.EnsureVisible();
                            return;
                        }
                    }
                }
            }
        }
        catch { }
    }

}

