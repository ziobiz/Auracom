using System;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Windows.Forms;

namespace AuraComNext;

public partial class MainForm : Form
{
    private string? _dataDirectory;
    private readonly Dictionary<string, int> _energyBySession = new();
    private string? _dbPath;
    private readonly Dictionary<string, int> _sessionToCustomerIndex = new();
    /// <summary>고객별 세션 목록 (네비게이터·히스토리용).</summary>
    private readonly Dictionary<int, List<string>> _customerToSessions = new();
    /// <summary>현재 선택된 세션에 연결된 고객 번호(저장 시 사용).</summary>
    private int? _currentCustomerNu;
    /// <summary>하드웨어 통신용 COM 포트 이름.</summary>
    private string _portName = "COM1";
    /// <summary>Self 측정 타이머(초). 5초 뒤 촬영 시작.</summary>
    private int _selfTimerSeconds = 5;
    /// <summary>현재 열려 있는 시리얼 포트 (있다면).</summary>
    private SerialPort? _serialPort;
    /// <summary>현재 표시 중인 오라 이미지 파일 경로 (이메일 전송용).</summary>
    private string? _currentAuraImagePath;
    /// <summary>폼이 한 번 표시된 후 true. 시작 시 네비 선택으로 첫 화면이 가려지는 것 방지.</summary>
    private bool _startupDone;

    public MainForm()
    {
        InitializeComponent();
        InitDatabasePath();
        LoadFirstScreenImage();
        LoadLogo();
        LoadSessionList();
        LoadNavigatorTree();
        ShowFirstScreen();
        _sessionList.SelectedIndexChanged += SessionListOnSelectedIndexChanged;
        _navigatorTree.AfterSelect += NavigatorTreeOnAfterSelect;
        _mainTabs.SelectedIndexChanged += MainTabsOnSelectedIndexChanged;
        _btnCustomerSave.Click += BtnCustomerSaveOnClick;
        _btnNew.Click += BtnNewOnClick;
        _btnFind.Click += BtnFindOnClick;
        _btnSetup.Click += BtnSetupOnClick;
        _btnPrint.Click += BtnPrintOnClick;
        _btnAura.Click += BtnAuraOnClick;
        _btnSelf.Click += BtnSelfOnClick;
        _btnSave.Click += BtnSaveOnClick;
        _btnExit.Click += BtnExitOnClick;
        _btnEmailReport.Click += BtnEmailReportOnClick;
        Shown += (_, _) =>
        {
            LoadFirstScreenImage();
            ShowFirstScreen();
            _startupDone = true;
        };
    }

