using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// 고객등록 — AuraCom Register customers 레이아웃.
/// 필수: 이름, 성별, 생년월일(양/음력). 국가코드는 핸드폰 앞에 배치.
/// </summary>
public class CustomerRegisterForm : Form
{
    private TextBox _nameText = null!;
    private ComboBox _genderCombo = null!;
    private ComboBox _birthYearCombo = null!;
    private ComboBox _birthMonthCombo = null!;
    private ComboBox _birthDayCombo = null!;
    private RadioButton _solarRadio = null!;
    private RadioButton _lunarRadio = null!;
    private ComboBox _countryCombo = null!;
    private ComboBox _mobilePrefixCombo = null!;
    private TextBox _mobile1 = null!, _mobile2 = null!;
    private TextBox _emailText = null!;
    private TextBox _addressText = null!;
    private TextBox _addressDetailText = null!;
    private TextBox _heightText = null!;
    private TextBox _weightText = null!;
    private ComboBox _bloodCombo = null!;
    private TextBox _noteText = null!;

    public CustomerInfo Result { get; private set; } = new();

    public CustomerRegisterForm(string? initialName = null)
        : this(initialName, existing: null)
    {
    }

    /// <summary>정보수정(Adjust Information) — 기존 고객 값으로 폼을 채움.</summary>
    public CustomerRegisterForm(CustomerInfo existing)
        : this(existing.Name, existing)
    {
    }

    private CustomerRegisterForm(string? initialName, CustomerInfo? existing)
    {
        Text = existing == null
            ? AppUiLanguage.T("고객등록", "Register customers")
            : AppUiLanguage.T("정보수정", "Adjust Information");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        ClientSize = new Size(560, 520);
        MinimumSize = new Size(520, 480);
        AutoScroll = true;
        Font = new Font("맑은 고딕", 9f);

        var scrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };

