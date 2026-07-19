using System.Drawing;

namespace AuraComNext;

/// <summary>
/// AuraCom 기준 색상 매핑 — 0~100 값을 Red, Orange, Yellow, Green, Violet(89-96), Blue(97-100)으로 변환.
/// 오라콤과 동일: 차가운 끝 구간은 Violet → Blue 순서. 경계값은 이 파일에서만 관리.
/// </summary>
public static class AuraComColorMapping
{
    /// <summary>
    /// AuraCom 6색 순서: Red(따뜻) → Blue(차가운). 오라콤과 동일: 89-96=Violet, 97-100=Blue.
    /// </summary>
    public static readonly string[] ColorNames = { "Red", "Orange", "Yellow", "Green", "Violet", "Blue" };

    /// <summary>
    /// 0~100 구간 경계 (미만 기준). 값 &lt; Boundaries[0] → Red, … &lt; Boundaries[5] → Blue.
    /// 오라콤과 동일: Red 0-15, Orange 16-30, Yellow 31-45, Green 46-88, Violet 89-96, Blue 97-100.
    /// </summary>
    public static readonly int[] Boundaries = { 16, 31, 46, 89, 97 };

    /// <summary>
    /// 0~100 색 인덱스를 AuraCom 기준 색 이름으로 변환.
    /// </summary>
    public static string ValueToColorName(int value)
    {
        value = value < 0 ? 0 : value > 100 ? 100 : value;
        for (int i = 0; i < Boundaries.Length; i++)
            if (value < Boundaries[i])
                return ColorNames[i];
        return ColorNames[ColorNames.Length - 1];
    }

    /// <summary>
    /// DB INCOLOR 값 정규화. 오라콤은 COLOR를 숫자(0~100)로 저장하므로, 숫자 문자열이면 ValueToColorName으로 변환.
    /// 이미 색 이름(Red, Green 등)이면 그대로 반환.
    /// </summary>
    public static string NormalizeColorFromDb(string? colorStr)
    {
        if (string.IsNullOrWhiteSpace(colorStr)) return "";
        var s = colorStr.Trim();
        if (int.TryParse(s, out var num) && num >= 0 && num <= 100)
            return ValueToColorName(num);
        // AuraCom English uses "Indigo" for the deep blue-violet band
        if (s.Equals("Indigo", StringComparison.OrdinalIgnoreCase))
            return "Indigo";
        return s;
    }

    /// <summary>
    /// 차트/막대 표시용 색 이름 → RGB. 오라콤 6색(+Indigo)에 맞춘 대표색.
    /// </summary>
    public static Color GetDisplayColor(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName)) return Color.FromArgb(0, 120, 190);
        var name = colorName.Trim();
        return name switch
        {
            "Red" => Color.FromArgb(200, 60, 60),
            "Orange" => Color.FromArgb(230, 140, 50),
            "Yellow" => Color.FromArgb(220, 200, 50),
            "Green" => Color.FromArgb(80, 160, 80),
            "Violet" => Color.FromArgb(140, 80, 180),
            "Indigo" => Color.FromArgb(70, 70, 180),
            "Blue" => Color.FromArgb(0, 120, 190),
            _ => Color.FromArgb(0, 120, 190)
        };
    }
}
