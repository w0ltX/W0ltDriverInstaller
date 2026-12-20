using System.Security.Principal;
using W0ltDriverInstaller.Services;

namespace W0ltDriverInstaller;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var localization = new LocalizationService();
        Application.ThreadException += (_, e) => ShowFatalError(e.Exception, localization);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                ShowFatalError(exception, localization);
        };

        if (!IsAdministrator())
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                foreach (var argument in args)
                    start.ArgumentList.Add(argument);
                System.Diagnostics.Process.Start(start);
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                MessageBox.Show(localization.Get("admin_required"), localization.Get("app_title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ShowFatalError(ex, localization);
            }
            return;
        }

        try
        {
            Application.Run(new MainForm(localization));
        }
        catch (Exception ex)
        {
            ShowFatalError(ex, localization);
        }
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static void ShowFatalError(Exception exception, LocalizationService localization) =>
        MessageBox.Show(localization.Format("operation_error", exception.Message), localization.Get("error_title"),
            MessageBoxButtons.OK, MessageBoxIcon.Error);
}
