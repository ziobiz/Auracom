using System;
using System.Windows.Forms;

namespace AuraComNext;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"프로그램 시작 중 오류가 발생했습니다.\n\n{ex.Message}\n\n{ex.StackTrace}",
                "AuraCom 오류",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