    private bool EnsureSerialConfigured()
    {
        if (string.IsNullOrWhiteSpace(_portName))
        {
            MessageBox.Show("통신 포트를 다시 설정해 주세요.", "AuraCom",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        return true;
    }

    /// <summary>첫 화면 이미지 파일 잠금을 해제합니다. 설정에서 같은 파일 덮어쓸 때 호출.</summary>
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
    /// SETUP → Screen에서 설정한 첫 화면 이미지(Picture1~4) 또는 기본 initial.jpg를 로드합니다.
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
                    // ImageLocation은 파일 잠금을 유지해 설정에서 같은 파일 덮어쓰기가 실패하므로 사용하지 않음
                }
                _measureWelcomeImage.Refresh();
                _measureWelcomePanel?.Refresh();
            }
        }
        catch { }
    }

    /// <summary>
    /// 첫 화면(홈)을 표시합니다. NEW 클릭 시 및 시작 시 호출.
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
    /// 측정 화면(오라 이미지 + 분석)을 표시합니다. 네비게이터/히스토리 선택, 오라/자가 촬영 시 호출.
    /// </summary>
    private void ShowMeasureContent()
    {
        _measureWelcomePanel.Visible = false;
        _analysisPanel.Visible = true;
    }

    /// <summary>
    /// AuraComDB.mdb 파일 경로를 찾습니다.
    /// </summary>
    private void InitDatabasePath()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidate = Path.Combine(
                baseDir,
                "..",
                "..",
                "..",
                "..",
                "AuraComDB.mdb");

            candidate = Path.GetFullPath(candidate);

            if (File.Exists(candidate))
            {
                _dbPath = candidate;
            }
        }
        catch
        {
            _dbPath = null;
        }
    }

    /// <summary>
    /// AuraComDB.mdb 의 AURADATA 테이블에서 세션 목록을 로드합니다.
    /// </summary>
    private bool TryLoadSessionsFromDatabase()
    {
        if (string.IsNullOrEmpty(_dbPath))
            return false;

        try
        {
            // 이미지 파일은 기존과 동일하게 Data 폴더에 있다고 가정
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _dataDirectory = Path.Combine(
                baseDir,
                "..",
                "..",
                "..",
                "..",
                "Data");
            _dataDirectory = Path.GetFullPath(_dataDirectory);

            if (!Directory.Exists(_dataDirectory))
            {
                return false;
            }

            var connectionString =
                $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";

            using var conn = new OleDbConnection(connectionString);
            conn.Open();

            // AURADATA 구조에 맞춰 필요한 컬럼만 조회
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT FILENAME, CUSTNU " +
                "FROM AURADATA " +
                "WHERE STATE = '정상' " +
                "ORDER BY INDF";

            using var adapter = new OleDbDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);

            if (table.Rows.Count == 0)
            {
                return false;
            }

            foreach (DataRow row in table.Rows)
            {
                var fileName = row["FILENAME"] as string;
                if (string.IsNullOrWhiteSpace(fileName))
                    continue;

                _sessionList.Items.Add(fileName);

                if (int.TryParse(Convert.ToString(row["CUSTNU"]), out var custIndex))
                {
                    _sessionToCustomerIndex[fileName] = custIndex;
                    if (!_customerToSessions.TryGetValue(custIndex, out var list))
                    {
                        list = new List<string>();
                        _customerToSessions[custIndex] = list;
                    }
                    list.Add(fileName);
                }
            }

            return _sessionList.Items.Count > 0;
        }
        catch
        {
            // DB에 연결하지 못하면 조용히 실패하고 Data 폴더 방식으로 돌아갑니다.
            return false;
        }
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
            // 로고는 선택 요소이므로 오류는 무시
        }
    }

    /// <summary>
    /// AuraComDB.mdb 또는 Data 폴더에서 세션 목록을 왼쪽 리스트에 채웁니다.
    /// </summary>
    private void LoadSessionList()
    {
        _sessionList.Items.Clear();
        _sessionToCustomerIndex.Clear();
        _customerToSessions.Clear();

        // 1순위: AuraComDB.mdb 의 AURADATA 테이블
        if (!string.IsNullOrEmpty(_dbPath) && TryLoadSessionsFromDatabase())
        {
            return;
        }

        // 실패 시: 기존처럼 Data 폴더에서 파일 목록 로드
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _dataDirectory = Path.Combine(
                baseDir,
                "..",
                "..",
                "..",
                "..",
                "Data");

            _dataDirectory = Path.GetFullPath(_dataDirectory);

            if (!Directory.Exists(_dataDirectory))
            {
                _sessionList.Items.Add("데이터 폴더(Data)를 찾지 못했습니다.");
                return;
            }

            var files = Directory.GetFiles(_dataDirectory, "*", SearchOption.TopDirectoryOnly);

            if (files.Length == 0)
            {
                _sessionList.Items.Add("세션 데이터가 없습니다.");
                return;
            }

            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                _sessionList.Items.Add(name);
            }
        }
        catch (Exception ex)
        {
            _sessionList.Items.Add($"세션 목록 로딩 오류: {ex.Message}");
        }
    }

    /// <summary>
    /// 네비게이터 트리를 고객별·세션별로 채웁니다 (촬영 히스토리).
    /// </summary>
    private void LoadNavigatorTree()
    {
        _navigatorTree.Nodes.Clear();
        var root = new TreeNode("AURIC");
        _navigatorTree.Nodes.Add(root);

        if (_customerToSessions.Count > 0)
        {
            foreach (var kv in _customerToSessions.OrderBy(x => GetCustomerDisplayName(x.Key)))
            {
                var custNu = kv.Key;
                var name = GetCustomerDisplayName(custNu);
                var parentNode = new TreeNode(name);
                foreach (var fileName in kv.Value.OrderByDescending(f => f))
                {
                    var childNode = new TreeNode(fileName) { Tag = fileName };
                    parentNode.Nodes.Add(childNode);
                }
                root.Nodes.Add(parentNode);
            }
        }
        else if (_sessionList.Items.Count > 0)
        {
            var flatNode = new TreeNode("세션");
            foreach (var item in _sessionList.Items)
            {
                if (item is string fileName)
                {
                    var childNode = new TreeNode(fileName) { Tag = fileName };
                    flatNode.Nodes.Add(childNode);
                }
            }
            root.Nodes.Add(flatNode);
        }
        else
        {
            root.Nodes.Add(new TreeNode("(기록 없음)"));
        }

        _navigatorTree.ExpandAll();
    }

    private string GetCustomerDisplayName(int custNu)
    {
        var info = TryLoadCustomerFromDatabase(custNu);
        return !string.IsNullOrWhiteSpace(info?.Name) ? info.Name : $"고객 {custNu}";
    }

    private void NavigatorTreeOnAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (!_startupDone) return;
        if (e.Node?.Tag is string fileName && _dataDirectory != null)
        {
            var path = Path.Combine(_dataDirectory, fileName);
            if (File.Exists(path))
            {
                UpdateAuraDisplay(path);
                LoadCustomerForSession(fileName);
                _mainTabs.SelectedIndex = 0; // 측정(Measure) 탭 = 메인 화면
                SelectSessionInList(fileName);
            }
        }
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

    private void MainTabsOnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_mainTabs.SelectedIndex == 1) // 히스토리 탭
            RefreshHistoryThumbnails();
    }

    /// <summary>
    /// 히스토리 탭에 현재 고객의 촬영 기록 썸네일을 표시합니다.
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
            var lbl = new Label { Text = "고객 또는 세션을 선택하면 촬영 기록이 여기에 표시됩니다.", AutoSize = true, Padding = new Padding(8) };
            _historyThumbnails.Controls.Add(lbl);
            return;
        }

        foreach (var fileName in list.OrderByDescending(f => f))
        {
            var path = Path.Combine(_dataDirectory, fileName);
            var pnl = new Panel { Size = new Size(160, 180), Margin = new Padding(8), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            var pic = new PictureBox
            {
                Size = new Size(150, 150),
                Location = new Point(5, 5),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(8, 16, 32)
            };
            try { if (File.Exists(path)) pic.ImageLocation = path; } catch { }
            var lbl = new Label { Text = fileName, AutoSize = false, Size = new Size(150, 22), Location = new Point(5, 158), Font = new Font("Segoe UI", 8f), ForeColor = Color.FromArgb(80, 100, 130) };
            pnl.Controls.Add(pic);
            pnl.Controls.Add(lbl);
            pnl.Tag = fileName;
            pnl.Cursor = Cursors.Hand;
            void OnThumbnailDoubleClick(string fn)
            {
                var p = Path.Combine(_dataDirectory!, fn);
                if (File.Exists(p)) { UpdateAuraDisplay(p); LoadCustomerForSession(fn); _mainTabs.SelectedIndex = 0; SelectSessionInList(fn); }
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

        var path = Path.Combine(_dataDirectory, selectedName);

        if (File.Exists(path))
        {
            try
            {
                UpdateAuraDisplay(path);
                _mainTabs.SelectedIndex = 0; // 측정(Measure) 탭
            }
            catch (Exception ex)
            {
                _hintLabel.Text = $"세션 이미지를 표시하는 중 오류: {ex.Message}";
            }
        }

        LoadCustomerForSession(selectedName);
    }

    /// <summary>
    /// 선택된 세션에 연결된 고객 정보를 DB에서 불러와 고객 정보 패널에 채웁니다.
    /// </summary>
    private void LoadCustomerForSession(string selectedSessionName)
    {
        _currentCustomerNu = null;
        if (_sessionToCustomerIndex.TryGetValue(selectedSessionName, out var custIndex))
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

    /// <summary>
    /// CUSTOMERS 테이블에서 CUSTNU로 고객 한 명을 조회합니다.
    /// 컬럼명은 실제 AuraComDB.mdb 스키마에 맞게 수정 가능합니다.
    /// </summary>
    private CustomerInfo? TryLoadCustomerFromDatabase(int custNu)
    {
        if (string.IsNullOrEmpty(_dbPath))
            return null;

        try
        {
            var connectionString =
                $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";

            using var conn = new OleDbConnection(connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM CUSTOMERS WHERE CUSTNU = ?";
            cmd.Parameters.AddWithValue("@p1", custNu);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return null;

            // 컬럼명은 실제 AuraComDB.mdb 스키마에 맞게 수정 가능 (없으면 GetString이 "" 반환)
            var info = new CustomerInfo
            {
                Name = GetString(reader, "NAME"),
                Gender = GetString(reader, "SEX"),
                BirthDate = GetString(reader, "BIRTH"),
                BirthCalendarType = NormalizeCalendar(GetString(reader, "CALENDAR")),
                Email = GetString(reader, "EMAIL"),
                Country = GetString(reader, "COUNTRY"),
                Temperament = GetString(reader, "TEMPERAMENT"),
                Note = GetString(reader, "MEMO")
            };

            if (string.IsNullOrEmpty(info.Note))
                info.Note = GetString(reader, "NOTE");

            // 성별 표기 통일
            if (info.Gender?.Trim().StartsWith("남", StringComparison.OrdinalIgnoreCase) == true ||
                string.Equals(info.Gender?.Trim(), "M", StringComparison.OrdinalIgnoreCase))
                info.Gender = "남";
            else if (info.Gender?.Trim().StartsWith("녀", StringComparison.OrdinalIgnoreCase) == true ||
                     string.Equals(info.Gender?.Trim(), "F", StringComparison.OrdinalIgnoreCase))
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
        if (string.IsNullOrWhiteSpace(value)) return "양력";
        return value.Trim().Contains("음") ? "음력" : "양력";
    }

    private static string GetString(OleDbDataReader reader, string columnName)
    {
        try
        {
            var idx = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(idx))
                return "";
            var v = reader.GetValue(idx);
            return v?.ToString()?.Trim() ?? "";
        }
        catch
        {
            return "";
        }
    }

    private void ApplyCustomerToUI(CustomerInfo info)
    {
        _customerNameText.Text = info.Name ?? "";
        _customerGenderCombo.SelectedIndex = info.Gender == "녀" ? 2 : (info.Gender == "남" ? 1 : 0);
        if (!string.IsNullOrWhiteSpace(info.BirthDate) &&
            DateTime.TryParse(info.BirthDate, out var birthDate))
        {
            _customerBirthPicker.Checked = true;
            _customerBirthPicker.Value = birthDate;
        }
        else
        {
            _customerBirthPicker.Checked = false;
        }
        _customerBirthCalCombo.SelectedIndex = info.BirthCalendarType == "음력" ? 1 : 0;
        _customerEmailText.Text = info.Email ?? "";
        SetCountryCombo(info.Country ?? "");
        _customerTemperamentText.Text = info.Temperament ?? "";
        _customerNoteText.Text = info.Note ?? "";
    }

    private void SetCountryCombo(string value)
    {
        for (int i = 0; i < _customerCountryCombo.Items.Count; i++)
        {
            if (string.Equals(_customerCountryCombo.Items[i]?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                _customerCountryCombo.SelectedIndex = i;
                return;
            }
        }
        _customerCountryCombo.SelectedIndex = 0;
    }

    private CustomerInfo GetCustomerFromUI()
    {
        var info = new CustomerInfo
        {
            Name = _customerNameText.Text.Trim(),
            Gender = _customerGenderCombo.SelectedIndex == 1 ? "남" : (_customerGenderCombo.SelectedIndex == 2 ? "녀" : ""),
            BirthDate = _customerBirthPicker.Checked ? _customerBirthPicker.Value.ToString("yyyy-MM-dd") : "",
            BirthCalendarType = _customerBirthCalCombo.SelectedIndex == 1 ? "음력" : "양력",
            Email = _customerEmailText.Text.Trim(),
            Country = _customerCountryCombo.SelectedItem?.ToString() ?? "",
            Temperament = _customerTemperamentText.Text.Trim(),
            Note = _customerNoteText.Text.Trim()
        };
        return info;
    }

    private void BtnCustomerSaveOnClick(object? sender, EventArgs e)
    {
        var info = GetCustomerFromUI();
        if (string.IsNullOrWhiteSpace(info.Name))
        {
            MessageBox.Show("이름을 입력한 뒤 저장해 주세요.", "고객 정보", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_currentCustomerNu.HasValue)
        {
            if (TryUpdateCustomerInDatabase(_currentCustomerNu.Value, info))
            {
                MessageBox.Show("고객 정보가 저장되었습니다.", "저장 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("DB에 저장하는 중 오류가 발생했습니다.", "저장 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else
        {
            if (TryInsertCustomerInDatabase(info, out var newCustNu))
            {
                _currentCustomerNu = newCustNu;
                MessageBox.Show("새 고객으로 저장되었습니다.", "저장 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("새 고객 저장 중 오류가 발생했습니다. DB 연결을 확인하거나, 기존 측정 기록을 선택한 뒤 저장해 보세요.", "저장 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private bool TryUpdateCustomerInDatabase(int custNu, CustomerInfo info)
    {
        if (string.IsNullOrEmpty(_dbPath)) return false;
        try
        {
            var connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "UPDATE CUSTOMERS SET [NAME]=?, SEX=?, BIRTH=?, EMAIL=?, COUNTRY=?, TEMPERAMENT=?, MEMO=? WHERE CUSTNU=?";
            cmd.Parameters.AddWithValue("@p1", info.Name);
            cmd.Parameters.AddWithValue("@p2", info.Gender);
            cmd.Parameters.AddWithValue("@p3", info.BirthDate);
            cmd.Parameters.AddWithValue("@p4", info.Email);
            cmd.Parameters.AddWithValue("@p5", info.Country);
            cmd.Parameters.AddWithValue("@p6", info.Temperament);
            cmd.Parameters.AddWithValue("@p7", info.Note);
            cmd.Parameters.AddWithValue("@p8", custNu);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch { return false; }
    }

    private bool TryInsertCustomerInDatabase(CustomerInfo info, out int newCustNu)
    {
        newCustNu = 0;
        if (string.IsNullOrEmpty(_dbPath)) return false;
        try
        {
            var connectionString = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={_dbPath};Persist Security Info=False;";
            using var conn = new OleDbConnection(connectionString);
            conn.Open();
            int nextNu;
            using (var cmdMax = conn.CreateCommand())
            {
                cmdMax.CommandText = "SELECT MAX(CUSTNU) FROM CUSTOMERS";
                var v = cmdMax.ExecuteScalar();
                nextNu = (v is DBNull || v == null) ? 1 : Convert.ToInt32(v) + 1;
            }
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO CUSTOMERS (CUSTNU, [NAME], SEX, BIRTH, EMAIL, COUNTRY, TEMPERAMENT, MEMO) VALUES (?,?,?,?,?,?,?,?)";
            cmd.Parameters.AddWithValue("@p1", nextNu);
            cmd.Parameters.AddWithValue("@p2", info.Name);
            cmd.Parameters.AddWithValue("@p3", info.Gender);
            cmd.Parameters.AddWithValue("@p4", info.BirthDate);
            cmd.Parameters.AddWithValue("@p5", info.Email);
            cmd.Parameters.AddWithValue("@p6", info.Country);
            cmd.Parameters.AddWithValue("@p7", info.Temperament);
            cmd.Parameters.AddWithValue("@p8", info.Note);
            cmd.ExecuteNonQuery();
            newCustNu = nextNu;
            return true;
        }
        catch { return false; }
    }

    private void UpdateAuraDisplay(string auraImagePath, bool analyze = true)
    {
        try
        {
            ShowMeasureContent();
            _imageView.Image = null;
            _imageView.ImageLocation = auraImagePath;
            _currentAuraImagePath = auraImagePath;
            _hintLabel.Text = $"이미지 파일: {auraImagePath}";

            if (analyze)
            {
                AnalyzeImage(auraImagePath);
            }
        }
        catch (Exception ex)
        {
            _hintLabel.Text = $"이미지 표시 중 오류: {ex.Message}";
        }
    }

    private void BtnEmailReportOnClick(object? sender, EventArgs e)
    {
        try
        {
            // 고객 이메일 확인
            var to = _customerEmailText.Text.Trim();
            if (string.IsNullOrWhiteSpace(to))
            {
                MessageBox.Show(this, "고객 이메일이 없습니다. 좌측 고객정보에서 이메일을 입력해 주세요.", "이메일 전송", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var settings = EmailSettingsManager.Load();
            if (string.IsNullOrWhiteSpace(settings.SmtpHost) ||
                string.IsNullOrWhiteSpace(settings.FromAddress))
            {
                MessageBox.Show(this, "이메일 환경 설정이 비어 있습니다.\r\n[설정] → [이메일] 탭에서 SMTP 정보를 먼저 입력해 주세요.", "이메일 전송", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Gmail 등은 SMTP 계정에 전체 이메일이 필요. @ 없으면 발신 이메일로 사용
            var smtpUser = string.IsNullOrWhiteSpace(settings.Username)
                ? settings.FromAddress
                : (settings.SmtpHost.Contains("gmail.com", StringComparison.OrdinalIgnoreCase) && !settings.Username.Contains('@')
                    ? settings.FromAddress
                    : settings.Username);

            // 분석 요약 텍스트 구성
            var customerName = _customerNameText.Text.Trim();
            var sessionInfo = _historyLabel.Text;
            var colorSummary = _colorSummaryLabel.Text;
            var energySummary = $"{_energyLabel.Text} : {_energyLevelBar.Value}";
            var interpretation = _interpretationLabel.Text;

            var body = $@"
<html>
<body>
  <h2>AURIC – 오라 분석 리포트</h2>
  <p><b>고객명:</b> {System.Net.WebUtility.HtmlEncode(customerName)}</p>
  <p><b>세션 정보:</b> {System.Net.WebUtility.HtmlEncode(sessionInfo)}</p>
  <hr/>
  <p><b>색상 분포</b><br/>{System.Net.WebUtility.HtmlEncode(colorSummary)}</p>
  <p><b>에너지 레벨</b><br/>{System.Net.WebUtility.HtmlEncode(energySummary)}</p>
  <p><b>세션 해석</b><br/>{System.Net.WebUtility.HtmlEncode(interpretation)}</p>
  <p>※ 첨부된 이미지가 있을 경우, 해당 손/오라 이미지를 함께 참고해 주세요.</p>
</body>
</html>";

            using var msg = new System.Net.Mail.MailMessage();
            msg.From = new System.Net.Mail.MailAddress(settings.FromAddress, string.IsNullOrWhiteSpace(settings.FromDisplayName) ? settings.FromAddress : settings.FromDisplayName);
            msg.To.Add(to);
            msg.Subject = $"[AURIC] {customerName}님 오라 분석 리포트";
            msg.Body = body;
            msg.IsBodyHtml = true;

            if (!string.IsNullOrWhiteSpace(_currentAuraImagePath) && File.Exists(_currentAuraImagePath))
            {
                try
                {
                    var attach = new System.Net.Mail.Attachment(_currentAuraImagePath);
                    msg.Attachments.Add(attach);
                }
                catch { /* 첨부 실패는 메일 본문만 전송 */ }
            }

            using var client = new System.Net.Mail.SmtpClient(settings.SmtpHost, settings.SmtpPort)
            {
                EnableSsl = settings.UseSsl,
                Credentials = new System.Net.NetworkCredential(smtpUser, settings.Password)
            };

            client.Send(msg);

            MessageBox.Show(this, "이메일을 전송했습니다.", "이메일 전송", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "이메일 전송 중 오류가 발생했습니다.\r\n" + ex.Message, "이메일 전송", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 단순 색/밝기 분석으로 색상 분포 요약과 에너지 레벨을 계산합니다.
    /// </summary>
    private void AnalyzeImage(string imagePath)
    {
        try
        {
            using var bmp = new Bitmap(imagePath);

            long total = 0;
            long sumLuma = 0;

            long warm = 0;   // 빨강/주황/노랑
            long cool = 0;   // 파랑/청록
            long neutral = 0; // 회색/흰색/검정/기타

            // 너무 무겁지 않게 가로세로를 일정 간격으로 샘플링
            int stepX = Math.Max(1, bmp.Width / 80);
            int stepY = Math.Max(1, bmp.Height / 60);

            for (int y = 0; y < bmp.Height; y += stepY)
            {
                for (int x = 0; x < bmp.Width; x += stepX)
                {
                    var c = bmp.GetPixel(x, y);

                    // 알파가 거의 투명하면 스킵
                    if (c.A < 16) continue;

                    total++;

                    // 밝기(Luma) 근사
                    var luma = (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
                    sumLuma += luma;

                    // 색상 분류: 매우 단순화된 규칙
                    if (c.R > c.G + 20 && c.R > c.B + 20)
                    {
                        warm++;
                    }
                    else if (c.G > c.R + 10 && c.G > c.B + 10)
                    {
                        // 녹색 계열은 쿨에 포함
                        cool++;
                    }
                    else if (c.B > c.R + 10 && c.B > c.G + 10)
                    {
                        cool++;
                    }
                    else
                    {
                        neutral++;
                    }
                }
            }

            if (total == 0)
            {
                _colorSummaryLabel.Text = "색상 분포: 분석할 픽셀이 없습니다.";
                _energyLevelBar.Value = 0;
                UpdateMeasureCharts(0, 0, 0, 0);
                return;
            }

            double warmPct = warm * 100.0 / total;
            double coolPct = cool * 100.0 / total;
            double neutralPct = neutral * 100.0 / total;

            var avgLuma = sumLuma / (double)total;
            // 밝기 0~255를 0~100 에너지 레벨로 매핑
            int energy = (int)Math.Round(Math.Clamp(avgLuma / 255.0 * 100.0, 0, 100));

            _colorSummaryLabel.Text =
                $"색상 분포\n" +
                $"- 따뜻한 색(노랑/주황/빨강): {warmPct:0}%\n" +
                $"- 차가운 색(파랑/청록): {coolPct:0}%\n" +
                $"- 중립색: {neutralPct:0}%";

            _energyLevelBar.Value = Math.Clamp(energy, _energyLevelBar.Minimum, _energyLevelBar.Maximum);
            _energyLabel.Text = $"에너지 레벨 ({energy} / 100)";

            UpdateMeasureCharts(energy, warmPct, coolPct, neutralPct);

            // 간단한 텍스트 해석 생성
            string mood;
            if (warmPct >= 60 && energy >= 50)
            {
                mood = "활발하고 외향적인 상태로 보입니다. 에너지가 밖으로 확장되는 경향이 강합니다.";
            }
            else if (coolPct >= 60 && energy <= 40)
            {
                mood = "차분하고 내향적인 상태로 보입니다. 집중·휴식에 좋은 패턴이지만, 활력이 부족할 수 있습니다.";
            }
            else if (neutralPct >= 50)
            {
                mood = "전체적으로 균형 잡힌 중립적인 상태로 보입니다. 큰 기복 없이 안정적인 컨디션입니다.";
            }
            else
            {
                mood = "따뜻한 색과 차가운 색이 섞여 있어, 에너지 흐름이 변화 중인 상태로 보입니다.";
            }

            string energyComment;
            if (energy >= 70)
            {
                energyComment = "에너지 레벨이 높아서 활동·도전적인 일에 적합한 시기입니다.";
            }
            else if (energy >= 40)
            {
                energyComment = "에너지 레벨이 보통 정도로, 일상적인 활동에는 무리가 없지만 과도한 부담은 피하는 것이 좋습니다.";
            }
            else
            {
                energyComment = "에너지 레벨이 낮게 나타나 휴식과 회복이 필요한 상태로 보입니다.";
            }

            _interpretationLabel.Text =
                "세션 해석\r\n" +
                $"- 전체 경향: {mood}\r\n" +
                $"- 에너지 코멘트: {energyComment}";

            // 세션별 에너지 기록 갱신 (Data 폴더 아래 파일만)
            if (imagePath.Contains("\\Data\\", StringComparison.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(imagePath);
                if (!string.IsNullOrEmpty(name))
                {
                    _energyBySession[name] = energy;
                    UpdateHistoryLabel();
                }
            }
        }
        catch (Exception ex)
        {
            _colorSummaryLabel.Text = $"분석 중 오류: {ex.Message}";
            _energyLevelBar.Value = _energyLevelBar.Minimum;
            _energyLabel.Text = "에너지 레벨";
            _interpretationLabel.Text = "세션 해석을 생성하는 중 오류가 발생했습니다.";
            UpdateMeasureCharts(0, 0, 0, 0);
        }
    }

    /// <summary>
    /// 분석 결과로 측정 화면 차트(Balance 원형/막대, Energy, Activity, Vigor)를 갱신합니다.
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
            _energyLevelChart.SetData(energy);
            _activityChart.SetData(energy);
            _vigorChart.SetData((int)vigor);
            _balanceRadarChart.SetData(balanceValues);
            _balanceBarChart.SetData(balanceValues);
        }
        catch { }
    }

    private void UpdateHistoryLabel()
    {
        if (_energyBySession.Count == 0)
        {
            _historyLabel.Text = "최근 세션 에너지: 기록 없음";
            return;
        }

        // 최근 최대 5개만 간단히 표시
        var lines = _energyBySession
            .OrderByDescending(kv => kv.Key) // 파일명 기준 정렬(대략 최신 순)
            .Take(5)
            .Select(kv => $"- {kv.Key}: {kv.Value} / 100");

        _historyLabel.Text = "최근 세션 에너지\r\n" + string.Join("\r\n", lines);
    }

    // ----- 메뉴 8개: New, Find, Setup, Print, Aura, Self, Save, Exit (오라컴 동일) -----
    /// <summary>NEW: 웹 홈처럼 첫 화면으로 돌아갑니다.</summary>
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
        var custNu = dlg.SelectedCustNu.Value;
        _currentCustomerNu = custNu;
        var info = TryLoadCustomerFromDatabase(custNu);
        if (info != null) ApplyCustomerToUI(info);
        if (_customerToSessions.TryGetValue(custNu, out var list) && list.Count > 0 && _dataDirectory != null)
        {
            var firstFile = list.OrderByDescending(f => f).First();
            var path = Path.Combine(_dataDirectory, firstFile);
            if (File.Exists(path)) { UpdateAuraDisplay(path); LoadCustomerForSession(firstFile); _mainTabs.SelectedIndex = 0; }
        }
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
    /// 설정 창에서 "적용" 클릭 시 호출. 선택한 첫 화면 슬롯을 바로 반영합니다.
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

    private void BtnPrintOnClick(object? sender, EventArgs e)
    {
        MessageBox.Show("프린터 인쇄 기능은 추후 연결됩니다.", "인쇄", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnAuraOnClick(object? sender, EventArgs e)
    {
        _mainTabs.SelectedIndex = 0;
        if (!EnsureSerialConfigured()) return;

        if (TryOpenSerialPort())
        {
            MessageBox.Show("장비와의 통신 채널이 열렸습니다.\n실제 측정 프로토콜은 추후에 추가합니다.", "측정",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnSelfOnClick(object? sender, EventArgs e)
    {
        _mainTabs.SelectedIndex = 0;
        var f = new Form { Text = "타이머 측정", Size = new Size(280, 120), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
        var lbl = new Label { Text = "잠시 기다려 주세요.", AutoSize = true, Location = new Point(80, 40) };
        f.Controls.Add(lbl);
        var t = new System.Windows.Forms.Timer { Interval = 1000 };
        int sec = _selfTimerSeconds;
        t.Tick += (_, _) =>
        {
            sec--;
            lbl.Text = $"잠시 기다려 주세요. ({sec}초)";
            if (sec <= 0)
            {
                t.Stop();
                f.Close();
                if (EnsureSerialConfigured())
                {
                    TryOpenSerialPort();
                    MessageBox.Show("타이머 측정 신호를 장비로 전송하는 위치입니다. (프로토콜 추후 구현)", "타이머",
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
    /// 장비와의 기본 통신 채널을 열어 보는 테스트용 메서드입니다.
    /// 실제 측정 명령/프로토콜은 추후에 추가합니다.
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
            // TODO: 실제 AuraCom 하드웨어 프로토콜에 맞는 명령 전송/수신 구현
            _serialPort.Close();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"통신 포트를 여는 중 오류가 발생했습니다.\n{ex.Message}", "통신",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}

