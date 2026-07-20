using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 고객검색: CUSTOMERS 기준으로 전체 등록 고객 표시.
/// 확인(선택) / 수정(개인정보 보강) / 검색 / 정렬.
/// </summary>
public class SearchCustomersForm : Form
{
    private readonly string? _dbPath;
    private TextBox _txtName = null!;
    private ComboBox _cmbYearFrom = null!;
    private ComboBox _cmbMonthFrom = null!;
    private ComboBox _cmbDayFrom = null!;
    private ComboBox _cmbYearTo = null!;
    private ComboBox _cmbMonthTo = null!;
    private ComboBox _cmbDayTo = null!;
    private CheckBox _chkPeriod = null!;
    private ComboBox _comboSort = null!;
    private Button _btnSearch = null!;
    private Button _btnEdit = null!;
    private Button _btnPrint = null!;
    private Button _btnReport = null!;
    private DataGridView _grid = null!;
    private Button _btnOk = null!;
    private Button _btnCancel = null!;

    public int? SelectedCustNu { get; private set; }

    /// <summary>고객 개인정보 수정. true 반환 시 목록 새로고침.</summary>
    public Func<int, bool>? EditCustomer { get; set; }

    public SearchCustomersForm(string? dbPath, string? initialName = null)
    {
        _dbPath = dbPath;
        InitializeComponent();
        if (!string.IsNullOrWhiteSpace(initialName)) _txtName.Text = initialName.Trim();
        PerformSearch();
    }

