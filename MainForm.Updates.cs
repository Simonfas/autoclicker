using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms;

namespace SfAutoClicker
{
    partial class MainForm
    {
        bool updateBusy;
        string releaseRepository;
        void InitUpdates()
        {
            try { releaseRepository = AppRelease.Repository(); }
            catch (Exception ex) { AddLog(L.Tr("ui.could_not_read_update_configuration") + ex.Message); }
            if (desktop.CheckUpdatesAtStartup && releaseRepository != null)
                Shown += delegate { CheckForUpdates(false); };
        }
        void AddUpdateMenu(ContextMenuStrip m)
        {
            ToolStripMenuItem version = new ToolStripMenuItem("SF Autoclicker " + AppRelease.VersionText);
            version.Enabled = false;
            m.Items.Add(version);
            AddMenu(m, "ui.check_for_updates", delegate { CheckForUpdates(true); });
            AddMenu(m, "ui.check_automatically_on_startup", delegate
            {
                if (releaseRepository == null && !desktop.CheckUpdatesAtStartup)
                {
                    MissingReleaseRepository();
                    return;
                }
                desktop.CheckUpdatesAtStartup = !desktop.CheckUpdatesAtStartup;
                SaveDesktop();
            }, desktop.CheckUpdatesAtStartup);
            if (releaseRepository != null) AddMenu(m, "ui.open_release_page", OpenReleasePage);
        }
        DialogResult UpdateDialog(string text, MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.Information)
        {
            bool previous = editingOptions;
            editingOptions = true;
            try { return MessageBox.Show(this, text, "SF Autoclicker", buttons, icon); }
            finally { editingOptions = previous; }
        }
        void MissingReleaseRepository()
        {
            UpdateDialog(L.Tr("ui.updates_are_not_configured_enter_owner_repository_in_release_repository_txt"));
        }
        void OpenReleasePage()
        {
            try
            {
                if (running) SetRunning(false);
                CancelSchedule();
                Process.Start(new ProcessStartInfo(AppRelease.ReleasesUrl(releaseRepository)) { UseShellExecute = true });
            }
            catch (Exception ex) { UpdateDialog(ex.Message); }
        }
        void CheckForUpdates(bool manual)
        {
            if (manual)
            {
                if (running) SetRunning(false);
                CancelSchedule();
            }
            if (releaseRepository == null) { if (manual) MissingReleaseRepository(); return; }
            if (updateBusy) { if (manual) UpdateDialog(L.Tr("ui.already_checking_for_updates")); return; }
            updateBusy = true;
            string repository = releaseRepository;
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e) { e.Result = AppRelease.Check(repository); };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                updateBusy = false;
                worker.Dispose();
                if (closing || IsDisposed) return;
                if (e.Error != null)
                {
                    string message = L.Tr("ui.update_check_failed") + e.Error.Message;
                    AddLog(message);
                    if (manual && !running && !scheduled) UpdateDialog(message);
                    return;
                }
                AppRelease.Release latest = (AppRelease.Release)e.Result;
                if (!AppRelease.IsNewer(latest.Tag))
                {
                    if (manual && !running && !scheduled) UpdateDialog(L.Tr("ui.no_newer_stable_version_found"));
                    return;
                }
                string available = L.Tr("ui.new_version_available") + latest.Tag;
                AddLog(available);
                if (manual && !running && !scheduled && Visible && WindowState != FormWindowState.Minimized)
                {
                    if (UpdateDialog(available + "\n" + L.Tr("ui.open_the_release_page_to_download_and_install_the_update_yourself"), MessageBoxButtons.YesNo) == DialogResult.Yes)
                        OpenReleasePage();
                }
                else if (tray != null) tray.ShowBalloonTip(5000, "SF Autoclicker", available + "\n" + L.Tr("ui.use_the_menu_to_open_the_release_page"), ToolTipIcon.Info);
            };
            worker.RunWorkerAsync();
        }
    }
}
