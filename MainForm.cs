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
    /// <summary>???????????????(ColorOverride.txt). ????????????/summary>
    private readonly Dictionary<string, string> _colorOverride = new();
    /// <summary>??? ???????(1-based). ????1~7?? D1~D7 ??V,G,B,G,G,B,V) ????</summary>
    private readonly Dictionary<string, int> _sessionListOrder = new();
    /// <summary>AURADATA INDF (??? ??? ?? ?? ?? ?? ??).</summary>
    private readonly Dictionary<string, int> _sessionToIndf = new();
    /// <summary>??? ????????????????? ??(?????????).</summary>
    private int? _currentCustomerNu;
    /// <summary>\uace0\uac1d \ub4f1\ub85d \ud6c4 \ub0b4\ubc84\ud2b8\uc5d0 \uc774\ub984 \ud45c\uc2dc\uc6a9 (\uace0\uac1d\uc815\ubcf4\uc740 \uba54\ubaa8\ub9ac, \ub0b4\ubc84\ud2b8\ub294 DB \uc77d\uae30 \ub418\ub294 \ud2b9\uc131 \ub300\ucf1c).</summary>
    private readonly Dictionary<int, string> _customerDisplayNameCache = new();
    /// <summary>?????? ?????COM ??? ???.</summary>
    private string _portName = "COM1";
    /// <summary>Self ?? ?????(??. 5?????? ???.</summary>
    private int _selfTimerSeconds = 5;
    /// <summary>??? ??? ??? ???????? (?????.</summary>
    private SerialPort? _serialPort;
    /// <summary>??? ??? ?? ??? ????? ??? ?? (??????????.</summary>
    private string? _currentAuraImagePath;

    /// <summary>????? ????????????? ?? ?????? 1.0 = ??? ????? ????????????? ????????D1????????? ????0.72 ??? (docs ?9, AuraCom_??????_??).</summary>
    private const double AuraDisplaySaturation = 0.72;
    /// <summary>??? ???????????true. ??? ????? ?????? ???????????????????.</summary>
    private bool _startupDone;

    public MainForm()
    {
        InitializeComponent();
        try
        {
            InitDatabasePath();
        }
        catch (Exception ex) { LogStartupError("InitDatabasePath", ex); }
        try { LoadFirstScreenImage(); } catch (Exception ex) { LogStartupError("LoadFirstScreenImage", ex); }
        try { LoadLogo(); } catch (Exception ex) { LogStartupError("LoadLogo", ex); }
        try { LoadSessionList(); } catch (Exception ex) { LogStartupError("LoadSessionList", ex); }
        try { InitNavigatorImageList(); } catch (Exception ex) { LogStartupError("InitNavigatorImageList", ex); }
        try { LoadNavigatorTree(); } catch (Exception ex) { LogStartupError("LoadNavigatorTree", ex); }
        try { ShowFirstScreen(); } catch (Exception ex) { LogStartupError("ShowFirstScreen", ex); }
        _sessionList.SelectedIndexChanged += SessionListOnSelectedIndexChanged;
        _navigatorTree.AfterSelect += NavigatorTreeOnAfterSelect;
        _navigatorTree.NodeMouseClick += NavigatorTreeOnNodeMouseClick;
        _navigatorTree.MouseDown += NavigatorTreeOnMouseDown;
        InitNavigatorContextMenu();
        _recentSpectrumList.DoubleClick += RecentSpectrumListOnDoubleClick;
        _recentSpectrumList.DrawMode = DrawMode.OwnerDrawFixed;
        _recentSpectrumList.ItemHeight = 20;
        _recentSpectrumList.DrawItem += RecentSpectrumListDrawItem;
        try { LoadRecentSpectrum(); } catch (Exception ex) { LogStartupError("LoadRecentSpectrum", ex); }
        _mainTabs.SelectedIndexChanged += MainTabsOnSelectedIndexChanged;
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
        Shown += (_, _) =>
        {
            try { LoadFirstScreenImage(); ShowFirstScreen(); } catch { /* ignore */ }
            _startupDone = true;
        };
        try { ApplyCurrentTheme(); } catch (Exception ex) { LogStartupError("ApplyCurrentTheme", ex); }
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
    }

    private void ApplyCurrentTheme()
    {
        var c = ThemeConfig.GetColors(ThemeConfig.GetCurrentTheme());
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
        _tabAnalysis.BackColor = c.ContentBackColor;
        _measureWelcomePanel.BackColor = c.WelcomePanelBackColor;
        _analysisTitle.ForeColor = c.SidebarTitleForeColor;
        _colorSummaryLabel.ForeColor = c.LabelForeColor;
        _energyLabel.ForeColor = c.LabelForeColor;
        _interpretationLabel.ForeColor = c.LabelForeColor;
        _historyLabel.ForeColor = c.LabelForeColor;
        _hintLabel.ForeColor = c.HintForeColor;
        foreach (var b in new[] { _btnNew, _btnFind, _btnSetup, _btnPrint, _btnAura, _btnSelf, _btnSave, _btnExit })
        {
            b.BackColor = c.ButtonMenuBackColor;
            b.ForeColor = c.ButtonMenuForeColor;
        }
        _historyThumbnails.BackColor = c.WelcomePanelBackColor;
        foreach (Control control in _analysisPanel.Controls)
        {
            if (control is Label lbl && control != _analysisTitle && control != _colorSummaryLabel && control != _energyLabel && control != _interpretationLabel && control != _historyLabel)
                lbl.ForeColor = c.LabelForeColor;
            if (control is MeasureChartPanel chart)
                chart.BackColor = c.ChartBackColor;
        }
    }

    private bool EnsureSerialConfigured()
    {
        if (string.IsNullOrWhiteSpace(_portName))
        {
            MessageBox.Show("\uD1B5\uC2E0 \uD3EC\uD2B8\uB97C \uB2E4\uC2DC \uC124\uC815\uD574 \uC8FC\uC138\uC694.", "AuraCom",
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
                try
                {
                    using var fromFile = Image.FromFile(path);
                    _measureWelcomeImage.Image = (Image)fromFile.Clone();
                }
                catch
                {
                    // ImageLocation?? ??? ????????????????? ??? ??? ???????? ???????????????? ???
                }
                _measureWelcomeImage.Refresh();
                _measureWelcomePanel?.Refresh();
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
            var saved = LoadDbPathFromConfig();
            if (!string.IsNullOrEmpty(saved))
            {
                _dbPath = saved;
                return;
            }

            var baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var candidates = new List<string>();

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
                var dataInAuraCom = Path.Combine(projectRoot, "AuraCom", "Data");
                _dataDirectory = Directory.Exists(dataInAuraCom)
                    ? Path.GetFullPath(dataInAuraCom)
                    : Path.GetFullPath(Path.Combine(projectRoot, "Data"));
            }

            if (!Directory.Exists(_dataDirectory))
            {
                _sessionList.Items.Add("\uB370\uC774\uD130(Data) \uD3F4\uB354\uAC00 \uC5C6\uC2B5\uB2C8\uB2E4.");
                return;
            }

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
                _sessionList.Items.Add(name);
                var lastWrite = File.GetLastWriteTime(file);
                _sessionDisplayMap[name] = (lastWrite.ToString("yyyy-MM-dd"), lastWrite.ToString("HH:mm:ss"), null, "");
            }

            TryEnrichSessionMappingFromDatabase();
            ApplySessionListOrder();
            LoadColorOverrides();
        }
        catch (Exception ex)
        {
            _sessionList.Items.Add($"\uC138\uC158 \uB85C\uB4DC \uC911 \uC624\uB958: {ex.Message}");
        }
    }

    /// <summary>DB 연결 문자열. 한 번 성공하면 캐시해서 재사용(버벅임 방지).</summary>
    private string? GetDbConnectionString()
    {
        if (string.IsNullOrEmpty(_dbPath)) return _cachedConnectionString = null;
        if (_cachedConnectionString != null) return _cachedConnectionString;
        var aceStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";
        var jetStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={_dbPath};Persist Security Info=False;";
        try
        {
            using var conn = new OleDbConnection(aceStr);
            conn.Open();
            return _cachedConnectionString = aceStr;
        }
        catch
        {
            try
            {
                using var conn = new OleDbConnection(jetStr);
                conn.Open();
                return _cachedConnectionString = jetStr;
            }
            catch
            {
                return _cachedConnectionString = aceStr;
            }
        }
    }

    /// <summary>
    /// ??? ???????? ???????????
    /// Data ??????? Data\???\ ????? ???????????????(?????Data ?? ???.
    /// </summary>
    private string? GetSessionFilePath(string fileName)
    {
        if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(_dataDirectory)) return null;
        var path = Path.Combine(_dataDirectory, fileName);
        if (File.Exists(path)) return path;
        var nameOnly = Path.GetFileName(fileName);
        if (string.IsNullOrEmpty(nameOnly)) return null;
        try
        {
            foreach (var fullPath in Directory.GetFiles(_dataDirectory, nameOnly, SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFileName(fullPath), nameOnly, StringComparison.OrdinalIgnoreCase))
                    return fullPath;
            }
        }
        catch { }
        return null;
    }

    /// <summary>??? ??? ?????????? ?????????? D1~D7 ??????????.</summary>
    private static bool IsSessionFileName(string s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length < 3) return false;
        if (s.StartsWith("Th", StringComparison.Ordinal) ||
            s.StartsWith("Desktop", StringComparison.Ordinal) ||
            s.StartsWith("\uC0C8 \uD3F4\uB354", StringComparison.Ordinal)) return false;
        return true;
    }

    /// <summary>????1~7??= ??? ???(??????????: V,G,B,G,G,B,V</summary>
    private static readonly string[] ListPositionColors = { "Violet", "Green", "Blue", "Green", "Green", "Blue", "Violet" };

    /// <summary>
    /// ????1~7?? D1~D7 ??? ??? DB INCOLOR? ????????? ???????? ???, ??? ??? D1~D7 ???????.
    /// </summary>
    private void ApplySessionListOrder()
    {
        _sessionListOrder.Clear();
        int pos = 1;
        foreach (var item in _sessionList.Items)
        {
            if (pos > 7) break;
            if (item is string fn && IsSessionFileName(fn))
            {
                _sessionListOrder[fn] = pos;
                string fallbackColor = ListPositionColors[pos - 1];
                if (_sessionDisplayMap.TryGetValue(fn, out var v))
                    _sessionDisplayMap[fn] = (v.Date, v.Time, v.CustNu,
                        string.IsNullOrWhiteSpace(v.Color) ? fallbackColor : v.Color);
                else
                    _sessionDisplayMap[fn] = ("", "", null, fallbackColor);
                pos++;
            }
        }
    }

    /// <summary>
    /// Data/ColorOverride.txt??? ????????????????? ??. ???? "?????Red|Orange|Yellow|Green|Blue|Violet"
    /// ????? ??????D1?D4?D6?D7 ??? ???.
    /// </summary>
    private void LoadColorOverrides()
    {
        _colorOverride.Clear();
        var dir = _dataDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
        var path = Path.Combine(dir, "ColorOverride.txt");
        if (!File.Exists(path)) return;
        try
        {
            foreach (var line in File.ReadAllLines(path))
            {
                var s = line.Trim();
                if (string.IsNullOrEmpty(s) || s.StartsWith("#", StringComparison.Ordinal)) continue;
                var eq = s.IndexOf('=');
                if (eq <= 0) continue;
                var fileName = s.Substring(0, eq).Trim();
                var color = s.Substring(eq + 1).Trim();
                if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(color)) continue;
                // ???????Red/Orange/Yellow/Green/Blue/Violet ????????????(?????????)
                string? normalized = null;
                foreach (var name in AuraComColorMapping.ColorNames)
                {
                    if (name.Equals(color, StringComparison.OrdinalIgnoreCase))
                    {
                        normalized = name;
                        break;
                    }
                }
                _colorOverride[fileName] = normalized ?? color;
            }
        }
        catch { /* ?? */ }
    }

    /// <summary>
    /// ??? ????? ??? ?????????? DB? ?????AURADATA??? FILENAME??CUSTNU ????????    /// _sessionToCustomerIndex, _customerToSessions, _sessionDisplayMap(?????????????????.
    /// ????????? ?????? ?? ????? ?????
    /// </summary>
    private void TryEnrichSessionMappingFromDatabase()
    {
        return;

        var fileSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var shortToFull = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in _sessionList.Items)
        {
            if (item is string fn)
            {
                fileSet.Add(fn);
                var shortName = Path.GetFileName(fn);
                if (!string.IsNullOrEmpty(shortName) && !shortToFull.ContainsKey(shortName))
                    shortToFull[shortName] = fn;
            }
        }
        if (fileSet.Count == 0) return;

        try
        {
            var connectionString = GetDbConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return;
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();

            DataTable? table = null;
            var hasDate = false;
            var hasTime = false;
            var hasColor = false;
            cmd.CommandText = "SELECT FILENAME, CUSTNUM, ADATE, ATIME, COLOR FROM AURADATA WHERE STATE = 'Nor.' ORDER BY [INDEX]";
            try
            {
                using var adapter = new OleDbDataAdapter(cmd);
                table = new DataTable();
                adapter.Fill(table);
                hasDate = table.Columns.Contains("ADATE");
                hasTime = table.Columns.Contains("ATIME");
                hasColor = table.Columns.Contains("COLOR");
                if (table.Rows.Count > 0) goto EnrichLoaded;
            }
            catch { }
            cmd.CommandText = "SELECT FILENAME, CUSTNU, INDATE, INTIME, INCOLOR FROM AURADATA WHERE STATE = '\uC815\uC0C1' ORDER BY INDF";
            try
            {
                using var adapter = new OleDbDataAdapter(cmd);
                table = new DataTable();
                adapter.Fill(table);
                hasDate = table.Columns.Contains("INDATE");
                hasTime = table.Columns.Contains("INTIME");
                hasColor = table.Columns.Contains("INCOLOR");
                if (table.Rows.Count > 0) goto EnrichLoaded;
            }
            catch { }
            if (table == null || table.Rows.Count == 0) return;

        EnrichLoaded:
            var eng = table!.Columns.Contains("ADATE");
            var dateCol = eng ? "ADATE" : "INDATE";
            var timeCol = eng ? "ATIME" : "INTIME";
            var colorCol = eng ? "COLOR" : "INCOLOR";
            var custNuCol = table.Columns.Contains("CUSTNU") ? "CUSTNU" : (table.Columns.Contains("CUSTNUM") ? "CUSTNUM" : null);
            foreach (DataRow row in table.Rows)
            {
                var fileName = row["FILENAME"] as string;
                if (string.IsNullOrWhiteSpace(fileName)) continue;
                var key = fileSet.Contains(fileName) ? fileName : (shortToFull.TryGetValue(Path.GetFileName(fileName), out var k) ? k : null);
                if (key == null) continue;

                var dateStr = table.Columns.Contains(dateCol) ? FormatDateFromDb(row[dateCol]) : "";
                var timeStr = table.Columns.Contains(timeCol) ? FormatTimeFromDb(row[timeCol]) : "";
                var colorStr = table.Columns.Contains(colorCol) ? Convert.ToString(row[colorCol])?.Trim() ?? "" : "";
                int? custNu = null;
                if (custNuCol != null && int.TryParse(Convert.ToString(row[custNuCol]), out var custIndex))
                {
                    _sessionToCustomerIndex[key] = custIndex;
                    custNu = custIndex;
                    if (!_customerToSessions.TryGetValue(custIndex, out var list))
                    {
                        list = new List<string>();
                        _customerToSessions[custIndex] = list;
                    }
                    list.Add(key);
                }

                if (_sessionDisplayMap.TryGetValue(key, out var existing))
                    _sessionDisplayMap[key] = (
                        string.IsNullOrEmpty(dateStr) ? existing.Date : dateStr,
                        string.IsNullOrEmpty(timeStr) ? existing.Time : timeStr,
                        custNu ?? existing.CustNu,
                        string.IsNullOrEmpty(colorStr) ? existing.Color : colorStr);
                else
                    _sessionDisplayMap[key] = (dateStr, timeStr, custNu, colorStr);
            }
        }
        catch
        {
            // DB ?? ??? ????(??? ?? ????)
        }
    }

    /// <summary>
    /// ???????"????????? ???)"????????? ????? '_'???, ???????? ????? ???????
    /// </summary>
    private static string GetFilePrefix(string fileName)
    {
        var idx = fileName.IndexOf('_');
        return idx > 0 ? fileName.Substring(0, idx) : fileName;
    }

    /// <summary>???????? ????? ?? A, ??(????/?? ???), ???(??? ??. ????? ???.</summary>
    private void InitNavigatorImageList()
    {
        _navigatorImageList.Images.Clear();
        const int size = 16;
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
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(Color.FromArgb(0, 120, 190));
            g.FillEllipse(brush, 4, 0, 6, 6);
            g.FillRectangle(brush, 5, 6, 4, 6);
            _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
        }
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(Color.FromArgb(200, 60, 60));
            g.FillEllipse(brush, 4, 0, 6, 6);
            g.FillRectangle(brush, 5, 6, 4, 6);
            using var font = new Font("Segoe UI", 7f, FontStyle.Bold);
            g.DrawString("!", font, Brushes.White, 6, -1);
            _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
        }
        foreach (var color in new[] { Color.FromArgb(140, 80, 180), Color.FromArgb(80, 160, 80), Color.FromArgb(0, 120, 190), Color.FromArgb(220, 200, 50), Color.FromArgb(230, 140, 50), Color.FromArgb(200, 60, 60) })
        {
            using (var bmp = new Bitmap(size, size))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (var brush = new SolidBrush(color))
                    g.FillEllipse(brush, 2, 2, size - 4, size - 4);
                using (var pen = new Pen(Color.FromArgb(180, 180, 180), 1f))
                    g.DrawEllipse(pen, 2, 2, size - 4, size - 4);
                _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
            }
        }
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(Color.FromArgb(120, 140, 160));
            g.FillEllipse(brush, 2, 2, size - 4, size - 4);
            _navigatorImageList.Images.Add((Bitmap)bmp.Clone());
        }
    }

    private static int GetSessionColorImageIndex(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName)) return 9;
        var n = colorName.Trim();
        return n switch { "Violet" => 3, "Green" => 4, "Blue" => 5, "Yellow" => 6, "Orange" => 7, "Red" => 8, _ => 9 };
    }

    private string GetSessionSortKey(string fileName)
    {
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v)) return fileName ?? "";
        var (date, time, _, _) = v;
        return $"{date ?? ""}_{time ?? ""}_{fileName}";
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

        cmd.CommandText = "SELECT [INDEX], [NAME] FROM CUSTOMERS ORDER BY [INDEX]";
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
        catch { }

        foreach (var pkCol in new[] { "CUSTNUM", "CUSTNU", GetCustomersPkColumnName() }.Distinct())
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

    /// <summary>
    /// AuraCom_eng 동일: 루트 "AuraCom" → 1단계 CUSTOMERS.NAME (테이블 순서) → 2단계 AURADATA 세션(단위/시간). DB 있을 때는 파일 그룹 백업 사용 안 함.
    /// </summary>
    private void LoadNavigatorTree()
    {
        EnsureAllCustomersInSessionMap();
        _navigatorTree.Nodes.Clear();
        var root = new TreeNode("AuraCom") { ImageIndex = 0, SelectedImageIndex = 0, Tag = "AuraComRoot" };
        _navigatorTree.Nodes.Add(root);

        if (!string.IsNullOrEmpty(_dbPath))
        {
            foreach (var kv in _customerToSessions.OrderBy(x => x.Key))
            {
                var custNu = kv.Key;
                var name = GetCustomerDisplayName(custNu);
                var isWarning = string.Equals(name?.Trim(), "Noname", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(name);
                var parentNode = new TreeNode(name) { Tag = custNu, ImageIndex = isWarning ? 2 : 1, SelectedImageIndex = isWarning ? 2 : 1 };
                foreach (var fileName in kv.Value.OrderByDescending(f => _sessionToIndf.TryGetValue(f, out var indf) ? indf : 0).ThenBy(f => GetSessionSortKey(f)))
                {
                    var display = GetSessionDisplayText(fileName);
                    var colorName = GetSessionColorName(fileName);
                    var iconIdx = GetSessionColorImageIndex(colorName);
                    parentNode.Nodes.Add(new TreeNode(display) { Tag = fileName, ImageIndex = iconIdx, SelectedImageIndex = iconIdx });
                }
                root.Nodes.Add(parentNode);
            }
        }
        else
        {
            var allFileNames = new List<string>();
            foreach (var item in _sessionList.Items)
                if (item is string fn) allFileNames.Add(fn);
            var byPrefix = allFileNames.GroupBy(GetFilePrefix).OrderBy(g => g.Key);
            foreach (var grp in byPrefix)
            {
                var firstFile = grp.OrderBy(GetSessionSortKey).FirstOrDefault();
                var custNu = !string.IsNullOrEmpty(firstFile) ? TryGetCustNuForFileName(firstFile) : null;
                var displayName = custNu.HasValue ? GetCustomerDisplayName(custNu.Value) : grp.Key;
                var isWarning = !custNu.HasValue || string.Equals(displayName?.Trim(), "Noname", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(displayName);
                var parentNode = new TreeNode(displayName)
                {
                    Tag = custNu ?? (object)grp.Key,
                    ImageIndex = isWarning ? 2 : 1,
                    SelectedImageIndex = isWarning ? 2 : 1
                };
                foreach (var fileName in grp.OrderByDescending(f => _sessionToIndf.TryGetValue(f, out var indf) ? indf : 0).ThenBy(f => GetSessionSortKey(f)))
                {
                    var display = GetSessionDisplayText(fileName);
                    var colorName = GetSessionColorName(fileName);
                    var iconIdx = GetSessionColorImageIndex(colorName);
                    parentNode.Nodes.Add(new TreeNode(display) { Tag = fileName, ImageIndex = iconIdx, SelectedImageIndex = iconIdx });
                }
                root.Nodes.Add(parentNode);
            }
        }

        if (root.Nodes.Count == 0)
            root.Nodes.Add(new TreeNode("(\uACE0\uAC1D \uC5C6\uC74C)") { ImageIndex = 9, SelectedImageIndex = 9 });

        _navigatorTree.ExpandAll();
    }

    /// <summary>
    /// ?????????? ?????????????? "??? ???" (DB ??? ??? ??????).
    /// </summary>
    private string GetSessionDisplayText(string fileName)
    {
        if (_sessionDisplayMap.TryGetValue(fileName, out var v))
        {
            var (date, time, _, _) = v;
            if (!string.IsNullOrEmpty(date) || !string.IsNullOrEmpty(time))
            {
                var d = (date ?? "").Replace("-", "/");
                return $"{d} {time}".Trim();
            }
        }
        return fileName;
    }

    /// <summary>
    /// ?? ??????/???????????? ??? ?????_sessionDisplayMap???????DB ??? ??? ?????????????.
    /// </summary>
    private void TryEnsureSessionDisplayInfo(string? fileName)
    {
        if (fileName is null || string.IsNullOrEmpty(fileName) || _sessionDisplayMap.ContainsKey(fileName))
            return;

        if (!string.IsNullOrEmpty(_dbPath))
        {
            var fnEsc = (fileName ?? "").Replace("'", "''");
            try
            {
                var connectionString = GetDbConnectionString();
                if (string.IsNullOrEmpty(connectionString)) return;
                using var conn = new OleDbConnection(connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT FILENAME, CUSTNUM, ADATE, ATIME, COLOR FROM AURADATA WHERE STATE = 'Nor.' AND FILENAME = '" + fnEsc + "'";
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    var dateStr = r["ADATE"] is DBNull || r["ADATE"] == null ? "" : FormatDateFromDb(r["ADATE"]);
                    var timeStr = r["ATIME"] is DBNull || r["ATIME"] == null ? "" : FormatTimeFromDb(r["ATIME"]);
                    var colorStr = Convert.ToString(r["COLOR"])?.Trim() ?? "";
                    int? custNu = null;
                    if (int.TryParse(Convert.ToString(r["CUSTNUM"]), out var cn)) custNu = cn;
                    _sessionDisplayMap[fileName!] = (dateStr, timeStr, custNu, colorStr);
                    return;
                }
            }
            catch { }
            try
            {
                var connectionString = GetDbConnectionString();
                if (string.IsNullOrEmpty(connectionString)) return;
                using var conn = new OleDbConnection(connectionString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT FILENAME, CUSTNU, INDATE, INTIME, INCOLOR FROM AURADATA WHERE (STATE = '\uC815\uC0C1' OR STATE = 'Normal') AND FILENAME = '" + fnEsc + "'";
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    var dateStr = r["INDATE"] is DBNull || r["INDATE"] == null ? "" : FormatDateFromDb(r["INDATE"]);
                    var timeStr = r["INTIME"] is DBNull || r["INTIME"] == null ? "" : FormatTimeFromDb(r["INTIME"]);
                    var colorStr = r["INCOLOR"]?.ToString()?.Trim() ?? "";
                    int? custNu = null;
                    if (int.TryParse(Convert.ToString(r["CUSTNU"]), out var cn)) custNu = cn;
                    _sessionDisplayMap[fileName!] = (dateStr, timeStr, custNu, colorStr);
                    return;
                }
            }
            catch { }
        }

        if (_dataDirectory != null && fileName != null)
        {
            var path = GetSessionFilePath(fileName);
            if (path != null)
            {
                var lastWrite = File.GetLastWriteTime(path);
                _sessionDisplayMap[fileName] = (lastWrite.ToString("yyyy-MM-dd"), lastWrite.ToString("HH:mm:ss"), null, "");
            }
        }
    }

    /// <summary>
    /// CUSTNU???????? ?? ?????? ????????????????
    /// </summary>
    private string GetSurname(int? custNu)
    {
        if (!custNu.HasValue) return "";
        var info = TryLoadCustomerFromDatabase(custNu.Value);
        var name = info?.Name?.Trim() ?? "";
        return name.Length > 0 ? name.Substring(0, 1) : "";
    }

    /// <summary>
    /// ?? ?????? ???? ??? ???? "????? ??? ?? (????????: ??????????????.
    /// </summary>
    private string GetRecentSpectrumDisplayText(string fileName)
    {
        TryEnsureSessionDisplayInfo(fileName);
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v))
            return fileName;
        var (date, time, custNu, _) = v;
        var surname = GetSurname(custNu);
        var color = GetSessionColorName(fileName);
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(surname)) parts.Add(surname);
        if (!string.IsNullOrEmpty(date)) parts.Add(date);
        if (!string.IsNullOrEmpty(time)) parts.Add(time);
        if (!string.IsNullOrEmpty(color)) parts.Add(color);
        return parts.Count > 0 ? string.Join(" ", parts) : fileName;
    }

    private string GetCustomerDisplayName(int custNu)
    {
        if (_customerDisplayNameCache.TryGetValue(custNu, out var cached) && !string.IsNullOrWhiteSpace(cached))
            return cached;
        var info = TryLoadCustomerFromDatabase(custNu);
        var name = !string.IsNullOrWhiteSpace(info?.Name) ? info.Name : null;
        if (!string.IsNullOrWhiteSpace(name))
            _customerDisplayNameCache[custNu] = name;
        return !string.IsNullOrWhiteSpace(name) ? name : "\uACE0\uAC1D " + custNu;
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

    /// <summary>???? ??: ????? AURADATA?? CUSTNU ??. _sessionToCustomerIndex ??, ??? DB ??.</summary>
    private int? TryGetCustNuForFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        if (_sessionToCustomerIndex.TryGetValue(fileName, out var idx)) return idx;
        var nameOnly = Path.GetFileName(fileName);
        if (!string.IsNullOrEmpty(nameOnly))
            foreach (var kv in _sessionToCustomerIndex)
                if (string.Equals(Path.GetFileName(kv.Key), nameOnly, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
        if (string.IsNullOrEmpty(_dbPath)) return null;
        var fnEsc = (fileName ?? "").Replace("'", "''");
        var nameOnlyEsc = (nameOnly ?? "").Replace("'", "''");
        try
        {
            var connStr = GetDbConnectionString();
            if (string.IsNullOrEmpty(connStr)) return null;
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT CUSTNUM FROM AURADATA WHERE STATE = 'Nor.' AND (FILENAME = '" + fnEsc + "' OR FILENAME = '" + nameOnlyEsc + "')";
            using var r = cmd.ExecuteReader();
            if (r.Read() && int.TryParse(Convert.ToString(r["CUSTNUM"]), out var cn))
                return cn;
        }
        catch { }
        try
        {
            var connStr = GetDbConnectionString();
            if (string.IsNullOrEmpty(connStr)) return null;
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT CUSTNU FROM AURADATA WHERE (STATE = '\uC815\uC0C1' OR STATE = 'Normal') AND (FILENAME = '" + fnEsc + "' OR FILENAME = '" + nameOnlyEsc + "')";
            using var r = cmd.ExecuteReader();
            if (r.Read() && int.TryParse(Convert.ToString(r["CUSTNU"]), out var cn))
                return cn;
        }
        catch { }
        return null;
    }

    /// <summary>??????????: ??? ??? ???????+????? / ?? ??? ????? ?????+?? ??? ?????. ????? ???.</summary>
    private ContextMenuStrip? _navigatorContextMenu;

    private void InitNavigatorContextMenu()
    {
        _navigatorContextMenu = new ContextMenuStrip();
        _navigatorContextMenu.Opening += NavigatorContextMenuOnOpening;
        _navigatorContextMenu.ItemClicked += NavigatorContextMenuOnItemClicked;
        _navigatorTree.ContextMenuStrip = _navigatorContextMenu;
    }

    /// <summary>?? ??: ?? ??. ??? ??: ?? ? ?? ??(Opening ??? ??? ?? MouseDown?? ???).</summary>
    private void NavigatorTreeOnNodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Node == null) return;
        if (e.Button == MouseButtons.Right)
            _navigatorTree.SelectedNode = e.Node;
    }

    /// <summary>??? ?? ?? ? ??? ?? ??? ??, ???? ??? ??? ?? ???? ??? ?.</summary>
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
        if (node == null) return;

        if (node.Tag is string tag && tag == "AuraComRoot")
        {
            _navigatorContextMenu!.Items.Add(new ToolStripMenuItem("\uACE0\uAC1D\uCD94\uAC00") { Tag = "NavAddCustomer" });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem("\uACE0\uAC1D Data \uB418\uC0B4\uB9AC\uAE30") { Tag = "NavRestoreCustomerData" });
            return;
        }

        if (node.Tag is string && !string.Equals((node.Tag as string), "AuraComRoot", StringComparison.OrdinalIgnoreCase))
        {
            e.Cancel = true;
            return;
        }
        if (node.Tag is int custNu)
        {
            _navigatorContextMenu!.Items.Add(new ToolStripMenuItem("\uC0AD\uC81C") { Tag = ("NavCustomerDelete", custNu) });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem("\uD648\uB9AC\uC2A4\uD2F1\uBD70") { Tag = ("NavHolisticView", custNu) });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem("\uACE0\uAC1D\uC815\uBCF4\uC218\uC815") { Tag = ("NavEditCustomer", custNu) });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem("\uC2A4\uD398\uD2B8\uB7EC\uB354\uAE30\uB85D (\uC624\uB77C\uAE30\uB85D\uBCF4\uAE30)") { Tag = ("NavSpectrumRecord", custNu) });
            _navigatorContextMenu.Items.Add(new ToolStripMenuItem("\uC624\uB77C Data \uB418\uC0B4\uB9AC\uAE30") { Tag = ("NavRestoreAuraData", custNu) });
        }
    }

    private void NavigatorContextMenuOnItemClicked(object? sender, ToolStripItemClickedEventArgs e)
    {
        if (e.ClickedItem?.Tag == null) return;
        if (e.ClickedItem.Tag is string action)
        {
            if (action == "NavAddCustomer") { BtnCustomerRegisterOnClick(null, EventArgs.Empty); return; }
            if (action == "NavRestoreCustomerData")
            {
                MessageBox.Show(this, "\uACE0\uAC1D Data \uB418\uC0B4\uB9AC\uAE30 \uAE30\uB2A5\uC740 \uCD94\uD6C4 \uC5F0\uACB0\uB429\uB2C8\uB2E4.", "\uB124\uBE44\uAC8C\uC774\uD130", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
        }
        if (e.ClickedItem.Tag is (string name, int custNu))
        {
            if (name == "NavCustomerDelete") { NavigatorMenuDeleteCustomer(custNu); return; }
            if (name == "NavHolisticView")
            {
                MessageBox.Show(this, "\uD648\uB9AC\uC2A4\uD2F1\uBD70 \uAE30\uB2A5\uC740 \uCD94\uD6C4 \uC5F0\uACB0\uB429\uB2C8\uB2E4.", "\uB124\uBE44\uAC8C\uC774\uD130", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (name == "NavEditCustomer") { NavigatorMenuEditCustomer(custNu); return; }
            if (name == "NavSpectrumRecord") { NavigatorMenuSpectrumRecord(custNu); return; }
            if (name == "NavRestoreAuraData")
            {
                MessageBox.Show(this, "\uC624\uB77C Data \uB418\uC0B4\uB9AC\uAE30 \uAE30\uB2A5\uC740 \uCD94\uD6C4 \uC5F0\uACB0\uB429\uB2C8\uB2E4.", "\uB124\uBE44\uAC8C\uC774\uD130", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
        }
    }

    private void NavigatorMenuDeleteCustomer(int custNu)
    {
        var name = GetCustomerDisplayName(custNu);
        if (MessageBox.Show(this, $"\uACE0\uAC1D \"{name}\" (\uBC88\uD638 {custNu})\uB97C \uC815\uB9D0 \uC0AD\uC81C\uD558\uC2DC\uACA0\uC2B5\uB2C8\uAE38?\r\nDB\uC5D0\uC11C\uB3C4 \uC0AD\uC81C\uB418\uBA70 \uBCF5\uAD6C\uD560 \uC218 \uC5C6\uC2B5\uB2C8\uB2E4.", "\uACE0\uAC1D \uC0AD\uC81C", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        try
        {
            var connStr = GetDbConnectionString();
            if (string.IsNullOrEmpty(connStr)) return;
            var pkCol = GetCustomersPkColumnName();
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM CUSTOMERS WHERE [" + pkCol + "]=" + custNu;
            cmd.ExecuteNonQuery();
            _customerToSessions.Remove(custNu);
            if (_currentCustomerNu == custNu) { _currentCustomerNu = null; ApplyCustomerToUI(new CustomerInfo()); }
            LoadNavigatorTree();
            MessageBox.Show(this, "\uC0AD\uC81C\uB418\uC5C8\uC2B5\uB2C8\uB2E4.", "\uB124\uBE44\uAC8C\uC774\uD130", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "\uC0AD\uC81C \uC911 \uC624\uB958: " + ex.Message, "\uB124\uBE44\uAC8C\uC774\uD130", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void NavigatorMenuEditCustomer(int custNu)
    {
        _currentCustomerNu = custNu;
        var info = TryLoadCustomerFromDatabase(custNu);
        if (info != null) ApplyCustomerToUI(info);
        else ApplyCustomerToUI(new CustomerInfo());
        _mainTabs.SelectedIndex = 1;
    }

    private void NavigatorMenuSpectrumRecord(int custNu)
    {
        _currentCustomerNu = custNu;
        var info = TryLoadCustomerFromDatabase(custNu);
        if (info != null) ApplyCustomerToUI(info);
        if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0 && _dataDirectory != null)
        {
            var latestFile = list.OrderByDescending(f => GetSessionSortKey(f)).First();
            var path = GetSessionFilePath(latestFile);
            if (path != null)
            {
                UpdateAuraDisplay(path);
                AddToRecentSpectrum(latestFile);
                _mainTabs.SelectedIndex = 0;
                SelectSessionInList(latestFile);
                SelectSessionInNavigator(latestFile);
            }
        }
        _mainTabs.SelectedIndex = 2;
    }

    private void NavigatorTreeOnAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (!_startupDone) return;
        var node = e.Node;
        if (node == null) return;

        if (node.Tag is string fileName && _dataDirectory != null)
        {
            var path = GetSessionFilePath(fileName);
            if (path != null)
            {
                UpdateAuraDisplay(path);
                AddToRecentSpectrum(fileName);
                LoadCustomerForSession(fileName);
                _mainTabs.SelectedIndex = 0;
                SelectSessionInList(fileName);
            }
            return;
        }

        if (node.Parent != null && node.Parent == _navigatorTree.Nodes[0] && node.Tag is int custNu)
        {
            _currentCustomerNu = custNu;
            var info = TryLoadCustomerFromDatabase(custNu);
            if (info != null) ApplyCustomerToUI(info);
            else ApplyCustomerToUI(new CustomerInfo());
            if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0 && _dataDirectory != null)
            {
                var latestFile = list.OrderByDescending(f => GetSessionSortKey(f)).First();
                var path = GetSessionFilePath(latestFile);
                if (path != null)
                {
                    UpdateAuraDisplay(path);
                    SelectSessionInList(latestFile);
                    SelectSessionInNavigator(latestFile);
                }
            }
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
        _recentSpectrumList.Items.Clear();
        foreach (var s in list.Take(5))
            _recentSpectrumList.Items.Add(s);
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

    private void RecentSpectrumListOnDoubleClick(object? sender, EventArgs e)
    {
        if (_dataDirectory == null) return;
        if (_recentSpectrumList.SelectedItem is not string fileName) return;
        var path = GetSessionFilePath(fileName);
        if (path == null) return;
        UpdateAuraDisplay(path);
        LoadCustomerForSession(fileName);
        _mainTabs.SelectedIndex = 0;
        SelectSessionInList(fileName);
    }

    private void SelectSessionInList(string fileName)
    {
        for (int i = 0; i < _sessionList.Items.Count; i++)
        {
            if (_sessionList.Items[i] is string s && s == fileName)
            {
                _sessionList.SelectedIndex = i;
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
        if (_mainTabs.SelectedIndex == 1) // ???? ?
            RefreshHistoryThumbnails();
    }

    /// <summary>
    /// ?????? ???? ??? ?????? ?? ?????? ????????
    /// </summary>
    private void RefreshHistoryThumbnails()
    {
        _historyThumbnails.Controls.Clear();
        if (_dataDirectory == null) return;

        List<string>? list = null;
        if (_currentCustomerNu.HasValue)
            _customerToSessions.TryGetValue(_currentCustomerNu.Value, out list);
        if (list == null || list.Count == 0)
        {
            list = new List<string>();
            foreach (var item in _sessionList.Items)
                if (item is string s) list.Add(s);
        }
        if (list.Count == 0)
        {
            var lbl = new Label { Text = "\uAE30\uB85D \uC0AD\uC9C4 \uC624\uB77C \uC774\uBBF8\uC9C0\uAC00 \uC5C6\uC2B5\uB2C8\uB2E4. \uC138\uC158\uC744 \uC120\uD0DD\uD558\uC138\uC694.", AutoSize = true, Padding = new Padding(8) };
            _historyThumbnails.Controls.Add(lbl);
            return;
        }

        foreach (var fileName in list.OrderByDescending(f => f))
        {
            var path = GetSessionFilePath(fileName);
            var pnl = new Panel { Size = new Size(160, 180), Margin = new Padding(8), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            var pic = new PictureBox
            {
                Size = new Size(150, 150),
                Location = new Point(5, 5),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(8, 16, 32)
            };
            try { if (path != null) pic.ImageLocation = path; } catch { }
            var lbl = new Label { Text = fileName, AutoSize = false, Size = new Size(150, 22), Location = new Point(5, 158), Font = new Font("Segoe UI", 8f), ForeColor = Color.FromArgb(80, 100, 130) };
            pnl.Controls.Add(pic);
            pnl.Controls.Add(lbl);
            pnl.Tag = fileName;
            pnl.Cursor = Cursors.Hand;
            void OnThumbnailDoubleClick(string fn)
            {
                var p = GetSessionFilePath(fn);
                if (p != null) { UpdateAuraDisplay(p); AddToRecentSpectrum(fn); LoadCustomerForSession(fn); _mainTabs.SelectedIndex = 0; SelectSessionInList(fn); }
            }
            pnl.DoubleClick += (_, _) => OnThumbnailDoubleClick(fileName);
            pic.DoubleClick += (_, _) => OnThumbnailDoubleClick(fileName);
            pic.Cursor = Cursors.Hand;
            lbl.DoubleClick += (_, _) => OnThumbnailDoubleClick(fileName);
            lbl.Cursor = Cursors.Hand;
            _historyThumbnails.Controls.Add(pnl);
        }
    }

    private void SessionListOnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_dataDirectory is null)
        {
            return;
        }

        if (_sessionList.SelectedItem is not string selectedName)
        {
            return;
        }

        var path = GetSessionFilePath(selectedName);

        if (path != null)
        {
            try
            {
                UpdateAuraDisplay(path);
                AddToRecentSpectrum(selectedName);
                _mainTabs.SelectedIndex = 0; // ??(Measure) ?
            }
            catch (Exception ex)
            {
                _hintLabel.Text = $"\uC774\uBBF8\uC9C0 \uD45C\uC2DC \uC911 \uC624\uB958: {ex.Message}";
            }
        }

        LoadCustomerForSession(selectedName);
    }

    /// <summary>
    /// 선택한 세션에 해당하는 고객 정보를 DB에서 로드해 UI에 적용.
    /// </summary>
    private void LoadCustomerForSession(string selectedSessionName)
    {
        _currentCustomerNu = null;
        if (!string.IsNullOrEmpty(selectedSessionName) && _sessionToCustomerIndex.TryGetValue(selectedSessionName, out var custIndex))
        {
            _currentCustomerNu = custIndex;
            var info = TryLoadCustomerFromDatabase(custIndex);
            if (info != null)
            {
                ApplyCustomerToUI(info);
                return;
            }
        }

        ApplyCustomerToUI(new CustomerInfo());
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
        var sqlAlias = "SELECT [" + pkCol + "], [NAME] AS CustName, SEX, BIRTH, EMAIL, Phone FROM CUSTOMERS WHERE [" + pkCol + "] = " + custNu;
        var info = TryLoadCustomerWithSqlCore(connectionString, sqlAlias, useCustName: true);
        if (info != null) return info;
        var sqlStar = "SELECT * FROM CUSTOMERS WHERE [" + pkCol + "] = " + custNu;
        return TryLoadCustomerWithSqlCore(connectionString, sqlStar, useCustName: false);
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
                BirthDate = GetString(reader, "BIRTH"),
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
            if (info.Gender?.Trim().StartsWith("?", StringComparison.Ordinal) == true ||
                string.Equals(info.Gender?.Trim(), "M", StringComparison.OrdinalIgnoreCase))
                info.Gender = "?";
            else if (info.Gender?.Trim().StartsWith("?", StringComparison.Ordinal) == true ||
                     string.Equals(info.Gender?.Trim(), "F", StringComparison.OrdinalIgnoreCase))
                info.Gender = "?";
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
        _customerBirthText.Text = info.BirthDate ?? "";
        _customerEmailText.Text = info.Email ?? "";
        var phoneDisplay = info.Phone ?? "";
        if (!string.IsNullOrWhiteSpace(info.Mobile))
            phoneDisplay = string.IsNullOrEmpty(phoneDisplay) ? info.Mobile : $"{phoneDisplay}  /  {info.Mobile}";
        _customerPhoneText.Text = phoneDisplay;
    }

    private CustomerInfo GetCustomerFromUI()
    {
        var info = new CustomerInfo
        {
            Name = _customerNameText.Text.Trim(),
            Gender = _customerGenderText.Text.Trim(),
            BirthDate = _customerBirthText.Text.Trim(),
            Email = _customerEmailText.Text.Trim(),
            Phone = _customerPhoneText.Text.Trim(),
        };
        return info;
    }

    private void BtnCustomerSaveOnClick(object? sender, EventArgs e)
    {
        var info = GetCustomerFromUI();
        if (string.IsNullOrWhiteSpace(info.Name))
        {
            MessageBox.Show("\uC774\uB984\uC744 \uC785\uB825\uD55C \uB4A4 \uC800\uC7A5\uD574 \uC8FC\uC138\uC694.", "\uACE0\uAC1D \uC815\uBCF4", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_currentCustomerNu.HasValue)
        {
            if (TryUpdateCustomerInDatabase(_currentCustomerNu.Value, info))
            {
                MessageBox.Show("\uACE0\uAC1D \uC815\uBCF4\uAC00 \uC800\uC7A5\uB418\uC5C8\uC2B5\uB2C8\uB2E4.", "\uC800\uC7A5 \uC644\uB8CC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("DB\uC5D0 \uC800\uC7A5\uD558\uB294 \uC911 \uC624\uB958\uAC00 \uBC1C\uC0DD\uD588\uC2B5\uB2C8\uB2E4.", "\uC800\uC7A5 \uC2E4\uD328", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else
        {
            if (TryInsertCustomerInDatabase(info, out var newCustNu, out var errMsg))
            {
                _currentCustomerNu = newCustNu;
                MessageBox.Show("\uC0C8 \uACE0\uAC1D\uC73C\uB85C \uC800\uC7A5\uB418\uC5C8\uC2B5\uB2C8\uB2E4.", "\uC800\uC7A5 \uC644\uB8CC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                var msg = "\uC624\uB958: \uACE0\uAC1D \uC800\uC7A5 \uC2E4\uD328.\r\n\r\n\uC0AC\uC6A9: "
                    + (string.IsNullOrWhiteSpace(errMsg) ? "DB \uC5F0\uACB0 \uB610\uB294 CUSTOMERS \uD14C\uC774\uBE4C\uC744 \uD655\uC778\uD558\uC138\uC694." : errMsg);
                MessageBox.Show(msg, "\uC800\uC7A5 \uC2E4\uD328", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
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
        catch { return false; }
    }

    /// <summary>OleDb \u003F \uBB38\uC790 \uBC14\uD2BC \uC624\uB958 \uBC29\uC9C0: \u003F \uB294 \uB9E4\uAC10\uC218\uB85C \uC778\uC2DC\uB418\uC5B4 \uC5EC\uBCF8\uB418\uB294 \u003F \uB294 \uC218\uC815.</summary>
    private static string Esc(object? s)
    {
        var t = (s?.ToString() ?? "").Replace("'", "''").Replace("?", " "); // OleDb \u003F = \uB9E4\uAC10\uC218 \uD328\uB825
        return "'" + t + "'";
    }

    /// <summary>??? CUSTOMERS ??? ??? ???? ?? UPDATE. ?? ??? SET.</summary>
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
                ["COUNTRY"] = info.Country ?? "",
                ["ZIPCODE"] = info.ZipCode ?? "",
                ["ADDRESS"] = info.Address ?? "",
                ["ADDRESS2"] = info.AddressDetail ?? "",
                ["ADDRESS_DETAIL"] = info.AddressDetail ?? "",
                ["TEMPERAMENT"] = info.Temperament ?? "",
                ["MEMO"] = memo ?? "",
                ["NOTE"] = memo ?? "",
                ["HEIGHT"] = info.Height ?? "",
                ["WEIGHT"] = info.Weight ?? "",
                ["BLOODTYPE"] = info.BloodType ?? "",
                ["BLOOD"] = info.BloodType ?? "",
            };
            var setParts = new List<string>();
            foreach (DataRow row in schema.Rows)
            {
                var col = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(col) || string.Equals(col, "CUSTNU", StringComparison.OrdinalIgnoreCase) || string.Equals(col, "CUSTNUM", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!valueByCol.TryGetValue(col, out var strVal)) strVal = "";
                var dbVal = ToDbValueByType(col, strVal, row, typeKey);
                setParts.Add("[" + col + "]=" + ToSqlLiteral(dbVal));
            }
            if (setParts.Count == 0) return false;
            var sql = "UPDATE CUSTOMERS SET " + string.Join(", ", setParts) + " WHERE CUSTNU=" + custNu;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return cmd.ExecuteNonQuery() > 0;
        }
        catch { return false; }
    }

    private static string BuildMemoForDb(CustomerInfo info)
    {
        var memo = (info.Note ?? "").Trim();
        var extra = new List<string>();
        if (!string.IsNullOrWhiteSpace(info.Height)) extra.Add("\uD0A4: " + info.Height + "cm");
        if (!string.IsNullOrWhiteSpace(info.Weight)) extra.Add("\uBAB8\uBB34\uAC8C: " + info.Weight + "kg");
        if (!string.IsNullOrWhiteSpace(info.BloodType)) extra.Add("\uD53C\uC5F0\uD615: " + info.BloodType);
        if (!string.IsNullOrWhiteSpace(info.Address)) extra.Add("\uC8FC\uc18C: " + info.Address);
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

    /// <summary>CUSTOMERS INSERT: \uC2A4\uD0A4\uB9C8\uC5D0\uC11C \uC2E4\uC81C \uCEEC\uB7FC\uBA85 \uC0AC\uC6A9(CUSTNU/CUSTNUM \uB4F1 \uD655\uC778).</summary>
    private static bool TryInsertCustomerSimple(OleDbConnection conn, CustomerInfo info, out int newCustNu, out string? errorMessage)
    {
        newCustNu = 0;
        errorMessage = null;
        var phone = (info.Phone ?? "").Trim();
        if (!string.IsNullOrEmpty(info.Mobile?.Trim()))
            phone = string.IsNullOrEmpty(phone) ? info.Mobile.Trim() : phone + " / " + info.Mobile.Trim();
        var memo = BuildMemoForDb(info);
        const string stateNormal = "\uC815\uC0C1";

        try
        {
            var schema = conn.GetSchema("Columns", new[] { null, null, "CUSTOMERS", null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            var colNames = new List<string>();
            string? pkCol = null;
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(c)) continue;
                colNames.Add(c);
                var cu = c.ToUpperInvariant();
                if ((cu == "CUSTNU" || cu == "CUSTNUM") && pkCol == null)
                    pkCol = c;
            }

            int nextCustNu = 1;
            if (!string.IsNullOrEmpty(pkCol))
            {
                try
                {
                    using (var cmdMax = new OleDbCommand("SELECT MAX([" + pkCol + "]) FROM [CUSTOMERS]", conn))
                    {
                        cmdMax.Parameters.Clear();
                        using (var r = cmdMax.ExecuteReader(System.Data.CommandBehavior.SingleResult))
                        {
                            if (r.Read() && !r.IsDBNull(0))
                                nextCustNu = Convert.ToInt32(r.GetValue(0)) + 1;
                        }
                    }
                }
                catch (Exception exMax)
                {
                    LogDbError("SELECT MAX(" + pkCol + ") \uC624\uB958: " + exMax.Message);
                }
            }

            var valueByCol = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                ["CUSTNU"] = nextCustNu,
                ["CUSTNUM"] = nextCustNu,
                ["NAME"] = info.Name ?? "",
                ["SEX"] = info.Gender ?? "",
                ["BIRTH"] = string.IsNullOrWhiteSpace(info.BirthDate) ? (object)DBNull.Value
                    : DateTime.TryParse(info.BirthDate.Trim(), out var bd) ? bd : (object)DBNull.Value,
                ["BIRTHDAY"] = string.IsNullOrWhiteSpace(info.BirthDate) ? (object)DBNull.Value
                    : DateTime.TryParse(info.BirthDate.Trim(), out var bd2) ? bd2 : (object)DBNull.Value,
                ["PHONE"] = phone,
                ["EMAIL"] = info.Email ?? "",
                ["COUNTRY"] = info.Country ?? "",
                ["MEMO"] = memo ?? "",
                ["NOTE"] = memo ?? "",
                ["STATE"] = stateNormal,
            };

            var insertCols = new List<string>();
            var parameters = new List<object>();
            foreach (var col in colNames)
            {
                if (!valueByCol.TryGetValue(col, out var val)) continue;
                insertCols.Add("[" + col + "]");
                parameters.Add(val);
            }
            if (insertCols.Count == 0)
            {
                errorMessage = "CUSTOMERS \uD14C\uC774\uBE4C\uC5D0 \uC0AC\uC6A9 \uAC00\uB2A5\uD55C \uCEEC\uB7FC\uC774 \uC5C6\uC2B5\uB2C8\uB2E4.";
                return false;
            }

            var placeholders = string.Join(",", parameters.Select(_ => "?"));
            var sql = "INSERT INTO CUSTOMERS (" + string.Join(",", insertCols) + ") VALUES (" + placeholders + ")";
            LogDbError("INSERT \uC2DC\uB3C4 \uCEEC\uB7FC: " + string.Join(",", insertCols));
            using (var cmd = new OleDbCommand(sql, conn))
            {
                cmd.Parameters.Clear();
                foreach (var p in parameters)
                    cmd.Parameters.AddWithValue("?", p);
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
                {
                    errLines.Add($"[OleDb] {err.NativeError} {err.Source}: {err.Message}");
                }
                detail = string.Join("\r\n", errLines);
                LogDbError("OleDb \uC624\uB958:\r\n" + detail + "\r\nStackTrace:\r\n" + (ex.StackTrace ?? ""));
            }
            else
            {
                LogDbError("Exception: " + ex.Message + "\r\nStackTrace:\r\n" + (ex.StackTrace ?? ""));
            }
            errorMessage = ex.Message + "\r\n\r\n(\uC0C1\uC138 \uB0B4\uC6A9\uC740 \uD504\uB85C\uAE45 \uD328\uC158\uC758 AuraComNext_error.log \uD30C\uC77C\uC744 \uCC38\uC870\uD558\uC138\uC624.)";
            return false;
        }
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

    /// <summary>Access INSERT? ???: ??? '...', ?? #...#, ?? ???.</summary>
    private static string ToSqlLiteral(object? val)
    {
        if (val == null || val == DBNull.Value) return "''";
        if (val is DateTime dt) return "#" + dt.ToString("yyyy-MM-dd") + "#";
        if (val is decimal d) return d.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (val is int i) return i.ToString();
        if (val is long l) return l.ToString();
        var s = (val.ToString() ?? "").Replace("'", "''");
        return "'" + s + "'";
    }

    /// <summary>Access/Jet: ?? ??? DateTime, ?? ??? ??, ???? ???.</summary>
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
        var colUpper = colName.ToUpperInvariant();
        bool isDateCol = dataType == 7 || dataType == 11 || colUpper == "BIRTH" || colUpper == "BIRTHDAY";
        bool isNumCol = dataType == 3 || dataType == 4 || dataType == 5 || dataType == 6 || colUpper == "HEIGHT" || colUpper == "WEIGHT";
        if (isDateCol)
        {
            if (string.IsNullOrWhiteSpace(strVal)) return new DateTime(1900, 1, 1);
            if (DateTime.TryParse(strVal.Trim(), out var d)) return d;
            return new DateTime(1900, 1, 1);
        }
        if (isNumCol)
        {
            if (string.IsNullOrWhiteSpace(strVal)) return 0m;
            if (decimal.TryParse(strVal.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var num))
                return num;
            return 0m;
        }
        if (string.IsNullOrWhiteSpace(strVal)) return "";
        return strVal;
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
            _currentAuraImagePath = auraImagePath;
            _hintLabel.Text = $"\uC624\uB77C \uC774\uBBF8\uC9C0: {auraImagePath}";
            var fileName = Path.GetFileName(auraImagePath);
            UpdateSessionHeaderLabel(fileName ?? "");

            if (AuraDisplaySaturation != 1.0 && File.Exists(auraImagePath))
            {
                var oldImage = _imageView.Image;
                _imageView.ImageLocation = null;
                var displayBitmap = LoadAuraImageWithSaturation(auraImagePath, AuraDisplaySaturation);
                _imageView.Image = displayBitmap;
                oldImage?.Dispose();
                if (analyze && displayBitmap != null)
                    AnalyzeImageFromBitmap(displayBitmap, auraImagePath);
            }
            else
            {
                _imageView.Image = null;
                _imageView.ImageLocation = auraImagePath;
                if (analyze)
                    AnalyzeImage(auraImagePath);
            }
        }
        catch (Exception ex)
        {
            _hintLabel.Text = $"\uC774\uBBF8\uC9C0 \uD45C\uC2DC \uC911 \uC624\uB958: {ex.Message}";
        }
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
            var sessionInfo = _historyLabel.Text;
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
    /// ???????? ?????. ColorOverride ??DB/????? ??INCOLOR) ??D1~D7 ???????????? ??????? 100% ????.
    /// </summary>
    private string GetSessionColorName(string fileName)
    {
        if (_colorOverride.TryGetValue(fileName, out var overrideColor) && !string.IsNullOrWhiteSpace(overrideColor))
            return overrideColor.Trim();
        if (_sessionDisplayMap.TryGetValue(fileName, out var v) && !string.IsNullOrWhiteSpace(v.Color))
            return AuraComColorMapping.NormalizeColorFromDb(v.Color);
        if (_sessionListOrder.TryGetValue(fileName, out var pos) && pos >= 1 && pos <= 7)
            return ListPositionColors[pos - 1];
        if (_sessionColorValue.TryGetValue(fileName, out var colorVal))
            return AuraComColorMapping.ValueToColorName(colorVal);
        if (_energyBySession.TryGetValue(fileName, out var energy))
            return AuraComColorMapping.ValueToColorName(energy);
        return "";
    }

    /// <summary>
    /// ??????? ??? ????? "YYYY/MM/DD HH:mm:ss Color" (????????????? ???).
    /// </summary>
    private string GetSessionHeaderText(string fileName)
    {
        TryEnsureSessionDisplayInfo(fileName);
        if (!_sessionDisplayMap.TryGetValue(fileName, out var v))
            return "";
        var (date, time, _, _) = v;
        var color = GetSessionColorName(fileName);
        if (string.IsNullOrEmpty(date) && string.IsNullOrEmpty(time) && string.IsNullOrEmpty(color))
            return "";
        var datePart = string.IsNullOrEmpty(date) ? "" : date.Replace("-", "/");
        var timePart = string.IsNullOrEmpty(time) ? "" : time;
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(datePart)) parts.Add(datePart);
        if (!string.IsNullOrEmpty(timePart)) parts.Add(timePart);
        if (!string.IsNullOrEmpty(color)) parts.Add(color);
        return string.Join(" ", parts);
    }

    /// <summary>
    /// ??? ?? ?????? ??? ??????????? ???????????? ??? ???????????????    /// ???????(AuraComColorMapping, ComputeColorValueFromDistribution)????? ???? ????????
    /// </summary>
    private void AnalyzeImageFromBitmap(Bitmap bmp, string imagePath)
    {
        if (bmp == null) return;
        try
        {
            long total = 0;
            long sumLuma = 0;
            long warm = 0;
            long green = 0;
            long blue = 0;
            long neutral = 0;

            int stepX = Math.Max(1, bmp.Width / 80);
            int stepY = Math.Max(1, bmp.Height / 60);

            for (int y = 0; y < bmp.Height; y += stepY)
            {
                for (int x = 0; x < bmp.Width; x += stepX)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.A < 16) continue;

                    total++;
                    var luma = (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
                    sumLuma += luma;

                    if (c.R > c.G + 20 && c.R > c.B + 20)
                        warm++;
                    else if (c.G >= c.R && c.G >= c.B)
                        green++;
                    else if (c.B > c.R && c.B > c.G)
                        blue++;
                    else
                        neutral++;
                }
            }

            if (total == 0)
            {
                _colorSummaryLabel.Text = "\uC0C9\uC0C1 \uBD84\uD3EC: \uB294\uC740\uC0C9 \uD310\uC5F0\uC5D0 \uC784\uC774 \uC5C6\uC2B5\uB2C8\uB2E4.";
                _energyLevelBar.Value = 0;
                UpdateMeasureCharts(0, 0, 0, 0);
                return;
            }

            double warmPct = warm * 100.0 / total;
            double greenPct = green * 100.0 / total;
            double bluePct = blue * 100.0 / total;
            double coolPct = greenPct + bluePct;
            double neutralPct = neutral * 100.0 / total;

            var avgLuma = sumLuma / (double)total;
            int energy = (int)Math.Round(Math.Clamp(avgLuma / 255.0 * 100.0, 0, 100));

            _colorSummaryLabel.Text =
                $"\uC0C9\uC0C1 \uBD84\uD3EC\n" +
                $"- \uB2E4\uD718\uC0C9(\uB0A8\uC740/\uB204\uC6A9): {warmPct:0}%\n" +
                $"- \uCE58\uC728\uC0C9(\uD478\uB8E8/\uD2B8\uC6A9): {coolPct:0}%\n" +
                $"- \uC911\uC801 {neutralPct:0}%";

            _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
            _energyLabel.Text = $"\uC5D0\uB108\uC9C0 \uB808\uBCA8 ({energy} / 100)";

            UpdateMeasureCharts(energy, warmPct, coolPct, neutralPct);

            string mood;
            if (warmPct >= 60 && energy >= 50)
                mood = "\uB2E4\uD718\uC0C9\uC774 \uC88B\uC740 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC131\uC7A5\uC774 \uC6B4\uC601\uD558\uACE0 \uD64D\uBC31\uD569\uB2C8\uB2E4.";
            else if (coolPct >= 60 && energy <= 40)
                mood = "\uCE58\uC728\uC0C9\uC774 \uB9CE\uC740 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC811\uC218\uD558\uACE0 \uC801\uC815\uC801\uC778 \uC0C1\uD0DC\uC5D0 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            else if (neutralPct >= 50)
                mood = "\uC911\uC801\uC758 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC5B4\uB290 \uD45C\uD604\uC740 \uC5B4\uB824\uC6CC \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            else
                mood = "\uC0C9\uC0C1\uC758 \uBD84\uD3EC\uAC00 \uACE0\uB4E0 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";

            string energyComment = energy >= 70
                ? "\uC5D0\uB108\uC9C0\uAC00 \uD798\uC131\uC801\uC774\uACE0 \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4."
                : (energy >= 40
                    ? "\uC5D0\uB108\uC9C0\uAC00 \uC911\uAC04 \uC218\uC900\uC73C\uB85C \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4."
                    : "\uC5D0\uB108\uC9C0\uAC00 \uB0A8\uC740 \uC218\uC900\uC73C\uB85C \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.");

            _interpretationLabel.Text =
                "\uC0C9\uC0C1 \uBD84\uD3EC\r\n" +
                $"- \uC0C1\uD0DC \uC758\uBBF8: {mood}\r\n" +
                $"- \uC5D0\uB108\uC9C0 \uC810\uACAC: {energyComment}";

            if (imagePath.Contains("\\Data\\", StringComparison.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(imagePath);
                if (!string.IsNullOrEmpty(name))
                {
                    _energyBySession[name] = energy;
                    int colorValue = ComputeColorValueFromDistribution(warmPct, greenPct, bluePct, energy);
                    string colorName = AuraComColorMapping.ValueToColorName(colorValue);
                    if (!_colorOverride.ContainsKey(name))
                    {
                        _sessionColorValue[name] = colorValue;
                        bool isListPos1To7 = _sessionListOrder.TryGetValue(name, out var ord) && ord >= 1 && ord <= 7;
                        if (!isListPos1To7 && _sessionDisplayMap.TryGetValue(name, out var v) && string.IsNullOrWhiteSpace(v.Color))
                            _sessionDisplayMap[name] = (v.Date, v.Time, v.CustNu, colorName);
                        else if (!isListPos1To7 && !_sessionDisplayMap.ContainsKey(name) && _dataDirectory != null)
                        {
                            var path = GetSessionFilePath(name);
                            if (path != null)
                            {
                                var lastWrite = File.GetLastWriteTime(path);
                                _sessionDisplayMap[name] = (lastWrite.ToString("yyyy-MM-dd"), lastWrite.ToString("HH:mm:ss"), null, colorName);
                            }
                        }
                    }
                    UpdateHistoryLabel();
                    UpdateSessionHeaderLabel(name);
                }
            }
        }
        catch (Exception ex)
        {
            _colorSummaryLabel.Text = $"\uBD84\uC11D \uC911 \uC624\uB958: {ex.Message}";
            _energyLevelBar.Value = _energyLevelBar.Minimum;
            _energyLabel.Text = "\uC5D0\uB108\uC9C0 \uB808\uBCA8";
            _interpretationLabel.Text = "\uC138\uC158 \uD574\uC11D\uC744 \uC0DD\uC131\uD558\uB294 \uC911 \uC624\uB958\uAC00 \uBC1C\uC0DD\uD588\uC2B5\uB2C8\uB2E4.";
            UpdateMeasureCharts(0, 0, 0, 0);
        }
    }

    /// <summary>
    /// ??? ???? ????? ??? ?? ????????? ????????????
    /// (??? ?????????????????? ???; ?? ??? ?????AnalyzeImageFromBitmap ???.)
    /// </summary>
    private void AnalyzeImage(string imagePath)
    {
        try
        {
            using var bmp = new Bitmap(imagePath);

            long total = 0;
            long sumLuma = 0;

            long warm = 0;
            long green = 0;
            long blue = 0;
            long neutral = 0;

            int stepX = Math.Max(1, bmp.Width / 80);
            int stepY = Math.Max(1, bmp.Height / 60);

            for (int y = 0; y < bmp.Height; y += stepY)
            {
                for (int x = 0; x < bmp.Width; x += stepX)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.A < 16) continue;

                    total++;
                    var luma = (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
                    sumLuma += luma;

                    if (c.R > c.G + 20 && c.R > c.B + 20)
                        warm++;
                    else if (c.G >= c.R && c.G >= c.B)
                        green++;
                    else if (c.B > c.R && c.B > c.G)
                        blue++;
                    else
                        neutral++;
                }
            }

            if (total == 0)
            {
                _colorSummaryLabel.Text = "\uC0C9\uC0C1 \uBD84\uD3EC: \uB294\uC740\uC0C9 \uD310\uC5F0\uC5D0 \uC784\uC774 \uC5C6\uC2B5\uB2C8\uB2E4.";
                _energyLevelBar.Value = 0;
                UpdateMeasureCharts(0, 0, 0, 0);
                return;
            }

            double warmPct = warm * 100.0 / total;
            double greenPct = green * 100.0 / total;
            double bluePct = blue * 100.0 / total;
            double coolPct = greenPct + bluePct;
            double neutralPct = neutral * 100.0 / total;

            var avgLuma = sumLuma / (double)total;
            // ?? 0~255??0~100 ???? ???????
            int energy = (int)Math.Round(Math.Clamp(avgLuma / 255.0 * 100.0, 0, 100));

            _colorSummaryLabel.Text =
                $"\uC0C9\uC0C1 \uBD84\uD3EC\n" +
                $"- \uB2E4\uD718\uC0C9(\uB0A8\uC740/\uB204\uC6A9): {warmPct:0}%\n" +
                $"- \uCE58\uC728\uC0C9(\uD478\uB8E8/\uD2B8\uC6A9): {coolPct:0}%\n" +
                $"- \uC911\uC801 {neutralPct:0}%";

            _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
            _energyLabel.Text = $"\uC5D0\uB108\uC9C0 \uB808\uBCA8 ({energy} / 100)";

            UpdateMeasureCharts(energy, warmPct, coolPct, neutralPct);

            // \uC0C1\uD0DC \uC758\uBBF8 \uB2E8\uC77C
            string mood;
            if (warmPct >= 60 && energy >= 50)
            {
                mood = "\uB2E8\uD718\uC0C9\uC774 \uC88B\uC740 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC131\uC7A5\uC774 \uC6B4\uC601\uD558\uACE0 \uD64D\uBC31\uD569\uB2C8\uB2E4.";
            }
            else if (coolPct >= 60 && energy <= 40)
            {
                mood = "\uCE58\uC728\uC0C9\uC774 \uB9CE\uC740 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC811\uC218\uD558\uACE0 \uC801\uC815\uC801\uC778 \uC0C1\uD0DC\uC5D0 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }
            else if (neutralPct >= 50)
            {
                mood = "\uC911\uC801\uC758 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC5B4\uB290 \uD45C\uD604\uC740 \uC5B4\uB824\uC6CC \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }
            else
            {
                mood = "\uC0C9\uC0C1\uC758 \uBD84\uD3EC\uAC00 \uACE0\uB4E0 \uC0C1\uD0DC\uC785\uB2C8\uB2E4. \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }

            string energyComment;
            if (energy >= 70)
            {
                energyComment = "\uC5D0\uB108\uC9C0\uAC00 \uD798\uC131\uC801\uC774\uACE0 \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }
            else if (energy >= 40)
            {
                energyComment = "\uC5D0\uB108\uC9C0\uAC00 \uC911\uAC04 \uC218\uC900\uC73C\uB85C \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }
            else
            {
                energyComment = "\uC5D0\uB108\uC9C0\uAC00 \uB0A8\uC740 \uC218\uC900\uC73C\uB85C \uC801\uC740 \uD64D\uBC31\uC774 \uC788\uC744 \uC218 \uC788\uC2B5\uB2C8\uB2E4.";
            }

            _interpretationLabel.Text =
                "\uC0C9\uC0C1 \uBD84\uD3EC\r\n" +
                $"- \uC0C1\uD0DC \uC758\uBBF8: {mood}\r\n" +
                $"- \uC5D0\uB108\uC9C0 \uC810\uACAC: {energyComment}";

            // ?????????????? (Data ?????. ColorOverride? ??????????????????? ???
            if (imagePath.Contains("\\Data\\", StringComparison.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(imagePath);
                if (!string.IsNullOrEmpty(name))
                {
                    _energyBySession[name] = energy;
                    int colorValue = ComputeColorValueFromDistribution(warmPct, greenPct, bluePct, energy);
                    string colorName = AuraComColorMapping.ValueToColorName(colorValue);
                    if (!_colorOverride.ContainsKey(name))
                    {
                        _sessionColorValue[name] = colorValue;
                        bool isListPos1To7 = _sessionListOrder.TryGetValue(name, out var ord) && ord >= 1 && ord <= 7;
                        if (!isListPos1To7 && _sessionDisplayMap.TryGetValue(name, out var v) && string.IsNullOrWhiteSpace(v.Color))
                            _sessionDisplayMap[name] = (v.Date, v.Time, v.CustNu, colorName);
                        else if (!isListPos1To7 && !_sessionDisplayMap.ContainsKey(name) && _dataDirectory != null)
                        {
                            var path = GetSessionFilePath(name);
                            if (path != null)
                            {
                                var lastWrite = File.GetLastWriteTime(path);
                                _sessionDisplayMap[name] = (lastWrite.ToString("yyyy-MM-dd"), lastWrite.ToString("HH:mm:ss"), null, colorName);
                            }
                        }
                    }
                    UpdateHistoryLabel();
                    UpdateSessionHeaderLabel(name);
                }
            }
        }
        catch (Exception ex)
        {
            _colorSummaryLabel.Text = $"\uBD84\uC11D \uC911 \uC624\uB958: {ex.Message}";
            _energyLevelBar.Value = _energyLevelBar.Minimum;
            _energyLabel.Text = "\uC5D0\uB108\uC9C0 \uB808\uBCA8";
            _interpretationLabel.Text = "\uC138\uC158 \uD574\uC11D\uC744 \uC0DD\uC131\uD558\uB294 \uC911 \uC624\uB958\uAC00 \uBC1C\uC0DD\uD588\uC2B5\uB2C8\uB2E4.";
            UpdateMeasureCharts(0, 0, 0, 0);
        }
    }

    /// <summary>
    /// ?? ?????? ??? ??(Balance ???/???, Energy, Activity, Vigor)?????????
    /// ??? ??? ??? ?? ??/??? ??? ?????? ??? ?????????????????????????
    /// </summary>
    private void UpdateMeasureCharts(int energy, double warmPct, double coolPct, double neutralPct)
    {
        try
        {
            float e = Math.Clamp(energy, 0, 100);
            float w = (float)Math.Clamp(warmPct, 0, 100);
            float c = (float)Math.Clamp(coolPct, 0, 100);
            float n = (float)Math.Clamp(neutralPct, 0, 100);
            float vigor = (float)(100 - Math.Abs(50 - energy));
            float[] balanceValues = { w, c, n, e, vigor };
            var barColor = GetCurrentSessionDisplayColor();
            foreach (var panel in new[] { _energyLevelChart, _activityChart, _vigorChart, _balanceRadarChart, _balanceBarChart })
            {
                if (panel is MeasureChartPanel chart)
                    chart.AccentColor = barColor;
            }
            _energyLevelChart.SetData(energy);
            _activityChart.SetData(energy);
            _vigorChart.SetData((int)vigor);
            _balanceRadarChart.SetData(balanceValues);
            _balanceBarChart.SetData(balanceValues);
        }
        catch { }
    }

    /// <summary>??? ??? ?? ?????????????????? ????RGB?????????</summary>
    private Color GetCurrentSessionDisplayColor()
    {
        var fileName = Path.GetFileName(_currentAuraImagePath ?? "");
        var colorName = GetSessionColorName(fileName);
        return AuraComColorMapping.GetDisplayColor(colorName);
    }

    private void UpdateHistoryLabel()
    {
        if (_energyBySession.Count == 0)
        {
            _historyLabel.Text = "\uCD5C\uADFC \uC138\uC158 \uC5D0\uB108\uC9C0: \uAE30\uB85D \uC5C6\uC74C";
            return;
        }

        // ?? ??? 5?? ???????
        var lines = _energyBySession
            .OrderByDescending(kv => kv.Key) // ???????? ???(?????? ??
            .Take(5)
            .Select(kv => $"- {kv.Key}: {kv.Value} / 100");

        _historyLabel.Text = "\uCD5C\uADFC \uC138\uC158 \uC5D0\uB108\uC9C0\r\n" + string.Join("\r\n", lines);
    }

    // ----- ?? 8?? New, Find, Setup, Print, Aura, Self, Save, Exit (????????) -----
    /// <summary>NEW: ??????????????? ???????</summary>
    private void BtnNewOnClick(object? sender, EventArgs e)
    {
        ShowFirstScreen();
        ApplyCustomerToUI(new CustomerInfo());
        _currentCustomerNu = null;
    }

    private void BtnFindOnClick(object? sender, EventArgs e)
    {
        using var dlg = new SearchCustomersForm(_dbPath);
        if (dlg.ShowDialog(this) != DialogResult.OK || !dlg.SelectedCustNu.HasValue) return;
        LoadCustomerByCustNu(dlg.SelectedCustNu.Value);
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
                    MessageBox.Show(this, "\uB124\uBE44\uAC8C\uC774\uD130\uC5D0\uC11C \uAC80\uC0C9\uD558\uC138\uC694.", "\uACE0\uAC1D\uB4F1\uB85D\uC644\uB8CC", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        using var dlg = new SearchCustomersForm(_dbPath, name);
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
            cmd.CommandText = "SELECT [" + pkCol + "] FROM CUSTOMERS WHERE [NAME] LIKE '%" + escaped + "%'";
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
        {
            _portName = dlg.PortName;
            _selfTimerSeconds = dlg.TimerSeconds;
        }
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
                MessageBox.Show(this, "\uB124\uBE44\uAC8C\uC774\uD130\uC5D0\uC11C \uAC80\uC0C9\uD558\uC138\uC694.", "\uACE0\uAC1D\uB4F1\uB85D\uC644\uB8CC",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        _mainTabs.SelectedIndex = 0;
        if (!EnsureSerialConfigured()) return;

        if (TryOpenSerialPort())
        {
            MessageBox.Show("\uC778\uC1C4\uC774 \uC2DC\uC791\uB418\uC5B4 \uC624\uB77C\uC774\uBBF8\uC9C0\uAC00 \uC218\uC2E0\uB429\uB2C8\uB2E4.\n\uC644\uB8CC\uB418\uBA74 \uC790\uB3D9\uC73C\uB85C \uC774\uBBF8\uC9C0\uAC00 \uB4F1\uB85D\uB429\uB2C8\uB2E4.", "\uC544\uC6B0\uB77C",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnSelfOnClick(object? sender, EventArgs e)
    {
        _mainTabs.SelectedIndex = 0;
        var f = new Form { Text = "\uC138\uC77C\uD504 \uC2DC\uC791", Size = new Size(280, 120), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
        var lbl = new Label { Text = "\uC2DC\uC791 \uC804 \uB300\uAE30\uC911...", AutoSize = true, Location = new Point(80, 40) };
        f.Controls.Add(lbl);
        var t = new System.Windows.Forms.Timer { Interval = 1000 };
        int sec = _selfTimerSeconds;
        t.Tick += (_, _) =>
        {
            sec--;
            lbl.Text = $"\uC2DC\uC791 \uC804 \uB300\uAE30\uC911... ({sec}\uCD9C)";
            if (sec <= 0)
            {
                t.Stop();
                f.Close();
                if (EnsureSerialConfigured())
                {
                    TryOpenSerialPort();
                    MessageBox.Show("\uC138\uC77C\uD504 \uC2DC\uC791\uC774 \uC644\uB8CC\uB418\uC5B4 \uC624\uB77C\uC774\uBBF8\uC9C0\uAC00 \uC218\uC2E0\uB429\uB2C8\uB2E4. (\uC774\uBBF8\uC9C0\uAC00 \uB4F1\uB85D\uB429\uB2C8\uB2E4)", "\uC138\uC77C\uD504",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        };
        t.Start();
        f.ShowDialog(this);
    }

    private void BtnSaveOnClick(object? sender, EventArgs e) => BtnCustomerSaveOnClick(sender, e);

    private void BtnExitOnClick(object? sender, EventArgs e) => Application.Exit();

    /// <summary>
    /// ????????? ??? ??????? ?? ?????? ????????.
    /// ??? ?? ??/???????? ????????????
    /// </summary>
    private bool TryOpenSerialPort()
    {
        try
        {
            _serialPort?.Dispose();
            _serialPort = new SerialPort(_portName, 9600, Parity.None, 8, StopBits.One)
            {
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };
            _serialPort.Open();
            // TODO: ??? AuraCom ?????? ?????????? ?? ???/??? ??
            _serialPort.Close();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"\uC2F1\uB9D0 \uD3EC\uD2B8 \uC5F0\uACB0\uC5D0 \uC2DC\uB3C4\uB418\uC9C0 \uC54A\uC558\uC2B5\uB2C8\uB2E4.\n{ex.Message}", "\uC5F0\uACB0 \uC624\uB958",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

}

