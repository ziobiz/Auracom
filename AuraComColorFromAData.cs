namespace AuraComNext;

/// <summary>
/// 오라컴 AURADATA.COLOR 산출 — DB 실측(ADATA 평균 → 1~7)로 검증됨.
/// 표본 19건 대비 EstimateColorFromMean 일치율 100% (Tools/_aurarecon).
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

    /// <summary>
    /// 오라컴 COLOR 1~7.
    /// 경계는 AuraComDB_origin + main AURADATA 실측 평균으로 고정.
    /// </summary>
    public static int EstimateColor(byte[]? aData) => EstimateColorFromMean(Mean(aData));

    public static int EstimateColorFromMean(double mean)
    {
        // 실측: C1≤41.7, C3∈[62.7,64.3], C4∈[68.0,92.8], C5≈100.6, C6≈125.4
        // C2·C7은 표본 없음 — 빈 구간을 균등 분할
        if (mean < 42) return 1;
        if (mean < 62) return 2;
        if (mean < 66) return 3;
        if (mean < 97) return 4;
        if (mean < 113) return 5;
        if (mean < 136) return 6;
        return 7;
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
}
