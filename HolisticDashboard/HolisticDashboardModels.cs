using System.Drawing;

namespace AuraComNext.HolisticDashboard;

/// <summary>홀리스틱 대시보드용 표시 데이터 (2단계에서 세션/ADATA 연동).</summary>
public sealed class HolisticDashboardModels
{
    public sealed class BalanceAtoE
    {
        public float A { get; set; }
        public float B { get; set; }
        public float C { get; set; }
        public float D { get; set; }
        public float E { get; set; }
        public int Ave { get; set; }
    }

    public sealed class BiomarkerItem
    {
        public string Name { get; set; } = "";
        public string ValueText { get; set; } = "";
        public string RefText { get; set; } = "";
        public Color GemColor { get; set; } = Color.CadetBlue;
        /// <summary>0~1 막대 비율. 음수면 Value/Ref 텍스트에서 추정.</summary>
        public float Level { get; set; } = -1f;
    }

    public sealed class DashboardSnapshot
    {
        public BalanceAtoE Balance { get; set; } = new();
        public int EnergyLevel { get; set; }
        public int CognitiveStability { get; set; }
        public int EmotionalStability { get; set; }
        public int Sympathetic { get; set; }
        public int Parasympathetic { get; set; }
        public int Dopamine { get; set; }
        public int Serotonin { get; set; }
        public int Gaba { get; set; }
        public int Cytokines { get; set; }
        public List<BiomarkerItem> Biomarkers { get; set; } = new();
        public string SessionStateText { get; set; } = "Session State";
        public Image? AuraImage { get; set; }
    }
}
