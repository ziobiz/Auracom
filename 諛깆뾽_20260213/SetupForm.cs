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
    private ComboBox _comboTimer = null!;
    private ComboBox _comboPort = null!;
    private ComboBox _comboVideo = null!;
    // 이메일 설정 입력용 컨트롤
    private ComboBox _comboSmtpPreset = null!;
    private TextBox _emailHostText = null!;
    private TextBox _emailPortText = null!;
    private CheckBox _emailSslCheck = null!;
    private TextBox _emailFromText = null!;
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
    private bool _appliedInSession;

    /// <summary>선택된 COM 포트 이름 (예: "COM3").</summary>
    public string PortName => _comboPort.SelectedItem?.ToString() ?? "";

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
        _appliedInSession = false;

        if (!string.IsNullOrWhiteSpace(currentPort))
        {
            for (int i = 0; i < _comboPort.Items.Count; i++)
            {
                if (string.Equals(_comboPort.Items[i]?.ToString(), currentPort, StringComparison.OrdinalIgnoreCase))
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

        var pageSetting = new TabPage("환경");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        layout.Controls.Add(new Label { Text = "타이머 설정", Anchor = AnchorStyles.Left }, 0, 0);
        _comboTimer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _comboTimer.Items.AddRange(new object[] { "1", "2", "3", "5" });
        _comboTimer.SelectedIndex = 3;
        layout.Controls.Add(_comboTimer, 1, 0);

        layout.Controls.Add(new Label { Text = "포트 설정", Anchor = AnchorStyles.Left }, 0, 1);
        _comboPort = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _comboPort.Items.Add("COM1"); _comboPort.Items.Add("COM2"); _comboPort.Items.Add("COM3"); _comboPort.Items.Add("COM4"); _comboPort.Items.Add("COM5");
        _comboPort.SelectedIndex = 0;
        layout.Controls.Add(_comboPort, 1, 1);

        layout.Controls.Add(new Label { Text = "비디오 드라이버", Anchor = AnchorStyles.Left }, 0, 2);
        _comboVideo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _comboVideo.Items.Add("카메라 미사용");
        _comboVideo.SelectedIndex = 0;
        layout.Controls.Add(_comboVideo, 1, 2);

        pageSetting.Controls.Add(layout);
        _tabs.TabPages.Add(pageSetting);

        // 이메일(SMTP) 설정 탭
        var pageEmail = new TabPage("이메일");
        _emailLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 11,
            Padding = new Padding(16, 12, 16, 12)
        };
        _emailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        _emailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 11; i++)
            _emailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        var emailSettings = EmailSettingsManager.Load();

        // SMTP 환경 프리셋 (Gmail, Naver, MSN, Amazon SES, Cafe24)
        _emailLayout.Controls.Add(new Label { Text = "SMTP 환경", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        _comboSmtpPreset = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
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

        _emailLayout.Controls.Add(new Label { Text = "포트", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
        _emailPortText = new TextBox { Dock = DockStyle.Left, Width = 80, Text = emailSettings.SmtpPort.ToString() };
        _emailLayout.Controls.Add(_emailPortText, 1, 2);

        _emailLayout.Controls.Add(new Label { Text = "SSL 사용", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
        _emailSslCheck = new CheckBox { Dock = DockStyle.Left, Checked = emailSettings.UseSsl };
        _emailLayout.Controls.Add(_emailSslCheck, 1, 3);

        _emailLayout.Controls.Add(new Label { Text = "발신 이메일", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
        _emailFromText = new TextBox { Dock = DockStyle.Fill, Text = emailSettings.FromAddress ?? "" };
        _emailFromText.PlaceholderText = "sender@example.com";
        _emailLayout.Controls.Add(_emailFromText, 1, 4);

        _emailLayout.Controls.Add(new Label { Text = "표시 이름", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
        var fromNameText = new TextBox { Dock = DockStyle.Fill, Text = emailSettings.FromDisplayName ?? "" };
        _emailLayout.Controls.Add(fromNameText, 1, 5);

        _emailLayout.Controls.Add(new Label { Text = "SMTP 계정", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 6);
        _emailUserText = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = emailSettings.Username ?? "",
            PlaceholderText = "Gmail/Naver: 전체 이메일(xxx@gmail.com) / 회사 메일: 아이디만 넣는 경우 있음"
        };
        _emailLayout.Controls.Add(_emailUserText, 1, 6);

        _emailPasswordStored = emailSettings.Password ?? "";
        _emailLayout.Controls.Add(new Label { Text = "비밀번호", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 7);
        _emailPasswordText = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = false,
            PlaceholderText = "Gmail: 앱 비밀번호 16자리 / 기타: 로그인 비밀번호"
        };
        _emailLayout.Controls.Add(_emailPasswordText, 1, 7);

        _emailLayout.Controls.Add(new Label { Text = "비밀번호 확인", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 8);
        _emailPasswordConfirmText = new TextBox
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = false,
            PlaceholderText = "위와 동일하게 다시 입력"
        };
        _emailLayout.Controls.Add(_emailPasswordConfirmText, 1, 8);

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

        // 테스트 수신 주소 + 테스트 보내기
        _emailLayout.Controls.Add(new Label { Text = "테스트 수신 주소", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 10);
        var testPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _emailTestToText = new TextBox { Width = 220, PlaceholderText = "테스트 메일을 받을 이메일 주소" };
        var btnTestSend = new Button { Text = "테스트 보내기", Width = 110 };
        btnTestSend.Click += BtnEmailTestSendOnClick;
        testPanel.Controls.Add(_emailTestToText);
        testPanel.Controls.Add(btnTestSend);
        _emailLayout.Controls.Add(testPanel, 1, 10);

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

        // 지메일 사용 시 안내
        var emailHint = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "※ 지메일 사용자는 지메일 계정에서 2단계 인증을 통한 \"앱비밀번호 16자리\" 입력 후 서비스 이용가능",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(100, 120, 140),
            Padding = new Padding(4, 2, 8, 4),
            AutoSize = false,
            MaximumSize = new Size(0, 50)
        };
        pageEmail.Controls.Add(emailHint);
        pageEmail.Controls.Add(_emailLayout);

        // 이메일 초기화 버튼 (테스트 행 옆에 배치)
        var btnEmailReset = new Button { Text = "이메일 초기화", Width = 100 };
        btnEmailReset.Click += BtnEmailResetOnClick;
        testPanel.Controls.Add(btnEmailReset);

        _tabs.TabPages.Add(pageEmail);

        var instructionAboveButtons = new Label
        {
            Text = "원하는 사진을 선택한 뒤 [적용]을 누르면 첫 화면에 바로 반영됩니다.",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(80, 100, 130),
            Padding = new Padding(12, 0, 0, 0)
        };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var btnApply = new Button { Text = "적용", Width = 80 };
        btnApply.Click += (_, _) =>
        {
            // 이메일 탭일 때: 비밀번호 확인 후 이메일 설정 저장
            if (_tabs.SelectedIndex == 2)
            {
                if (!EnsurePasswordConfirmed()) return;
                SaveEmailSettingsFromForm();
                MessageBox.Show(this, "이메일 설정을 저장했습니다.", "적용", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _appliedInSession = true;
            for (int i = 0; i < _radioSlots.Length; i++)
            {
                if (_radioSlots[i].Checked)
                {
                    SelectedFirstScreenSlot = i + 1;
                    FirstScreenImageConfig.SetCurrentSlot(i + 1);
                    if (Owner is MainForm main)
                        main.RefreshFirstScreenFromSlot(SelectedFirstScreenSlot);
                    break;
                }
            }
        };
        _btnCancel = new Button { Text = "취소", Width = 80 };
        _btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        _btnSure = new Button { Text = "확인", Width = 80 };
        _btnSure.Click += (_, _) =>
        {
            // 비밀번호 확인 후 이메일 설정 저장
            if (!EnsurePasswordConfirmed()) return;
            SaveEmailSettingsFromForm();
            // 화면 탭에서 적용을 눌렀을 때만 첫 화면 이미지 반영
            if (_appliedInSession)
            {
                for (int i = 0; i < _radioSlots.Length; i++)
                {
                    if (_radioSlots[i].Checked)
                    {
                        SelectedFirstScreenSlot = i + 1;
                        FirstScreenImageConfig.SetCurrentSlot(i + 1);
                        if (Owner is MainForm main)
                            main.RefreshFirstScreenFromSlot(SelectedFirstScreenSlot);
                        break;
                    }
                }
            }
            DialogResult = DialogResult.OK;
            Close();
        };
        bottom.Controls.Add(btnApply);
        bottom.Controls.Add(_btnCancel);
        bottom.Controls.Add(_btnSure);

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 72 };
        bottomPanel.Controls.Add(bottom);
        bottomPanel.Controls.Add(instructionAboveButtons);
        bottomPanel.Controls.SetChildIndex(instructionAboveButtons, 0);

        Controls.Add(_tabs);
        Controls.Add(bottomPanel);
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
        settings.FromDisplayName = "";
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
        _emailUserText.Clear();
        _emailPasswordText.Clear();
        _emailPasswordConfirmText.Clear();
        _emailPasswordStored = "";
        _emailPasswordMaskedLabel.Text = "";
        _emailTestToText.Clear();

        var displayNameBox = _emailLayout.GetControlFromPosition(1, 5);
        if (displayNameBox is TextBox tb)
            tb.Clear();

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
