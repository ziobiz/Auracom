namespace AuraComNext;

/// <summary>
/// UI 표시 언어. 한국어면 한국어만, 영어면 영어만 표시.
/// </summary>
public enum AppLanguage
{
    Korean = 0,
    English = 1
}

public static class AppUiLanguage
{
    /// <summary>현재 UI 언어. 기본 한국어. 설정에서 변경 예정.</summary>
    public static AppLanguage Current { get; set; } = AppLanguage.Korean;

    public static bool IsKorean => Current == AppLanguage.Korean;

    public static string T(string ko, string en) => IsKorean ? ko : en;
}
