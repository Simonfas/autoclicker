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
        public MainForm()
        {
            Text = "SF Autoclicker";
            ClientSize = new Size(486, 760);
            AutoScroll = true;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(486, 390);
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = T.Bg;
            ForeColor = T.Text;
            Font = new Font("Segoe UI", 9);
            AutoScaleMode = AutoScaleMode.Dpi;
            Panel rig = PanelAt(this, 22, 10, 442, 740, T.Surface);
            rig.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(T.Line))e.Graphics.DrawRectangle(p, 0, 0, rig.Width-2, rig.Height-2);
                float scale = rig.Width/442f;
                T.Shape(e.Graphics, new RectangleF(24*scale,62*scale,192*scale,78*scale), 9*scale, T.Surface2, T.Line);
                T.Shape(e.Graphics, new RectangleF(224*scale,62*scale,194*scale,78*scale), 9*scale, T.Surface2, T.Line);
            };
            Panel head = PanelAt(rig, 1, 1, 440, 56, T.Surface);
            head.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(T.Line))e.Graphics.DrawLine(p, 0, head.Height-1, head.Width, head.Height-1);
            };
            dot = LabelAt(head, "●", 14, 18, 15, 20, T.Dim, T.Mono);
            LabelAt(head, "SF Autoclicker", 31, 16, 146, 26, T.Text, new Font("Segoe UI Semibold", 11));
            profileButton = ButtonAt(head, L.Tr("ui.profiles"), 180, 11, 104, 34, false);
            profileButton.Click += delegate
            {
                ShowProfiles();
            };
            keyLabel = LabelAt(head, "F6", 290, 12, 66, 32, T.Accent, T.Small);
            keyLabel.TextAlign = ContentAlignment.MiddleCenter;
            keyLabel.BackColor = T.Surface2;
            readout = LabelAt(rig, "10.0", 24, 64, 192, 52, T.Text, new Font("Segoe UI Semibold", 30));
            readout.TextAlign = ContentAlignment.MiddleCenter;
            actualReadout = LabelAt(rig, "—", 224, 64, 192, 52, T.Accent, new Font("Segoe UI Semibold", 30));
            actualReadout.TextAlign = ContentAlignment.MiddleCenter;
            modeCaption = LabelAt(rig, L.Tr("ui.target_cps"), 24, 118, 192, 21, T.Dim, T.Small);
            modeCaption.TextAlign = ContentAlignment.MiddleCenter;
            measuredCaption = LabelAt(rig, L.Tr("ui.actual_cps_2_sec"), 224, 118, 192, 21, T.Dim, T.Small);
            measuredCaption.TextAlign = ContentAlignment.MiddleCenter;
            measuredCaption.AccessibleDescription = L.Tr("ui.p99_description");
            countdown = LabelAt(rig, "", 120, 139, 200, 18, T.Accent, T.Small);
            countdown.TextAlign = ContentAlignment.MiddleCenter;
            pulse = new PulsePanel();
            pulse.SetBounds(24, 162, 394, 42);
            rig.Controls.Add(pulse);
            string[] names =
            {
                "RAPID", "STEADY", "BURST", "CUSTOM"
            };
            for (int i = 0; i<4; i++)
            {
                int n = i;
                presets[i] = ButtonAt(rig, names[i], 24+i*100, 214, 94, 32, i == 3);
                presets[i].Click += delegate
                {
                    Preset(n);
                };
            }
            tabBasic = ButtonAt(rig, L.Tr("ui.controls"), 24, 255, 194, 34, true);
            tabAdvanced = ButtonAt(rig, L.Tr("ui.advanced"), 224, 255, 194, 34, false);
            tabBasic.Click += delegate
            {
                ShowAdvanced(false);
            };
            tabAdvanced.Click += delegate
            {
                ShowAdvanced(true);
            };
            basic = PanelAt(rig, 24, 300, 394, 308, T.Surface);
            cpsText = Field(basic, L.Tr("ui.speed_cps"), "10.0", 0);
            cps = Slider(basic, 0, 18, 394, 1, 1000, 10);
            cps.ValueChanged += delegate
            {
                UpdateCps(true);
            };
            intervalText = Field(basic, L.Tr("ui.click_interval"), "100 MS", 48);
            clickInterval = NumberAt(basic, 0, 67, 240);
            clickInterval.AccessibleName = L.Tr("ui.click_interval_2");
            clickInterval.DecimalPlaces = 3;
            clickInterval.Minimum = 1;
            clickInterval.Maximum = 86400000;
            clickInterval.Value = 100;
            intervalUnit = new DarkUnitPicker(L.Tr("ui.milliseconds"), L.Tr("ui.seconds"));
            intervalUnit.SetBounds(250, 67, 144, 30);
            basic.Controls.Add(intervalUnit);
            clickInterval.ValueChanged += delegate
            {
                if (!updatingSpeed)SetInterval(clickInterval.Value*(intervalUnit.SelectedIndex == 1?1000m:1m), true);
            };
            intervalUnit.SelectedIndexChanged += delegate
            {
                SetInterval(intervalMilliseconds, false);
            };
            mousePicker = new DarkUnitPicker(L.Tr("ui.left_click"), L.Tr("ui.right_click"), L.Tr("ui.middle_click"), L.Tr("ui.x1_back"), L.Tr("ui.x2_forward"));
            mousePicker.SetBounds(0, 104, 394, 32);
            mousePicker.AccessibleName = L.Tr("ui.mouse_button");
            basic.Controls.Add(mousePicker);
            mousePicker.SelectedIndexChanged += delegate
            {
                SetMouse(mousePicker.SelectedIndex, true);
            };
            Field(basic, L.Tr("ui.trigger_mode"), "", 143);
            trigger[0] = ButtonAt(basic, L.Tr("ui.hold"), 0, 163, 194, 32, true);
            trigger[1] = ButtonAt(basic, "TOGGLE", 200, 163, 194, 32, false);
            trigger[0].Click += delegate
            {
                SetTrigger(0, true);
            };
            trigger[1].Click += delegate
            {
                SetTrigger(1, true);
            };
            LabelAt(basic, L.Tr("ui.hold_the_hotkey_down_or_select_toggle"), 0, 199, 394, 18, T.Dim, T.Small);
            Field(basic, L.Tr("ui.mouse_action"), "", 219);
            action[0] = ButtonAt(basic, L.Tr("ui.repeat_clicks"), 0, 239, 194, 32, true);
            action[1] = ButtonAt(basic, L.Tr("ui.hold_mouse_button"), 200, 239, 194, 32, false);
            action[0].Click += delegate
            {
                SetAction(false);
            };
            action[1].Click += delegate
            {
                SetAction(true);
            };
            LabelAt(basic, L.Tr("ui.press_time_ms"), 0, 280, 245, 22, T.Dim, T.Small);
            pressLength = NumberAt(basic, 255, 274, 139);
            pressLength.AccessibleName = L.Tr("ui.press_time");
            pressLength.Maximum = 5000;
            pressLength.Value = 0;
            pressLength.ValueChanged += delegate
            {
                ApplySettings(false);
                RefreshMode();
            };
            advanced = PanelAt(rig, 24, 300, 394, 308, T.Surface);
            advanced.Visible = false;
            jitterText = Field(advanced, L.Tr("ui.jitter_normal_distribution"), "0%", 0);
            jitter = Slider(advanced, 0, 22, 394, 0, 60, 0);
            jitter.ValueChanged += delegate
            {
                jitterText.Text = jitter.Value+"%";
                MarkCustom();
                ApplySettings(false);
            };
            LabelAt(advanced, L.Tr("ui.click_limit"), 0, 70, 190, 17, T.Dim, T.Small);
            LabelAt(advanced, L.Tr("ui.duration_sec"), 204, 70, 190, 17, T.Dim, T.Small);
            clickLimit = NumberAt(advanced, 0, 87, 190);
            duration = NumberAt(advanced, 204, 87, 190);
            LabelAt(advanced, L.Tr("ui.delayed_start_sec"), 0, 121, 190, 17, T.Dim, T.Small);
            delay = NumberAt(advanced, 0, 138, 190);
            plan = ButtonAt(advanced, L.Tr("ui.schedule"), 204, 138, 190, 32, false);
            plan.Click += delegate
            {
                Schedule();
            };
            dbl = CheckAt(advanced, L.Tr("ui.double_click"), 0, 174);
            sound = CheckAt(advanced, L.Tr("ui.click_sound"), 204, 174);
            clickLimit.ValueChanged += delegate
            {
                MarkCustom();
                ApplySettings(false);
            };
            duration.ValueChanged += delegate
            {
                ApplySettings(false);
            };
            dbl.CheckedChanged += delegate
            {
                ApplySettings(false);
                RefreshMode();
            };
            log = new ListBox();
            log.SetBounds(0, 210, 394, 91);
            log.BackColor = T.Surface2;
            log.ForeColor = T.Dim;
            log.BorderStyle = BorderStyle.FixedSingle;
            log.Font = T.Small;
            advanced.Controls.Add(log);
            target = new FlatButton { AllowEngineClicks = true };
            target.Text = L.Tr("ui.test_clicks_here");
            target.SetBounds(24, 617, 190, 34);
            target.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                target.Text = e.Button.ToString().ToUpper()+L.Tr("ui.held_down");
            };
            target.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                target.Text = e.Button.ToString().ToUpper()+L.Tr("ui.registered");
            };
            rig.Controls.Add(target);
            automationButton = ButtonAt(rig, L.Tr("ui.automation"), 220, 617, 198, 34, false);
            automationButton.Click += delegate
            {
                EditOptions();
            };
            power = new PowerSwitch();
            power.Location = new Point(24, 661);
            power.CheckedChanged += delegate
            {
                if (power.Checked != running)SetRunning(power.Checked);
            };
            rig.Controls.Add(power);
            state = LabelAt(rig, L.Tr("ui.activate"), 100, 655, 194, 22, T.Text, new Font("Segoe UI Semibold", 10));
            hint = LabelAt(rig, L.Tr("ui.click_the_switch_or_press_f6"), 100, 677, 194, 26, T.Dim, T.Small);
            Panel foot = PanelAt(rig, 1, 707, 440, 32, T.Surface);
            foot.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(T.Line))e.Graphics.DrawLine(p, 0, 0, foot.Width, 0);
            };
            LabelAt(foot, L.Tr("ui.clicks"), 23, 6, 45, 20, T.Dim, T.Mono);
            count = LabelAt(foot, "0", 70, 4, 190, 23, T.Text, new Font("Segoe UI Semibold", 11));
            clock = LabelAt(foot, "00:00.0", 339, 5, 77, 20, T.Dim, T.Mono);
            clock.TextAlign = ContentAlignment.MiddleRight;
            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 20;
            uiTimer.Tick += UiTick;
            uiTimer.Start();
            Shown += OnShown;
            FormClosing += OnClose;
            UpdateCps(false);
            try
            {
                store = ProfileStore.Load();
                LoadProfile(store.Last);
                if (store.RecoveredFromBackup)AddLog(L.Tr("ui.profiles_recovered_from_backup"));
            }
            catch (Exception ex)
            {
                profileStorageAvailable = false;
                AddLog(L.Tr("ui.could_not_load_profiles")+ex.Message);
            }
            RefreshProfileHeader();
            AddLog(L.Tr("ui.panel_loaded_ready"));
            InitDesktop(head, rig);
            // Keep the compact control surface centered on wide windows; small screens can scroll.
            Resize += delegate
            {
                if (AutoScrollPosition.X == 0)rig.Left = Math.Max(12, (ClientSize.Width-rig.Width)/2);
            };
        }
        static Panel PanelAt(Control p, int x, int y, int w, int h, Color c)
        {
            Panel n = new Panel();
            n.SetBounds(x, y, w, h);
            n.BackColor = c;
            p.Controls.Add(n);
            return n;
        }
        static Label LabelAt(Control p, string t, int x, int y, int w, int h, Color c, Font f)
        {
            Label n = new Label();
            n.Text = t;
            n.AutoEllipsis = true;
            n.SetBounds(x, y, w, h);
            n.ForeColor = c;
            n.Font = f;
            n.BackColor = Color.Transparent;
            p.Controls.Add(n);
            return n;
        }
        static FlatButton ButtonAt(Control p, string t, int x, int y, int w, int h, bool sel)
        {
            FlatButton n = new FlatButton();
            n.Text = t;
            n.SetBounds(x, y, w, h);
            n.Selected = sel;
            p.Controls.Add(n);
            return n;
        }
        static Label Field(Control p, string name, string val, int y)
        {
            LabelAt(p, name, 0, y, 260, 20, T.Dim, T.Small);
            Label n = LabelAt(p, val, 275, y, 119, 20, T.Accent, T.Mono);
            n.TextAlign = ContentAlignment.TopRight;
            return n;
        }
        static DarkSlider Slider(Control p, int x, int y, int w, int min, int max, int value)
        {
            DarkSlider n = new DarkSlider();
            n.SetBounds(x, y, w, 29);
            n.Minimum = min;
            n.Maximum = max;
            n.Value = value;
            n.AccessibleName = min == 1?L.Tr("ui.speed_cps_2"):"Jitter";
            p.Controls.Add(n);
            return n;
        }
        static DarkNumber NumberAt(Control p, int x, int y, int w)
        {
            DarkNumber n = new DarkNumber();
            n.SetBounds(x, y, w, 30);
            n.Minimum = 0;
            n.Maximum = 999999;
            p.Controls.Add(n);
            return n;
        }
        static CheckBox CheckAt(Control p, string t, int x, int y)
        {
            CheckBox n = new CheckBox();
            n.Text = t;
            n.SetBounds(x, y, 180, 24);
            n.ForeColor = T.Text;
            n.Font = T.Small;
            n.FlatStyle = FlatStyle.Flat;
            p.Controls.Add(n);
            return n;
        }
    }
}