        flow.Controls.Add(BuildPersonnelGroup(initialName));
        flow.Controls.Add(BuildBioGroup());
        flow.Controls.Add(BuildEtcGroup());
        scrollPanel.Controls.Add(flow);

        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10, 8, 10, 8),
        };
        var btnOk = new Button
        {
            Text = AppUiLanguage.T("확인", "Sure"),
            Width = 90,
            Height = 28
        };
        var btnCancel = new Button
        {
            Text = AppUiLanguage.T("취소", "Cancel"),
            DialogResult = DialogResult.Cancel,
            Width = 90,
            Height = 28
        };
        bottomPanel.Controls.Add(btnCancel);
        bottomPanel.Controls.Add(btnOk);

        Controls.Add(scrollPanel);
        Controls.Add(bottomPanel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        btnOk.Click += (_, _) => OnOk();

        if (existing != null)
            ApplyExisting(existing);
    }

    private void ApplyExisting(CustomerInfo info)
    {
        _nameText.Text = info.Name ?? "";

        var g = (info.Gender ?? "").Trim();
        if (g is "남" or "M" or "Male" or "male")
            _genderCombo.SelectedIndex = 1;
        else if (g is "녀" or "여" or "F" or "Female" or "female")
            _genderCombo.SelectedIndex = 2;

        if (DateTime.TryParse(info.BirthDate, out var bd))
        {
            SelectComboText(_birthYearCombo, bd.Year.ToString());
            SelectComboText(_birthMonthCombo, bd.Month.ToString());
            SelectComboText(_birthDayCombo, bd.Day.ToString());
        }
        // 음력이 명시되지 않으면 양력 기본
        if (info.BirthIsLunar) _lunarRadio.Checked = true;
        else
        {
            _solarRadio.Checked = true;
            _lunarRadio.Checked = false;
        }

        // 국가
        var code = string.IsNullOrWhiteSpace(info.Country) ? info.ZipCode : info.Country;
        if (!string.IsNullOrWhiteSpace(code))
        {
            for (int i = 0; i < _countryCombo.Items.Count; i++)
            {
                if (_countryCombo.Items[i] is CountryList.CountryItem ci &&
                    string.Equals(ci.Code, code.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    _countryCombo.SelectedIndex = i;
                    break;
                }
            }
        }

        SplitPhone(info.Mobile ?? info.Phone ?? "", out var pref, out var m1, out var m2);
        SelectComboText(_mobilePrefixCombo, pref);
        _mobile1.Text = m1;
        _mobile2.Text = m2;

        _emailText.Text = info.Email ?? "";
        _addressText.Text = info.Address ?? "";
        _addressDetailText.Text = info.AddressDetail ?? "";
        _heightText.Text = info.Height ?? "";
        _weightText.Text = info.Weight ?? "";
        SelectComboText(_bloodCombo, info.BloodType ?? "");
        _noteText.Text = info.Note ?? "";
    }

    private static void SelectComboText(ComboBox combo, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (string.Equals(combo.Items[i]?.ToString(), text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    private static void SplitPhone(string phone, out string prefix, out string mid, out string last)
    {
        prefix = "010";
        mid = "";
        last = "";
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length >= 10 && digits.StartsWith("01", StringComparison.Ordinal))
        {
            prefix = digits[..3];
            last = digits[^4..];
            mid = digits[3..^4];
        }
        else if (digits.Length >= 8)
        {
            mid = digits[..^4];
            last = digits[^4..];
        }
    }

    private GroupBox BuildPersonnelGroup(string? initialName)
    {
        var box = new GroupBox
        {
            Text = AppUiLanguage.T(
                "개인정보  (* 표시는 필수 입력사항입니다.)",
                "Personnel info  (* indicates essential items)"),
            Width = 520,
            Height = 300,
            Padding = new Padding(8),
            Margin = new Padding(0, 0, 0, 8),
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(4),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        void AddRow(string label, Control ctrl, int rowH = 30)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));
            layout.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 0, 0)
            }, 0, row);
            layout.Controls.Add(ctrl, 1, row);
            row++;
        }

        _nameText = new TextBox { Dock = DockStyle.Fill };
        if (!string.IsNullOrWhiteSpace(initialName))
            _nameText.Text = initialName.Trim();
        AddRow(AppUiLanguage.T("*이름", "*Name"), _nameText);

        _genderCombo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        if (AppUiLanguage.IsKorean)
            _genderCombo.Items.AddRange(new object[] { "", "남", "녀" });
        else
            _genderCombo.Items.AddRange(new object[] { "", "Male", "Female" });
        _genderCombo.SelectedIndex = 0;
        AddRow(AppUiLanguage.T("*성별", "*Sex"), _genderCombo);

        // 생년월일: 년/월/일 모두 드롭다운 + 양력/음력
        var birthPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true
        };
        _birthYearCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };
        _birthMonthCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 52 };
        _birthDayCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 52 };
        int thisYear = DateTime.Now.Year;
        _birthYearCombo.Items.Add("");
        for (int y = thisYear; y >= thisYear - 100; y--)
            _birthYearCombo.Items.Add(y.ToString());
        for (int i = 1; i <= 12; i++) _birthMonthCombo.Items.Add(i.ToString());
        for (int i = 1; i <= 31; i++) _birthDayCombo.Items.Add(i.ToString());
        _birthYearCombo.SelectedIndex = 0;
        _birthMonthCombo.SelectedIndex = 0;
        _birthDayCombo.SelectedIndex = 0;

        birthPanel.Controls.Add(_birthYearCombo);
        birthPanel.Controls.Add(new Label { Text = AppUiLanguage.T("년", ""), AutoSize = true, Margin = new Padding(2, 6, 4, 0) });
        birthPanel.Controls.Add(_birthMonthCombo);
        birthPanel.Controls.Add(new Label { Text = AppUiLanguage.T("월", ""), AutoSize = true, Margin = new Padding(2, 6, 4, 0) });
        birthPanel.Controls.Add(_birthDayCombo);
        birthPanel.Controls.Add(new Label { Text = AppUiLanguage.T("일", ""), AutoSize = true, Margin = new Padding(2, 6, 8, 0) });

        _solarRadio = new RadioButton
        {
            Text = AppUiLanguage.T("양력", "Solar"),
            AutoSize = true,
            Checked = true,
            Margin = new Padding(8, 4, 4, 0)
        };
        _lunarRadio = new RadioButton
        {
            Text = AppUiLanguage.T("음력", "Lunar"),
            AutoSize = true,
            Margin = new Padding(4, 4, 0, 0)
        };
        birthPanel.Controls.Add(_solarRadio);
        birthPanel.Controls.Add(_lunarRadio);
        AddRow(AppUiLanguage.T("*생년월일", "*Birthday"), birthPanel, 34);

        // 핸드폰: [국가코드] [국번] - [중간] - [끝]
        var mobilePanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        _countryCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 110,
            Margin = new Padding(0, 0, 6, 0)
        };
        foreach (var c in CountryList.GetCountries())
            _countryCombo.Items.Add(c);
        for (int i = 0; i < _countryCombo.Items.Count; i++)
        {
            if (_countryCombo.Items[i] is CountryList.CountryItem ci && ci.Code == "KR")
            {
                _countryCombo.SelectedIndex = i;
                break;
            }
        }
        if (_countryCombo.SelectedIndex < 0 && _countryCombo.Items.Count > 0)
            _countryCombo.SelectedIndex = 0;

        _mobilePrefixCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 58 };
        _mobilePrefixCombo.Items.AddRange(new object[] { "010", "011", "016", "017", "018", "019" });
        _mobilePrefixCombo.SelectedIndex = 0;
        _mobile1 = new TextBox { Width = 52 };
        _mobile2 = new TextBox { Width = 52 };
        mobilePanel.Controls.Add(_countryCombo);
        mobilePanel.Controls.Add(_mobilePrefixCombo);
        mobilePanel.Controls.Add(new Label { Text = "-", AutoSize = true, Margin = new Padding(2, 6, 2, 0) });
        mobilePanel.Controls.Add(_mobile1);
        mobilePanel.Controls.Add(new Label { Text = "-", AutoSize = true, Margin = new Padding(2, 6, 2, 0) });
        mobilePanel.Controls.Add(_mobile2);
        AddRow(AppUiLanguage.T("핸드폰", "Mobile"), mobilePanel);

        _emailText = new TextBox { Dock = DockStyle.Fill };
        AddRow(AppUiLanguage.T("이메일", "E-Mail"), _emailText);

        _addressText = new TextBox { Dock = DockStyle.Fill };
        AddRow(AppUiLanguage.T("주소", "Address"), _addressText);
        _addressDetailText = new TextBox { Dock = DockStyle.Fill };
        AddRow(AppUiLanguage.T("상세주소", "Address detail"), _addressDetailText);

        box.Controls.Add(layout);
        return box;
    }

    /// <summary>키 / 몸무게 / 혈액형 — 한 줄.</summary>
    private GroupBox BuildBioGroup()
    {
        var box = new GroupBox
        {
            Text = AppUiLanguage.T("신체정보", "Bio Data"),
            Width = 520,
            Height = 64,
            Padding = new Padding(8, 6, 8, 6),
            Margin = new Padding(0, 0, 0, 8),
        };

        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(4, 4, 4, 0)
        };

        _heightText = new TextBox { Width = 56 };
        _weightText = new TextBox { Width = 56 };
        _bloodCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 64 };
        _bloodCombo.Items.AddRange(new object[] { "", "A", "B", "O", "AB" });
        _bloodCombo.SelectedIndex = 0;

        void AddLabeled(string label, Control ctrl, string? unit = null)
        {
            row.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                Margin = new Padding(0, 6, 4, 0)
            });
            row.Controls.Add(ctrl);
            if (!string.IsNullOrEmpty(unit))
            {
                row.Controls.Add(new Label
                {
                    Text = unit,
                    AutoSize = true,
                    Margin = new Padding(4, 6, 16, 0)
                });
            }
            else
            {
                ((Control)ctrl).Margin = new Padding(0, 0, 16, 0);
            }
        }

        AddLabeled(AppUiLanguage.T("키", "Height"), _heightText, "cm");
        AddLabeled(AppUiLanguage.T("몸무게", "Weight"), _weightText, "kg");
        AddLabeled(AppUiLanguage.T("혈액형", "Blood"), _bloodCombo);
        row.Controls.Add(new Label
        {
            Text = AppUiLanguage.T("형", "Type"),
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0)
        });

        box.Controls.Add(row);
        return box;
    }

    private GroupBox BuildEtcGroup()
    {
        var box = new GroupBox
        {
            Text = AppUiLanguage.T("기타", "Etc."),
            Width = 520,
            Height = 90,
            Padding = new Padding(8),
            Margin = new Padding(0, 0, 0, 4),
        };
        _noteText = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };
        box.Controls.Add(_noteText);
        return box;
    }

    private void OnOk()
    {
        var name = _nameText.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this,
                AppUiLanguage.T("이름(*)을 입력해 주세요.", "Please enter *Name."),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_genderCombo.SelectedIndex <= 0)
        {
            MessageBox.Show(this,
                AppUiLanguage.T("성별(*)을 선택해 주세요.", "Please select *Sex."),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var birthDate = ToBirthDate(
            _birthYearCombo.SelectedItem?.ToString(),
            _birthMonthCombo.SelectedItem?.ToString(),
            _birthDayCombo.SelectedItem?.ToString());
        if (string.IsNullOrEmpty(birthDate))
        {
            MessageBox.Show(this,
                AppUiLanguage.T("생년월일(*)을 선택해 주세요.", "Please select *Birthday."),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var genderDb = _genderCombo.SelectedIndex == 1 ? "남" : "녀";
        var countryCode = "";
        if (_countryCombo.SelectedItem is CountryList.CountryItem ci)
            countryCode = ci.Code;
        else
            countryCode = CountryList.CodeFromListText(_countryCombo.Text) ?? "";

        Result = new CustomerInfo
        {
            Name = name,
            Gender = genderDb,
            BirthDate = birthDate,
            // 음력 라디오가 켜진 경우만 음력. 미선택·양력 → 양력
            BirthIsLunar = _lunarRadio.Checked && !_solarRadio.Checked,
            Mobile = JoinPhone(_mobilePrefixCombo.Text, _mobile1.Text, _mobile2.Text),
            Phone = "",
            Email = _emailText.Text.Trim(),
            Country = countryCode,
            ZipCode = countryCode,
            Address = _addressText.Text.Trim(),
            AddressDetail = _addressDetailText.Text.Trim(),
            Height = _heightText.Text.Trim(),
            Weight = _weightText.Text.Trim(),
            BloodType = _bloodCombo.SelectedItem?.ToString()?.Trim() ?? "",
            Note = _noteText.Text.Trim(),
        };
        DialogResult = DialogResult.OK;
        Close();
    }

    private static string JoinPhone(string a, string b, string c)
    {
        var x = $"{a?.Trim()}-{b?.Trim()}-{c?.Trim()}".Trim('-');
        return string.IsNullOrWhiteSpace(x) || x == "--" ? "" : x;
    }

    private static string ToBirthDate(string? y, string? m, string? d)
    {
        if (string.IsNullOrWhiteSpace(y) || string.IsNullOrWhiteSpace(m) || string.IsNullOrWhiteSpace(d))
            return "";
        if (!int.TryParse(y, out var yi) || !int.TryParse(m, out var mi) || !int.TryParse(d, out var di))
            return "";
        if (mi < 1 || mi > 12 || di < 1 || di > 31) return "";
        try
        {
            var dt = new DateTime(yi, mi, Math.Min(di, DateTime.DaysInMonth(yi, mi)));
            return dt.ToString("yyyy-MM-dd");
        }
        catch { return ""; }
    }
}
