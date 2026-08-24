using System.ComponentModel;
using System.IO.Ports;
using System.Text;

namespace AuraSensorTestTool;

public sealed class MainForm : Form
{
    private readonly ComboBox _comboPort = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly ComboBox _comboLang = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly Label _lblLang = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
    private readonly Label _lblCom = new() { AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
    private readonly Button _btnRefresh = new() { AutoSize = true };
    private readonly Button _btnMeasure = new() { AutoSize = true, Height = 32 };
    private readonly Button _btnFullTest = new() { AutoSize = true, Height = 32 };
    private readonly Button _btnSaveReport = new() { AutoSize = true };
    private readonly Button _btnParseFile = new() { AutoSize = true };
    private readonly CheckBox _chkDtr = new() { Text = "DTR", Checked = true, AutoSize = true };
    private readonly CheckBox _chkRts = new() { Text = "RTS", Checked = true, AutoSize = true };
    private readonly Label _lblStatus = new() { AutoSize = true, ForeColor = Color.DarkBlue };
    private readonly Label _lblSummary = new() { AutoSize = true };
    private readonly TextBox _txtLog = new() { Multiline = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, ReadOnly = true };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly DataGridView _gridTests = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly TextBox _txtAdata = new() { ReadOnly = true, Dock = DockStyle.Top, Height = 48 };
    private readonly Label _lblColor = new() { AutoSize = true };

    private SensorTestReport? _lastReport;
    private readonly BackgroundWorker _worker = new();

    public MainForm()
    {
        Size = new Size(1100, 780);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 600);

        BuildLayout();
        _txtLog.Font = new Font("Consolas", 9);
        _txtAdata.Font = new Font("Consolas", 9);
        _lblColor.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 10, FontStyle.Bold);
        _lblSummary.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 11, FontStyle.Bold);
        InitGrid();
        InitLangCombo();
        ApplyLanguage();
        InitWorker();
        RefreshPorts();

        _btnRefresh.Click += (_, _) => RefreshPorts();
        _btnMeasure.Click += (_, _) => RunMeasureOnly();
        _btnFullTest.Click += (_, _) => RunFullTest();
        _btnSaveReport.Click += (_, _) => SaveReport();
        _btnParseFile.Click += (_, _) => ParseLogFile();
        _comboLang.SelectedIndexChanged += (_, _) => OnLangChanged();
    }

    private void InitLangCombo()
    {
        _comboLang.Items.Clear();
        _comboLang.Items.Add("한국어");
        _comboLang.Items.Add("English");
        _comboLang.Items.Add("中文");
        _comboLang.SelectedIndex = 0;
    }

    private void OnLangChanged()
    {
        Loc.Current = _comboLang.SelectedIndex switch
        {
            1 => AppLang.En,
            2 => AppLang.Zh,
            _ => AppLang.Ko
        };
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        Text = Loc.T("AppTitle");
        _lblLang.Text = Loc.T("Lang") + ":";
        _lblCom.Text = "COM:";
        _btnRefresh.Text = Loc.T("Refresh");
        _btnMeasure.Text = Loc.T("Measure");
        _btnFullTest.Text = Loc.T("FullTest");
        _btnSaveReport.Text = Loc.T("SaveReport");
        _btnParseFile.Text = Loc.T("ParseFile");

        if (_grid.Columns.Count >= 8)
        {
            _grid.Columns[0].HeaderText = Loc.T("ColSample");
            _grid.Columns[6].HeaderText = Loc.T("ColChecksum");
            _grid.Columns[7].HeaderText = Loc.T("ColResult");
        }
        if (_gridTests.Columns.Count >= 5)
        {
            _gridTests.Columns[1].HeaderText = Loc.T("ColResult");
            _gridTests.Columns[2].HeaderText = Loc.T("ColItem");
            _gridTests.Columns[3].HeaderText = Loc.T("ColDetail");
            _gridTests.Columns[4].HeaderText = Loc.T("ColNote");
        }
    }

    private void BuildLayout()
    {
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8),
            WrapContents = true
        };
        top.Controls.Add(_lblLang);
        top.Controls.Add(_comboLang);
        top.Controls.Add(_lblCom);
        top.Controls.Add(_comboPort);
        top.Controls.Add(_btnRefresh);
        top.Controls.Add(_chkDtr);
        top.Controls.Add(_chkRts);
        top.Controls.Add(_btnMeasure);
        top.Controls.Add(_btnFullTest);
        top.Controls.Add(_btnParseFile);
        top.Controls.Add(_btnSaveReport);

        var info = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(8, 0, 8, 4) };
        info.Controls.Add(_lblStatus);
        _lblStatus.Location = new Point(8, 4);
        info.Controls.Add(_lblSummary);
        _lblSummary.Location = new Point(8, 24);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(8) };
        bottom.Controls.Add(_lblColor);
        _lblColor.Dock = DockStyle.Bottom;
        bottom.Controls.Add(_txtAdata);

        var center = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 220
        };
        center.Panel1.Controls.Add(_txtLog);
        var lowerSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 520
        };
        lowerSplit.Panel1.Controls.Add(_grid);
        lowerSplit.Panel2.Controls.Add(_gridTests);
        center.Panel2.Controls.Add(lowerSplit);

        Controls.Add(center);
        Controls.Add(bottom);
        Controls.Add(info);
        Controls.Add(top);
    }

    private void InitGrid()
    {
        _grid.Columns.Add("Idx", Loc.T("ColSample"));
        _grid.Columns.Add("Ch0", "Ch0");
        _grid.Columns.Add("Ch1", "Ch1");
        _grid.Columns.Add("Ch2", "Ch2");
        _grid.Columns.Add("Ch3", "Ch3");
        _grid.Columns.Add("Ch4", "Ch4");
        _grid.Columns.Add("CS", Loc.T("ColChecksum"));
        _grid.Columns.Add("OK", Loc.T("ColResult"));

        _gridTests.Columns.Add("Id", "ID");
        _gridTests.Columns.Add("Pass", Loc.T("ColResult"));
        _gridTests.Columns.Add("Title", Loc.T("ColItem"));
        _gridTests.Columns.Add("Detail", Loc.T("ColDetail"));
        _gridTests.Columns.Add("Note", Loc.T("ColNote"));
    }

    private void InitWorker()
    {
        _worker.DoWork += (_, e) =>
        {
            var args = (WorkerArgs)e.Argument!;
            if (args.Mode == WorkerMode.Measure)
            {
                var m = AuraComSensorProtocol.Measure(args.Port, line => args.LogLines.Add(line));
                e.Result = new WorkerResult { Measure = m };
            }
            else
            {
                var r = SensorTestRunner.RunFullTest(args.Port, line => args.LogLines.Add(line));
                e.Result = new WorkerResult { Report = r, Measure = r.Measure };
            }
        };
        _worker.RunWorkerCompleted += (_, e) =>
        {
            SetBusy(false);
            if (e.Error != null)
            {
                AppendLog(Loc.Tf("ErrorPrefix", e.Error.Message));
                _lblStatus.Text = Loc.T("ErrorOccurred");
                return;
            }
            var wr = (WorkerResult)e.Result!;
            if (wr.Report != null)
                ApplyReport(wr.Report);
            else if (wr.Measure != null)
                ApplyMeasure(wr.Measure);
        };
    }

    private void RefreshPorts()
    {
        var sel = _comboPort.SelectedItem as string;
        _comboPort.Items.Clear();
        foreach (var p in SerialPort.GetPortNames().OrderBy(x => x))
            _comboPort.Items.Add(p);
        if (sel != null && _comboPort.Items.Contains(sel))
            _comboPort.SelectedItem = sel;
        else if (_comboPort.Items.Count > 0)
            _comboPort.SelectedIndex = 0;
    }

    private string? SelectedPort()
    {
        if (_comboPort.SelectedItem is not string p || string.IsNullOrWhiteSpace(p))
        {
            MessageBox.Show(Loc.T("SelectPort"), Loc.T("Info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }
        return p;
    }

    private void RunMeasureOnly()
    {
        var port = SelectedPort();
        if (port == null) return;
        StartWorker(WorkerMode.Measure, port);
    }

    private void RunFullTest()
    {
        var port = SelectedPort();
        if (port == null) return;
        var r = MessageBox.Show(Loc.T("FullTestGuide"), Loc.T("FullTestTitle"),
            MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
        if (r != DialogResult.OK) return;
        StartWorker(WorkerMode.FullTest, port);
    }

    private void StartWorker(WorkerMode mode, string port)
    {
        if (_worker.IsBusy) return;
        _txtLog.Clear();
        _grid.Rows.Clear();
        _gridTests.Rows.Clear();
        _txtAdata.Clear();
        _lblColor.Text = "";
        _lblSummary.Text = "";
        SetBusy(true);
        _lblStatus.Text = mode == WorkerMode.FullTest ? Loc.T("BusyFull") : Loc.T("BusyMeasure");
        _worker.RunWorkerAsync(new WorkerArgs { Mode = mode, Port = port });
    }

    private void SetBusy(bool busy)
    {
        _btnMeasure.Enabled = !busy;
        _btnFullTest.Enabled = !busy;
        _btnParseFile.Enabled = !busy;
        _comboPort.Enabled = !busy;
        _comboLang.Enabled = !busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }

    private void ApplyReport(SensorTestReport report)
    {
        _lastReport = report;
        foreach (var line in report.Measure?.RawLog.Split('\n') ?? Array.Empty<string>())
            if (!string.IsNullOrWhiteSpace(line))
                AppendLog(line.TrimEnd('\r'));
        if (report.Measure != null)
            FillMeasureGrid(report.Measure);
        FillTestGrid(report);
        _lblSummary.Text = report.OverallPass ? Loc.T("PassOverall") : Loc.T("FailOverall");
        _lblSummary.ForeColor = report.OverallPass ? Color.DarkGreen : Color.DarkRed;
        _lblStatus.Text = report.OverallPass ? Loc.T("PassStatus") : report.Measure?.Error ?? Loc.T("FailStatus");
    }

    private void ApplyMeasure(AuraComSensorProtocol.MeasureResult m)
    {
        foreach (var line in m.RawLog.Split('\n'))
            if (!string.IsNullOrWhiteSpace(line))
                AppendLog(line.TrimEnd('\r'));
        FillMeasureGrid(m);
        _lblStatus.Text = m.Success ? Loc.T("MeasureDone") : m.Error ?? Loc.T("MeasureFail");
        _lblSummary.Text = m.Success
            ? Loc.Tf("MeasureOk", m.Mean, m.ColorIndex, m.ColorName)
            : m.IsTimeout ? Loc.T("TimeoutRetry") : Loc.T("MeasureFail");
        _lblSummary.ForeColor = m.Success ? Color.DarkGreen : Color.DarkOrange;
    }

    private void FillMeasureGrid(AuraComSensorProtocol.MeasureResult m)
    {
        _grid.Rows.Clear();
        foreach (var s in m.Samples.OrderBy(x => x.Index))
        {
            _grid.Rows.Add(
                s.Index.ToString("D4"),
                s.Channels[0].ToString("X4"),
                s.Channels[1].ToString("X4"),
                s.Channels[2].ToString("X4"),
                s.Channels[3].ToString("X4"),
                s.Channels[4].ToString("X4"),
                s.ChecksumRaw.ToString("X4"),
                s.ChecksumOk ? "OK" : "FAIL");
        }
        if (m.AData.Length == 50)
        {
            _txtAdata.Text = Loc.Tf("AdataLine", AuraComColorFromAData.ToHex(m.AData));
            _lblColor.Text = Loc.Tf("ColorLine", m.Mean, m.ColorIndex, m.ColorName);
        }
    }

    private void FillTestGrid(SensorTestReport report)
    {
        _gridTests.Rows.Clear();
        foreach (var c in report.Cases)
        {
            var row = _gridTests.Rows.Add(c.Id, c.Passed ? "PASS" : "FAIL", c.Title, c.Detail, c.SolutionNote);
            _gridTests.Rows[row].DefaultCellStyle.ForeColor = c.Passed ? Color.DarkGreen : Color.DarkRed;
        }
    }

    private void AppendLog(string line) => _txtLog.AppendText(line + Environment.NewLine);

    private void SaveReport()
    {
        if (_lastReport == null)
        {
            MessageBox.Show(Loc.T("NeedFullTest"), Loc.T("Info"));
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Filter = Loc.T("FilterText"),
            FileName = $"sensor_test_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var sb = new StringBuilder(_lastReport.ToText());
        sb.AppendLine();
        sb.AppendLine(Loc.T("RawLogHeader"));
        sb.Append(_lastReport.Measure?.RawLog ?? "");
        File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show(Loc.Tf("Saved", dlg.FileName), Loc.T("Done"));
    }

    private void ParseLogFile()
    {
        using var dlg = new OpenFileDialog { Filter = Loc.T("FilterLog") };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var text = File.ReadAllText(dlg.FileName);
        _txtLog.Text = text;
        var report = SensorTestRunner.RunOfflineParse(text);
        _lastReport = report;
        if (report.Measure != null)
            FillMeasureGrid(report.Measure);
        FillTestGrid(report);
        _lblSummary.Text = Loc.T("OfflineDone");
        _lblStatus.Text = report.Measure?.Error ?? Loc.T("ParseDone");
    }

    private enum WorkerMode { Measure, FullTest }

    private sealed class WorkerArgs
    {
        public WorkerMode Mode { get; init; }
        public string Port { get; init; } = "";
        public List<string> LogLines { get; } = new();
    }

    private sealed class WorkerResult
    {
        public SensorTestReport? Report { get; init; }
        public AuraComSensorProtocol.MeasureResult? Measure { get; init; }
    }
}
