using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.HolisticDashboard.Columns;

/// <summary>좌측 — 오라(메인) → Biomarkers → Cognitive, 동일 폭·균일 간격.</summary>
public class AuraStabilityColumn : Panel
{
    public AuraMapPanel AuraMap { get; }
    public BiomarkerCardListPanel BiomarkerList { get; }
    public StabilityRingGaugesPanel StabilityGauges { get; }

    public AuraStabilityColumn()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(0);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        // 오라 · Biomarkers(막대) · Cognitive
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 30f));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));

        AuraMap = new AuraMapPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 3) };
        BiomarkerList = new BiomarkerCardListPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 3) };
        StabilityGauges = new StabilityRingGaugesPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };

        split.Controls.Add(AuraMap, 0, 0);
        split.Controls.Add(BiomarkerList, 0, 1);
        split.Controls.Add(StabilityGauges, 0, 2);
        Controls.Add(split);
    }
}
