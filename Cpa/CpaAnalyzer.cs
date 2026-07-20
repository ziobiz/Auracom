using System.Drawing;
using System.Globalization;
using System.Linq;
using CalendarLib;

namespace AuraComNext.Cpa;

/// <summary>
/// CPA(CalendarLib.AstroCal) 래퍼 — 성명·생년월일(양/음력) → 성향·3색 분석.
/// 알고리즘은 utill/CPA source Form1과 동일. 이름은 표시용만.
/// </summary>
public static class CpaAnalyzer
{
    private static readonly string[] ColorEn =
    {
        "Orange", "Gold", "Yellow", "Indigo",
        "Magenta", "Blue", "BlueGreen", "Red",
        "Green", "Violet", "Turquoise", "Pink"
    };

    public sealed class Result
    {
        public string Name { get; init; } = "";
        public string BirthSolarText { get; init; } = "";
        public string BirthLunarText { get; init; } = "";
        public string SexagenaryText { get; init; } = "";
        public string Tendency { get; init; } = "";
        public int TendencyIndex { get; init; }
        public string FirstColor { get; init; } = "";
        public string SecondColor { get; init; } = "";
        public string ThirdColor { get; init; } = "";
        public Color FirstRgb { get; init; }
        public Color SecondRgb { get; init; }
        public Color ThirdRgb { get; init; }
        public string FirstColorEn { get; init; } = "";
        public string SecondColorEn { get; init; } = "";
        public string ThirdColorEn { get; init; } = "";
    }

    /// <param name="isLunar">true=입력 생일이 음력. false/미설정=양력 기본.</param>
    /// <param name="leapMonth">음력 윤달</param>
    public static Result? Analyze(string name, DateTime birth, bool isLunar = false, bool leapMonth = false)
    {
        try
        {
            var aCal = new AstroCal();
            AstroCal._YMDHM solar60;
            AstroCal._YMDHM luna;
            AstroCal._YMDHM solar;

            if (!isLunar)
            {
                solar = new AstroCal._YMDHM(birth.Year, birth.Month, birth.Day, 12, 0);
                luna = aCal.SolortoLunar(birth.Year, birth.Month, birth.Day);
                solar60 = aCal.SolartoSolar60(birth.Year, birth.Month, birth.Day, 12, 0);
            }
            else
            {
                solar = aCal.LunartoSolar(birth.Year, birth.Month, birth.Day, leapMonth);
                luna = new AstroCal._YMDHM(birth.Year, birth.Month, birth.Day, 12, 0) { LeapMon = leapMonth };
                solar60 = aCal.SolartoSolar60(solar.Year, solar.Mon, solar.Day, 12, 0);
            }

            string sol60Day = aCal.GetSexAgenary(solar60.Day);
            string sol60Month = aCal.GetSexAgenary(solar60.Mon);
            string sol60Year = aCal.GetSexAgenary(solar60.Year);

            int tendType = solar60.Day;
            string tendency = aCal.GetTendency(tendType);

            string dayBranch = SafeBranch(sol60Day);
            string monBranch = SafeBranch(sol60Month);
            string yearBranch = SafeBranch(sol60Year);

            string first = aCal.GetColor(tendType, dayBranch);
            string second = aCal.GetColor(tendType, monBranch);
            string third = aCal.GetColor(tendType, yearBranch);
            Color firstRgb = aCal.GetColorRGB(tendType, dayBranch);
            Color secondRgb = aCal.GetColorRGB(tendType, monBranch);
            Color thirdRgb = aCal.GetColorRGB(tendType, yearBranch);

            return new Result
            {
                Name = name?.Trim() ?? "",
                BirthSolarText = $"{solar.Year}-{solar.Mon:D2}-{solar.Day:D2}",
                BirthLunarText = $"{luna.Year}-{luna.Mon:D2}-{luna.Day:D2}" + (luna.LeapMon ? " (윤달)" : ""),
                SexagenaryText = $"{sol60Year}年 {sol60Month}月 {sol60Day}日",
                Tendency = tendency,
                TendencyIndex = ((tendType % 10) + 10) % 10,
                FirstColor = first,
                SecondColor = second,
                ThirdColor = third,
                FirstRgb = firstRgb,
                SecondRgb = secondRgb,
                ThirdRgb = thirdRgb,
                FirstColorEn = ColorToEn(firstRgb),
                SecondColorEn = ColorToEn(secondRgb),
                ThirdColorEn = ColorToEn(thirdRgb)
            };
        }
        catch
        {
            return null;
        }
    }

    public static Result? AnalyzeCustomer(CustomerInfo info, bool leapMonth = false)
    {
        if (info == null) return null;
        if (string.IsNullOrWhiteSpace(info.BirthDate)) return null;

        var s = info.BirthDate.Trim();
        DateTime birth;
        if (!DateTime.TryParseExact(s, new[] { "yyyy-MM-dd", "yyyy/MM/dd", "yyyy.MM.dd", "yyyyMMdd" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out birth))
        {
            var digits = new string(s.Where(char.IsDigit).ToArray());
            if (digits.Length >= 8 &&
                DateTime.TryParseExact(digits.AsSpan(0, 8), "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out birth))
            { }
            else if (!DateTime.TryParse(s, System.Globalization.CultureInfo.CurrentCulture,
                         System.Globalization.DateTimeStyles.AllowWhiteSpaces, out birth) &&
                     !DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
                         System.Globalization.DateTimeStyles.AllowWhiteSpaces, out birth))
            {
                return null;
            }
        }

        return Analyze(info.Name ?? "", birth.Date, info.BirthIsLunar, leapMonth);
    }

    private static string SafeBranch(string sexagenary)
    {
        if (string.IsNullOrEmpty(sexagenary) || sexagenary.Length < 2)
            return sexagenary ?? "";
        return sexagenary.Substring(1, 1);
    }

    private static string ColorToEn(Color c)
    {
        for (int i = 0; i < 12; i++)
        {
            var rgb = new[]
            {
                Color.Orange, Color.Gold, Color.Yellow, Color.Indigo,
                Color.Magenta, Color.Blue, Color.LightSeaGreen, Color.Red,
                Color.Green, Color.Violet, Color.Turquoise, Color.Pink
            };
            if (rgb[i].ToArgb() == c.ToArgb()) return ColorEn[i];
        }
        return c.Name;
    }
}
