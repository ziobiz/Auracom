using System;
using System.IO;
using System.Text.Json;

namespace AuraComNext;

/// <summary>
/// 이메일(SMTP) 전송 설정.
/// AppData\AuraCom\emailsettings.json 에 저장/로드합니다.
/// </summary>
public class EmailSettings
{
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string FromAddress { get; set; } = "";
    public string FromDisplayName { get; set; } = "AURIC Studio";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

/// <summary>
/// 자주 쓰는 SMTP 환경 프리셋 (Gmail, Naver, MSN, Amazon SES, Cafe24).
/// </summary>
public static class SmtpPresets
{
    public const int IndexCustom = 0;

    public static readonly (string DisplayName, string Host, int Port, bool UseSsl)[] Presets =
    {
        ("직접 입력", "", 587, true),
        ("Gmail", "smtp.gmail.com", 587, true),
        ("Naver", "smtp.naver.com", 587, true),
        ("MSN / Outlook", "smtp-mail.outlook.com", 587, true),
        ("Amazon SES", "email-smtp.ap-northeast-2.amazonaws.com", 587, true),
        ("Cafe24", "smtp.cafe24.com", 587, true),
        ("기타 (회사 메일)", "", 587, true),
    };

}

public static class EmailSettingsManager
{
    private static string GetConfigPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AuraCom");
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        return Path.Combine(dir, "emailsettings.json");
    }

    public static EmailSettings Load()
    {
        try
        {
            var path = GetConfigPath();
            if (!File.Exists(path)) return new EmailSettings();
            var json = File.ReadAllText(path);
            var s = JsonSerializer.Deserialize<EmailSettings>(json);
            return s ?? new EmailSettings();
        }
        catch
        {
            return new EmailSettings();
        }
    }

    public static void Save(EmailSettings settings)
    {
        try
        {
            var path = GetConfigPath();
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
        catch
        {
            // 설정 저장 실패는 치명적이지 않으므로 무시
        }
    }
}

