using System.IO;

namespace AuraComNext;

/// <summary>솔루션 브랜드 / 하단 저작권 문구 설정.</summary>
public static class BrandConfig
{
    public const string DefaultFooter =
        "© 2026 Auric by Ontheline Company. All rights reserved.";

    public const string DefaultBrandName = "Auric";
    public const string DefaultCompany = "Ontheline Company";

    private static string GetDir()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AURIC");
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        return dir;
    }

    private static string FooterPath => Path.Combine(GetDir(), "brand_footer.txt");
    private static string BrandNamePath => Path.Combine(GetDir(), "brand_name.txt");
    private static string CompanyPath => Path.Combine(GetDir(), "brand_company.txt");

    public static string GetFooterText()
    {
        try
        {
            if (File.Exists(FooterPath))
            {
                var s = File.ReadAllText(FooterPath).Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        catch { }
        return DefaultFooter;
    }

    public static void SetFooterText(string? text)
    {
        try
        {
            var s = string.IsNullOrWhiteSpace(text) ? DefaultFooter : text.Trim();
            File.WriteAllText(FooterPath, s);
        }
        catch { }
    }

    public static string GetBrandName()
    {
        try
        {
            if (File.Exists(BrandNamePath))
            {
                var s = File.ReadAllText(BrandNamePath).Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        catch { }
        return DefaultBrandName;
    }

    public static void SetBrandName(string? text)
    {
        try
        {
            File.WriteAllText(BrandNamePath,
                string.IsNullOrWhiteSpace(text) ? DefaultBrandName : text.Trim());
        }
        catch { }
    }

    public static string GetCompanyName()
    {
        try
        {
            if (File.Exists(CompanyPath))
            {
                var s = File.ReadAllText(CompanyPath).Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        catch { }
        return DefaultCompany;
    }

    public static void SetCompanyName(string? text)
    {
        try
        {
            File.WriteAllText(CompanyPath,
                string.IsNullOrWhiteSpace(text) ? DefaultCompany : text.Trim());
        }
        catch { }
    }

    public static void ResetToDefaults()
    {
        SetBrandName(DefaultBrandName);
        SetCompanyName(DefaultCompany);
        SetFooterText(DefaultFooter);
    }
}
