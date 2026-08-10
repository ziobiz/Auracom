using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Mail;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// SETUP: COM PORT 설정 및 메인 화면 설정. 기존 오라컴 Set up과 동일.
/// </summary>
public class SetupForm : Form
{
    private TabControl _tabs = null!;
    private RadioButton[] _radioSlots = null!;
    private PictureBox[] _thumbnailBoxes = null!;
    private PictureBox _themePreviewBox = null!;
    private TextBox _brandNameText = null!;
    private TextBox _brandCompanyText = null!;
    private TextBox _brandFooterText = null!;
    private ComboBox _comboTimer = null!;
    private ComboBox _comboPort = null!;
    private ComboBox _comboVideo = null!;
    // 이메일 설정 입력용 컨트롤
    private ComboBox _comboSmtpPreset = null!;
    private TextBox _emailHostText = null!;
    private TextBox _emailPortText = null!;
    private CheckBox _emailSslCheck = null!;
    private TextBox _emailFromText = null!;
    private TextBox _emailFromNameText = null!;
    private TextBox _emailUserText = null!;
    private TextBox _emailPasswordText = null!;
    private TextBox _emailPasswordConfirmText = null!;
    private Label _emailPasswordMaskedLabel = null!;
    /// <summary>확인된 비밀번호(저장/전송 시 사용). 로드 시 및 두 칸 일치 시 설정.</summary>
    private string _emailPasswordStored = "";
    private TextBox _emailTestToText = null!;
    private TableLayoutPanel _emailLayout = null!;
    private Button _btnSure = null!;
    private Button _btnCancel = null!;

    /// <summary>선택된 COM 포트 이름 (표시 문자열에서 COMn만 추출).</summary>
    public string PortName => SerialPortCatalog.ExtractComName(_comboPort.SelectedItem?.ToString());

    /// <summary>화면 탭에서 선택한 첫 화면 슬롯(1~4). 확인 시에만 설정됨.</summary>
    public int SelectedFirstScreenSlot { get; private set; } = 1;

    /// <summary>Self 측정 타이머(초).</summary>
    public int TimerSeconds
    {
        get
        {
            if (int.TryParse(_comboTimer.SelectedItem?.ToString(), out var s)) return s;
            return 2;
        }
    }

    public SetupForm(string? currentPort, int currentTimerSeconds)
    {
        InitializeComponent();
        SelectedFirstScreenSlot = FirstScreenImageConfig.GetCurrentSlot();

        if (!string.IsNullOrWhiteSpace(currentPort))
        {
            var want = SerialPortCatalog.ExtractComName(currentPort);
            for (int i = 0; i < _comboPort.Items.Count; i++)
            {
                var item = SerialPortCatalog.ExtractComName(_comboPort.Items[i]?.ToString());
                if (string.Equals(item, want, StringComparison.OrdinalIgnoreCase))
                {
                    _comboPort.SelectedIndex = i;
                    break;
                }
            }
        }

        for (int i = 0; i < _comboTimer.Items.Count; i++)
        {
            if (int.TryParse(_comboTimer.Items[i]?.ToString(), out var s) && s == currentTimerSeconds)
            {
                _comboTimer.SelectedIndex = i;
                break;
            }
        }

        LoadVideoDrivers();
    }

    /// <summary>설정 화면에서 선택 가능한 최대 COM 번호.</summary>
    public const int MaxSelectableComPort = 10;

    /// <summary>COM1~COM10 고정 목록 + Bluetooth/장치 설명(있으면 표시).</summary>
    private void FillPortCombo()
    {
        _comboPort.Items.Clear();
        var live = SerialPortCatalog.ListPorts()
            .GroupBy(e => e.PortName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i <= MaxSelectableComPort; i++)
        {
            var com = $"COM{i}";
            if (live.TryGetValue(com, out var entry) &&
                !string.Equals(entry.DisplayName, com, StringComparison.OrdinalIgnoreCase))
                _comboPort.Items.Add(entry.DisplayName);
            else
                _comboPort.Items.Add(com);
        }

        // 기본: 열 수 있는 Bluetooth 송신 포트 우선
        var preferred = -1;
        for (int i = 0; i < _comboPort.Items.Count; i++)
        {
            var name = SerialPortCatalog.ExtractComName(_comboPort.Items[i]?.ToString());
            if (!live.TryGetValue(name, out var e)) continue;
            if (e.CanOpen &&
                e.Kind == SerialPortCatalog.PortKind.BluetoothSpp &&
                e.Direction == SerialPortCatalog.BtDirection.Outgoing)
            {
                preferred = i;
                break;
            }
        }
        if (preferred < 0)
        {
            for (int i = 0; i < _comboPort.Items.Count; i++)
            {
                var name = SerialPortCatalog.ExtractComName(_comboPort.Items[i]?.ToString());
                if (live.TryGetValue(name, out var e) && e.CanOpen) { preferred = i; break; }
            }
        }
        _comboPort.SelectedIndex = preferred >= 0 ? preferred : 0;
    }

