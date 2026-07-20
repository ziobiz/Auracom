namespace AuraComNext;

/// <summary>
/// 오라컴 AURADATA.COLOR 산출 — VirtualStore 실측 DB 140건 분포로 경계 확정.
/// </summary>
public static class AuraComColorFromAData
{
    public static readonly string[] ColorNames =
    {
        "Red", "Orange", "Yellow", "Green", "Blue", "Indigo", "Violet"
    };

    /// <summary>ADATA 50바이트 전체 평균.</summary>
    public static double Mean(byte[]? aData)
    {
        if (aData is not { Length: > 0 }) return 0;
        double sum = 0;
        for (int i = 0; i < aData.Length; i++) sum += aData[i];
        return sum / aData.Length;
    }

    /// <summary>오라컴 COLOR 1~7 (ADATA 평균).</summary>
    public static int EstimateColor(byte[]? aData) => EstimateColorFromMean(Mean(aData));

    /// <summary>
    /// 오라컴 VirtualStore AuraComDB.mdb AURADATA 실측 클러스터 경계.
    /// C1≤36.2 / C2∈[46.8,51.7] / C3∈[53.8,67.5] / C4∈[68.0,93.6] /
    /// C5∈[96.1,103.8] / C6∈[104.5,134.2] / C7≥137.
    /// </summary>
    public static int EstimateColorFromMean(double mean)
    {
        if (mean < 42) return 1;       // Red
        if (mean < 52.7) return 2;     // Orange (…51.66 | 53.76…)
        if (mean < 67.73) return 3;    // Yellow (…67.48 | 67.98…)
        if (mean < 94.83) return 4;    // Green (…93.58 | 96.08…)
        if (mean < 104.15) return 5;   // Blue (…103.84 | 104.46…)
        if (mean < 135.61) return 6;   // Indigo (…134.18 | 137.04…)
        return 7;                      // Violet
    }

    public static string ColorName(int colorCode)
    {
        int i = colorCode - 1;
        if (i < 0 || i >= ColorNames.Length) return $"Unknown({colorCode})";
        return ColorNames[i];
    }

    /// <summary>5채널 평균 (sample-major ADATA: [s*5+c]).</summary>
    public static float[] ChannelMeans(byte[]? aData)
    {
        var m = new float[] { 0.55f, 0.55f, 0.55f, 0.55f, 0.55f };
        if (aData is not { Length: >= 50 }) return m;
        for (int ch = 0; ch < 5; ch++)
        {
            int sum = 0;
            for (int s = 0; s < 10; s++) sum += aData[s * 5 + ch];
            m[ch] = sum / 10f;
        }
        return m;
    }

    /// <summary>ADATA 유클리드 거리 (렌더 최근접 샘플용).</summary>
    public static double Distance(byte[] a, byte[] b)
    {
        int n = Math.Min(a.Length, b.Length);
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            double d = a[i] - b[i];
            sum += d * d;
        }
        return Math.Sqrt(sum);
    }

    /// <summary>hex 100자 → 50바이트.</summary>
    public static byte[]? ParseADataHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        hex = hex.Trim().Replace(" ", "");
        if (hex.Length < 100) return null;
        var a = new byte[50];
        for (int i = 0; i < 50; i++)
            a[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return a;
    }
}
