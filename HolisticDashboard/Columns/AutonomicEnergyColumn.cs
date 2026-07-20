using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.HolisticDashboard.Columns;

/// <summary>
/// 우측 — 상단 Autonomic | Neuro 가로, 하단 Energy Level 전체 폭.
/// </summary>
public class AutonomicEnergyColumn : Panel
{
    public AutonomicTubeBarsPanel AutonomicBars { get; }
    public EnergyLevelNeedleGaugePanel EnergyGauge { get; }
    public NeurotransmitterBarsPanel NeuroBars { get; }

    public AutonomicEnergyColumn()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));

        AutonomicBars = new AutonomicTubeBarsPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 3) };
        NeuroBars = new NeurotransmitterBarsPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 3) };
        EnergyGauge = new EnergyLevelNeedleGaugePanel { Dock = DockStyle.Fill, Margin = new Padding(0) };

        // 상단: Autonomic | Neuro (오른쪽으로 이동)
        grid.Controls.Add(AutonomicBars, 0, 0);
        grid.Controls.Add(NeuroBars, 1, 0);

        // 하단: Energy Level (두 그래프 아래, 전체 폭)
        grid.Controls.Add(EnergyGauge, 0, 1);
        grid.SetColumnSpan(EnergyGauge, 2);

        Controls.Add(grid);
    }
}
