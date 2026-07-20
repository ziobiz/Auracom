using System.Drawing;

namespace AuraComNext;

/// <summary>
/// Balance A~E ↔ 오행(木火土金水) 매핑. 차트·범례 공유. 수치 알고리즘과 무관(표시용).
/// </summary>
public static class AuraComFiveElements
{
    public sealed class ElementInfo
    {
        public required char Letter { get; init; }
        public required string Hanja { get; init; }
        public required string OrgansEn { get; init; }
        public required Color Color { get; init; }
    }

    /// <summary>A=木, B=火, C=土, D=金, E=水 (참고 Balance Diagram).</summary>
    public static readonly ElementInfo[] AtoE =
    {
        new() { Letter = 'A', Hanja = "木", OrgansEn = "GALL, LIVER", Color = Color.FromArgb(0, 180, 190) },
        new() { Letter = 'B', Hanja = "火", OrgansEn = "HEART, SMALL INTESTINES", Color = Color.FromArgb(220, 50, 50) },
        new() { Letter = 'C', Hanja = "土", OrgansEn = "SPLEEN, STOMACH", Color = Color.FromArgb(230, 190, 40) },
        new() { Letter = 'D', Hanja = "金", OrgansEn = "LUNG, COLON", Color = Color.FromArgb(210, 210, 215) },
        new() { Letter = 'E', Hanja = "水", OrgansEn = "KIDNEY, BLADDER", Color = Color.FromArgb(55, 55, 60) },
    };

    public static ElementInfo Get(int index) =>
        index >= 0 && index < AtoE.Length ? AtoE[index] : AtoE[0];

    public static Color DataFill => Color.FromArgb(100, 70, 180, 210);
    public static Color DataStroke => Color.FromArgb(40, 140, 180);
    public static Color AveStroke => Color.FromArgb(220, 40, 40);
}
