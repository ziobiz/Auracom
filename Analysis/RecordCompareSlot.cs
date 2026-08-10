using System.Drawing;
using AuraComNext.HolisticDashboard;

namespace AuraComNext.Analysis;

/// <summary>스펙트럼에서 고른 비교 슬롯 (선택 번호 1~3 = 클릭 순서).</summary>
public sealed class RecordCompareSlot
{
    public int SelectionNumber { get; init; }
    public string FileName { get; init; } = "";
    public DateTime? MeasuredAt { get; init; }
    public string DisplayMeta { get; init; } = "";
    public HolisticDashboardModels.DashboardSnapshot Snapshot { get; init; } = new();
    public Image? AuraImage { get; init; }

    public string ShortLabel
    {
        get
        {
            var when = MeasuredAt?.ToString("yyyy-MM-dd HH:mm") ?? FileName;
            return $"선택 {SelectionNumber}번 · {when}";
        }
    }
}
