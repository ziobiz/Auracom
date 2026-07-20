namespace AuraComNext;

/// <summary>
/// 오라컴 Balance Diagram / Energy 수치 — ADATA에서 산출 (화면 실측으로 확정).
/// </summary>
/// <remarks>
/// 검증 세션:
/// <list type="bullet">
/// <item>
/// ANN J000120_00000026 (2026-07-20 13:37:23 Green):
/// A~E = 76,83,64,64,65 / 평균선 80 / Energy Ave 401 — 아래 식과 일치.
/// </item>
/// <item>
/// COM01 J000112_00000011: ADATA 첫 샘플이 이상치(채널 10 등). Energy Ave(333)는
/// ADATA와 맞지만 A~E 화면값과 DB 재계산이 어긋남 → 이상치 세션은 별도 확인.
/// </item>
/// </list>
/// 확정 식 (채널 = 10샘플 평균, sample-major ADATA):
/// <code>
/// mean  = avg(all 50 bytes)           → 평균선 / Ava
/// c[i]  = avg(sample[*].channel[i])
/// A = round(c0)
/// B = round((c2 + c4) / 2)
/// C = round((c1 + c4) / 2)
/// D = round((c1 + c4) / 2)            // 오라컴과 동일(Earth·Metal 동식)
/// E = round(2 * mean - c3)
/// EnergyAve = round(c0+c1+c2+c3+c4)   // = round(mean*5)
/// </code>
/// </remarks>
public static class AuraComBalanceFromAData
{
    /// <summary>Balance Diagram A~E (0~100+). 오라컴 막대 숫자.</summary>
    public static float[] BalanceAtoE(byte[]? aData)
    {
        if (aData is not { Length: >= 50 })
            return new float[] { 0, 0, 0, 0, 0 };

        var ch = AuraComColorFromAData.ChannelMeans(aData);
        double mean = AuraComColorFromAData.Mean(aData);
        return new float[]
        {
            (float)Math.Round(ch[0]),
            (float)Math.Round((ch[2] + ch[4]) / 2.0),
            (float)Math.Round((ch[1] + ch[4]) / 2.0),
            (float)Math.Round((ch[1] + ch[4]) / 2.0),
            (float)Math.Round(2.0 * mean - ch[3])
        };
    }

    /// <summary>평균선 / Energy Ava — ADATA 전체 평균 반올림.</summary>
    public static int EnergyAva(byte[]? aData)
    {
        if (aData is not { Length: > 0 }) return 0;
        return (int)Math.Round(AuraComColorFromAData.Mean(aData));
    }

    /// <summary>Energy Level 차트 Ave — 전 바이트 합 / 10 (정수, = mean×5).</summary>
    public static int EnergyLevelAve(byte[]? aData)
    {
        if (aData is not { Length: >= 50 }) return 0;
        int sum = 0;
        for (int i = 0; i < aData.Length; i++) sum += aData[i];
        return sum / 10;
    }
}
