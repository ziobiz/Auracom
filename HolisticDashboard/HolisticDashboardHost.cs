using System.Drawing;
using System.Windows.Forms;
using AuraComNext.HolisticDashboard.Columns;
using AuraComNext.HolisticDashboard.Components;

namespace AuraComNext.HolisticDashboard;

/// <summary>홀리스틱뷰 B — 균형 잡힌 3열 + Session 밴드.</summary>
public class HolisticDashboardHost : Panel
{
    private readonly Label _sessionHeader;
    public AuraStabilityColumn ColAura { get; }
    public FiveElementsRadarColumn ColRadar { get; }
    public AutonomicEnergyColumn ColAutonomic { get; }
    public SessionStateCardPanel SessionState { get; }

    public PictureBox AuraView => ColAura.AuraMap.AuraView;
    public FiveElementsRadarPanel Radar => ColRadar.Radar;
    public BiomarkerCardListPanel BiomarkerList => ColAura.BiomarkerList;

    public HolisticDashboardHost()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        BackColor = DashDraw.Bg;
        Padding = new Padding(8, 6, 8, 8);

        _sessionHeader = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            AutoSize = false,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            ForeColor = Color.FromArgb(45, 90, 120),
            Text = "",
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 8, 0),
            Margin = new Padding(0, 0, 0, 4)
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0),
            BackColor = Color.Transparent,
            Padding = new Padding(0)
        };
        // 오라 30% 유지 · 중앙·우측 균형
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 77f));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 23f));

        ColAura = new AuraStabilityColumn();
        ColRadar = new FiveElementsRadarColumn();
        ColAutonomic = new AutonomicEnergyColumn();
        SessionState = new SessionStateCardPanel { Dock = DockStyle.Fill };

        var auraPad = Pad(ColAura, 3);
        grid.Controls.Add(auraPad, 0, 0);
        grid.SetRowSpan(auraPad, 2);

        grid.Controls.Add(Pad(ColRadar, 3), 1, 0);
        grid.Controls.Add(Pad(ColAutonomic, 3), 2, 0);

        var sessionPad = Pad(SessionState, 3);
        grid.Controls.Add(sessionPad, 1, 1);
        grid.SetColumnSpan(sessionPad, 2);

        Controls.Add(grid);
        Controls.Add(_sessionHeader);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        DashDraw.EnableQuality(e.Graphics);
        DashDraw.FillDashboardBackground(e.Graphics, ClientRectangle);
    }

    private static Panel Pad(Control content, int padding = 3)
    {
        var p = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(padding),
            Margin = new Padding(2)
        };
        content.Dock = DockStyle.Fill;
        p.Controls.Add(content);
        return p;
    }

    public void SetSessionHeader(string text) => _sessionHeader.Text = text ?? "";

    public void BindSnapshot(HolisticDashboardModels.DashboardSnapshot snap)
    {
        if (snap == null) return;
        if (snap.AuraImage != null)
            ColAura.AuraMap.SetAuraImage(snap.AuraImage);
        ColAura.StabilityGauges.SetValues(snap.CognitiveStability, snap.EmotionalStability);
        ColAura.BiomarkerList.SetItems(snap.Biomarkers);
        ColRadar.Radar.SetBalance(snap.Balance.A, snap.Balance.B, snap.Balance.C, snap.Balance.D, snap.Balance.E);
        ColAutonomic.AutonomicBars.SetValues(snap.Sympathetic, snap.Parasympathetic);
        ColAutonomic.EnergyGauge.SetEnergy(snap.EnergyLevel);
        ColAutonomic.NeuroBars.SetProfile(snap.Dopamine, snap.Serotonin, snap.Gaba, snap.Cytokines);

        string zone = string.IsNullOrWhiteSpace(snap.SessionStateText)
            ? "Homeost Zone"
            : snap.SessionStateText;
        SessionState.Bind(zone, snap.EnergyLevel, "", SessionStateCardPanel.BuildTopics(snap));
    }

    public void SyncAuraFrom(PictureBox? source)
    {
        if (source?.Image == null) return;
        try { ColAura.AuraMap.SetAuraImage((Image)source.Image.Clone()); }
        catch { }
    }
}
