using System.Drawing;
using System.IO;

namespace AuraComNext;

/// <summary>
/// 앱 전체 톤/스킨 테마.
/// HolisticView(홀리스틱뷰)가 기본 — 의사 3D 차트·오행 Balance UI.
/// </summary>
public enum AppTheme
{
    HolisticView = 0,      // 홀리스틱뷰 (기존 3D 그리드)
    HolisticViewB = 1,     // 홀리스틱뷰 B (프로 대시보드)
    Default = 2,           // 기본(평면)
    Futuristic = 3,
    Innovative = 4,
    Medical = 5,
    SoutheastAsian = 6,
    Chinese = 7,
    Japanese = 8,
    HolisticViewC = 9      // 홀리스틱뷰 C — 현재 저장된 대시보드 스냅샷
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
    public Color AccentColor { get; set; }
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
    /// <summary>앱 최초/미설정 시 기본 테마 — 홀리스틱뷰 C (현재 저장 스냅샷).</summary>
    public static AppTheme DefaultTheme => AppTheme.HolisticViewC;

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
            if (!File.Exists(path)) return DefaultTheme;
            var s = File.ReadAllText(path).Trim();
            // 구 이름 호환
            if (string.Equals(s, "HolisticDashboard", StringComparison.OrdinalIgnoreCase))
                return AppTheme.HolisticViewB;
            if (Enum.TryParse<AppTheme>(s, out var theme))
                return theme;
        }
        catch { }
        return DefaultTheme;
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

    /// <summary>홀리스틱뷰 테마: 의사 3D 차트·카드·오행 라벨 (기존 그리드).</summary>
    public static bool UsesHolisticCharts(AppTheme theme) => theme == AppTheme.HolisticView;

    public static bool UsesHolisticCharts() => UsesHolisticCharts(GetCurrentTheme());

    /// <summary>홀리스틱뷰 B/C — 프로 대시보드 (C = 현재 저장된 레이아웃).</summary>
    public static bool UsesHolisticDashboard(AppTheme theme) =>
        theme == AppTheme.HolisticViewB || theme == AppTheme.HolisticViewC;

    public static bool UsesHolisticDashboard() => UsesHolisticDashboard(GetCurrentTheme());

    public static string GetDisplayName(AppTheme theme)
    {
        return theme switch
        {
            AppTheme.HolisticView => "홀리스틱뷰",
            AppTheme.HolisticViewB => "홀리스틱뷰 B",
            AppTheme.HolisticViewC => "홀리스틱뷰 C",
            AppTheme.Default => "기본(평면)",
            AppTheme.Futuristic => "미래지향적",
            AppTheme.Innovative => "혁신적인",
            AppTheme.Medical => "의료적",
            AppTheme.SoutheastAsian => "동남아시아적",
            AppTheme.Chinese => "중국적",
            AppTheme.Japanese => "일본적",
            _ => "홀리스틱뷰 C"
        };
    }

    public static ThemeColors GetColors(AppTheme theme)
    {
        return theme switch
        {
            AppTheme.Futuristic => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(8, 10, 24),
                ContentBackColor = Color.FromArgb(4, 6, 16),
                HeaderBackColor = Color.FromArgb(16, 18, 40),
                AnalysisPanelBackColor = Color.FromArgb(14, 16, 36),
                AccentColor = Color.FromArgb(0, 210, 255),
                LabelForeColor = Color.FromArgb(190, 210, 255),
                SidebarTitleForeColor = Color.FromArgb(180, 120, 255),
                ButtonMenuBackColor = Color.FromArgb(24, 26, 60),
                ButtonMenuForeColor = Color.FromArgb(210, 225, 255),
                ListBackColor = Color.FromArgb(12, 14, 32),
                ListForeColor = Color.FromArgb(200, 215, 255),
                GroupBoxForeColor = Color.FromArgb(170, 130, 255),
                WelcomePanelBackColor = Color.FromArgb(10, 12, 28),
                ChartBackColor = Color.FromArgb(18, 20, 44),
                HintForeColor = Color.FromArgb(150, 170, 230)
            },

            AppTheme.Innovative => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(246, 247, 250),
                ContentBackColor = Color.FromArgb(252, 253, 255),
                HeaderBackColor = Color.FromArgb(245, 246, 250),
                AnalysisPanelBackColor = Color.FromArgb(248, 249, 253),
                AccentColor = Color.FromArgb(0, 185, 170),
                LabelForeColor = Color.FromArgb(60, 65, 78),
                SidebarTitleForeColor = Color.FromArgb(40, 45, 58),
                ButtonMenuBackColor = Color.FromArgb(235, 238, 244),
                ButtonMenuForeColor = Color.FromArgb(40, 45, 58),
                ListBackColor = Color.FromArgb(249, 251, 254),
                ListForeColor = Color.FromArgb(60, 65, 78),
                GroupBoxForeColor = Color.FromArgb(60, 65, 78),
                WelcomePanelBackColor = Color.FromArgb(249, 251, 254),
                ChartBackColor = Color.White,
                HintForeColor = Color.FromArgb(115, 125, 138)
            },

            AppTheme.Medical => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(34, 38, 44),
                ContentBackColor = Color.FromArgb(40, 44, 52),
                HeaderBackColor = Color.FromArgb(36, 40, 48),
                AnalysisPanelBackColor = Color.FromArgb(38, 42, 52),
                AccentColor = Color.FromArgb(90, 140, 200),
                LabelForeColor = Color.FromArgb(210, 215, 225),
                SidebarTitleForeColor = Color.FromArgb(170, 190, 215),
                ButtonMenuBackColor = Color.FromArgb(52, 58, 68),
                ButtonMenuForeColor = Color.FromArgb(225, 230, 238),
                ListBackColor = Color.FromArgb(44, 49, 58),
                ListForeColor = Color.FromArgb(210, 215, 225),
                GroupBoxForeColor = Color.FromArgb(175, 190, 210),
                WelcomePanelBackColor = Color.FromArgb(42, 46, 56),
                ChartBackColor = Color.FromArgb(32, 36, 44),
                HintForeColor = Color.FromArgb(160, 170, 188)
            },

            AppTheme.SoutheastAsian => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(158, 92, 40),
                ContentBackColor = Color.FromArgb(236, 190, 120),
                HeaderBackColor = Color.FromArgb(204, 128, 52),
                AnalysisPanelBackColor = Color.FromArgb(192, 130, 70),
                AccentColor = Color.FromArgb(10, 120, 70),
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

            AppTheme.Chinese => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(24, 16, 18),
                ContentBackColor = Color.FromArgb(30, 22, 24),
                HeaderBackColor = Color.FromArgb(36, 24, 26),
                AnalysisPanelBackColor = Color.FromArgb(32, 24, 26),
                AccentColor = Color.FromArgb(220, 180, 60),
                LabelForeColor = Color.FromArgb(235, 220, 205),
                SidebarTitleForeColor = Color.FromArgb(210, 80, 70),
                ButtonMenuBackColor = Color.FromArgb(70, 32, 32),
                ButtonMenuForeColor = Color.FromArgb(235, 210, 170),
                ListBackColor = Color.FromArgb(40, 26, 28),
                ListForeColor = Color.FromArgb(235, 220, 205),
                GroupBoxForeColor = Color.FromArgb(210, 80, 70),
                WelcomePanelBackColor = Color.FromArgb(36, 26, 28),
                ChartBackColor = Color.FromArgb(44, 32, 34),
                HintForeColor = Color.FromArgb(195, 180, 165)
            },

            AppTheme.Japanese => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(249, 243, 235),
                ContentBackColor = Color.FromArgb(253, 249, 243),
                HeaderBackColor = Color.FromArgb(252, 247, 240),
                AnalysisPanelBackColor = Color.FromArgb(251, 247, 242),
                AccentColor = Color.FromArgb(124, 150, 90),
                LabelForeColor = Color.FromArgb(38, 36, 32),
                SidebarTitleForeColor = Color.FromArgb(46, 44, 40),
                ButtonMenuBackColor = Color.FromArgb(244, 236, 230),
                ButtonMenuForeColor = Color.FromArgb(46, 44, 40),
                ListBackColor = Color.FromArgb(253, 248, 244),
                ListForeColor = Color.FromArgb(38, 36, 32),
                GroupBoxForeColor = Color.FromArgb(62, 56, 50),
                WelcomePanelBackColor = Color.FromArgb(252, 247, 242),
                ChartBackColor = Color.FromArgb(255, 252, 248),
                HintForeColor = Color.FromArgb(104, 98, 92)
            },

            // 홀리스틱뷰 B — 라이트 그레이/블루 의료 UI
            AppTheme.HolisticViewB or AppTheme.HolisticViewC => new ThemeColors
            {
                SidebarBackColor = Color.FromArgb(232, 238, 246),
                ContentBackColor = Color.FromArgb(236, 242, 250),
                HeaderBackColor = Color.FromArgb(242, 246, 252),
                AnalysisPanelBackColor = Color.FromArgb(230, 238, 248),
                AccentColor = Color.FromArgb(45, 145, 165),
                LabelForeColor = Color.FromArgb(50, 72, 95),
                SidebarTitleForeColor = Color.FromArgb(40, 90, 120),
                ButtonMenuBackColor = Color.FromArgb(218, 228, 240),
                ButtonMenuForeColor = Color.FromArgb(45, 70, 95),
                ListBackColor = Color.FromArgb(244, 248, 252),
                ListForeColor = Color.FromArgb(50, 72, 95),
                GroupBoxForeColor = Color.FromArgb(50, 90, 120),
                WelcomePanelBackColor = Color.FromArgb(240, 246, 252),
                ChartBackColor = Color.FromArgb(250, 252, 255),
                HintForeColor = Color.FromArgb(110, 130, 150)
            },

            // HolisticView + Default(평면): 동일 라이트 팔레트 (차이는 차트 스타일)
            _ => new ThemeColors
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