    /// <summary>노트북/USB 카메라 목록 (WinRT 이름 우선).</summary>
    private void LoadVideoDrivers()
    {
        var items = new List<VideoDriverItem>
        {
            new(-1, "카메라 미사용")
        };

        var drivers = AuraComVideoCapture.ListDrivers();
        if (drivers.Count == 0)
        {
            items.Add(new VideoDriverItem(-2, "(검색된 카메라 없음 — [새로고침] 클릭)"));
        }
        else
        {
            foreach (var d in drivers)
                items.Add(new VideoDriverItem(d.Index, $"[{d.Index}] {d.Name}"));
        }

        // DisplayMember+Items.Add 조합은 선택이 깨질 수 있어 DataSource로 바인딩
        _comboVideo.DataSource = null;
        _comboVideo.DisplayMember = nameof(VideoDriverItem.Text);
        _comboVideo.ValueMember = nameof(VideoDriverItem.Index);
        _comboVideo.DataSource = items;
        _comboVideo.Enabled = true;
        _comboVideo.DropDownStyle = ComboBoxStyle.DropDownList;

        short saved = AuraComVideoCapture.LoadDriverIndex();
        int sel = 0;
        if (saved < 0)
        {
            sel = 0; // 미사용
        }
        else
        {
            short prefer = AuraComVideoCapture.ResolvePreferredDriverIndex(saved);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Index == prefer)
                {
                    sel = i;
                    break;
                }
            }
        }
        _comboVideo.SelectedIndex = Math.Clamp(sel, 0, Math.Max(0, items.Count - 1));
    }

    private sealed class VideoDriverItem
    {
        public int Index { get; }
        public string Text { get; }
        public VideoDriverItem(int index, string text)
        {
            Index = index;
            Text = text;
        }
        public override string ToString() => Text;
    }

    private void InitializeComponent()
    {
        Text = "설정";
        Size = new Size(560, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;

        _tabs = new TabControl { Dock = DockStyle.Fill };

        var pageScreen = new TabPage("화면");
        FirstScreenImageConfig.EnsureFolderAndDefaultSlots();
        int slotCount = FirstScreenImageConfig.SlotCountValue;
        _radioSlots = new RadioButton[slotCount];
        _thumbnailBoxes = new PictureBox[slotCount];

        var guideTopSpacer = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.FromArgb(252, 253, 255) };

        var guidePanel = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12, 10, 12, 8), BackColor = Color.FromArgb(248, 250, 252) };
        var guideLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "• 이미지 크기 제한 없음 (비율 유지 시 화면에 맞춤)\r\n• 파일 형식: JPG, PNG만 가능 (찾아보기로 선택 시 프로그램에 저장됩니다)",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(80, 100, 130),
            AutoSize = false
        };
        guidePanel.Controls.Add(guideLabel);

        var topSpacer = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(252, 253, 255) };

        var thumbPanel = new Panel { Dock = DockStyle.Top, Height = 172, Padding = new Padding(12, 8, 12, 12), BackColor = Color.FromArgb(252, 253, 255) };
        var thumbGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0) };
        thumbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        thumbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        thumbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        thumbGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        thumbGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        int current = FirstScreenImageConfig.GetCurrentSlot();
        var cardPanels = new Panel[slotCount];
        var checkLabels = new Label[slotCount];
        var updatingSelection = false;
        for (int i = 0; i < slotCount; i++)
        {
            int slot = i + 1;
            int idx = i;
            var card = new Panel { Margin = new Padding(4, 4, 4, 4), BorderStyle = BorderStyle.FixedSingle, BackColor = (current == slot) ? Color.FromArgb(220, 235, 255) : Color.White, Cursor = Cursors.Hand, MinimumSize = new Size(100, 118), Size = new Size(120, 118) };
            card.Tag = idx;
            cardPanels[idx] = card;
            var checkLbl = new Label { Text = "✓ 선택됨", AutoSize = true, ForeColor = Color.FromArgb(0, 100, 180), Font = new Font("Segoe UI", 8f, FontStyle.Bold), Location = new Point(4, 96), Visible = (current == slot) };
            checkLabels[idx] = checkLbl;
            var pb = new PictureBox { Size = new Size(112, 60), Location = new Point(4, 4), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(240, 242, 245) };
            var btnBrowse = new Button { Text = "찾아보기", Size = new Size(112, 24), Location = new Point(4, 66), FlatStyle = FlatStyle.Flat };
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(200, 205, 210);
            _radioSlots[i] = new RadioButton { Text = "선택", AutoSize = true, Location = new Point(4, 92), Checked = (current == slot) };
            _radioSlots[i].CheckedChanged += (_, _) =>
            {
                if (updatingSelection) return;
                if (!_radioSlots[idx].Checked) return;
                updatingSelection = true;
                try
                {
                    for (int k = 0; k < slotCount; k++)
                    {
                        _radioSlots[k].Checked = (k == idx);
                        cardPanels[k].BackColor = (k == idx) ? Color.FromArgb(220, 235, 255) : Color.White;
                        checkLabels[k].Visible = (k == idx);
                    }
                }
                finally { updatingSelection = false; }
            };
            card.Controls.Add(checkLbl);
            card.Controls.Add(pb);
            card.Controls.Add(btnBrowse);
            card.Controls.Add(_radioSlots[i]);
            _thumbnailBoxes[i] = pb;
            LoadThumbnail(i);
            card.Click += (_, _) => { _radioSlots[idx].Checked = true; };
            pb.Click += (_, _) => { _radioSlots[idx].Checked = true; };
            btnBrowse.Click += (_, _) =>
            {
                using var dlg = new OpenFileDialog
                {
                    Title = "이미지 선택 (JPG, PNG)",
                    Filter = "이미지 (JPG, PNG)|*.jpg;*.jpeg;*.png|JPG|*.jpg;*.jpeg|PNG|*.png"
                };
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    // 같은 파일 덮어쓰기 시 "used by another process" 방지: 저장 전 해당 슬롯·첫 화면 이미지 해제
                    _thumbnailBoxes[idx].Image?.Dispose();
                    _thumbnailBoxes[idx].Image = null;
                    _thumbnailBoxes[idx].ImageLocation = null;
                    if (Owner is MainForm main)
                        main.ReleaseFirstScreenImage();

                    if (FirstScreenImageConfig.SaveToSlot(slot, dlg.FileName, out var errMsg))
                    {
                        RefreshThumbnail(idx);
                        if (Owner is MainForm m && FirstScreenImageConfig.GetCurrentSlot() == slot)
                            m.RefreshFirstScreenFromSlot(slot);
                    }
                    else if (!string.IsNullOrEmpty(errMsg))
                        MessageBox.Show(this, errMsg, "이미지 저장", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            thumbGrid.Controls.Add(card, i, 0);
        }
        var thumbTitle = new Label { Text = "저장된 이미지 (사진 클릭 또는 [선택]으로 고른 뒤 [적용])", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(60, 90, 120) };
        thumbPanel.Controls.Add(thumbGrid);
        thumbPanel.Controls.Add(thumbTitle);

        var footerPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 12), BackColor = Color.FromArgb(248, 250, 252) };
        var logoPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "Image", "auric_logo.png"));
        var footerLogo = new PictureBox { Size = new Size(48, 48), Location = new Point(12, 8), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        if (File.Exists(logoPath)) try { footerLogo.Image = Image.FromFile(logoPath); } catch { }
        var footerText = new Label { Text = "AURIC – The Science of Inner Light", Location = new Point(68, 18), AutoSize = true, Font = new Font("Segoe UI", 10f), ForeColor = Color.FromArgb(0, 120, 190) };
        footerPanel.Controls.Add(footerLogo);
        footerPanel.Controls.Add(footerText);

        pageScreen.Controls.Add(footerPanel);
        pageScreen.Controls.Add(thumbPanel);
        pageScreen.Controls.Add(guidePanel);
        pageScreen.Controls.Add(guideTopSpacer);
        pageScreen.Controls.Add(topSpacer);
        pageScreen.Controls.SetChildIndex(topSpacer, 0);
        pageScreen.Controls.SetChildIndex(guideTopSpacer, 1);
        pageScreen.Controls.SetChildIndex(guidePanel, 2);
        pageScreen.Controls.SetChildIndex(thumbPanel, 3);
        pageScreen.Controls.SetChildIndex(footerPanel, 4);

        _tabs.TabPages.Add(pageScreen);

        var pageSetting = new TabPage("통신");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        layout.Controls.Add(new Label { Text = "타이머 설정", Anchor = AnchorStyles.Left }, 0, 0);
        _comboTimer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _comboTimer.Items.AddRange(new object[] { "1", "2", "3", "5" });
        _comboTimer.SelectedIndex = 3;
        layout.Controls.Add(_comboTimer, 1, 0);

        layout.Controls.Add(new Label { Text = "포트 설정", Anchor = AnchorStyles.Left }, 0, 1);
        _comboPort = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        FillPortCombo();
        layout.Controls.Add(_comboPort, 1, 1);
        // row 3 already used for video hint — add BT note into video hint area change below

        layout.Controls.Add(new Label { Text = "카메라(캡처) 장치", Anchor = AnchorStyles.Left }, 0, 2);
        var videoRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0)
        };
        videoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        videoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        videoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        _comboVideo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DropDownWidth = 480,
            IntegralHeight = false,
            MaxDropDownItems = 12
        };
        var btnRefreshVideo = new Button
        {
            Text = "새로고침",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(6, 0, 0, 0)
        };
        btnRefreshVideo.Click += (_, _) =>
        {
            LoadVideoDrivers();
            MessageBox.Show(this,
                AppUiLanguage.T(
                    "카메라 목록을 다시 읽었습니다.\n원하는 장치를 선택한 뒤 [적용] 또는 [확인]을 누르세요.",
                    "Camera list refreshed. Select a device, then Apply/OK."),
                "캡처 장치", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        var btnPreviewVideo = new Button
        {
            Text = "미리보기",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(6, 0, 0, 0)
        };
        btnPreviewVideo.Click += (_, _) => PreviewSelectedCamera();
        videoRow.Controls.Add(_comboVideo, 0, 0);
        videoRow.Controls.Add(btnRefreshVideo, 1, 0);
        videoRow.Controls.Add(btnPreviewVideo, 2, 0);
        layout.Controls.Add(videoRow, 1, 2);
        layout.Controls.Add(new Label
        {
            Text = "노트북 전면/USB 카메라(예: Integrated Camera)를 선택한 뒤 [적용]하세요. [미리보기]로 촬영 확인.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(90, 100, 120),
            Font = new Font("Segoe UI", 8.25f)
        }, 1, 3);

        pageSetting.Controls.Add(layout);
        _tabs.TabPages.Add(pageSetting);

        // 이메일(SMTP) 설정 탭
        var pageEmail = new TabPage("이메일")
        {
            AutoScroll = true // 높이가 모자랄 때 테스트 이메일 영역까지 스크롤 가능하도록
        };
        _emailLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 11,
            Padding = new Padding(16, 12, 16, 12)
        };
        _emailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        _emailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _emailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // 메일 서버 선택 행은 조금 더 높게
        for (int i = 1; i < 11; i++)
            _emailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        var emailSettings = EmailSettingsManager.Load();

        // 메일 서버 선택 (맨 위에 배치해 잘 보이도록)
        _emailLayout.Controls.Add(new Label { Text = "메일 서버 선택", Anchor = AnchorStyles.Left, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular) }, 0, 0);
        _comboSmtpPreset = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9f),
            MinimumSize = new Size(200, 0)
        };
        foreach (var p in SmtpPresets.Presets)
            _comboSmtpPreset.Items.Add(p.DisplayName);
        _comboSmtpPreset.SelectedIndex = SmtpPresets.IndexCustom;
        _comboSmtpPreset.SelectedIndexChanged += (_, _) =>
        {
            var idx = _comboSmtpPreset.SelectedIndex;
            if (idx <= 0 || idx >= SmtpPresets.Presets.Length) return;
            var p = SmtpPresets.Presets[idx];
            _emailHostText.Text = p.Host;
            _emailPortText.Text = p.Port.ToString();
            _emailSslCheck.Checked = p.UseSsl;
        };
        _emailLayout.Controls.Add(_comboSmtpPreset, 1, 0);

        _emailLayout.Controls.Add(new Label { Text = "SMTP 서버", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
        _emailHostText = new TextBox { Dock = DockStyle.Fill, Text = emailSettings.SmtpHost ?? "" };
        _emailLayout.Controls.Add(_emailHostText, 1, 1);

        // 포트 / SSL을 한 줄에 배치
        _emailLayout.Controls.Add(new Label { Text = "포트 / SSL", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
        var portSslPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        _emailPortText = new TextBox
        {
            Width = 80,
            Text = emailSettings.SmtpPort.ToString()
        };
        _emailSslCheck = new CheckBox
        {
            AutoSize = true,
            Text = "SSL 사용",
            Checked = emailSettings.UseSsl,
            Margin = new Padding(12, 3, 0, 0)
        };
        portSslPanel.Controls.Add(_emailPortText);
        portSslPanel.Controls.Add(_emailSslCheck);
        _emailLayout.Controls.Add(portSslPanel, 1, 2);

        // 발신 정보: 두 줄 (발신 이메일 / 표시 이름)
        _emailLayout.Controls.Add(new Label { Text = "발신 이메일", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
        _emailFromText = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = emailSettings.FromAddress ?? "",
            PlaceholderText = "예: user@example.com"
        };
        _emailLayout.Controls.Add(_emailFromText, 1, 3);

        _emailLayout.Controls.Add(new Label { Text = "발신 정보", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
        _emailFromNameText = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = emailSettings.FromDisplayName ?? "",
            PlaceholderText = "수신자에게 보일 이름"
        };
        _emailLayout.Controls.Add(_emailFromNameText, 1, 4);

        _emailLayout.Controls.Add(new Label { Text = "SMTP 계정", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
        _emailUserText = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = emailSettings.Username ?? "",
            PlaceholderText = "Gmail/Naver: 전체 이메일(xxx@gmail.com) / 회사 메일: 아이디만 넣는 경우 있음"
        };
        _emailLayout.Controls.Add(_emailUserText, 1, 5);

        _emailPasswordStored = emailSettings.Password ?? "";
        _emailLayout.Controls.Add(new Label { Text = "비밀번호", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 6);
        _emailPasswordText = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = false,
            PlaceholderText = "Gmail: 앱 비밀번호 16자리 / 기타: 로그인 비밀번호"
        };
        _emailLayout.Controls.Add(_emailPasswordText, 1, 6);

        _emailLayout.Controls.Add(new Label { Text = "비밀번호 확인", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 7);
        _emailPasswordConfirmText = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = false,
            PlaceholderText = "위와 동일하게 다시 입력"
        };
        _emailLayout.Controls.Add(_emailPasswordConfirmText, 1, 7);

        // 테스트 수신 주소 + 테스트 보내기
        _emailLayout.Controls.Add(new Label { Text = "테스트 수신 주소", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 8);
        var testPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _emailTestToText = new TextBox { Width = 220, PlaceholderText = "테스트 메일을 받을 이메일 주소" };
        var btnTestSend = new Button { Text = "테스트 보내기", Width = 110 };
        btnTestSend.Click += BtnEmailTestSendOnClick;
        testPanel.Controls.Add(_emailTestToText);
        testPanel.Controls.Add(btnTestSend);
        _emailLayout.Controls.Add(testPanel, 1, 8);

        // 저장된 비밀번호 표시
        _emailPasswordMaskedLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Text = string.IsNullOrEmpty(_emailPasswordStored) ? "" : "저장된 비밀번호 표시: " + MaskPasswordDisplay(_emailPasswordStored),
            ForeColor = Color.FromArgb(80, 100, 130),
            Font = new Font("Segoe UI", 8.5f)
        };
        _emailLayout.SetColumnSpan(_emailPasswordMaskedLabel, 2);
        _emailLayout.Controls.Add(_emailPasswordMaskedLabel, 0, 9);

        // 저장된 설정이 프리셋과 일치하면 콤보에 반영
        var host = emailSettings.SmtpHost?.Trim() ?? "";
        var matched = false;
        for (int i = 1; i < SmtpPresets.Presets.Length; i++)
        {
            var p = SmtpPresets.Presets[i];
            if (string.Equals(p.Host, host, StringComparison.OrdinalIgnoreCase) &&
                p.Port == emailSettings.SmtpPort && p.UseSsl == emailSettings.UseSsl)
            {
                _comboSmtpPreset.SelectedIndex = i;
                matched = true;
                break;
            }
        }
        if (!matched)
            _comboSmtpPreset.SelectedIndex = string.IsNullOrEmpty(host) ? SmtpPresets.IndexCustom : SmtpPresets.Presets.Length - 1;

        // 이메일 탭: 메일 서버 선택이 맨 위에 보이도록 레이아웃을 먼저 추가
        pageEmail.Controls.Add(_emailLayout);

        // 지메일 안내는 아래쪽에 배치 (메일 서버 선택이 가리지 않도록)
        var emailHint = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 36,
            Text = "※ 지메일 사용자는 지메일 계정에서 2단계 인증을 통한 \"앱비밀번호 16자리\" 입력 후 서비스 이용가능",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(100, 120, 140),
            Padding = new Padding(8, 4, 8, 4),
            AutoSize = false
        };
        pageEmail.Controls.Add(emailHint);

        // 이메일 초기화 버튼 (테스트 행 옆에 배치)
        var btnEmailReset = new Button { Text = "이메일 초기화", Width = 100 };
        btnEmailReset.Click += BtnEmailResetOnClick;
        testPanel.Controls.Add(btnEmailReset);

        _tabs.TabPages.Add(pageEmail);

        // 테마 탭: 홀리스틱뷰(기본) + 평면/지역 테마
        var pageTheme = new TabPage("테마");
        var themeTitle = new Label
        {
            Text = "홀리스틱뷰 C = 현재 저장 대시보드(권장). B = 동일 대시보드. 홀리스틱뷰 = 기존 그리드. [적용]/[확인] 시 반영.",
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(0, 0, 0, 8)
        };
        // 테마 목록(왼쪽) + 미리보기(오른쪽)을 나누는 레이아웃
        var themeContentPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
        };
        themeContentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
        themeContentPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));

        var themeListPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            AutoScroll = true,
            Padding = new Padding(8, 4, 8, 8)
        };
        _themePreviewBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.Black
        };
        var themes = new[]
        {
            AppTheme.HolisticView, AppTheme.HolisticViewB, AppTheme.HolisticViewC, AppTheme.Default, AppTheme.Futuristic, AppTheme.Innovative,
            AppTheme.Medical, AppTheme.SoutheastAsian, AppTheme.Chinese, AppTheme.Japanese
        };
        var currentTheme = ThemeConfig.GetCurrentTheme();
        RadioButton? lastThemeRadio = null;
        foreach (var t in themes)
        {
            var rb = new RadioButton
            {
                Text = ThemeConfig.GetDisplayName(t),
                AutoSize = true,
                Checked = (t == currentTheme),
                Tag = t,
                Font = new Font("Segoe UI", 9f),
                Margin = new Padding(0, 4, 0, 4)
            };
            rb.CheckedChanged += (_, _) =>
            {
                if (!rb.Checked) return;
                if (rb.Tag is AppTheme theme)
                    UpdateThemePreview(theme);
            };
            themeListPanel.Controls.Add(rb);
            lastThemeRadio = rb;
        }
        themeContentPanel.Controls.Add(themeListPanel, 0, 0);
        themeContentPanel.Controls.Add(_themePreviewBox, 1, 0);
        pageTheme.Controls.Add(themeContentPanel);
        pageTheme.Controls.Add(themeTitle);
        pageTheme.Controls.SetChildIndex(themeTitle, 0);
        _tabs.TabPages.Add(pageTheme);

        // 브랜드 탭 (테마 옆)
        var pageBrand = new TabPage("브랜드");
        var brandTitle = new Label
        {
            Text = "솔루션 브랜드 정보입니다. 하단 상태줄에 표시되는 저작권 문구를 수정할 수 있습니다. [적용]/[확인] 시 반영.",
            Dock = DockStyle.Top,
            Height = 40,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(0, 0, 0, 8)
        };
        var brandLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(12, 8, 12, 8)
        };
        brandLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
        brandLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        brandLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        brandLayout.Controls.Add(new Label { Text = "브랜드명", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) }, 0, 0);
        _brandNameText = new TextBox { Dock = DockStyle.Fill, Text = BrandConfig.GetBrandName() };
        brandLayout.Controls.Add(_brandNameText, 1, 0);

        brandLayout.Controls.Add(new Label { Text = "회사명", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) }, 0, 1);
        _brandCompanyText = new TextBox { Dock = DockStyle.Fill, Text = BrandConfig.GetCompanyName() };
        brandLayout.Controls.Add(_brandCompanyText, 1, 1);

        brandLayout.Controls.Add(new Label { Text = "하단 표시 문구", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) }, 0, 2);
        _brandFooterText = new TextBox { Dock = DockStyle.Fill, Text = BrandConfig.GetFooterText() };
        brandLayout.Controls.Add(_brandFooterText, 1, 2);

        var brandHint = new Label
        {
            Text = "예) © 2026 Auric by Ontheline Company. All rights reserved.\r\n메인 화면 하단에 표시됩니다.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(100, 120, 140),
            Font = new Font("Segoe UI", 8.5f),
            Padding = new Padding(0, 8, 0, 0)
        };
        brandLayout.Controls.Add(brandHint, 0, 3);
        brandLayout.SetColumnSpan(brandHint, 2);

        pageBrand.Controls.Add(brandLayout);
        pageBrand.Controls.Add(brandTitle);
        pageBrand.Controls.SetChildIndex(brandTitle, 0);
        _tabs.TabPages.Add(pageBrand);

        // 현재 선택된 테마 기준으로 미리보기 초기화
        UpdateThemePreview(currentTheme);

        void ApplyThemeIfSelected()
        {
            foreach (Control c in themeListPanel.Controls)
            {
                if (c is RadioButton rb && rb.Checked && rb.Tag is AppTheme theme)
                {
                    ThemeConfig.SetCurrentTheme(theme);
                    if (Owner is MainForm main)
                        main.RefreshTheme();
                    UpdateThemePreview(theme);
                    break;
                }
            }
        }

        // 모든 탭 설정을 한꺼번에 반영 (적용/확인 공통)
        bool ApplyAllSettings(bool showMessage)
        {
            if (!EnsurePasswordConfirmed()) return false;

            // 1) 첫 화면 슬롯
            for (int i = 0; i < _radioSlots.Length; i++)
            {
                if (_radioSlots[i].Checked)
                {
                    SelectedFirstScreenSlot = i + 1;
                    FirstScreenImageConfig.SetCurrentSlot(i + 1);
                    if (Owner is MainForm mainFs)
                        mainFs.RefreshFirstScreenFromSlot(SelectedFirstScreenSlot);
                    break;
                }
            }

            // 2) 포트·타이머
            if (Owner is MainForm mainSerial)
                mainSerial.ApplySerialFromDialog(PortName, TimerSeconds);
            else
                SerialSettings.Save(PortName, TimerSeconds);

            // 2b) 비디오 드라이버 (카메라 선택)
            if (_comboVideo.SelectedItem is VideoDriverItem selectedVideo)
            {
                // -2 = 검색 없음 안내 항목 → 미사용으로 저장
                var idx = selectedVideo.Index < 0 ? (short)-1 : (short)selectedVideo.Index;
                AuraComVideoCapture.SaveDriverIndex(idx);
            }
            else if (_comboVideo.SelectedValue is int iv)
                AuraComVideoCapture.SaveDriverIndex(iv < 0 ? (short)-1 : (short)iv);
            else if (_comboVideo.SelectedValue is short sv)
                AuraComVideoCapture.SaveDriverIndex(sv < 0 ? (short)-1 : sv);

            // 3) 테마
            ApplyThemeIfSelected();

            // 3b) 브랜드
            BrandConfig.SetBrandName(_brandNameText.Text);
            BrandConfig.SetCompanyName(_brandCompanyText.Text);
            BrandConfig.SetFooterText(_brandFooterText.Text);
            if (Owner is MainForm mainBrand)
                mainBrand.RefreshBrandFooter();

            // 4) 이메일
            SaveEmailSettingsFromForm();

            if (showMessage)
            {
                var videoLabel = _comboVideo.SelectedItem?.ToString() ?? "-";
                var msg = $"설정을 적용했습니다.\r\n\r\n• 포트: {PortName}\r\n• 타이머: {TimerSeconds}초\r\n• 비디오: {videoLabel}\r\n• 첫 화면: 슬롯 {SelectedFirstScreenSlot}";
                MessageBox.Show(this, msg, "적용", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return true;
        }

        var instructionAboveButtons = new Label
        {
            Text = "선택 및 설정 후 [적용] 또는 [확인]을 누르면 반영됩니다.",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(12, 0, 0, 0)
        };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var btnApply = new Button { Text = "적용", Width = 80 };
        btnApply.Click += (_, _) => ApplyAllSettings(showMessage: true);

        var btnResetTheme = new Button { Text = "기본으로 복원", Width = 110 };
        btnResetTheme.Click += (_, _) =>
        {
            var tab = _tabs.SelectedIndex;
            if (tab == 3)
            {
                ThemeConfig.SetCurrentTheme(ThemeConfig.DefaultTheme);
                foreach (Control c in themeListPanel.Controls)
                {
                    if (c is RadioButton rb && rb.Tag is AppTheme theme && theme == ThemeConfig.DefaultTheme)
                    {
                        rb.Checked = true;
                        break;
                    }
                }
                if (Owner is MainForm main)
                    main.RefreshTheme();
                UpdateThemePreview(ThemeConfig.DefaultTheme);
                MessageBox.Show(this, "기본 테마(홀리스틱뷰 C)로 복원되었습니다.", "테마 복원", MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (tab == 4)
            {
                BrandConfig.ResetToDefaults();
                _brandNameText.Text = BrandConfig.DefaultBrandName;
                _brandCompanyText.Text = BrandConfig.DefaultCompany;
                _brandFooterText.Text = BrandConfig.DefaultFooter;
                if (Owner is MainForm mainBrand)
                    mainBrand.RefreshBrandFooter();
                MessageBox.Show(this, "브랜드 정보를 기본값으로 복원했습니다.", "브랜드 복원",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (tab == 1)
            {
                _comboPort.SelectedIndex = 0;
                for (int i = 0; i < _comboTimer.Items.Count; i++)
                {
                    if (_comboTimer.Items[i]?.ToString() == "5")
                    {
                        _comboTimer.SelectedIndex = i;
                        break;
                    }
                }
                if (Owner is MainForm main)
                    main.ApplySerialFromDialog("COM1", 5);
                MessageBox.Show(this, "포트·타이머를 기본값(COM1 / 5초)으로 복원했습니다.", "기본으로 복원",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (tab == 0)
            {
                if (_radioSlots.Length > 0)
                    _radioSlots[0].Checked = true;
                SelectedFirstScreenSlot = 1;
                FirstScreenImageConfig.SetCurrentSlot(1);
                if (Owner is MainForm main)
                    main.RefreshFirstScreenFromSlot(1);
                MessageBox.Show(this, "첫 화면을 슬롯 1로 복원했습니다.", "기본으로 복원",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        };

        _btnCancel = new Button { Text = "취소", Width = 80 };
        _btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        _btnSure = new Button { Text = "확인", Width = 80 };
        _btnSure.Click += (_, _) =>
        {
            if (!ApplyAllSettings(showMessage: false)) return;
            DialogResult = DialogResult.OK;
            Close();
        };
        bottom.Controls.Add(btnApply);
        bottom.Controls.Add(btnResetTheme);
        bottom.Controls.Add(_btnCancel);
        bottom.Controls.Add(_btnSure);

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 72 };
        bottomPanel.Controls.Add(bottom);
        bottomPanel.Controls.Add(instructionAboveButtons);
        bottomPanel.Controls.SetChildIndex(instructionAboveButtons, 0);

        Controls.Add(_tabs);
        Controls.Add(bottomPanel);
    }

    /// <summary>
    /// 선택한 테마에 해당하는 미리보기 이미지를 오른쪽 박스에 표시합니다.
    /// 실행 파일이 있는 폴더 아래 ThemePreviews 폴더에
    /// Default.png, Futuristic.png, Innovative.png, Medical.png,
    /// SoutheastAsian.png, Chinese.png, Japanese.png, HolisticView.png 로 넣으면 됩니다.
    /// </summary>
    private void UpdateThemePreview(AppTheme theme)
    {
        if (_themePreviewBox == null)
            return;

        try
        {
            _themePreviewBox.Image?.Dispose();
            _themePreviewBox.Image = null;

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var dir = Path.Combine(baseDir, "ThemePreviews");
            var fileName = theme + ".png";
            var path = Path.Combine(dir, fileName);

            if (!File.Exists(path))
                return;

            using var src = Image.FromFile(path);
            _themePreviewBox.Image = (Image)src.Clone();
        }
        catch
        {
            // 미리보기 실패 시 조용히 무시
        }
    }

    private void PreviewSelectedCamera()
    {
        int index = -1;
        if (_comboVideo.SelectedItem is VideoDriverItem item)
            index = item.Index;
        else if (_comboVideo.SelectedValue is int iv)
            index = iv;
        else if (_comboVideo.SelectedValue is short sv)
            index = sv;

        if (index < 0)
        {
            MessageBox.Show(this,
                "카메라를 선택한 뒤 [미리보기]를 누르세요.\n(카메라 미사용이면 미리볼 수 없습니다.)",
                "캡처 미리보기", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            using var frame = AuraComVideoCapture.GrabFrame((short)index, settleMs: 500);
            if (frame == null)
            {
                MessageBox.Show(this,
                    "카메라에서 영상을 가져오지 못했습니다.\n\n" +
                    "• Windows 설정 → 개인 정보 보호 → 카메라 허용 확인\n" +
                    "• 다른 앱이 카메라를 쓰고 있지 않은지 확인\n" +
                    "• IR(적외선) 카메라가 아닌 Integrated Camera를 선택",
                    "캡처 미리보기", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new Form
            {
                Text = "카메라 미리보기 — " + (_comboVideo.SelectedItem?.ToString() ?? ""),
                Size = new Size(420, 360),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
            var pb = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = (Image)frame.Clone(),
                BackColor = Color.Black
            };
            dlg.FormClosed += (_, _) => { pb.Image?.Dispose(); };
            dlg.Controls.Add(pb);
            dlg.ShowDialog(this);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void LoadThumbnail(int index)
    {
        if (_thumbnailBoxes == null || index < 0 || index >= _thumbnailBoxes.Length) return;
        var path = FirstScreenImageConfig.GetSlotPath(index + 1);
        try
        {
            _thumbnailBoxes[index].Image?.Dispose();
            _thumbnailBoxes[index].Image = null;
            _thumbnailBoxes[index].ImageLocation = null;
            if (File.Exists(path))
            {
                try
                {
                    using var fromFile = Image.FromFile(path);
                    _thumbnailBoxes[index].Image = (Image)fromFile.Clone();
                }
                catch
                {
                    // ImageLocation 사용 시 파일 잠금으로 같은 슬롯 덮어쓰기 실패하므로 사용하지 않음
                }
            }
        }
        catch { }
    }

    private void RefreshThumbnail(int index)
    {
        LoadThumbnail(index);
    }

    /// <summary>비밀번호 앞 2자 + **** + 뒤 2자 표시. 빈 값이면 빈 문자열.</summary>
    private static string MaskPasswordDisplay(string? pwd)
    {
        if (string.IsNullOrEmpty(pwd)) return "";
        var s = pwd.Trim();
        if (s.Length <= 2) return "****";
        if (s.Length <= 4) return s[0] + "****";
        return s.Substring(0, 2) + "****" + s.Substring(s.Length - 2, 2);
    }

    /// <summary>비밀번호/비밀번호 확인 일치 시 _emailPasswordStored 반영 및 마스크 라벨 갱신. 불일치 시 false.</summary>
    private bool EnsurePasswordConfirmed()
    {
        var a = _emailPasswordText.Text;
        var b = _emailPasswordConfirmText.Text;
        if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b))
            return true;
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
        {
            MessageBox.Show(this, "비밀번호와 비밀번호 확인을 모두 입력해 주세요.", "비밀번호 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        if (a != b)
        {
            MessageBox.Show(this, "비밀번호가 일치하지 않습니다. 다시 입력해 주세요.", "비밀번호 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        _emailPasswordStored = a;
        _emailPasswordText.Clear();
        _emailPasswordConfirmText.Clear();
        _emailPasswordMaskedLabel.Text = string.IsNullOrEmpty(_emailPasswordStored) ? "" : "저장된 비밀번호 표시: " + MaskPasswordDisplay(_emailPasswordStored);
        return true;
    }

    /// <summary>현재 폼의 이메일 입력값을 읽어 저장합니다.</summary>
    private void SaveEmailSettingsFromForm()
    {
        var settings = new EmailSettings();
        settings.SmtpHost = _emailHostText.Text.Trim();
        if (!int.TryParse(_emailPortText.Text.Trim(), out var port)) port = 587;
        settings.SmtpPort = port;
        settings.UseSsl = _emailSslCheck.Checked;
        settings.FromAddress = _emailFromText.Text.Trim();
        settings.FromDisplayName = _emailFromNameText.Text.Trim();
        settings.Username = _emailUserText.Text.Trim();
        settings.Password = _emailPasswordStored;
        EmailSettingsManager.Save(settings);
    }

    private void BtnEmailResetOnClick(object? sender, EventArgs e)
    {
        var result = MessageBox.Show(this,
            "이메일 설정을 모두 지우고 처음부터 다시 입력하시겠습니까?\n다른 이메일로 변경할 때 사용하세요.",
            "이메일 초기화",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;

        _comboSmtpPreset.SelectedIndex = SmtpPresets.IndexCustom;
        _emailHostText.Clear();
        _emailPortText.Text = "587";
        _emailSslCheck.Checked = true;
        _emailFromText.Clear();
        _emailFromNameText.Clear();
        _emailUserText.Clear();
        _emailPasswordText.Clear();
        _emailPasswordConfirmText.Clear();
        _emailPasswordStored = "";
        _emailPasswordMaskedLabel.Text = "";
        _emailTestToText.Clear();

        var settings = new EmailSettings();
        settings.SmtpHost = "";
        settings.SmtpPort = 587;
        settings.UseSsl = true;
        settings.FromAddress = "";
        settings.FromDisplayName = "";
        settings.Username = "";
        settings.Password = "";
        EmailSettingsManager.Save(settings);

        MessageBox.Show(this, "이메일 설정이 초기화되었습니다. 새 이메일 정보를 입력한 뒤 [적용] 또는 [확인]을 눌러 주세요.", "이메일 초기화", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnEmailTestSendOnClick(object? sender, EventArgs e)
    {
        // 입력한 비밀번호 두 칸이 일치하면 먼저 반영
        EnsurePasswordConfirmed();

        var host = _emailHostText.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            MessageBox.Show(this, "SMTP 서버를 입력해 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!int.TryParse(_emailPortText.Text.Trim(), out var port) || port <= 0)
            port = 587;
        var from = _emailFromText.Text.Trim();
        if (string.IsNullOrWhiteSpace(from))
        {
            MessageBox.Show(this, "발신 이메일을 입력해 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var to = _emailTestToText.Text.Trim();
        if (string.IsNullOrWhiteSpace(to))
        {
            MessageBox.Show(this, "테스트 수신 주소를 입력해 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var username = _emailUserText.Text.Trim();
        if (string.IsNullOrWhiteSpace(username))
        {
            MessageBox.Show(this, "SMTP 계정을 입력해 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrEmpty(_emailPasswordStored))
        {
            MessageBox.Show(this, "비밀번호와 비밀번호 확인을 동일하게 입력한 뒤 [적용] 또는 [테스트 보내기]를 눌러 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Gmail 등은 SMTP 계정에 전체 이메일 주소가 필요함. @ 없으면 발신 이메일로 대체
        var smtpUser = username;
        if (host.Contains("gmail.com", StringComparison.OrdinalIgnoreCase) && !username.Contains('@'))
            smtpUser = from;

        try
        {
            // 일부 SMTP 서버(Gmail, Naver 등)는 TLS 1.2 필요
            System.Net.ServicePointManager.SecurityProtocol =
                System.Net.SecurityProtocolType.Tls12 | System.Net.SecurityProtocolType.Tls11 | System.Net.SecurityProtocolType.Tls;

            using var msg = new MailMessage();
            msg.From = new MailAddress(from);
            msg.To.Add(to);
            msg.Subject = "[AURIC] 이메일 설정 테스트";
            msg.Body = "AURIC 이메일 설정이 정상적으로 동작합니다.\r\n이 메일은 설정 화면에서 보낸 테스트 메일입니다.";

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = _emailSslCheck.Checked,
                UseDefaultCredentials = false,
                Credentials = new System.Net.NetworkCredential(smtpUser, _emailPasswordStored)
            };
            client.Send(msg);
            MessageBox.Show(this, "테스트 메일을 전송했습니다.\r\n수신 주소의 받은편지함을 확인해 주세요.", "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            var msg = "테스트 메일 전송에 실패했습니다.\r\n\r\n" + ex.Message;
            var exLower = ex.Message.ToLowerInvariant();
            if (exLower.Contains("authentication") || exLower.Contains("5.7.0") || exLower.Contains("authenticated"))
            {
                var isGmail = host.Contains("gmail.com", StringComparison.OrdinalIgnoreCase);
                msg += "\r\n\r\n[해결 방법]\r\n";
                if (isGmail)
                {
                    msg += "• Gmail은 데스크톱/외부 앱에서 일반 비밀번호를 허용하지 않습니다.\r\n" +
                           "  1) Google 계정 → 보안 → 2단계 인증을 켭니다.\r\n" +
                           "  2) 같은 보안 메뉴에서 '앱 비밀번호'를 생성합니다.\r\n" +
                           "  3) 여기 비밀번호란에 생성된 16자리 앱 비밀번호를 입력하세요.\r\n";
                }
                msg += "• SMTP 계정: 발신 이메일과 동일하게 전체 주소(예: xxx@gmail.com)를 입력하세요.\r\n" +
                       "• Naver: 메일 환경설정에서 'POP3/IMAP 사용'을 켜고 비밀번호를 확인하세요.";
            }
            MessageBox.Show(this, msg, "이메일 테스트", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
