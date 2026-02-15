using System.Drawing;
using System.IO;
using System.Text.Json;

namespace AuraComNext;

/// <summary>
/// 앱 전체 톤/스킨 테마. 기본 + 6가지 (미래지향적, 혁신적인, 의료적, 동남아시아적, 중국적, 일본적).
/// </summary>
public enum AppTheme
{
    Default = 0,
    Futuristic = 1,   // Cyberpunk, neon blue/purple
    Innovative = 2,   // Apple, white/silver, teal
    Medical = 3,      // MRI/CT, slate blue, alert red
    SoutheastAsian = 4, // Spa, warm orange, deep green
    Chinese = 5,      // Imperial red/gold on black
    Japanese = 6      // Zen, washi, sakura, matcha
}

/// <summary>
/// 테마별 적용할 색상 팔레트.
/// </summary>
public class ThemeColors
{
    public Color SidebarBackColor { get; set; }
    public Color ContentBackColor { get; set; }
    public Color HeaderBackColor { get; set; }
    public Color AnalysisPanelBackColor { get; set; }
    public Color AccentColor { get; set; }           // 타이틀, 메인 버튼
    public Color LabelForeColor { get; set; }
    public Color SidebarTitleForeColor { get; set; }
    public Color ButtonMenuBackColor { get; set; }
    public Color ButtonMenuForeColor { get; set; }
    public Color ListBackColor { get; set; }
    public Color ListForeColor { get; set; }
    public Color GroupBoxForeColor { get; set; }
    public Color WelcomePanelBackColor { get; set; }
    public Color ChartBackColor { get; set; }
    public Color HintForeColor { get; set; }
}

