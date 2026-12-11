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
        ClickEngine.RunOptions BuildRunOptions()
        {
            Settings p = CaptureProfile();
            ForegroundGuard guard = String.IsNullOrWhiteSpace(p.ProcessName)?null:new ForegroundGuard(p.ProcessName,p.RelativePoints && p.PositionMode!=0 && p.AutoKey==0);
            ClickEngine.RunOptions run = new ClickEngine.RunOptions
            {
                Safety = delegate
                {
                    return physical == null || !physical.Ready?L.Tr("ui.input_hook_unavailable"):safetyReason ?? (Integrity.HigherForeground() && (guard == null || guard.Allowed())?UipiReason:null);
                }, Offset = p.Offset, Cycle = p.Cycle, HoldMs = p.HoldMs, RestMs = p.RestMs, Sequence = p.PositionMode == 2
            };
            if (guard != null)run.Allowed = guard.Allowed;
            if (p.PositionMode == 1)run.Points = new[]
            {
                new ClickEngine.PointStep(p.X, p.Y, 1)
            };
            else if (p.PositionMode == 2)
            {
                List<ClickEngine.PointStep> list = new List<ClickEngine.PointStep>();
                foreach (PointConfig point in p.Points)list.Add(new ClickEngine.PointStep(point.X, point.Y, point.DelayMs) { ButtonOverride=point.ButtonOverride, Count=point.Count, Variation=point.Variation });
                run.Points = list.ToArray();
            }
            if (run.Points != null && p.AutoKey==0)run.Move = p.RelativePoints ? (Func<int,int,string>)delegate(int x,int y) { return guard!=null && guard.Allowed()?WindowPoints.Move(x,y):L.Tr("ui.target_window_changed"); } : InputSender.MoveCursor;
            return run;
        }
        void UpdateDisplay(ClickEngine.Status status)
        {
            if (status.Clicks != shownClicks)
            {
                shownClicks = status.Clicks;
                count.Text = shownClicks.ToString("N0");
                if (sound.Checked && status.Seconds-lastSound >= 0.1)
                {
                    lastSound = status.Seconds;
                    SystemSounds.Beep.Play();
                }
            }
            double sec = status.Seconds;
            if (sec-lastSample >= 0.05 || !status.Running)
            {
                lastSample = sec;
                actualReadout.Text = holdButton || sec<0.25?"—":status.ActualCps.ToString("0.0");
                bool timingSample = status.Seconds>=2 && !Double.IsNaN(status.P99ErrorMs);
                measuredCaption.Text = timingSample ? String.Format(L.Tr("ui.cps_p99"),status.P99ErrorMs) : L.Tr("ui.actual_cps_2_sec");
                measuredCaption.ForeColor = timingSample && (status.P99ErrorMs>1 || status.ActualCps<status.TargetCps*0.99) ? T.Danger : T.Dim;
                pulse.Sample(status.ActualCps, status.TargetCps, status.Running && sec >= 0.25, holdButton);
            }
            clock.Text = ((long)(sec/60)).ToString("00")+":"+(sec%60).ToString("00.0");
        }
        void FinishRun(ClickEngine.Status status)
        {
            if (!lifecycle.Finish())return;
            EndSession(status);
            power.Checked = false;
            dot.ForeColor = T.Dim;
            state.Text = L.Tr("ui.activate");
            state.ForeColor = T.Text;
            hint.ForeColor = status.Error?T.Danger:(!hotkeyRegistered?T.Danger:T.Dim);
            hint.Text = status.Error?L.Tr("ui.mouse_input_error_see_advanced_log"):(!hotkeyRegistered?L.Tr("ui.hotkeys_unavailable"):"Start: "+KeyText()+" | Stop: "+options.Emergency);
            if (!String.IsNullOrEmpty(status.Reason))AddLog(L.Reason(status.Reason));
            if (status.Reason != null && status.Reason.Contains(UipiReason) && !integrityWarning)ShowIntegrityWarning();
            else if (integrityWarning)
            {
                hint.Text = L.Tr("ui.uipi_higher_integrity_level");
                hint.ForeColor = T.Danger;
            }
            AddLog(holdButton?L.Tr("ui.stopped_mouse_hold_ended"):L.Tr("ui.stopped")+status.Clicks+L.Tr("ui.clicks_2"));
            if (status.Skipped>0)AddLog(L.Tr("ui.skipped_delay_approx")+status.Skipped+L.Tr("ui.clicks_2"));
        }
        void SetRunning(bool on, bool heldTrigger = false)
        {
            if (closing || on && (editingOptions || loadingProfile))return;
            if (!on)
            {
                CancelSchedule();
                if (!running && engine.GetStatus().ButtonDown)engine.Stop();
            }
            if (on == running)
            {
                power.Checked = running;
                return;
            }
            CancelSchedule();
            if (on)
            {
                safetyReason = null;
                if (Integrity.HigherForeground() && (String.IsNullOrWhiteSpace(options.ProcessName) || new ForegroundGuard(options.ProcessName).Allowed()))
                {
                    ShowIntegrityWarning();
                    power.Checked = false;
                    return;
                }
                ClearIntegrityWarning();
                if (!hotkeyRegistered || physical == null || !physical.Ready)
                {
                    AddLog(L.Tr("ui.start_refused_safety_stop_and_hotkeys_require_working_input_hooks"));
                    power.Checked = false;
                    return;
                }
                if (options.RelativePoints && options.PositionMode != 0 && options.AutoKey==0 && String.IsNullOrWhiteSpace(options.ProcessName)) { AddLog(L.Tr("ui.relative_points_require_a_target_process")); power.Checked=false; return; }
                if (options.AutoKey != 0 && (options.AutoKey==options.Start.Key || options.AutoKey==options.Stop.Key || options.AutoKey==options.Emergency.Key)) { AddLog(L.Tr("ui.choose_a_different_automation_key_and_hotkey")); power.Checked=false; return; }
                if (options.PositionMode == 2 && options.Points.Count == 0)
                {
                    AddLog(L.Tr("ui.start_refused_point_sequence_is_empty"));
                    power.Checked = false;
                    return;
                }
                if (options.AutoKey == 0 && ((options.Start.IsMouse && options.Start.Key == InputSender.MouseVirtualKey(mouseIndex)) || (options.Stop.IsMouse && options.Stop.Key == InputSender.MouseVirtualKey(mouseIndex)) || (options.Emergency.IsMouse && options.Emergency.Key == InputSender.MouseVirtualKey(mouseIndex))))
                {
                    AddLog(L.Tr("ui.select_a_trigger_other_than_the_automated_mouse_button"));
                    power.Checked = false;
                    return;
                }
                if (options.Corner)
                {
                    Point p = Cursor.Position;
                    if (p.X >= cornerPoint.X && p.X <= cornerPoint.X+2 && p.Y >= cornerPoint.Y && p.Y <= cornerPoint.Y+2)
                    {
                        AddLog(L.Tr("ui.start_refused_cursor_is_in_the_failsafe_corner"));
                        power.Checked = false;
                        return;
                    }
                }
                engine.ConfigureOptions(BuildRunOptions());
                ApplySettings(false);
                shownClicks = 0;
                count.Text = "0";
                clock.Text = "00:00.0";
                pulse.Clear();
                lastSample = lastSound = 0;
                actualReadout.Text = "—";
                if (!lifecycle.Start(heldTrigger))return;
                power.Checked = true;
                dot.ForeColor = T.Accent;
                state.Text = L.Tr("ui.active");
                state.ForeColor = T.Accent;
                hint.ForeColor = T.Dim;
                hint.Text = holdButton?L.Tr("ui.mouse_hold_stop")+options.Emergency:options.PositionMode == 2?L.Tr("ui.point_sequence_stop")+options.Emergency:L.Tr("ui.one_click_every")+intervalText.Text.ToLower();
                AddLog(holdButton?(options.Cycle?L.Tr("ui.started_hold_release_cycle"):L.Tr("ui.started_holding_mouse_button")):options.PositionMode == 2?L.Tr("ui.started_point_sequence"):L.Tr("ui.started")+SpeedText()+" CPS");
                BeginSession();
                engine.Start();
                ClickEngine.Status started = engine.GetStatus();
                if (!started.Running)
                {
                    UpdateDisplay(started);
                    FinishRun(started);
                }
            }
            else
            {
                engine.Stop();
                ClickEngine.Status status = engine.GetStatus();
                UpdateDisplay(status);
                FinishRun(status);
            }
        }
        void ApplySettings(bool reschedule)
        {
            if (loadingProfile || dbl == null || jitter == null || duration == null || clickLimit == null || pressLength == null)return;
            engine.Configure(CaptureProfile(), reschedule);
        }
        void Schedule()
        {
            if (scheduled)
            {
                CancelSchedule();
                AddLog(L.Tr("ui.scheduled_start_canceled"));
                return;
            }
            if (running)
            {
                AddLog(L.Tr("ui.stop_autoclicker_before_scheduling"));
                return;
            }
            if (delay.Value <= 0)
            {
                AddLog(L.Tr("ui.select_a_delay_greater_than_0"));
                return;
            }
            safetyReason = null;
            scheduleSeconds = (double)delay.Value;
            if (!lifecycle.Schedule())return;
            scheduleWatch.Restart();
            plan.Text = L.Tr("ui.cancel");
            countdown.Text = L.Tr("ui.starting_in")+delay.Value+"S";
            AddLog(L.Tr("ui.scheduled_start_in")+delay.Value+L.Tr("ui.sec_2"));
        }
        void CancelSchedule()
        {
            lifecycle.CancelSchedule();
            scheduleWatch.Reset();
            countdown.Text = "";
            plan.Text = L.Tr("ui.schedule");
        }
    }
}
