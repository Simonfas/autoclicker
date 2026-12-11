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
        // Hook callbacks must not call WinForms (not even BeginInvoke): SendInput
        // may be waiting for this hook while the UI waits on the click-engine lock.
        readonly System.Collections.Concurrent.ConcurrentQueue<Settings> pendingStarts = new System.Collections.Concurrent.ConcurrentQueue<Settings>();
        void ClearPendingStarts()
        {
            Settings ignored;
            while (pendingStarts.TryDequeue(out ignored)) { }
        }
        void DrainPendingStarts()
        {
            if ((desktopMenu != null && desktopMenu.Visible) || (trayMenu != null && trayMenu.Visible))
            {
                ClearPendingStarts();
                return;
            }
            Settings captured;
            for (int i = 0; i < 32 && pendingStarts.TryDequeue(out captured); i++)
            {
                if (closing || editingOptions || loadingProfile || !Object.ReferenceEquals(options, captured))continue;
                if (triggerIndex == 1)
                {
                    if (scheduled)CancelSchedule();
                    else SetRunning(!running);
                }
                else if (running && !holdActive)SetRunning(false);
                else if (!running && physical.IsDown(captured.Start.Key) && physical.Mods == captured.Start.Mods)SetRunning(true, true);
            }
        }
        void OnShown(object s, EventArgs e)
        {
            cornerPoint = Screen.PrimaryScreen.Bounds.Location;
            physical = new HotkeyManager();
            hotkeyRegistered = physical.Ready;
            if (hotkeyRegistered)
            {
                physical.Key = PhysicalKey;
                physical.Suppress = delegate(int k,int mods) { Settings p=options; return !closing && !editingOptions && !loadingProfile && p.SwallowHotkeys && (p.Start.Matches(k,mods) || p.Stop.Matches(k,mods) || p.Emergency.Matches(k,mods)); };
                physical.Move = PhysicalMove;
            }
            else
            {
                hint.Text = L.Tr("ui.global_hotkeys_could_not_start");
                hint.ForeColor = T.Danger;
                AddLog(L.Tr("ui.windows_input_hooks_could_not_be_created"));
            }
            RefreshProfileHeader();
        }
        void RequestStop(string reason)
        {
            System.Threading.Interlocked.CompareExchange(ref safetyReasonField, reason, null);
        }
        void PhysicalMove(Point p)
        {
            if (editingOptions || closing || (!running && !scheduled))return;
            if (options.ManualStop)RequestStop(L.Tr("ui.safety_stop_physical_mouse_movement"));
            else if (options.Corner && p.X >= cornerPoint.X && p.X <= cornerPoint.X+2 && p.Y >= cornerPoint.Y && p.Y <= cornerPoint.Y+2)RequestStop(L.Tr("ui.safety_stop_corner"));
        }
        void PhysicalKey(int key, bool down, int mods)
        {
            if (closing || editingOptions || loadingProfile)return;
            if (down && options.Emergency.Matches(key, mods))
            {
                ClearPendingStarts();
                if (running || scheduled)RequestStop(L.Tr("ui.emergency_stop")+options.Emergency);
                return;
            }
            if (down && options.Stop.Matches(key, mods))
            {
                ClearPendingStarts();
                if (running || scheduled)RequestStop(L.Tr("ui.stop_hotkey")+options.Stop);
                return;
            }
            if (!down)
            {
                if (holdActive && (!physical.IsDown(options.Start.Key) || physical.Mods != options.Start.Mods))RequestStop(L.Tr("ui.hold_hotkey_released"));
                return;
            }
            Settings triggerSettings = options;
            if (!triggerSettings.Start.Matches(key, mods))return;
            if (pendingStarts.Count < 32)pendingStarts.Enqueue(triggerSettings);
        }
    }
}
