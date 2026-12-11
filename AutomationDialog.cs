using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
namespace SfAutoClicker
{
    sealed partial class AutomationDialog : Form
    {
        readonly Settings profile;
        readonly HotkeyManager input;
        readonly FlowLayoutPanel body;
        readonly Label message;
        readonly DarkUnitPicker position;
        readonly DarkTextBox process;
        readonly DarkNumber x, y, offset, holdMs, restMs, pointDelay;
        readonly DarkCheckBox manual, corner, cycle, swallow, relative;
        readonly DarkNumber stepCount, stepVariation;
        readonly DarkUnitPicker stepButton;
        readonly KeyEditor autoKey;
        readonly ListBox points;
        readonly KeyEditor start, stop, emergency;
        volatile bool picking;
        object pickedPoint;
        Action<Point> onPick;
        readonly Timer pickTimer;
        DateTime pickDeadline;
        public Settings Result
        {
            get
            {
                return profile;
            }
        }
        public AutomationDialog(Settings source, HotkeyManager hooks)
        {
            profile = ProfileStore.Clone(source);
            input = hooks;
            Text = L.Tr("ui.automation_and_safety");
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(575, 690);
            MinimumSize = new Size(540, 480);
            BackColor = T.Bg;
            ForeColor = T.Text;
            Font = new Font("Segoe UI", 9);
            AutoScaleMode = AutoScaleMode.Dpi;
            Panel footer = new Panel
            {
                Dock = DockStyle.Bottom, Height = 78, BackColor = T.Surface
            };
            Controls.Add(footer);
            message = new Label
            {
                Dock = DockStyle.Top, Height = 35, ForeColor = T.Dim, Text = L.Tr("ui.changes_take_effect_on_the_next_start"), Padding = new Padding(10, 4, 0, 0)
            };
            footer.Controls.Add(message);
            FlatButton ok = new FlatButton
            {
                Text = L.Tr("ui.save_settings"), Primary = true, Width = 190, Height = 34, Anchor = AnchorStyles.Bottom|AnchorStyles.Right
            };
            ok.Location = new Point(footer.Width-200, 42);
            footer.Controls.Add(ok);
            ok.Click += delegate
            {
                Save();
            };
            FlatButton cancel = new FlatButton
            {
                Text = L.Tr("ui.cancel"), Width = 120, Height = 34, Location = new Point(10, 42), Anchor = AnchorStyles.Bottom|AnchorStyles.Left
            };
            footer.Controls.Add(cancel);
            cancel.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            footer.Resize += delegate
            {
                ok.Left = footer.ClientSize.Width-ok.Width-10;
            };
            body = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), BackColor = T.Bg
            };
            Controls.Add(body);
            body.BringToFront();
            Section(L.Tr("ui.hotkeys"));
            start = new KeyEditor(L.Tr("ui.start_toggle_hold"), profile.Start, false);
            stop = new KeyEditor(L.Tr("ui.separate_stop_optional"), profile.Stop, true);
            emergency = new KeyEditor(L.Tr("ui.emergency_stop_2"), profile.Emergency, false);
            Add(start);
            Add(stop);
            Add(emergency);
            Note(L.Tr("ui.global_hotkeys_use_physical_presses_only_matching_events_can_optionally_be_"));
            swallow = Check(L.Tr("ui.suppress_matching_hotkeys"), profile.SwallowHotkeys); Add(swallow);
            Section(L.Tr("ui.keyboard_automation"));
            autoKey = new KeyEditor(L.Tr("ui.key_none_mouse"), new HotkeyConfig { Key=profile.AutoKey }, true, true); Add(autoKey);
            Note(L.Tr("ui.choose_a_key_here_then_use_repeat_or_hold_in_the_main_window_position_seque"));
            Section(L.Tr("ui.click_position"));
            relative = Check(L.Tr("ui.client_relative_coordinates_target_app_required"), profile.RelativePoints); Add(relative);
            Note(L.Tr("ui.changing_coordinate_mode_does_not_convert_existing_points_pick_them_again_w"));
            position = Picker(new[]
            {
                L.Tr("ui.follow_cursor"), L.Tr("ui.fixed_position"), L.Tr("ui.point_sequence")
            });
            position.SelectedIndex = profile.PositionMode;
            Add(Row(L.Tr("ui.position"), position));
            x = Number(-100000, 100000, profile.X);
            y = Number(-100000, 100000, profile.Y);
            FlatButton pick = Btn(L.Tr("ui.pick_with_click"), 145, delegate
            {
                Pick(delegate(Point p)
                {
                    x.Value = p.X;
                    y.Value = p.Y;
                });
            });
            Add(Inline(Label("X"), x, Label("Y"), y, pick));
            offset = Number(0, 100, profile.Offset);
            Add(Row(L.Tr("ui.random_offset_pixels"), offset));
            points = new ListBox
            {
                Width = 515, Height = 108, BackColor = T.Surface2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, Font = T.Mono
            };
            foreach (PointConfig p in profile.Points)points.Items.Add(p);
            Add(points);
            pointDelay = Number(1, 86400000, 100);
            Add(Row(L.Tr("ui.delay_after_point_ms"), pointDelay));
            stepButton = Picker(new[]{ L.Tr("ui.inherit_mouse_button"), L.Tr("ui.left_click"), L.Tr("ui.right_click"), L.Tr("ui.middle_click"), L.Tr("ui.x1_back"), L.Tr("ui.x2_forward") }); stepButton.SelectedIndex=0;
            Add(Row(L.Tr("ui.step_button"),stepButton));
            stepCount=Number(1,1000,1); Add(Row(L.Tr("ui.clicks_per_step"),stepCount));
            stepVariation=Number(0,60,0); Add(Row(L.Tr("ui.delay_variation"),stepVariation));
            Add(Inline(Btn(L.Tr("ui.add"), 80, delegate
            {
                points.Items.Add(new PointConfig
                {
                    X = (int)x.Value, Y = (int)y.Value, DelayMs = (int)pointDelay.Value, ButtonOverride=stepButton.SelectedIndex, Count=(int)stepCount.Value, Variation=(int)stepVariation.Value
                });
                points.SelectedIndex = points.Items.Count-1;
            }), Btn(L.Tr("ui.pick_point"), 105, delegate
            {
                Pick(delegate(Point p)
                {
                    points.Items.Add(new PointConfig
                    {
                        X = p.X, Y = p.Y, DelayMs = (int)pointDelay.Value, ButtonOverride=stepButton.SelectedIndex, Count=(int)stepCount.Value, Variation=(int)stepVariation.Value
                    });
                    points.SelectedIndex = points.Items.Count-1;
                });
            }), Btn(L.Tr("ui.update"), 90, delegate
            {
                int i = points.SelectedIndex;
                if (i >= 0)
                {
                    points.Items[i] = new PointConfig
                    {
                        X = (int)x.Value, Y = (int)y.Value, DelayMs = (int)pointDelay.Value, ButtonOverride=stepButton.SelectedIndex, Count=(int)stepCount.Value, Variation=(int)stepVariation.Value
                    };
                    points.SelectedIndex = i;
                }
            }), Btn(L.Tr("ui.remove"), 75, delegate
            {
                int i = points.SelectedIndex;
                if (i >= 0)points.Items.RemoveAt(i);
            }), Btn("↑", 50, delegate
            {
                MovePoint(-1);
            }), Btn("↓", 50, delegate
            {
                MovePoint(1);
            })));
            Add(Btn(L.Tr("ui.record_clicks_15_sec"),220,RecordSequence));
            Note(L.Tr("ui.recording_appends_physical_clicks_and_their_timing_for_15_seconds_playback_"));
            points.SelectedIndexChanged += delegate
            {
                PointConfig p = points.SelectedItem as PointConfig;
                if (p != null)
                {
                    x.Value = Math.Max(x.Minimum, Math.Min(x.Maximum, p.X));
                    y.Value = Math.Max(y.Minimum, Math.Min(y.Maximum, p.Y));
                    pointDelay.Value = p.DelayMs; stepButton.SelectedIndex=p.ButtonOverride; stepCount.Value=Math.Max(1,p.Count); stepVariation.Value=p.Variation;
                }
            };
            Note(L.Tr("ui.sequences_repeat_in_order_delay_begins_after_each_completed_click_double_cl"));
            Section(L.Tr("ui.safety_and_windows"));
            manual = Check(L.Tr("ui.stop_on_physical_mouse_movement"), profile.ManualStop);
            corner = Check(L.Tr("ui.failsafe_at_top_left_corner_of_primary_screen"), profile.Corner);
            Add(manual);
            Add(corner);
            process = new DarkTextBox
            {
                Width = 242, Height = 30
            };
            SortedSet<string> names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    if (p.MainWindowHandle != IntPtr.Zero)names.Add(p.ProcessName);
                }
                catch
                {
                }
                finally
                {
                    p.Dispose();
                }
            }
            process.SetSuggestions(new List<string>(names).ToArray());
            process.Text = profile.ProcessName;
            Add(Row(L.Tr("ui.only_app_empty_all"), process));
            Note(L.Tr("ui.select_or_enter_a_process_name_without_exe_clicking_pauses_without_accumula"));
            Section(L.Tr("ui.mouse_hold_cycles"));
            cycle = Check(L.Tr("ui.repeat_hold_and_release"), profile.Cycle);
            Add(cycle);
            holdMs = Number(1, 86400000, profile.HoldMs);
            restMs = Number(1, 86400000, profile.RestMs);
            Add(Row(L.Tr("ui.hold_down_ms"), holdMs));
            Add(Row(L.Tr("ui.release_pause_ms"), restMs));
            Note(L.Tr("ui.applies_to_the_selected_mouse_button_the_click_limit_counts_completed_hold_"));
            pickTimer = new Timer
            {
                Interval = 100
            };
            pickTimer.Tick += delegate
            {
                if (recording) { if (DateTime.UtcNow >= pickDeadline)FinishRecording(); return; }
                object result = System.Threading.Interlocked.Exchange(ref pickedPoint, null);
                if (picking && result != null)FinishPick((Point)result);
                else if (picking && DateTime.UtcNow >= pickDeadline)FinishPick(null);
            };
            FormClosing += delegate
            {
                if (picking)
                {
                    input.Pick = null;
                    picking = false;
                }
                if (input != null)input.RecordClick=null; recording=false;
                pickTimer.Stop();
                pickTimer.Dispose();
            };
            Shown += delegate
            {
                DesktopLayout.Fit(this);
            };
            position.SelectedIndexChanged += delegate
            {
                UpdateMode();
            };
            cycle.CheckedChanged += delegate
            {
                UpdateMode();
            };
            UpdateMode();
        }
        void UpdateMode()
        {
            cycle.Enabled = position.SelectedIndex != 2;
            if (!cycle.Enabled)cycle.Checked = false;
            holdMs.Enabled = restMs.Enabled = cycle.Checked;
        }
        void MovePoint(int delta)
        {
            int i = points.SelectedIndex, j = i+delta;
            if (i<0 || j<0 || j >= points.Items.Count)return;
            object p = points.Items[i];
            points.Items.RemoveAt(i);
            points.Items.Insert(j, p);
            points.SelectedIndex = j;
        }
        void Pick(Action<Point> done)
        {
            if (input == null || !input.Ready || picking || recording)
            {
                message.Text = L.Tr("ui.could_not_activate_global_mouse_input");
                return;
            }
            bool rel=relative.Checked; string target=process.Text; IntPtr bound=IntPtr.Zero;
            if(rel && String.IsNullOrWhiteSpace(target)) { message.Text=L.Tr("ui.relative_points_require_a_target_process"); return; }
            picking = true;
            System.Threading.Interlocked.Exchange(ref pickedPoint, null);
            onPick = done;
            pickDeadline = DateTime.UtcNow.AddSeconds(15);
            message.Text = L.Tr("ui.click_the_desired_point_within_15_seconds");
            input.Pick = delegate(Point p)
            {
                if (!picking)return false;
                try { if(rel)p=WindowPoints.Capture(p,target,ref bound); }
                catch(InvalidOperationException) { return false; }
                System.Threading.Interlocked.CompareExchange(ref pickedPoint, (object)p, null);
                return true;
            };
            WindowState = FormWindowState.Minimized;
            pickTimer.Start();
        }
        void FinishPick(Point? p)
        {
            if (!picking)return;
            picking = false;
            input.Pick = null;
            System.Threading.Interlocked.Exchange(ref pickedPoint, null);
            pickTimer.Stop();
            WindowState = FormWindowState.Normal;
            Activate();
            if (p.HasValue)
            {
                try { Point chosen=p.Value; onPick(chosen); message.Text=L.Tr("ui.point_selected")+chosen.X+", "+chosen.Y; }
                catch(Exception ex) { message.Text=ex.Message; }
            }
            else message.Text = L.Tr("ui.point_selection_canceled");
        }
        void Save()
        {
            profile.Start = start.Value;
            profile.Stop = stop.Value;
            profile.Emergency = emergency.Value;
            if (profile.Start.Key == profile.Emergency.Key && profile.Start.Mods == profile.Emergency.Mods || profile.Stop.Key != 0 && ((profile.Start.Key == profile.Stop.Key && profile.Start.Mods == profile.Stop.Mods) || (profile.Emergency.Key == profile.Stop.Key && profile.Emergency.Mods == profile.Stop.Mods)))
            {
                message.Text = L.Tr("ui.hotkeys_must_be_different");
                return;
            }
            profile.PositionMode = position.SelectedIndex;
            profile.AutoKey=autoKey.Value.Key; profile.SwallowHotkeys=swallow.Checked; profile.RelativePoints=relative.Checked;
            if(profile.RelativePoints && profile.PositionMode!=0 && profile.AutoKey==0 && String.IsNullOrWhiteSpace(process.Text)) { message.Text=L.Tr("ui.relative_points_require_a_target_process"); return; }
            if(profile.PositionMode==2 && profile.AutoKey!=0) { message.Text=L.Tr("ui.point_sequences_require_mouse_automation"); return; }
            if(profile.AutoKey!=0 && (profile.AutoKey==profile.Start.Key || profile.AutoKey==profile.Stop.Key || profile.AutoKey==profile.Emergency.Key)) { message.Text=L.Tr("ui.choose_a_different_automation_key_and_hotkey"); return; }
            profile.X = (int)x.Value;
            profile.Y = (int)y.Value;
            profile.Offset = (int)offset.Value;
            profile.Points.Clear();
            foreach (PointConfig p in points.Items)profile.Points.Add(p);
            if (profile.PositionMode == 2 && profile.Points.Count == 0)
            {
                message.Text = L.Tr("ui.add_at_least_one_point_to_the_sequence");
                return;
            }
            profile.ManualStop = manual.Checked;
            profile.Corner = corner.Checked;
            profile.ProcessName = process.Text.Trim();
            profile.Cycle = cycle.Checked;
            profile.HoldMs = (int)holdMs.Value;
            profile.RestMs = (int)restMs.Value;
            profile.Normalize();
            DialogResult = DialogResult.OK;
            Close();
        }
        void Add(Control c)
        {
            c.Margin = new Padding(0, 4, 0, 4);
            body.Controls.Add(c);
        }
        void Section(string title)
        {
            Add(new Label
            {
                Text = title, ForeColor = T.Accent, Font = new Font("Segoe UI Semibold", 11), Width = 515, Height = 34, Padding = new Padding(0, 7, 0, 0)
            });
        }
        void Note(string text)
        {
            Add(new Label
            {
                Text = text, ForeColor = T.Dim, Width = 515, Height = 42
            });
        }
        static Label Label(string t)
        {
            return new Label
            {
                Text = t, ForeColor = T.Dim, AutoSize = true, Margin = new Padding(3, 8, 3, 0)
            };
        }
        static FlowLayoutPanel Inline(params Control[] controls)
        {
            FlowLayoutPanel row = new FlowLayoutPanel
            {
                Width = 520, Height = 34, WrapContents = false, FlowDirection = FlowDirection.LeftToRight
            };
            foreach (Control c in controls)row.Controls.Add(c);
            return row;
        }
        static Control Row(string name, Control c)
        {
            Label l = Label(name);
            l.AutoSize = false;
            l.Width = 250;
            l.Height = 24;
            return Inline(l, c);
        }
        static DarkNumber Number(decimal min, decimal max, decimal value)
        {
            DarkNumber n = new DarkNumber
            {
                Width = 105, Height = 27, Minimum = min, Maximum = max
            };
            n.Value = Math.Max(min, Math.Min(max, value));
            return n;
        }
        static FlatButton Btn(string text, int w, Action action)
        {
            FlatButton b = new FlatButton
            {
                Text = text, Width = w, Height = 30
            };
            b.Click += delegate
            {
                action();
            };
            return b;
        }
        static DarkCheckBox Check(string text, bool value)
        {
            return new DarkCheckBox
            {
                Text = text, Checked = value, AutoSize = false, Width = 515, Height = 28
            };
        }
        static DarkUnitPicker Picker(string[] values) { return new DarkUnitPicker(values) { Width=242, Height=30 }; }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkFrame.Apply(this);
        }
    }
}
