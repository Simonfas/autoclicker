using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Collections.Generic; using System.Windows.Forms;
namespace SfAutoClicker { sealed partial class AutomationDialog {
        sealed class KeyEditor:FlowLayoutPanel
        {
            readonly DarkUnitPicker key;
            readonly DarkCheckBox ctrl, alt, shift;
            readonly List<int> codes = new List<int>();
            public KeyEditor(string label, HotkeyConfig value, bool optional, bool keyboardOnly=false)
            {
                Width = 520;
                Height = 34;
                WrapContents = false;
                Label l = Label(label);
                l.AutoSize = false;
                l.Width = 155;
                l.Height = 24;
                Controls.Add(l);
                if (optional)AddKey(0);
                foreach (int i in new[]
                {
                    4, 5, 6, 8, 9, 13, 19, 20, 27, 32, 33, 34, 35, 36, 37, 38, 39, 40, 45, 46
                })if(!keyboardOnly || i>=8)AddKey(i);
                for (int i = 48; i <= 57; i++)AddKey(i);
                for (int i = 65; i <= 90; i++)AddKey(i);
                for (int i = 96; i <= 111; i++)AddKey(i);
                for (int i = 112; i <= 135; i++)AddKey(i);
                foreach (int i in new[]
                {
                    186, 187, 188, 189, 190, 191, 192, 219, 220, 221, 222, 226
                })AddKey(i);
                if(value.Key!=0 && !codes.Contains(value.Key))AddKey(value.Key);
                var labels=new List<string>(); foreach(int k in codes)labels.Add(k==0?L.Tr("ui.none"):HotkeyConfig.KeyName(k));
                key=new DarkUnitPicker(labels.ToArray()) { Width=112, Height=30, AccessibleName=label };
                int selected = codes.IndexOf(value.Key);
                key.SelectedIndex = selected >= 0?selected:codes.IndexOf(117);
                Controls.Add(key);
                ctrl = Mod("Ctrl", (value.Mods&1) != 0);
                alt = Mod("Alt", (value.Mods&2) != 0);
                shift = Mod("Shift", (value.Mods&4) != 0);
                Controls.Add(ctrl);
                Controls.Add(alt);
                Controls.Add(shift);
                if(keyboardOnly) { ctrl.Visible=alt.Visible=shift.Visible=false; }
            }
            void AddKey(int k)
            {
                codes.Add(k);

            }
            static DarkCheckBox Mod(string s, bool value)
            {
                return new DarkCheckBox
                {
                    Text = s, Checked = value, AutoSize = false, Width = 62, Height = 24, Margin = new Padding(3, 4, 3, 0)
                };
            }
            public HotkeyConfig Value
            {
                get
                {
                    return new HotkeyConfig
                    {
                        Key = codes[key.SelectedIndex], Mods = (ctrl.Checked?1:0)|(alt.Checked?2:0)|(shift.Checked?4:0)
                    };
                }
            }
        }
} }
