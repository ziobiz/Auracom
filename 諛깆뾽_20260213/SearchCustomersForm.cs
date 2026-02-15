using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// FIND: 촬영 기록지 검색 (이름/기간 검색, 결과 테이블). 기존 오라컴 Search customers와 동일.
/// </summary>
public class SearchCustomersForm : Form
{
    private readonly string? _dbPath;
    private TextBox _txtName = null!;
    private DateTimePicker _dateFrom = null!;
    private DateTimePicker _dateTo = null!;
    private Button _btnSearch = null!;
    private DataGridView _grid = null!;
    private Button _btnSure = null!;
    private Button _btnCancel = null!;

    public int? SelectedCustNu { get; private set; }

    public SearchCustomersForm(string? dbPath)
    {
        _dbPath = dbPath;
        InitializeComponent();
        PerformSearch();
    }

    private void InitializeComponent()
    {
        Text = "고객 검색";
        Size = new Size(700, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "이름", AutoSize = true, Anchor = AnchorStyles.Left });
        _txtName = new TextBox { Width = 120 };
        top.Controls.Add(_txtName);
        _btnSearch = new Button { Text = "검색", Width = 70 };
        _btnSearch.Click += (_, _) => PerformSearch();
        top.Controls.Add(_btnSearch);
        top.Controls.Add(new Label { Text = "  기간", AutoSize = true });
        _dateFrom = new DateTimePicker { Width = 100, Format = DateTimePickerFormat.Short };
        top.Controls.Add(_dateFrom);
        top.Controls.Add(new Label { Text = " ~ ", AutoSize = true });
        _dateTo = new DateTimePicker { Width = 100, Format = DateTimePickerFormat.Short };
        top.Controls.Add(_dateTo);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false
        };

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(8) };
        _btnSure = new Button { Text = "확인", Width = 80 };
        _btnSure.Click += BtnSureOnClick;
        _btnCancel = new Button { Text = "취소", Width = 80 };
        _btnCancel.Click += (_, _) => { SelectedCustNu = null; DialogResult = DialogResult.Cancel; Close(); };
        bottom.Controls.Add(_btnSure);
        bottom.Controls.Add(_btnCancel);

        Controls.Add(_grid);
        Controls.Add(bottom);
        Controls.Add(top);
    }

    private void PerformSearch()
    {
        if (string.IsNullOrEmpty(_dbPath))
        {
            _grid.DataSource = null;
            return;
        }
        try
        {
            var connStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={_dbPath};Persist Security Info=False;";
            using var conn = new OleDbConnection(connStr);
            conn.Open();
            var name = _txtName.Text.Trim();
            var from = _dateFrom.Value.Date;
            var to = _dateTo.Value.Date;
            var sql = @"
                SELECT c.CUSTNU AS [No.], c.[NAME] AS Name, c.SEX AS Sex, c.BIRTH AS Birthday, c.Phone AS Phone,
                    COUNT(a.INDF) AS [Freque...]
                FROM CUSTOMERS c
                LEFT JOIN AURADATA a ON a.CUSTNU = c.CUSTNU AND a.STATE = '정상'
                WHERE 1=1 ";
            if (!string.IsNullOrEmpty(name)) sql += " AND c.[NAME] LIKE ? ";
            sql += " GROUP BY c.CUSTNU, c.[NAME], c.SEX, c.BIRTH, c.Phone ";
            sql += " ORDER BY c.CUSTNU ";
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            if (!string.IsNullOrEmpty(name)) cmd.Parameters.AddWithValue("@n", "%" + name + "%");
            using var adapter = new OleDbDataAdapter(cmd);
            var dt = new DataTable();
            adapter.Fill(dt);
            _grid.DataSource = dt;
        }
        catch
        {
            try
            {
                var connStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={_dbPath};Persist Security Info=False;";
                using var conn = new OleDbConnection(connStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT CUSTNU AS [No.], [NAME] AS Name, SEX AS Sex, BIRTH AS Birthday, Phone FROM CUSTOMERS ORDER BY CUSTNU";
                using var adapter = new OleDbDataAdapter(cmd);
                var dt = new DataTable();
                adapter.Fill(dt);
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
}
