using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 고객탐색: 이름/기간 검색, 정렬(이름순서 등), 그리드(번호·고객명·성별·생년월일·전화·최초등록일·촬영횟수), 인쇄/보고서, 확인/취소.
/// </summary>
public class SearchCustomersForm : Form
{
    private readonly string? _dbPath;
    private TextBox _txtName = null!;
    private TextBox _txtYearFrom = null!;
    private TextBox _txtMonthFrom = null!;
    private TextBox _txtDayFrom = null!;
    private TextBox _txtYearTo = null!;
    private TextBox _txtMonthTo = null!;
    private TextBox _txtDayTo = null!;
    private CheckBox _chkPeriod = null!;
    private ComboBox _comboSort = null!;
    private Button _btnSearch = null!;
    private Button _btnPrint = null!;
    private Button _btnReport = null!;
    private DataGridView _grid = null!;
    private Button _btnOk = null!;
    private Button _btnCancel = null!;

    public int? SelectedCustNu { get; private set; }

    public SearchCustomersForm(string? dbPath, string? initialName = null)
    {
        _dbPath = dbPath;
        InitializeComponent();
        if (!string.IsNullOrWhiteSpace(initialName)) _txtName.Text = initialName.Trim();
        PerformSearch();
    }

    private void InitializeComponent()
    {
        Text = "고객탐색";
        Size = new Size(720, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Color.FromArgb(240, 240, 240);

        var topPanel = new Panel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(10), BackColor = Color.FromArgb(240, 240, 240) };

        // 1행: 이름 + 넓은 입력 + 검색 버튼
        var lblName = new Label { Text = "이름", AutoSize = true, Location = new Point(10, 10) };
        _txtName = new TextBox { Width = 220, Location = new Point(50, 7), Anchor = AnchorStyles.Left };
        _btnSearch = new Button { Text = "검색", Width = 60, Location = new Point(278, 6), FlatStyle = FlatStyle.Standard };
        _btnSearch.Click += (_, _) => PerformSearch();

        // 2행: 기간 (년월일 ~ 년월일) + 체크 + 정렬 콤보 + 인쇄/보고서 버튼
        var lblPeriod = new Label { Text = "기간", AutoSize = true, Location = new Point(10, 38) };
        _txtYearFrom = new TextBox { Width = 44, Location = new Point(50, 35), MaxLength = 4 };
        _txtMonthFrom = new TextBox { Width = 28, Location = new Point(98, 35), MaxLength = 2 };
        _txtDayFrom = new TextBox { Width = 28, Location = new Point(130, 35), MaxLength = 2 };
        var lblTilde = new Label { Text = " ~ ", AutoSize = true, Location = new Point(162, 38) };
        _txtYearTo = new TextBox { Width = 44, Location = new Point(178, 35), MaxLength = 4 };
        _txtMonthTo = new TextBox { Width = 28, Location = new Point(226, 35), MaxLength = 2 };
        _txtDayTo = new TextBox { Width = 28, Location = new Point(258, 35), MaxLength = 2 };
        _chkPeriod = new CheckBox { Text = "", Location = new Point(292, 36), AutoSize = true };
        _comboSort = new ComboBox { Width = 90, Location = new Point(312, 35), DropDownStyle = ComboBoxStyle.DropDownList };
        _comboSort.Items.AddRange(new object[] { "이름순서", "번호순서", "최초등록일순서" });
        _comboSort.SelectedIndex = 0;
        _comboSort.SelectedIndexChanged += (_, _) => PerformSearch();
        _btnPrint = new Button { Text = "인쇄", Width = 50, Location = new Point(410, 34), FlatStyle = FlatStyle.Flat };
        _btnPrint.FlatAppearance.BorderSize = 1;
        _btnPrint.Click += BtnPrintOnClick;
        _btnReport = new Button { Text = "보고서", Width = 55, Location = new Point(464, 34), FlatStyle = FlatStyle.Flat };
        _btnReport.FlatAppearance.BorderSize = 1;
        _btnReport.Click += BtnReportOnClick;

        topPanel.Controls.Add(lblName);
        topPanel.Controls.Add(_txtName);
        topPanel.Controls.Add(_btnSearch);
        topPanel.Controls.Add(lblPeriod);
        topPanel.Controls.Add(_txtYearFrom);
        topPanel.Controls.Add(_txtMonthFrom);
        topPanel.Controls.Add(_txtDayFrom);
        topPanel.Controls.Add(lblTilde);
        topPanel.Controls.Add(_txtYearTo);
        topPanel.Controls.Add(_txtMonthTo);
        topPanel.Controls.Add(_txtDayTo);
        topPanel.Controls.Add(_chkPeriod);
        topPanel.Controls.Add(_comboSort);
        topPanel.Controls.Add(_btnPrint);
        topPanel.Controls.Add(_btnReport);

        var today = DateTime.Today;
        _txtYearFrom.Text = today.Year.ToString();
        _txtMonthFrom.Text = today.Month.ToString("00");
        _txtDayFrom.Text = today.Day.ToString("00");
        _txtYearTo.Text = today.Year.ToString();
        _txtMonthTo.Text = today.Month.ToString("00");
        _txtDayTo.Text = today.Day.ToString("00");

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
            BorderStyle = BorderStyle.FixedSingle
        };
        _grid.CellFormatting += GridOnCellFormatting;

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        _btnOk = new Button { Text = "확인", Width = 80, Location = new Point(520, 8) };
        _btnOk.Click += BtnSureOnClick;
        _btnCancel = new Button { Text = "취소", Width = 80, Location = new Point(608, 8) };
        _btnCancel.Click += (_, _) => { SelectedCustNu = null; DialogResult = DialogResult.Cancel; Close(); };
        bottomPanel.Controls.Add(_btnOk);
        bottomPanel.Controls.Add(_btnCancel);

