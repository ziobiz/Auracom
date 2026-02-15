using System;
using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 고객등록 폼. 오라컴과 동일: 이름, 성별, 생년월일, 전화번호, 헨드폰, 이메일만.
/// </summary>
public class CustomerRegisterForm : Form
{
    private TextBox _nameText = null!;
    private ComboBox _genderCombo = null!;
    private TextBox _birthYearText = null!;
    private ComboBox _birthMonthCombo = null!;
    private ComboBox _birthDayCombo = null!;
    private TextBox _phone1 = null!, _phone2 = null!, _phone3 = null!;
    private ComboBox _mobilePrefixCombo = null!;
    private TextBox _mobile1 = null!, _mobile2 = null!;
    private TextBox _emailText = null!;

    public CustomerInfo Result { get; private set; } = new();

    /// <param name="initialName">검색에서 없을 때 고객등록으로 넘어올 때 채울 이름.</param>
    public CustomerRegisterForm(string? initialName = null)
    {
        Text = "고객등록";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        ClientSize = new Size(520, 380);
        MinimumSize = new Size(480, 320);
        AutoScroll = true;

        var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = Padding.Empty,
        };

        // 개인정보
        var personnel = new GroupBox
        {
            Text = "개인정보",
            MinimumSize = new Size(480, 260),
            Height = 260,
            Padding = new Padding(8),
        };
        var pLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(4) };
        pLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        pLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        int pRow = 0;
        void AddRow(string label, Control ctrl)
        {
            pLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            pLayout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, pRow);
            pLayout.Controls.Add(ctrl, 1, pRow);
            pRow++;
        }

        var reqNote = new Label
        {
            Text = "(* 표시는 필수 입력사항입니다.)",
            AutoSize = true,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8f),
        };
        pLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        pLayout.Controls.Add(reqNote, 0, pRow);
        pLayout.SetColumnSpan(reqNote, 2);
        pRow++;

        _nameText = new TextBox { Dock = DockStyle.Fill };
        if (!string.IsNullOrWhiteSpace(initialName)) _nameText.Text = initialName.Trim();
        AddRow("*이름 (Name)", _nameText);

        _genderCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _genderCombo.Items.AddRange(new object[] { "", "남", "녀" });
        _genderCombo.SelectedIndex = 0;
        AddRow("*성별 (Gender)", _genderCombo);

        var birthPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        _birthYearText = new TextBox { Width = 60 };
        _birthMonthCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 50 };
        _birthDayCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 50 };
        birthPanel.Controls.Add(_birthYearText);
        birthPanel.Controls.Add(new Label { Text = " 년 ", AutoSize = true });
        for (int i = 1; i <= 12; i++) _birthMonthCombo.Items.Add(i.ToString());
        for (int i = 1; i <= 31; i++) _birthDayCombo.Items.Add(i.ToString());
        _birthMonthCombo.SelectedIndex = 0;
        _birthDayCombo.SelectedIndex = 0;
        birthPanel.Controls.Add(_birthMonthCombo);
        birthPanel.Controls.Add(new Label { Text = " 월 ", AutoSize = true });
        birthPanel.Controls.Add(_birthDayCombo);
        birthPanel.Controls.Add(new Label { Text = " 일", AutoSize = true });
        AddRow("*생년월일 (Date of Birth)", birthPanel);

        var phonePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _phone1 = new TextBox { Width = 60 };
        _phone2 = new TextBox { Width = 70 };
        _phone3 = new TextBox { Width = 70 };
        phonePanel.Controls.Add(_phone1);
        phonePanel.Controls.Add(new Label { Text = " - ", AutoSize = true });
        phonePanel.Controls.Add(_phone2);
        phonePanel.Controls.Add(new Label { Text = " - ", AutoSize = true });
        phonePanel.Controls.Add(_phone3);
        AddRow("전화번호 (Phone Number)", phonePanel);

        pLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        var phoneNote = new Label { Text = "전화번호, 헨드폰 하나만 입력해도 됨", AutoSize = true, ForeColor = Color.Gray, Font = new Font("Segoe UI", 8f) };
        pLayout.Controls.Add(phoneNote, 0, pRow);
        pLayout.SetColumnSpan(phoneNote, 2);
        pRow++;

        var mobilePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _mobilePrefixCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };
        _mobilePrefixCombo.Items.AddRange(new object[] { "010", "011", "016", "017", "018", "019" });
        _mobilePrefixCombo.SelectedIndex = 0;
        _mobile1 = new TextBox { Width = 60 };
        _mobile2 = new TextBox { Width = 60 };
        mobilePanel.Controls.Add(_mobilePrefixCombo);
        mobilePanel.Controls.Add(new Label { Text = " - ", AutoSize = true });
        mobilePanel.Controls.Add(_mobile1);
        mobilePanel.Controls.Add(new Label { Text = " - ", AutoSize = true });
        mobilePanel.Controls.Add(_mobile2);
        AddRow("헨드폰 (Mobile Phone)", mobilePanel);

        _emailText = new TextBox { Dock = DockStyle.Fill };
        AddRow("E-Mail", _emailText);

        personnel.Controls.Add(pLayout);
        flow.Controls.Add(personnel);
        scrollPanel.Controls.Add(flow);

        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8),
        };
        var btnOk = new Button { Text = "확인", Width = 90 };
        var btnCancel = new Button { Text = "취소", DialogResult = DialogResult.Cancel, Width = 90 };
        bottomPanel.Controls.Add(btnOk);
        bottomPanel.Controls.Add(btnCancel);

        Controls.Add(scrollPanel);
        Controls.Add(bottomPanel);

        AcceptButton = btnOk;
        CancelButton = btnCancel;

        btnOk.Click += (_, _) =>
        {
            var name = _nameText.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, "이름(*)을 입력해 주세요.", "고객등록", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var phone = JoinPhone(_phone1.Text, _phone2.Text, _phone3.Text);
            var mobile = JoinPhone(_mobilePrefixCombo.Text, _mobile1.Text, _mobile2.Text);
            if (string.IsNullOrWhiteSpace(phone) && string.IsNullOrWhiteSpace(mobile))
            {
                MessageBox.Show(this, "전화번호 또는 헨드폰 중 하나는 입력해 주세요.", "고객등록", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var birthDate = ToBirthDate(_birthYearText.Text.Trim(), _birthMonthCombo.SelectedItem?.ToString(), _birthDayCombo.SelectedItem?.ToString());

            Result = new CustomerInfo
            {
                Name = name,
                Gender = _genderCombo.SelectedIndex == 1 ? "남" : (_genderCombo.SelectedIndex == 2 ? "녀" : ""),
                BirthDate = birthDate,
                Phone = phone,
                Mobile = mobile,
                Email = _emailText.Text.Trim(),
            };
            DialogResult = DialogResult.OK;
            Close();
        };
    }

    private static string JoinPhone(string a, string b, string c)
    {
        var x = $"{a?.Trim()}-{b?.Trim()}-{c?.Trim()}".Trim('-');
        return string.IsNullOrWhiteSpace(x) || x == "--" ? "" : x;
    }

    private static string ToBirthDate(string? y, string? m, string? d)
    {
        if (string.IsNullOrWhiteSpace(y) || string.IsNullOrWhiteSpace(m) || string.IsNullOrWhiteSpace(d)) return "";
        if (!int.TryParse(y, out var yi) || !int.TryParse(m, out var mi) || !int.TryParse(d, out var di)) return "";
        if (mi < 1 || mi > 12 || di < 1 || di > 31) return "";
        try
        {
            var dt = new DateTime(yi, mi, Math.Min(di, DateTime.DaysInMonth(yi, mi)));
            return dt.ToString("yyyy-MM-dd");
        }
        catch { return ""; }
    }
}
