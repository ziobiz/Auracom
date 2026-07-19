using System.Drawing;
using System.Windows.Forms;

namespace AuraComNext;

/// <summary>
/// AuraCom 재촬영 선택 창 — 세로 3버튼.
/// 1) Not save and then photograph again
/// 2) Save and photograph again
/// 3) Cancel
/// </summary>
public enum PhotographAgainChoice
{
    Cancel = 0,
    NotSaveAndPhotographAgain = 1,
    SaveAndPhotographAgain = 2
}

public sealed class PhotographAgainForm : Form
{
    public PhotographAgainChoice Choice { get; private set; } = PhotographAgainChoice.Cancel;

    public PhotographAgainForm()
    {
        Text = AuraComUiMessages.AppDialogTitle;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(300, 148);
        BackColor = SystemColors.Control;
        Font = new Font("맑은 고딕", 9f);

        var btnNotSave = MakeButton(AuraComUiMessages.NotSaveAndPhotographAgain, 12);
        var btnSave = MakeButton(AuraComUiMessages.SaveAndPhotographAgain, 52);
        var btnCancel = MakeButton(AuraComUiMessages.PhotographAgainCancel, 92);

        btnNotSave.Click += (_, _) =>
        {
            Choice = PhotographAgainChoice.NotSaveAndPhotographAgain;
            DialogResult = DialogResult.OK;
            Close();
        };
        btnSave.Click += (_, _) =>
        {
            Choice = PhotographAgainChoice.SaveAndPhotographAgain;
            DialogResult = DialogResult.OK;
            Close();
        };
        btnCancel.Click += (_, _) =>
        {
            Choice = PhotographAgainChoice.Cancel;
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.Add(btnNotSave);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);

        AcceptButton = btnCancel;
        CancelButton = btnCancel;
    }

    private static Button MakeButton(string text, int y) => new()
    {
        Text = text,
        Location = new Point(16, y),
        Size = new Size(268, 32),
        UseVisualStyleBackColor = true
    };
}