public static class ThemeConfig
{
    private static string GetConfigPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AURIC");
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        return Path.Combine(dir, "theme.txt");
    }

    public static AppTheme GetCurrentTheme()
    {
        try
        {
            var path = GetConfigPath();
            if (!File.Exists(path)) return AppTheme.Default;
            var s = File.ReadAllText(path).Trim();
            if (Enum.TryParse<AppTheme>(s, out var theme))
                return theme;
        }
        catch { }
        return AppTheme.Default;
    }

    public static void SetCurrentTheme(AppTheme theme)
    {
        try
        {
            var path = GetConfigPath();
            File.WriteAllText(path, theme.ToString());
        }
        catch { }
    }

    public static string GetDisplayName(AppTheme theme)
    {
        return theme switch
        {
            AppTheme.Default => "기본",
            AppTheme.Futuristic => "미래지향적",
            AppTheme.Innovative => "혁신적인",
            AppTheme.Medical => "의료적",
            AppTheme.SoutheastAsian => "동남아시아적",
            AppTheme.Chinese => "중국적",
            AppTheme.Japanese => "일본적",
            _ => "기본"
        };
    }

    public static ThemeColors GetColors(AppTheme theme)
    {
        return theme switch
        {
            // 1. 미래지향적 (Futuristic) – Cyberpunk, Neon Blue/Purple, Deep Black
            AppTheme.Futuristic => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(8, 10, 24),       // 거의 블랙 네이비
                ContentBackColor = Color.FromArgb(4, 6, 16),        // 중앙 배경 – 딥 블랙
                HeaderBackColor = Color.FromArgb(16, 18, 40),       // 상단 헤더
                AnalysisPanelBackColor = Color.FromArgb(14, 16, 36),
                AccentColor = Color.FromArgb(0, 210, 255),          // 네온 블루 포인트
                LabelForeColor = Color.FromArgb(190, 210, 255),     // 밝은 블루 텍스트
                SidebarTitleForeColor = Color.FromArgb(180, 120, 255), // 네온 퍼플 + 블루
                ButtonMenuBackColor = Color.FromArgb(24, 26, 60),
                ButtonMenuForeColor = Color.FromArgb(210, 225, 255),
                ListBackColor = Color.FromArgb(12, 14, 32),
                ListForeColor = Color.FromArgb(200, 215, 255),
                GroupBoxForeColor = Color.FromArgb(170, 130, 255),
                WelcomePanelBackColor = Color.FromArgb(10, 12, 28),
                ChartBackColor = Color.FromArgb(18, 20, 44),
                HintForeColor = Color.FromArgb(150, 170, 230)
            },

            // 2. 혁신적인 (Innovative) – Apple 스타일, White/Silver + Electric Teal
            AppTheme.Innovative => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(246, 247, 250),   // 옅은 그레이(사이드)
                ContentBackColor = Color.FromArgb(252, 253, 255),   // 거의 순백
                HeaderBackColor = Color.FromArgb(245, 246, 250),    // 상단 헤더
                AnalysisPanelBackColor = Color.FromArgb(248, 249, 253),
                AccentColor = Color.FromArgb(0, 185, 170),          // Electric Teal
                LabelForeColor = Color.FromArgb(60, 65, 78),
                SidebarTitleForeColor = Color.FromArgb(40, 45, 58),
                ButtonMenuBackColor = Color.FromArgb(235, 238, 244),// 실버 톤 버튼
                ButtonMenuForeColor = Color.FromArgb(40, 45, 58),
                ListBackColor = Color.FromArgb(249, 251, 254),
                ListForeColor = Color.FromArgb(60, 65, 78),
                GroupBoxForeColor = Color.FromArgb(60, 65, 78),
                WelcomePanelBackColor = Color.FromArgb(249, 251, 254),
                ChartBackColor = Color.White,
                HintForeColor = Color.FromArgb(115, 125, 138)
            },

            // 3. 의료적 (Medical) – Dark Grey, Slate Blue + Alert Red
            AppTheme.Medical => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(34, 38, 44),       // 사이드 다크 그레이
                ContentBackColor = Color.FromArgb(40, 44, 52),       // 중앙 배경
                HeaderBackColor = Color.FromArgb(36, 40, 48),        // 헤더
                AnalysisPanelBackColor = Color.FromArgb(38, 42, 52),
                AccentColor = Color.FromArgb(90, 140, 200),          // 슬레이트 블루
                LabelForeColor = Color.FromArgb(210, 215, 225),
                SidebarTitleForeColor = Color.FromArgb(170, 190, 215),
                ButtonMenuBackColor = Color.FromArgb(52, 58, 68),
                ButtonMenuForeColor = Color.FromArgb(225, 230, 238),
                ListBackColor = Color.FromArgb(44, 49, 58),
                ListForeColor = Color.FromArgb(210, 215, 225),
                GroupBoxForeColor = Color.FromArgb(175, 190, 210),
                WelcomePanelBackColor = Color.FromArgb(42, 46, 56),
                ChartBackColor = Color.FromArgb(32, 36, 44),         // 그래프 배경
                HintForeColor = Color.FromArgb(160, 170, 188)        // 설명 텍스트
            },

            // 4. 동남아시아적 (Southeast Asian) – Tropical Spa, Warm Orange/Gold + Deep Green
            AppTheme.SoutheastAsian => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(158, 92, 40),      // 따뜻한 우드/오렌지
                ContentBackColor = Color.FromArgb(236, 190, 120),    // 메인 오렌지
                HeaderBackColor = Color.FromArgb(204, 128, 52),
                AnalysisPanelBackColor = Color.FromArgb(192, 130, 70),
                AccentColor = Color.FromArgb(10, 120, 70),           // 딥 그린 포인트
                LabelForeColor = Color.FromArgb(255, 245, 232),
                SidebarTitleForeColor = Color.FromArgb(255, 252, 240),
                ButtonMenuBackColor = Color.FromArgb(145, 84, 38),
                ButtonMenuForeColor = Color.FromArgb(255, 238, 220),
                ListBackColor = Color.FromArgb(132, 78, 38),
                ListForeColor = Color.FromArgb(255, 232, 210),
                GroupBoxForeColor = Color.FromArgb(255, 240, 220),
                WelcomePanelBackColor = Color.FromArgb(198, 132, 72),
                ChartBackColor = Color.FromArgb(228, 202, 160),
                HintForeColor = Color.FromArgb(255, 232, 210)
            },

            // 5. 중국적 (Chinese) – Imperial Red & Gold on Dark
            AppTheme.Chinese => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(24, 16, 18),        // 매우 어두운 붉은 블랙
                ContentBackColor = Color.FromArgb(30, 22, 24),
                HeaderBackColor = Color.FromArgb(36, 24, 26),
                AnalysisPanelBackColor = Color.FromArgb(32, 24, 26),
                AccentColor = Color.FromArgb(220, 180, 60),           // 골드 포인트
                LabelForeColor = Color.FromArgb(235, 220, 205),
                SidebarTitleForeColor = Color.FromArgb(210, 80, 70),  // 임페리얼 레드
                ButtonMenuBackColor = Color.FromArgb(70, 32, 32),     // 짙은 레드 버튼
                ButtonMenuForeColor = Color.FromArgb(235, 210, 170),  // 골드 텍스트
                ListBackColor = Color.FromArgb(40, 26, 28),
                ListForeColor = Color.FromArgb(235, 220, 205),
                GroupBoxForeColor = Color.FromArgb(210, 80, 70),
                WelcomePanelBackColor = Color.FromArgb(36, 26, 28),
                ChartBackColor = Color.FromArgb(44, 32, 34),
                HintForeColor = Color.FromArgb(195, 180, 165)
            },

            // 6. 일본적 (Japanese) – Zen, Washi Off-white, Ink Black, Sakura & Matcha accents
            AppTheme.Japanese => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(249, 243, 235),     // 와시지 느낌
                ContentBackColor = Color.FromArgb(253, 249, 243),
                HeaderBackColor = Color.FromArgb(252, 247, 240),
                AnalysisPanelBackColor = Color.FromArgb(251, 247, 242),
                AccentColor = Color.FromArgb(124, 150, 90),           // 말차 그린
                LabelForeColor = Color.FromArgb(38, 36, 32),          // 먹색 텍스트
                SidebarTitleForeColor = Color.FromArgb(46, 44, 40),
                ButtonMenuBackColor = Color.FromArgb(244, 236, 230),  // 연한 사쿠라 톤
                ButtonMenuForeColor = Color.FromArgb(46, 44, 40),
                ListBackColor = Color.FromArgb(253, 248, 244),
                ListForeColor = Color.FromArgb(38, 36, 32),
                GroupBoxForeColor = Color.FromArgb(62, 56, 50),
                WelcomePanelBackColor = Color.FromArgb(252, 247, 242),
                ChartBackColor = Color.FromArgb(255, 252, 248),
                HintForeColor = Color.FromArgb(104, 98, 92)
            },
            _ => new ThemeColors // Default
            {
                SidebarBackColor = Color.FromArgb(238, 241, 245),
                ContentBackColor = Color.FromArgb(250, 252, 255),
                HeaderBackColor = Color.FromArgb(248, 250, 252),
                AnalysisPanelBackColor = Color.FromArgb(244, 247, 251),
                AccentColor = Color.FromArgb(0, 120, 190),
                LabelForeColor = Color.FromArgb(80, 100, 130),
                SidebarTitleForeColor = Color.FromArgb(60, 90, 120),
                ButtonMenuBackColor = Color.FromArgb(230, 235, 242),
                ButtonMenuForeColor = Color.FromArgb(70, 95, 125),
                ListBackColor = Color.FromArgb(244, 247, 251),
                ListForeColor = Color.FromArgb(70, 95, 125),
                GroupBoxForeColor = Color.FromArgb(60, 90, 120),
                WelcomePanelBackColor = Color.FromArgb(248, 250, 252),
                ChartBackColor = Color.White,
                HintForeColor = Color.FromArgb(120, 140, 160)
            }
        };
    }
}
