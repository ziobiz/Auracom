namespace AuraSensorTestTool;

/// <summary>
/// ADATA 50바이트 평균 → AuraCom / AURIC COLOR (1~7).
/// </summary>
public static class AuraComColorFromAData
{
    public static readonly (double Max, string Name, int Index)[] Bands =
    {
        (42, "Red", 1),
        (62, "Orange", 2),
        (66, "Yellow", 3),
        (97, "Green", 4),
        (113, "Blue", 5),
        (136, "Indigo", 6),
        (double.MaxValue, "Violet", 7),
    };

    public static (int Index, string Name) Estimate(double mean)
    {
        foreach (var (max, name, index) in Bands)
        {
            if (mean < max)
                return (index, name);
        }
        return (7, "Violet");
    }

    public static string ToHex(byte[] adata) =>
        Convert.ToHexString(adata).ToUpperInvariant();
}
