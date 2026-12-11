using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
namespace SfAutoClicker
{
    partial class MainForm
    {
        DesktopSettings desktop;
        SessionStats statistics;
        SessionEntry currentSession;
        NotifyIcon tray;
        ContextMenuStrip trayMenu;
        FlatButton desktopButton, adminButton;
        bool integrityWarning;
        int integrityTicks;
        const string UipiReason = "UIPI: Higher integrity foreground window";
        const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        void InitDesktop(Panel head, Panel rig)
        {
            desktop = Program.Desktop;
            try
            {
                statistics = SessionStats.Load();
            }
            catch (Exception ex)
            {
                statistics = new SessionStats();
                AddLog(L.Tr("ui.could_not_load_statistics")+ex.Message);
            }
            TopMost = desktop.Top;
            desktopButton = ButtonAt(head, L.Tr("MENU"), 362, 11, 64, 34, false);
            desktopButton.Click += delegate
            {
                ShowDesktopMenu();
            };
            adminButton = ButtonAt(rig, L.Tr("ui.restart_as_admin"), 299, 656, 119, 43, false);
            adminButton.AccessibleName = L.Tr("ui.restart_as_administrator");
            adminButton.Visible = false;
            adminButton.Click += delegate
            {
                RestartDesktop(true);
            };
            trayMenu = new ContextMenuStrip();
            trayMenu.Opening += delegate
            {
                FillMenu(trayMenu, true);
            };
            tray = new NotifyIcon
            {
                Icon = SystemIcons.Application, Text = "SF Autoclicker", ContextMenuStrip = trayMenu, Visible = true
            };
            InitUpdates();
            tray.DoubleClick += delegate
            {
                RestoreWindow();
            };
            Resize += delegate
            {
                if (WindowState == FormWindowState.Minimized && desktop.Tray)Hide();
            };
            Shown += delegate
            {
                DesktopLayout.Fit(this);
                if (desktop.StartMinimized)
                {
                    WindowState = FormWindowState.Minimized;
                    if (desktop.Tray)Hide();
                }
            };
        }
        void RestoreWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            DesktopLayout.Fit(this);
            Activate();
        }
        ContextMenuStrip desktopMenu;
        void ShowDesktopMenu()
        {
            if (closing || editingOptions)return;
            if (desktopMenu == null)desktopMenu = new ContextMenuStrip();
            if (desktopMenu.Visible)return;
            CancelSchedule();
            SetRunning(false);
            ClearPendingStarts();
            FillMenu(desktopMenu, false);
            desktopMenu.Show(desktopButton, new Point(0, desktopButton.Height));
        }
        void AddMenu(ContextMenuStrip m, string text, Action action, bool? check = null)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(L.Tr(text));
            i.ForeColor = T.Text;
            i.Padding = new Padding(4, 5, 12, 5);
            if (check.HasValue)i.Checked = check.Value;
            i.Click += delegate
            {
                action();
            };
            m.Items.Add(i);
        }
        void FillMenu(ContextMenuStrip m, bool fromTray)
        {
            while (m.Items.Count>0)
            {
                ToolStripItem old = m.Items[0];
                m.Items.RemoveAt(0);
                old.Dispose();
            }
            m.Renderer = new DarkUnitPicker.MenuRenderer();
            m.Font = T.Mono;
            m.Padding = new Padding(5);
            m.BackColor = T.Surface2;
            m.ForeColor = T.Text;
            m.ShowImageMargin = true;
            if (fromTray)
            {
                AddMenu(m, "ui.open_window", RestoreWindow);
                AddMenu(m, running || scheduled?"Stop":"Start", delegate
                {
                    if (scheduled)CancelSchedule();
                    else SetRunning(!running);
                });
                m.Items.Add(new ToolStripSeparator());
            }
            AddMenu(m, "ui.minimize_to_system_tray", delegate
            {
                desktop.Tray = !desktop.Tray;
                SaveDesktop();
            }, desktop.Tray);
            AddMenu(m, "ui.always_on_top", delegate
            {
                desktop.Top = !desktop.Top;
                TopMost = desktop.Top;
                SaveDesktop();
            }, desktop.Top);
            AddMenu(m, "ui.start_minimized", delegate
            {
                desktop.StartMinimized = !desktop.StartMinimized;
                SaveDesktop();
            }, desktop.StartMinimized);
            if (!DesktopSettings.Portable)AddMenu(m, "ui.start_with_windows", ToggleStartup, StartupEnabled());
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem language = new ToolStripMenuItem(L.Tr("ui.language"));
            foreach (string code in L.Available())
            {
                string selectedCode = code;
                var item = new ToolStripMenuItem(L.Name(code));
                item.Checked = String.Equals(code, L.Language, StringComparison.OrdinalIgnoreCase);
                item.Click += delegate { ChangeLanguage(selectedCode); };
                language.DropDownItems.Add(item);
            }
            language.DropDown.Renderer = new DarkUnitPicker.MenuRenderer();
            language.DropDown.BackColor = T.Surface2;
            language.DropDown.ForeColor = T.Text;
            m.Items.Add(language);
            AddMenu(m, "ui.statistics_and_csv", ShowStatistics);
            m.Items.Add(new ToolStripSeparator());
            AddUpdateMenu(m);
            if (!Integrity.Elevated)AddMenu(m, "ui.restart_as_administrator", delegate
            {
                RestartDesktop(true);
            });
            m.Items.Add(new ToolStripSeparator());
            AddMenu(m, "ui.exit", delegate
            {
                Close();
            });
        }
        bool StartupEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunPath))return k != null && k.GetValue("SF Autoclicker") != null;
            }
            catch
            {
                return false;
            }
        }
        void ToggleStartup()
        {
            if (DesktopSettings.Portable)return;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunPath))
                {
                    if (k.GetValue("SF Autoclicker") != null)k.DeleteValue("SF Autoclicker", false);
                    else k.SetValue("SF Autoclicker", "\""+Application.ExecutablePath+"\" --startup");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.Tr("ui.could_not_change_windows_startup")+ex.Message);
            }
        }
        void SaveDesktop()
        {
            try
            {
                desktop.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.Tr("ui.could_not_save_settings")+ex.Message);
            }
        }
        void ChangeLanguage(string lang)
        {
            if (desktop.Language == lang)return;
            string old = desktop.Language;
            desktop.Language = lang;
            try
            {
                desktop.Save();
            }
            catch (Exception ex)
            {
                desktop.Language = old;
                MessageBox.Show(ex.Message);
                return;
            }
            if (!RestartDesktop(false))
            {
                desktop.Language = old;
                SaveDesktop();
            }
        }
        bool RestartDesktop(bool admin)
        {
            if (running)SetRunning(false);
            CancelSchedule();
            SaveSettings(true);
            try
            {
                ProcessStartInfo p = new ProcessStartInfo(Application.ExecutablePath, "--wait-instance")
                {
                    UseShellExecute = true, WorkingDirectory = Application.StartupPath
                };
                if (admin)p.Verb = "runas";
                using (Process started = Process.Start(p))
                {
                    if (started == null)throw new InvalidOperationException(L.Tr("ui.could_not_start_a_new_instance"));
                }
                Close();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(L.Tr("ui.restart_failed")+ex.Message, "SF Autoclicker");
                return false;
            }
        }
        void CheckIntegrity()
        {
            if (++integrityTicks<10)return;
            integrityTicks = 0;
            if (Integrity.HigherForeground() && (String.IsNullOrWhiteSpace(options.ProcessName) || new ForegroundGuard(options.ProcessName).Allowed()))
            {
                if (!integrityWarning)ShowIntegrityWarning();
                if (running)RequestStop(UipiReason);
            }
        }
        void ShowIntegrityWarning()
        {
            integrityWarning = true;
            adminButton.Visible = !Integrity.Elevated;
            hint.Text = L.Tr("ui.uipi_higher_integrity_level");
            hint.ForeColor = T.Danger;
            AddLog(L.Tr("ui.uipi_the_target_has_a_higher_integrity_level_windows_may_block_input"));
            if (!Visible || WindowState == FormWindowState.Minimized)tray.ShowBalloonTip(4000, "SF Autoclicker", L.Tr("ui.uipi_the_target_has_a_higher_integrity_level_windows_may_block_input"), ToolTipIcon.Warning);
        }
        void ClearIntegrityWarning()
        {
            integrityWarning = false;
            adminButton.Visible = false;
        }
        void BeginSession()
        {
            currentSession = new SessionEntry
            {
                StartedUtc = DateTime.UtcNow, Profile = store.Active, Mode = holdButton?(options.Cycle?"cycle":"hold"):options.PositionMode == 2?"sequence":"click"
            };
        }
        void EndSession(ClickEngine.Status status)
        {
            if (currentSession == null)return;
            currentSession.Seconds = status.Seconds;
            currentSession.Clicks = currentSession.Mode == "cycle" || currentSession.Mode == "hold"?0:status.Clicks;
            currentSession.Cycles = currentSession.Mode == "cycle"?status.Clicks:0;
            currentSession.Reason = status.Reason ?? safetyReason ?? "stopped";
            statistics.Sessions.Add(currentSession);
            currentSession = null;
            try
            {
                statistics.Save();
            }
            catch (Exception ex)
            {
                AddLog(L.Tr("ui.could_not_save_statistics")+ex.Message);
            }
        }
        void ShowStatistics()
        {
            if (running)SetRunning(false);
            CancelSchedule();
            using (Form f = new Form
            {
                Text = L.Tr("ui.statistics_and_csv"), ClientSize = new Size(620, 380), StartPosition = FormStartPosition.CenterScreen, Font = T.Mono, BackColor = T.Bg, ForeColor = T.Text, AutoScaleMode = AutoScaleMode.Dpi, MinimumSize = new Size(350, 240)
            })
            {
                Label totals = new Label
                {
                    Dock = DockStyle.Top, Height = 54, Padding = new Padding(8), ForeColor = T.Accent, Text = String.Format(L.Tr("ui.total_clicks_0_n0_longest_run_1_sessions_2"), statistics.Total, TimeSpan.FromSeconds(Math.Max(0, statistics.Longest)).ToString("c"), statistics.Sessions.Count)
                };
                ListView v = new ListView
                {
                    Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BackColor = T.Surface2, ForeColor = T.Text
                };
                v.Columns.Add(L.Tr("Start"), 142);
                v.Columns.Add(L.Tr("ui.profile"), 110);
                v.Columns.Add(L.Tr("ui.clicks_3"), 75);
                v.Columns.Add(L.Tr("ui.cycles"), 75);
                v.Columns.Add(L.Tr("ui.seconds"), 75);
                v.Columns.Add(L.Tr("ui.mode"), 85);
                v.Columns.Add(L.Tr("ui.stop_reason"), 170);
                for (int i = statistics.Sessions.Count-1; i >= 0; i--)
                {
                    SessionEntry e = statistics.Sessions[i];
                    v.Items.Add(new ListViewItem(new[]
                    {
                        e.StartedUtc.ToLocalTime().ToString("g"), e.Profile ?? "", e.Clicks.ToString(), e.Cycles.ToString(), e.Seconds.ToString("0.0"), L.Mode(e.Mode), L.Reason(e.Reason)
                    }));
                }
                FlatButton export = new FlatButton
                {
                    Text = L.Tr("ui.export_csv"), Primary = true, Dock = DockStyle.Bottom, Height = 36
                };
                export.Click += delegate
                {
                    using (SaveFileDialog d = new SaveFileDialog
                    {
                        Filter = "CSV (*.csv)|*.csv", FileName = "sf-autoclicker-sessions.csv"
                    })if (d.ShowDialog(f) == DialogResult.OK)try
                    {
                        statistics.Export(d.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(f, ex.Message);
                    }
                };
                f.Controls.Add(v);
                f.Controls.Add(totals);
                f.Controls.Add(export);
                f.Shown += delegate
                {
                    DesktopLayout.Fit(f);
                    DarkFrame.Apply(f);
                };
                editingOptions = true;
                try
                {
                    f.ShowDialog(this);
                }
                finally
                {
                    editingOptions = false;
                }
            }
        }
        void DisposeDesktop()
        {
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
                tray = null;
            }
            if (trayMenu != null)trayMenu.Dispose();
            if (desktopMenu != null)desktopMenu.Dispose();
        }
    }
}
