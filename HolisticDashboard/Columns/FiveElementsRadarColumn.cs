using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.HolisticDashboard.Columns;

/// <summary>중앙 — 오행 레이더.</summary>
public class FiveElementsRadarColumn : Panel
{
    public FiveElementsRadarPanel Radar { get; }

    public FiveElementsRadarColumn()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(0);
        Radar = new FiveElementsRadarPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        Controls.Add(Radar);
    }
}