    private static ComboBox CreateDateCombo(int width)
    {
        return new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = width,
            Height = 24,
            FlatStyle = FlatStyle.Standard,
            IntegralHeight = false,
            MaxDropDownItems = 12
        };
    }

    private static void FillYearCombo(ComboBox combo, int selectedYear)
    {
        combo.Items.Clear();
        int thisYear = DateTime.Today.Year;
        for (int y = thisYear; y >= thisYear - 40; y--)
            combo.Items.Add(y.ToString());
        var idx = combo.Items.IndexOf(selectedYear.ToString());
        combo.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private static void FillMonthCombo(ComboBox combo, int selectedMonth)
    {
        combo.Items.Clear();
        for (int m = 1; m <= 12; m++)
            combo.Items.Add(m.ToString("00"));
        combo.SelectedIndex = Math.Clamp(selectedMonth, 1, 12) - 1;
    }

    private static void FillDayCombo(ComboBox combo, int year, int month, int selectedDay)
    {
        combo.Items.Clear();
        int days = 31;
        try { days = DateTime.DaysInMonth(year, month); } catch { }
        for (int d = 1; d <= days; d++)
            combo.Items.Add(d.ToString("00"));
        combo.SelectedIndex = Math.Clamp(selectedDay, 1, days) - 1;
    }

    private void SyncDayCombo(ComboBox yearCombo, ComboBox monthCombo, ComboBox dayCombo)
    {
        int.TryParse(yearCombo.SelectedItem?.ToString(), out var y);
        int.TryParse(monthCombo.SelectedItem?.ToString(), out var m);
        int.TryParse(dayCombo.SelectedItem?.ToString(), out var d);
        if (y <= 0) y = DateTime.Today.Year;
        if (m <= 0) m = 1;
        if (d <= 0) d = 1;
        FillDayCombo(dayCombo, y, m, d);
    }

    private void InitializeComponent()
    {
        Text = "고객검색";
        Size = new Size(820, 540);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Color.FromArgb(240, 240, 240);

        var topPanel = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(10), BackColor = Color.FromArgb(240, 240, 240) };

        var lblName = new Label { Text = "이름", AutoSize = true, Location = new Point(10, 12) };
        _txtName = new TextBox { Width = 220, Location = new Point(50, 9), Anchor = AnchorStyles.Left };
        _btnSearch = new Button { Text = "검색", Width = 60, Location = new Point(278, 8), FlatStyle = FlatStyle.Standard };
        _btnSearch.Click += (_, _) => PerformSearch();
        _txtName.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; PerformSearch(); }
        };

        var today = DateTime.Today;
        var lblPeriod = new Label { Text = "기간", AutoSize = true, Location = new Point(10, 46) };

        _cmbYearFrom = CreateDateCombo(70);
        _cmbMonthFrom = CreateDateCombo(48);
        _cmbDayFrom = CreateDateCombo(48);
        _cmbYearTo = CreateDateCombo(70);
        _cmbMonthTo = CreateDateCombo(48);
        _cmbDayTo = CreateDateCombo(48);

        FillYearCombo(_cmbYearFrom, today.Year);
        FillMonthCombo(_cmbMonthFrom, today.Month);
        FillDayCombo(_cmbDayFrom, today.Year, today.Month, today.Day);
        FillYearCombo(_cmbYearTo, today.Year);
        FillMonthCombo(_cmbMonthTo, today.Month);
        FillDayCombo(_cmbDayTo, today.Year, today.Month, today.Day);

        void WireDayRefresh(ComboBox y, ComboBox m, ComboBox d)
        {
            y.SelectedIndexChanged += (_, _) => SyncDayCombo(y, m, d);
            m.SelectedIndexChanged += (_, _) => SyncDayCombo(y, m, d);
        }
        WireDayRefresh(_cmbYearFrom, _cmbMonthFrom, _cmbDayFrom);
        WireDayRefresh(_cmbYearTo, _cmbMonthTo, _cmbDayTo);

        _cmbYearFrom.Location = new Point(50, 42);
        _cmbMonthFrom.Location = new Point(124, 42);
        _cmbDayFrom.Location = new Point(176, 42);
        var lblTilde = new Label { Text = "~", AutoSize = true, Location = new Point(230, 46) };
        _cmbYearTo.Location = new Point(248, 42);
        _cmbMonthTo.Location = new Point(322, 42);
        _cmbDayTo.Location = new Point(374, 42);

        _chkPeriod = new CheckBox
        {
            Text = "기간적용",
            Location = new Point(430, 44),
            AutoSize = true,
            Checked = false
        };
        _comboSort = new ComboBox { Width = 110, Location = new Point(520, 42), DropDownStyle = ComboBoxStyle.DropDownList };
        _comboSort.Items.AddRange(new object[] { "이름순서", "번호순서", "최초등록일순서" });
        _comboSort.SelectedIndex = 0;
        _comboSort.SelectedIndexChanged += (_, _) => PerformSearch();
        _btnPrint = new Button { Text = "인쇄", Width = 50, Location = new Point(640, 41), FlatStyle = FlatStyle.Flat };
        _btnPrint.FlatAppearance.BorderSize = 1;
        _btnPrint.Click += BtnPrintOnClick;
        _btnReport = new Button { Text = "보고서", Width = 55, Location = new Point(694, 41), FlatStyle = FlatStyle.Flat };
        _btnReport.FlatAppearance.BorderSize = 1;
        _btnReport.Click += BtnReportOnClick;

        topPanel.Controls.Add(lblName);
        topPanel.Controls.Add(_txtName);
        topPanel.Controls.Add(_btnSearch);
        topPanel.Controls.Add(lblPeriod);
        topPanel.Controls.Add(_cmbYearFrom);
        topPanel.Controls.Add(_cmbMonthFrom);
        topPanel.Controls.Add(_cmbDayFrom);
        topPanel.Controls.Add(lblTilde);
        topPanel.Controls.Add(_cmbYearTo);
        topPanel.Controls.Add(_cmbMonthTo);
        topPanel.Controls.Add(_cmbDayTo);
        topPanel.Controls.Add(_chkPeriod);
        topPanel.Controls.Add(_comboSort);
        topPanel.Controls.Add(_btnPrint);
        topPanel.Controls.Add(_btnReport);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _grid.CellFormatting += GridOnCellFormatting;
        _grid.CellDoubleClick += (_, _) => BtnEditOnClick();

        var hint = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            Text = "더블클릭 또는 [수정]으로 개인정보를 보강할 수 있습니다. [확인]으로 해당 고객을 선택합니다.",
            ForeColor = Color.FromArgb(80, 100, 120),
            Padding = new Padding(10, 2, 10, 0)
        };

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8) };
        _btnEdit = new Button { Text = "수정", Width = 80, Location = new Point(8, 10) };
        _btnEdit.Click += (_, _) => BtnEditOnClick();
        _btnOk = new Button { Text = "확인", Width = 80, Location = new Point(620, 10) };
        _btnOk.Click += BtnSureOnClick;
        _btnCancel = new Button { Text = "취소", Width = 80, Location = new Point(708, 10) };
        _btnCancel.Click += (_, _) => { SelectedCustNu = null; DialogResult = DialogResult.Cancel; Close(); };
        bottomPanel.Controls.Add(_btnEdit);
        bottomPanel.Controls.Add(_btnOk);
        bottomPanel.Controls.Add(_btnCancel);

        Controls.Add(_grid);
        Controls.Add(hint);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);
        AcceptButton = _btnOk;
        CancelButton = _btnCancel;
    }

    private void GridOnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value == null || e.ColumnIndex < 0 || _grid == null) return;
        var colName = _grid.Columns[e.ColumnIndex].DataPropertyName ?? _grid.Columns[e.ColumnIndex].Name ?? "";
        if (!colName.Contains("최초등록일", StringComparison.OrdinalIgnoreCase)) return;
        var s = e.Value.ToString()?.Trim() ?? "";
        if (s.Length == 8 && long.TryParse(s, out _))
            e.Value = $"{s.Substring(0, 4)}-{s.Substring(4, 2)}-{s.Substring(6, 2)}";
    }

    private static string Esc(object? s)
    {
        // Jet/OleDb: SQL 안의 ? 는 매개변수로 해석됨
        var t = (s?.ToString() ?? "").Replace("'", "''").Replace("?", " ");
        return "'" + t + "'";
    }

    private static string? GetConnectionString(string dbPath)
    {
        if (string.IsNullOrEmpty(dbPath)) return null;
        var jet = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={dbPath};Persist Security Info=False;";
        var ace = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};Persist Security Info=False;";
        var order = dbPath.EndsWith(".mdb", StringComparison.OrdinalIgnoreCase)
            ? new[] { jet, ace }
            : new[] { ace, jet };
        foreach (var cs in order)
        {
            try
            {
                using var conn = new OleDbConnection(cs);
                conn.Open();
                return cs;
            }
            catch { }
        }
        return null;
    }

    private static HashSet<string> GetTableColumns(OleDbConnection conn, string table)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var schema = conn.GetSchema("Columns", new[] { null, null, table, null });
            var colKey = schema.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
            foreach (DataRow row in schema.Rows)
            {
                var c = row[colKey]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(c)) set.Add(c);
            }
        }
        catch { }
        return set;
    }

    private static string? FindCol(HashSet<string> cols, params string[] candidates)
    {
        foreach (var cand in candidates)
        {
            foreach (var c in cols)
            {
                if (string.Equals(c, cand, StringComparison.OrdinalIgnoreCase))
                    return c;
            }
        }
        return null;
    }

    private static string ResolveCustomersPk(OleDbConnection conn)
    {
        var cols = GetTableColumns(conn, "CUSTOMERS");
        return FindCol(cols, "CUSTNU", "CUSTNUM", "INDEX") ?? "CUSTNU";
    }

    private static string? ResolvePhoneColumn(OleDbConnection conn)
    {
        var cols = GetTableColumns(conn, "CUSTOMERS");
        return FindCol(cols, "PHONE", "TEL", "MOBILE", "MOBILPH", "CELL");
    }

    private static string? ResolveAuraCustColumn(OleDbConnection conn, string customersPk)
    {
        var cols = GetTableColumns(conn, "AURADATA");
        if (cols.Count == 0) return null;
        return FindCol(cols, customersPk, "CUSTNU", "CUSTNUM", "INDEX");
    }

    private bool TryParseDate(string? y, string? m, string? d, out int ymdNum)
    {
        ymdNum = 0;
        if (int.TryParse(y, out var year) && int.TryParse(m, out var month) && int.TryParse(d, out var day))
        {
            if (year >= 1900 && year <= 2100 && month >= 1 && month <= 12 && day >= 1 && day <= 31)
            {
                ymdNum = year * 10000 + month * 100 + day;
                return true;
            }
        }
        return false;
    }

    private int? GetSelectedCustNu()
    {
        if (_grid.CurrentRow?.Cells.Count > 0 && _grid.CurrentRow.Cells[0].Value != null &&
            int.TryParse(_grid.CurrentRow.Cells[0].Value.ToString(), out var nu))
            return nu;
        return null;
    }

    private void BtnEditOnClick()
    {
        var nu = GetSelectedCustNu();
        if (nu == null)
        {
            MessageBox.Show(this, "수정할 고객을 목록에서 선택하세요.", "고객검색",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (EditCustomer == null)
        {
            MessageBox.Show(this, "고객 수정 기능을 사용할 수 없습니다.", "고객검색",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (EditCustomer(nu.Value))
            PerformSearch();
    }

    private void PerformSearch()
    {
        if (string.IsNullOrEmpty(_dbPath))
        {
            _grid.DataSource = null;
            return;
        }
        var connStr = GetConnectionString(_dbPath);
        if (string.IsNullOrEmpty(connStr))
        {
            _grid.DataSource = null;
            MessageBox.Show(this, "데이터베이스에 연결할 수 없습니다.", "고객검색",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();

            var cols = GetTableColumns(conn, "CUSTOMERS");
            var pk = FindCol(cols, "CUSTNU", "CUSTNUM", "INDEX") ?? "CUSTNU";
            var nameCol = FindCol(cols, "NAME", "CUSTNAME", "CUST_NAME") ?? "NAME";
            var sexCol = FindCol(cols, "SEX", "GENDER");
            var birthCol = FindCol(cols, "BIRTH", "BIRTHDAY", "BIRTHDATE");
            var phoneCol = FindCol(cols, "PHONE", "TEL", "MOBILE", "MOBILPH", "CELL");
            var stateCol = FindCol(cols, "STATE");

            var name = _txtName.Text.Trim();
            var usePeriod = _chkPeriod.Checked;
            var fromNum = 0;
            var toNum = 99991231;
            if (usePeriod)
            {
                if (!TryParseDate(
                        _cmbYearFrom.SelectedItem?.ToString(),
                        _cmbMonthFrom.SelectedItem?.ToString(),
                        _cmbDayFrom.SelectedItem?.ToString(), out fromNum))
                    fromNum = 19000101;
                if (!TryParseDate(
                        _cmbYearTo.SelectedItem?.ToString(),
                        _cmbMonthTo.SelectedItem?.ToString(),
                        _cmbDayTo.SelectedItem?.ToString(), out toNum))
                    toNum = 99991231;
            }

            // 존재하는 컬럼만 SELECT — Jet은 없는 컬럼을 매개변수로 오인함
            var selectParts = new List<string>
            {
                "[" + pk + "] AS [번호]",
                "[" + nameCol + "] AS [고객명]"
            };
            selectParts.Add(sexCol != null ? "[" + sexCol + "] AS [성별]" : "'' AS [성별]");
            selectParts.Add(birthCol != null ? "[" + birthCol + "] AS [생년월일]" : "'' AS [생년월일]");
            selectParts.Add(phoneCol != null ? "[" + phoneCol + "] AS [전화번호]" : "'' AS [전화번호]");

            var where = "1=1";
            if (stateCol != null)
            {
                where = "([" + stateCol + "] IS NULL OR [" + stateCol + "]='' OR [" + stateCol + "]='Nor.' OR [" + stateCol + "]='정상')";
            }
            if (!string.IsNullOrEmpty(name))
                where += " AND [" + nameCol + "] LIKE " + Esc("%" + name + "%");

            var orderBy = _comboSort.SelectedIndex == 1
                ? " ORDER BY [" + pk + "] "
                : " ORDER BY [" + nameCol + "], [" + pk + "] ";

            DataTable? dt = null;
            var sql = "SELECT " + string.Join(", ", selectParts) + " FROM [CUSTOMERS] WHERE " + where + orderBy;
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                using var adapter = new OleDbDataAdapter(cmd);
                dt = new DataTable();
                adapter.Fill(dt);
            }
            catch
            {
                // 최소 조회 폴백
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT [" + pk + "] AS [번호], [" + nameCol + "] AS [고객명] FROM [CUSTOMERS]" +
                                 (string.IsNullOrEmpty(name) ? "" : " WHERE [" + nameCol + "] LIKE " + Esc("%" + name + "%")) +
                                 " ORDER BY [" + nameCol + "]";
                using var adapter = new OleDbDataAdapter(cmd);
                dt = new DataTable();
                adapter.Fill(dt);
                if (!dt.Columns.Contains("성별")) dt.Columns.Add("성별", typeof(string));
                if (!dt.Columns.Contains("생년월일")) dt.Columns.Add("생년월일", typeof(string));
                if (!dt.Columns.Contains("전화번호")) dt.Columns.Add("전화번호", typeof(string));
            }

            if (!dt.Columns.Contains("최초등록일"))
                dt.Columns.Add("최초등록일", typeof(string));
            if (!dt.Columns.Contains("촬영횟수"))
                dt.Columns.Add("촬영횟수", typeof(int));

            // AURADATA 보강 (실패해도 목록은 유지)
            Dictionary<int, (string FirstDate, int Count)>? auraStats = null;
            try
            {
                var auraCols = GetTableColumns(conn, "AURADATA");
                var auraCust = FindCol(auraCols, pk, "CUSTNU", "CUSTNUM", "INDEX");
                var dateCol = FindCol(auraCols, "INDATE", "ADATE", "REGDAY", "DATE");
                var countCol = FindCol(auraCols, "INDF", "AINDEX", "FILENAME");
                var auraState = FindCol(auraCols, "STATE");
                if (auraCust != null && dateCol != null)
                {
                    auraStats = new Dictionary<int, (string, int)>();
                    var countExpr = countCol != null ? "COUNT([" + countCol + "])" : "COUNT(*)";
                    var auraWhere = "1=1";
                    if (auraState != null)
                        auraWhere = "([" + auraState + "] IS NULL OR [" + auraState + "]='' OR [" + auraState + "]='Nor.' OR [" + auraState + "]='정상')";
                    using var cmdA = conn.CreateCommand();
                    cmdA.CommandText =
                        "SELECT [" + auraCust + "], MIN([" + dateCol + "]), " + countExpr +
                        " FROM [AURADATA] WHERE " + auraWhere + " GROUP BY [" + auraCust + "]";
                    using var r = cmdA.ExecuteReader();
                    while (r.Read())
                    {
                        if (r.IsDBNull(0)) continue;
                        var id = Convert.ToInt32(r.GetValue(0));
                        var first = r.IsDBNull(1) ? "" : r.GetValue(1)?.ToString()?.Trim() ?? "";
                        var cnt = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2));
                        auraStats[id] = (first, cnt);
                    }
                }
            }
            catch
            {
                auraStats = null;
            }

            var removeRows = new List<DataRow>();
            foreach (DataRow row in dt.Rows)
            {
                var idObj = row["번호"];
                if (idObj == null || idObj == DBNull.Value || !int.TryParse(idObj.ToString(), out var id))
                {
                    row["최초등록일"] = "";
                    row["촬영횟수"] = 0;
                    continue;
                }

                if (auraStats != null && auraStats.TryGetValue(id, out var st))
                {
                    row["최초등록일"] = st.FirstDate;
                    row["촬영횟수"] = st.Count;
                }
                else
                {
                    row["최초등록일"] = "";
                    row["촬영횟수"] = 0;
                }

                if (usePeriod)
                {
                    var first = row["최초등록일"]?.ToString()?.Trim() ?? "";
                    var ymd = NormalizeYmd(first);
                    if (ymd == 0 || ymd < fromNum || ymd > toNum)
                        removeRows.Add(row);
                }
            }

            foreach (var row in removeRows)
                dt.Rows.Remove(row);

            if (_comboSort.SelectedIndex == 2)
            {
                var view = dt.DefaultView;
                view.Sort = "최초등록일 DESC, 번호 ASC";
                _grid.DataSource = view.ToTable();
            }
            else
            {
                _grid.DataSource = dt;
            }
        }
        catch (Exception ex)
        {
            _grid.DataSource = null;
            MessageBox.Show(this, "고객 목록을 불러오지 못했습니다.\r\n" + ex.Message, "고객검색",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static int NormalizeYmd(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length >= 8 && int.TryParse(digits.AsSpan(0, 8), out var ymd))
            return ymd;
        if (DateTime.TryParse(raw, out var dt))
            return dt.Year * 10000 + dt.Month * 100 + dt.Day;
        return 0;
    }

    private void BtnSureOnClick(object? sender, EventArgs e)
    {
        SelectedCustNu = GetSelectedCustNu();
        if (SelectedCustNu == null)
        {
            MessageBox.Show(this, "고객을 선택하세요.", "고객검색",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void BtnPrintOnClick(object? sender, EventArgs e)
    {
        if (_grid.DataSource is not DataTable dt || dt.Rows.Count == 0)
        {
            MessageBox.Show("인쇄할 데이터가 없습니다.", "고객검색", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show("인쇄 기능은 추후 연결할 수 있습니다.", "고객검색", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnReportOnClick(object? sender, EventArgs e)
    {
        if (_grid.DataSource is not DataTable dt || dt.Rows.Count == 0)
        {
            MessageBox.Show("보고서로 내보낼 데이터가 없습니다.", "고객검색", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show("보고서 기능은 추후 연결할 수 있습니다.", "고객검색", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
