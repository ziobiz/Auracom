using System;
using System.IO;

namespace AuraComNext;

/// <summary>
/// 통신 포트·셀프 타이머 설정. AppData\AURIC\serial.txt 에 저장합니다.
/// </summary>
public static class SerialSettings
{
    private static string GetConfigPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AURIC");
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        return Path.Combine(dir, "serial.txt");
    }

    public static (string PortName, int TimerSeconds) Load()
    {
        try
        {
            var path = GetConfigPath();
            if (!File.Exists(path)) return ("COM1", 5);
            var lines = File.ReadAllLines(path);
            var port = lines.Length > 0 && !string.IsNullOrWhiteSpace(lines[0]) ? lines[0].Trim() : "COM1";
            var timer = 5;
            if (lines.Length > 1 && int.TryParse(lines[1].Trim(), out var t) && t >= 1 && t <= 60)
                timer = t;
            return (port, timer);
        }
        catch
        {
            return ("COM1", 5);
        }
    }

    public static void Save(string portName, int timerSeconds)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(portName)) portName = "COM1";
            timerSeconds = Math.Clamp(timerSeconds, 1, 60);
            File.WriteAllText(GetConfigPath(), portName.Trim() + Environment.NewLine + timerSeconds);
        }
        catch { }
    }
}
