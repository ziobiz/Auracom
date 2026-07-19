namespace AuraComNext;

/// <summary>
/// 국가코드 목록. 표시명은 현재 UI 언어, 저장값은 ISO 코드.
/// </summary>
public static class CountryList
{
    public readonly record struct CountryItem(string Code, string DialCode, string NameKo, string NameEn)
    {
        public string DisplayName => AppUiLanguage.IsKorean ? NameKo : NameEn;
        /// <summary>핸드폰 앞 표시: +82 KR</summary>
        public string ListText => $"{DialCode} {Code}";
        public override string ToString() => ListText;
    }

    private static readonly CountryItem[] Items =
    {
        new("KR", "+82", "대한민국", "South Korea"),
        new("US", "+1", "미국", "United States"),
        new("JP", "+81", "일본", "Japan"),
        new("CN", "+86", "중국", "China"),
        new("GB", "+44", "영국", "United Kingdom"),
        new("DE", "+49", "독일", "Germany"),
        new("FR", "+33", "프랑스", "France"),
        new("CA", "+1", "캐나다", "Canada"),
        new("AU", "+61", "호주", "Australia"),
        new("IN", "+91", "인도", "India"),
        new("TH", "+66", "태국", "Thailand"),
        new("VN", "+84", "베트남", "Vietnam"),
        new("ID", "+62", "인도네시아", "Indonesia"),
        new("ES", "+34", "스페인", "Spain"),
        new("IT", "+39", "이탈리아", "Italy"),
        new("BR", "+55", "브라질", "Brazil"),
        new("MX", "+52", "멕시코", "Mexico"),
        new("RU", "+7", "러시아", "Russia"),
        new("TW", "+886", "대만", "Taiwan"),
        new("HK", "+852", "홍콩", "Hong Kong"),
        new("SG", "+65", "싱가포르", "Singapore"),
        new("PH", "+63", "필리핀", "Philippines"),
        new("MY", "+60", "말레이시아", "Malaysia"),
        new("OTHER", "+", "기타", "Other"),
    };

    public static CountryItem[] GetCountries() => Items;

    public static string[] GetCountryDisplayNames() =>
        Items.Select(c => c.ListText).ToArray();

    public static string? CodeFromListText(string? listText)
    {
        if (string.IsNullOrWhiteSpace(listText)) return null;
        var t = listText.Trim();
        foreach (var c in Items)
        {
            if (string.Equals(c.ListText, t, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Code, t, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.NameKo, t, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.NameEn, t, StringComparison.OrdinalIgnoreCase))
                return c.Code;
        }
        var space = t.IndexOf(' ');
        if (space > 0) return t[..space].Trim().ToUpperInvariant();
        return t.ToUpperInvariant();
    }
}
