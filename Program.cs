using System;
using System.IO;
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
            var msg = $"프로그램 시작 중 오류가 발생했습니다.\n\n{ex.Message}\n\n{ex.StackTrace}";
            try
            {
                var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AuraComNext_error.log");
                File.WriteAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]\r\n{msg}\r\n\r\n");
            }
            catch { /* ignore */ }
            MessageBox.Show(
                msg,
                "AuraCom 오류",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

