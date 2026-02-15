namespace AuraComNext;

/// <summary>
/// 언어별 국가 목록 + "기타". 다국어 지원 시 확장 가능.
/// </summary>
public static class CountryList
{
    private static readonly string[] CountriesKo = new[]
    {
        "대한민국", "미국", "일본", "중국", "영국", "독일", "프랑스", "캐나다", "호주", "인도",
        "태국", "베트남", "인도네시아", "스페인", "이탈리아", "브라질", "멕시코", "러시아",
        "기타"
    };

    private static readonly string[] CountriesEn = new[]
    {
        "South Korea", "United States", "Japan", "China", "United Kingdom", "Germany", "France",
        "Canada", "Australia", "India", "Thailand", "Vietnam", "Indonesia", "Spain", "Italy",
        "Brazil", "Mexico", "Russia", "Other"
    };

    /// <summary>
    /// 현재 UI 언어에 맞는 국가 목록 반환 (한국어 기본). 추후 Culture 기반 확장.
    /// </summary>
    public static string[] GetCountries()
    {
        var lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return lang == "ko" ? CountriesKo : CountriesEn;
    }
}
