using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.HolisticDashboard.Columns;

/// <summary>열2 — 바이오마커 리스트.</summary>
public class BiomarkerListColumn : Panel
{
    public BiomarkerCardListPanel BiomarkerList { get; }

    public BiomarkerListColumn()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(4);
        BiomarkerList = new BiomarkerCardListPanel { Dock = DockStyle.Fill };
        Controls.Add(BiomarkerList);
    }
}
