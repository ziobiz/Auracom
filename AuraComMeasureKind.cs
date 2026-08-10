namespace AuraComNext;

/// <summary>
/// 측정 종류. 업무 규칙은 동일하며, 인증(확장)만 얼굴 레이어를 별도 보관한다.
/// </summary>
public enum AuraComMeasureKind
{
    /// <summary>일반측정 — 실루엣 가이드 + 오라만.</summary>
    Normal = 0,
    /// <summary>인증측정(확장모드) — 실루엣 구멍 안 얼굴 + 오라. 얼굴/오라 분리 저장.</summary>
    Certified = 1
}

/// <summary>Data/MeasureKind.txt — 세션별 일반/인증 구분.</summary>
public static class AuraComMeasureKindStore
{
    public static string FileName => "MeasureKind.txt";

    public static string GetPath(string dataDirectory) =>
        Path.Combine(dataDirectory, FileName);

    public static AuraComMeasureKind Load(string dataDirectory, string sessionFileName)
    {
        var map = LoadAll(dataDirectory);
        var key = Path.GetFileName(sessionFileName);
        return map.TryGetValue(key, out var k) ? k : AuraComMeasureKind.Normal;
    }

    public static Dictionary<string, AuraComMeasureKind> LoadAll(string? dataDirectory)
    {
        var map = new Dictionary<string, AuraComMeasureKind>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(dataDirectory) || !Directory.Exists(dataDirectory))
            return map;
        var path = GetPath(dataDirectory);
        if (!File.Exists(path)) return map;
        try
        {
            foreach (var line in File.ReadAllLines(path))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var fn = line[..eq].Trim();
                var val = line[(eq + 1)..].Trim();
                if (fn.Length == 0) continue;
                map[fn] = Parse(val);
            }
        }
        catch { /* ignore */ }
        return map;
    }

    public static void Save(string dataDirectory, string sessionFileName, AuraComMeasureKind kind)
    {
        Directory.CreateDirectory(dataDirectory);
        var path = GetPath(dataDirectory);
        var map = LoadAll(dataDirectory);
        map[Path.GetFileName(sessionFileName)] = kind;
        var lines = map
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => $"{kv.Key}={Format(kv.Value)}");
        File.WriteAllLines(path, lines);
    }

    public static void Remove(string dataDirectory, string sessionFileName)
    {
        var path = GetPath(dataDirectory);
        if (!File.Exists(path)) return;
        var map = LoadAll(dataDirectory);
        if (!map.Remove(Path.GetFileName(sessionFileName))) return;
        var lines = map
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => $"{kv.Key}={Format(kv.Value)}");
        File.WriteAllLines(path, lines);
    }

    public static AuraComMeasureKind Parse(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return AuraComMeasureKind.Normal;
        s = s.Trim();
        if (s.Equals("Certified", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("인증", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("인증측정", StringComparison.OrdinalIgnoreCase) ||
            s.Equals("Extended", StringComparison.OrdinalIgnoreCase) ||
            s == "1")
            return AuraComMeasureKind.Certified;
        return AuraComMeasureKind.Normal;
    }

    public static string Format(AuraComMeasureKind kind) =>
        kind == AuraComMeasureKind.Certified ? "Certified" : "Normal";

    public static string DisplayName(AuraComMeasureKind kind) =>
        kind == AuraComMeasureKind.Certified
            ? AppUiLanguage.T("인증측정", "Certified")
            : AppUiLanguage.T("일반측정", "Standard");

    public static string FaceSidePath(string sessionPath) => sessionPath + ".face.jpg";
    public static string AuraSidePath(string sessionPath) => sessionPath + ".aura.jpg";
}
