using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SfAutoClicker
{
    sealed partial class MainForm
    {
        Settings CaptureProfile()
        {
            Settings p = options.Copy();
            p.Interval = intervalMilliseconds;
            p.Unit = intervalUnit.SelectedIndex;
            p.Jitter = jitter.Value;
            p.Button = mouseIndex;
            p.Trigger = triggerIndex;
            p.Press = (int)pressLength.Value;
            p.Hold = holdButton;
            p.Double = dbl.Checked;
            p.Sound = sound.Checked;
            p.Duration = duration.Value;
            p.Limit = clickLimit.Value;
            p.Delay = delay.Value;
            p.Normalize();
            return p;
        }
        void LoadProfile(Settings p)
        {
            if (running)SetRunning(false);
            CancelSchedule();
            loadingProfile = true;
            try
            {
                options = p.Copy();
                options.Normalize();
                intervalUnit.SelectedIndex = options.Unit;
                SetInterval(options.Interval, false);
                jitter.Value = options.Jitter;
                mousePicker.SelectedIndex = options.Button;
                SetMouse(options.Button, false);
                SetTrigger(options.Trigger, false);
                pressLength.Value = options.Press;
                SetAction(options.Hold);
                dbl.Checked = options.Double;
                sound.Checked = options.Sound;
                duration.Value = options.Duration;
                clickLimit.Value = options.Limit;
                delay.Value = options.Delay;
                RefreshMode();
                MarkCustom();
            }
            finally
            {
                loadingProfile = false;
            }
            ApplySettings(false);
            RefreshProfileHeader();
        }
        void RefreshProfileHeader()
        {
            keyLabel.Text = KeyText();
            profileButton.Text = String.IsNullOrEmpty(store.Active)?L.Tr("ui.profiles"):store.Active;
            if (physical != null && !physical.Ready)
            {
                hint.Text = L.Tr("ui.global_hotkeys_could_not_start");
                hint.ForeColor = T.Danger;
            }
            else if (!integrityWarning)
                hint.Text = hotkeyRegistered?"Start: "+KeyText()+" | Stop: "+options.Emergency:L.Tr("ui.click_the_switch_to_start");
        }
        void SaveSettings(bool report)
        {
            if (loadingProfile)return;
            if (!profileStorageAvailable)
            {
                if (report)AddLog(L.Tr("ui.profiles_could_not_be_read_the_existing_file_is_protected_from_being_overwr"));
                return;
            }
            try
            {
                store.Last = CaptureProfile();
                string fingerprint;
                using (var ms = new System.IO.MemoryStream())
                {
                    new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(ProfileStore)).WriteObject(ms, store);
                    fingerprint = Convert.ToBase64String(ms.ToArray());
                }
                if (fingerprint == lastSaved)return;
                store.Save();
                lastSaved = fingerprint;
            }
            catch (Exception ex)
            {
                if (report)AddLog(L.Tr("ui.could_not_save_settings")+ex.Message);
            }
        }
        void EditOptions()
        {
            if (editingOptions || closing)return;
            editingOptions = true;
            try
            {
                ClearPendingStarts();
                SetRunning(false);
                CancelSchedule();
                using (AutomationDialog dialog = new AutomationDialog(CaptureProfile(), physical))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        LoadProfile(dialog.Result);
                        SaveSettings(true);
                        AddLog(L.Tr("ui.automation_updated"));
                    }
                }
            }
            finally
            {
                ClearPendingStarts();
                editingOptions = false;
            }
        }
        void ShowProfiles()
        {
            if (closing || editingOptions || loadingProfile)return;
            // No input injection or global start while a profile is being chosen.
            editingOptions = true;
            ClearPendingStarts();
            try
            {
                CancelSchedule();
                SetRunning(false);
                using (ProfileDialog dialog = new ProfileDialog(store))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)return;
                    NamedProfile saved = dialog.SelectedProfile;
                    switch (dialog.Command)
                    {
                        case ProfileCommand.Load:
                            if (saved == null)return;
                            LoadProfile(saved.Settings);
                            store.Active = saved.Name;
                            RefreshProfileHeader();
                            SaveSettings(true);
                            AddLog(L.Tr("ui.profile_loaded")+saved.Name);
                            break;
                        case ProfileCommand.New:
                            SaveNamed(false);
                            break;
                        case ProfileCommand.Update:
                            SaveNamed(true);
                            break;
                        case ProfileCommand.Import:
                            ImportNamedProfile();
                            break;
                        case ProfileCommand.Export:
                            if(saved!=null)ExportNamedProfile(saved);
                            break;
                        case ProfileCommand.Delete:
                            if (MessageBox.Show(this, L.Tr("ui.delete_profile")+store.Active+"?", L.Tr("ui.profiles_2"), MessageBoxButtons.YesNo) == DialogResult.Yes)
                            {
                                store.Profiles.RemoveAll(delegate(NamedProfile p)
                                {
                                    return String.Equals(p.Name, store.Active, StringComparison.OrdinalIgnoreCase);
                                });
                                store.Active = "";
                                RefreshProfileHeader();
                                SaveSettings(true);
                            }
                            break;
                    }
                }
            }
            finally
            {
                ClearPendingStarts();
                editingOptions = false;
            }
        }
        void SaveNamed(bool update)
        {
            if (running)SetRunning(false);
            CancelSchedule();
            bool previousEditing = editingOptions;
            editingOptions = true;
            try
            {
                string name = store.Active;
                if (!update)
                {
                    using (Form f = new Form
                    {
                        Text = L.Tr("ui.save_profile"), ClientSize = new Size(335, 120), BackColor = T.Bg, ForeColor = T.Text, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
                    })
                    {
                        TextBox box = new TextBox
                        {
                            Location = new Point(12, 35), Width = 310, BackColor = T.Surface2, ForeColor = T.Text, MaxLength = 60
                        };
                        f.Controls.Add(box);
                        f.Controls.Add(new Label
                        {
                            Text = L.Tr("ui.profile_name_e_g_work"), Location = new Point(12, 10), AutoSize = true, ForeColor = T.Dim
                        });
                        FlatButton ok = new FlatButton
                        {
                            Text = L.Tr("ui.save"), Selected = true, Location = new Point(212, 75), Size = new Size(110, 30), DialogResult = DialogResult.OK
                        };
                        f.Controls.Add(ok);
                        f.AcceptButton = ok;
                        if (f.ShowDialog(this) != DialogResult.OK)return;
                        name = box.Text.Trim();
                    }
                }
                if (String.IsNullOrWhiteSpace(name))return;
                NamedProfile existing = store.Profiles.Find(delegate(NamedProfile p)
                {
                    return String.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase);
                });
                if (existing != null && !update && MessageBox.Show(this, L.Tr("ui.overwrite_profile"), L.Tr("ui.profiles_2"), MessageBoxButtons.YesNo) != DialogResult.Yes)return;
                if (existing == null)
                {
                    existing = new NamedProfile
                    {
                        Name = name
                    };
                    store.Profiles.Add(existing);
                }
                existing.Settings = CaptureProfile();
                store.Active = existing.Name;
                RefreshProfileHeader();
                SaveSettings(true);
                AddLog(L.Tr("ui.profile_saved")+existing.Name);
            }
            finally
            {
                editingOptions = previousEditing;
            }
        }
    }
}