        Controls.Add(_grid);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);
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

    private static string Esc(object? s) => "'" + (s?.ToString() ?? "").Replace("'", "''") + "'";

    private static string? GetConnectionString(string dbPath)
    {
        if (string.IsNullOrEmpty(dbPath)) return null;
        try
        {
            using var conn = new OleDbConnection($"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};Persist Security Info=False;");
            conn.Open();
            return conn.ConnectionString;
        }
        catch
        {
            try
            {
                using var conn = new OleDbConnection($"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={dbPath};Persist Security Info=False;");
                conn.Open();
                return conn.ConnectionString;
            }
            catch { return null; }
        }
    }

    private bool TryParseDate(string y, string m, string d, out int ymdNum)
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
            return;
        }
        try
        {
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            var name = _txtName.Text.Trim();
            var usePeriod = _chkPeriod.Checked;
            var fromNum = 0;
            var toNum = 99991231;
            if (usePeriod)
            {
                if (TryParseDate(_txtYearFrom.Text, _txtMonthFrom.Text, _txtDayFrom.Text, out fromNum)) { }
                if (TryParseDate(_txtYearTo.Text, _txtMonthTo.Text, _txtDayTo.Text, out toNum)) { }
            }

            var orderBy = _comboSort.SelectedIndex switch
            {
                1 => " ORDER BY c.CUSTNU ",
                2 => " ORDER BY MIN(a.INDATE) DESC, c.CUSTNU ",
                _ => " ORDER BY c.[NAME], c.CUSTNU "
            };

            var sql = @"
                SELECT c.CUSTNU AS [번호], c.[NAME] AS [고객명], c.SEX AS [성별], c.BIRTH AS [생년월일], c.Phone AS [전화번호],
                    MIN(a.INDATE) AS [최초등록일], COUNT(a.INDF) AS [촬영횟수]
                FROM CUSTOMERS c
                LEFT JOIN AURADATA a ON a.CUSTNU = c.CUSTNU AND a.STATE = '정상'
                WHERE 1=1 ";
            if (!string.IsNullOrEmpty(name))
                sql += " AND c.[NAME] LIKE " + Esc("%" + name + "%") + " ";
            if (usePeriod)
                sql += " AND c.CUSTNU IN (SELECT CUSTNU FROM AURADATA WHERE STATE='정상' AND INDATE >= " + fromNum + " AND INDATE <= " + toNum + ") ";
            sql += " GROUP BY c.CUSTNU, c.[NAME], c.SEX, c.BIRTH, c.Phone ";
            sql += orderBy;

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            using var adapter = new OleDbDataAdapter(cmd);
            var dt = new DataTable();
            adapter.Fill(dt);
            _grid.DataSource = dt;
        }
        catch
        {
            try
            {
                using var conn = new OleDbConnection(connStr);
                conn.Open();
                var orderBy = _comboSort.SelectedIndex == 1 ? " ORDER BY CUSTNU " : " ORDER BY [NAME], CUSTNU ";
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT CUSTNU AS [번호], [NAME] AS [고객명], SEX AS [성별], BIRTH AS [생년월일], Phone AS [전화번호] FROM CUSTOMERS " + orderBy;
                using var adapter = new OleDbDataAdapter(cmd);
                var dt = new DataTable();
                adapter.Fill(dt);
                dt.Columns.Add("최초등록일", typeof(string));
                dt.Columns.Add("촬영횟수", typeof(int));
                foreach (DataRow r in dt.Rows) { r["최초등록일"] = ""; r["촬영횟수"] = 0; }
                _grid.DataSource = dt;
            }
            catch { _grid.DataSource = null; }
        }
    }

    private void BtnSureOnClick(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow?.Cells.Count > 0 && _grid.CurrentRow.Cells[0].Value != null &&
            int.TryParse(_grid.CurrentRow.Cells[0].Value.ToString(), out var nu))
        {
            SelectedCustNu = nu;
            DialogResult = DialogResult.OK;
        }
        else
            SelectedCustNu = null;
        Close();
    }

    private void BtnPrintOnClick(object? sender, EventArgs e)
    {
        if (_grid.DataSource is not DataTable dt || dt.Rows.Count == 0)
        {
            MessageBox.Show("인쇄할 데이터가 없습니다.", "고객탐색", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show("인쇄 기능은 추후 연결할 수 있습니다.", "고객탐색", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnReportOnClick(object? sender, EventArgs e)
    {
        if (_grid.DataSource is not DataTable dt || dt.Rows.Count == 0)
        {
            MessageBox.Show("보고서로 내보낼 데이터가 없습니다.", "고객탐색", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        MessageBox.Show("보고서 기능은 추후 연결할 수 있습니다.", "고객탐색", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
