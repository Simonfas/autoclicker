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
    sealed partial class MainForm : Form
    {
        readonly Label actualReadout, readout, cpsText, intervalText, dot, state, hint, count, clock, jitterText, countdown;
        readonly DarkSlider cps, jitter;
        readonly DarkNumber clickLimit, duration, delay, clickInterval;
        readonly DarkUnitPicker intervalUnit;
        bool updatingSpeed;
        decimal intervalMilliseconds = 100m;
        readonly CheckBox dbl, sound;
        readonly DarkNumber pressLength;
        readonly Label modeCaption, measuredCaption;
        readonly FlatButton[] action = new FlatButton[2];
        bool holdButton;
        readonly Panel basic, advanced;
        readonly PulsePanel pulse;
        readonly PowerSwitch power;
        readonly FlatButton[] presets = new FlatButton[4], trigger = new FlatButton[2];
        readonly DarkUnitPicker mousePicker;
        readonly FlatButton tabBasic, tabAdvanced, plan;
        readonly Button target;
        readonly ListBox log;
        readonly ClickEngine engine = new ClickEngine(InputSender.SendAction, InputSender.TransitionAction);
        readonly Stopwatch scheduleWatch = new Stopwatch();
        ProfileStore store = new ProfileStore();
        volatile Settings options = new Settings();
        HotkeyManager physical;
        readonly Label keyLabel;
        readonly FlatButton profileButton;
        readonly FlatButton automationButton;
        volatile bool loadingProfile, editingOptions;
        // All accesses are atomic, including the first-writer-wins hook callback.
        string safetyReasonField;
        string safetyReason
        {
            get { return System.Threading.Interlocked.CompareExchange(ref safetyReasonField, null, null); }
            set { System.Threading.Interlocked.Exchange(ref safetyReasonField, value); }
        }
        Point cornerPoint;
        string lastSaved = "";
        bool profileStorageAvailable = true;
        int ticksSinceSave;
        string KeyText()
        {
            return options.Start.ToString();
        }
        System.Windows.Forms.Timer uiTimer;
        volatile bool closing;
        readonly RunStateMachine lifecycle = new RunStateMachine();
        bool running
        {
            get
            {
                return lifecycle.IsActive;
            }
        }
        bool scheduled
        {
            get
            {
                return lifecycle.State == RunState.Scheduled;
            }
        }
        bool holdActive
        {
            get
            {
                return lifecycle.State == RunState.Hold;
            }
        }
        bool hotkeyRegistered;
        int mouseIndex, triggerIndex;
        long shownClicks;
        double scheduleSeconds;
        double lastSample, lastSound;
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkFrame.Apply(this);
        }
        void UiTick(object s, EventArgs e)
        {
            if (closing)return;
            if (editingOptions || loadingProfile)
            {
                ClearPendingStarts();
                return;
            }
            CheckIntegrity();
            if (safetyReason != null && (running || scheduled))
            {
                string why = safetyReason;
                CancelSchedule();
                if (running)SetRunning(false);
                AddLog(why);
                safetyReason = null;
                ClearPendingStarts();
            }
            DrainPendingStarts();
            if (holdActive && physical != null && (!physical.IsDown(options.Start.Key) || physical.Mods != options.Start.Mods))
            {
                SetRunning(false);
            }
            if (running)
            {
                ClickEngine.Status status = engine.GetStatus();
                UpdateDisplay(status);
                if (!status.Running)FinishRun(status);
                else
                {
                    state.Text = status.Paused?L.Tr("ui.paused_window"):L.Tr("ui.active");
                    state.ForeColor = status.Paused?T.Dim:T.Accent;
                }
            }
            if (!running && engine.GetStatus().ButtonDown)engine.Stop();
            if (scheduled)
            {
                double left = scheduleSeconds-scheduleWatch.Elapsed.TotalSeconds;
                countdown.Text = left>0?L.Tr("ui.starting_in")+left.ToString("0.0")+"S":"";
                if (left <= 0)
                {
                    CancelSchedule();
                    SetRunning(true);
                }
            }
            if (++ticksSinceSave >= 100)
            {
                ticksSinceSave = 0;
                if (!running && !scheduled && !editingOptions)SaveSettings(false);
            }
        }
        void SetAction(bool hold)
        {
            if (hold && options.PositionMode == 2 && !loadingProfile)
            {
                AddLog(L.Tr("ui.point_sequences_require_repeated_clicks"));
                return;
            }
            if (!hold && options.Cycle && !loadingProfile)options.Cycle = false;
            if (hold == holdButton)return;
            if (running)SetRunning(false);
            holdButton = hold;
            action[0].Selected = !hold;
            action[1].Selected = hold;
            RefreshMode();
            ApplySettings(false);
            MarkCustom();
        }
        void RefreshMode()
        {
            if (pressLength == null || dbl == null)return;
            bool seq = options.PositionMode == 2;
            cps.Enabled = clickInterval.Enabled = intervalUnit.Enabled = dbl.Enabled = jitter.Enabled = !holdButton && !seq;
            pressLength.Enabled = !holdButton;
            clickLimit.Enabled = !holdButton || options.Cycle;
            modeCaption.Text = holdButton?(options.Cycle?L.Tr("ui.hold_release_cycle"):L.Tr("ui.continuous_mouse_hold")):seq?L.Tr("ui.target_cps_sequence"):L.Tr("ui.target_cps");
            readout.Text = holdButton?(options.Cycle?L.Tr("ui.cycle"):"HOLD"):seq?SequenceSpeedText():SpeedText();
            if(options.AutoKey!=0)modeCaption.Text=holdButton?L.Tr("ui.key_hold")+HotkeyConfig.KeyName(options.AutoKey):L.Tr("ui.key_rate")+HotkeyConfig.KeyName(options.AutoKey);
            if (holdButton)actualReadout.Text = "—";
            if (!holdButton && !seq && ((pressLength.Value>0 && intervalMilliseconds<pressLength.Value+1) || (dbl.Checked && intervalMilliseconds<(2*pressLength.Value+36)/2)))modeCaption.Text = L.Tr("ui.target_cps_limited");
        }
        string SequenceSpeedText()
        {
            if (options.Points.Count == 0)return "—";
            double total = 0;
            int n=0; foreach (PointConfig p in options.Points) { int count=Math.Max(1,p.Count); n+=count; total+=count*(p.DelayMs+(double)pressLength.Value); }
            return (1000.0*n/Math.Max(1, total)).ToString("0.##");
        }
        double CpsValue()
        {
            return 1000.0/(double)intervalMilliseconds;
        }
        string SpeedText()
        {
            return CpsValue().ToString(CpsValue()<0.01?"0.#####":"0.##");
        }
        void UpdateCps(bool custom)
        {
            if (updatingSpeed)return;
            SetInterval(1000m/cps.Value, custom, true);
        }
        void SetInterval(decimal milliseconds, bool custom, bool fromSlider = false)
        {
            intervalMilliseconds = Math.Max(1m, Math.Min(86400000m, milliseconds));
            intervalMilliseconds = Math.Round(intervalMilliseconds, 6, MidpointRounding.AwayFromZero);
            updatingSpeed = true;
            try
            {
                bool seconds = intervalUnit.SelectedIndex == 1;
                // Widen the range before converting, so switching units preserves the interval.
                clickInterval.Minimum = 0;
                clickInterval.Maximum = 86400000;
                clickInterval.DecimalPlaces = seconds?6:3;
                clickInterval.Value = Math.Round(intervalMilliseconds/(seconds?1000m:1m), seconds?6:3);
                clickInterval.Minimum = seconds?0.001m:1m;
                clickInterval.Maximum = seconds?86400m:86400000m;
                clickInterval.Increment = seconds?0.000001m:0.001m;
                if (!fromSlider)cps.Value = Math.Max(cps.Minimum, Math.Min(cps.Maximum, (int)Math.Round(1000m/intervalMilliseconds)));
            }
            finally
            {
                updatingSpeed = false;
            }
            readout.Text = cpsText.Text = SpeedText();
            intervalText.Text = intervalMilliseconds >= 1000m?(intervalMilliseconds/1000m).ToString("0.###")+L.Tr("ui.sec"):intervalMilliseconds.ToString("0.###")+" MS";
            if (running)hint.Text = holdButton?L.Tr("ui.mouse_hold_stop")+options.Emergency:options.PositionMode == 2?L.Tr("ui.point_sequence_stop")+options.Emergency:L.Tr("ui.one_click_every")+intervalText.Text.ToLower();
            RefreshMode();
            ApplySettings(custom);
            if (custom)MarkCustom();
        }
        void Preset(int i)
        {
            if (options.PositionMode == 2)
            {
                AddLog(L.Tr("ui.change_position_mode_to_use_speed_presets"));
                return;
            }
            if (i != 3 && holdButton)SetAction(false);
            if (i == 0)
            {
                cps.Value = 30;
                jitter.Value = 10;
                clickLimit.Value = 0;
            }
            else if (i == 1)
            {
                cps.Value = 8;
                jitter.Value = 0;
                clickLimit.Value = 0;
            }
            else if (i == 2)
            {
                cps.Value = 45;
                jitter.Value = 0;
                clickLimit.Value = 6;
            }
            if (i != 3)UpdateCps(false);
            for (int n = 0; n<4; n++)presets[n].Selected = n == i;
            AddLog("Preset "+presets[i].Text+L.Tr("ui.applied"));
        }
        void MarkCustom()
        {
            if (presets == null)return;
            for (int i = 0; i<4; i++)presets[i].Selected = i == 3;
        }
        void SetMouse(int i, bool custom)
        {
            if (i != mouseIndex && running)SetRunning(false);
            mouseIndex = i;
            if (mousePicker.SelectedIndex != i)mousePicker.SelectedIndex = i;
            if (custom)MarkCustom();
            ApplySettings(false);
        }
        void SetTrigger(int i, bool custom)
        {
            if (i != triggerIndex && running)
            {
                SetRunning(false);
            }
            triggerIndex = i;
            trigger[0].Selected = i == 0;
            trigger[1].Selected = i == 1;
            if (custom)MarkCustom();
        }
        void ShowAdvanced(bool show)
        {
            tabBasic.Selected = !show;
            tabAdvanced.Selected = show;
            basic.Visible = !show;
            advanced.Visible = show;
            if (show)advanced.BringToFront();
            else basic.BringToFront();
        }
        void AddLog(string text)
        {
            if (log == null)return;
            log.Items.Insert(0, "["+DateTime.Now.ToString("HH:mm:ss")+"] "+text);
            while (log.Items.Count>100)log.Items.RemoveAt(log.Items.Count-1);
        }
        void OnClose(object s, FormClosingEventArgs e)
        {
            closing = true;
            uiTimer.Stop();
            uiTimer.Dispose();
            CancelSchedule();
            engine.Stop();
            FinishRun(engine.GetStatus());
            SaveSettings(true);
            if (physical != null)physical.Dispose();
            hotkeyRegistered = false;
            DisposeDesktop();
        }
    }
}
