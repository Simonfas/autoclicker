using System;
using System.Windows.Forms;

namespace SfAutoClicker
{
    static class Program
    {
        internal static DesktopSettings Desktop;
        internal static bool Startup;
        [STAThread] static void Main(string[] args)
        {
            Desktop = DesktopSettings.Load();
            L.Select(Desktop.Language);
            Startup = Array.IndexOf(args, "--startup") >= 0;
            bool wait = Array.IndexOf(args, "--wait-instance") >= 0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                using (System.Threading.Mutex mutex = new System.Threading.Mutex(false, @"Local\SF.Autoclicker.SingleInstance"))
                {
                    bool acquired = false;
                    try
                    {
                        try
                        {
                            acquired = mutex.WaitOne(wait?30000:0);
                        }
                        catch (System.Threading.AbandonedMutexException)
                        {
                            acquired = true;
                        }
                        if (!acquired)
                        {
                            if (!Startup)MessageBox.Show(L.Tr("ui.sf_autoclicker_is_already_running_check_the_system_tray"), "SF Autoclicker");
                            return;
                        }
                        Application.Run(new MainForm());
                    }
                    finally
                    {
                        if (acquired)mutex.ReleaseMutex();
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                if (!Startup)MessageBox.Show(L.Tr("ui.sf_autoclicker_is_already_running_with_different_permissions"), "SF Autoclicker");
            }
        }
    }
}
