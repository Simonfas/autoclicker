using System;
using System.Drawing;
using System.Windows.Forms;

namespace SfAutoClicker
{
    internal enum ProfileCommand { Load, New, Update, Delete, Import, Export }

    // An owned modal form avoids native dropdown hook/reentrancy and scales to many profiles.
    internal sealed class ProfileDialog : Form
    {
        readonly ListBox profiles;
        readonly FlatButton load;
        public ProfileCommand Command { get; private set; }
        public NamedProfile SelectedProfile { get { return profiles.SelectedItem as NamedProfile; } }

        public ProfileDialog(ProfileStore store)
        {
            Text = L.Tr("ui.profiles_2");
            BackColor = T.Bg;
            ForeColor = T.Text;
            Font = T.Mono;
            ClientSize = new Size(480, 424);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            Label caption = new Label { Text = L.Tr("ui.select_a_profile_or_save_your_current_settings"), AutoEllipsis = true, ForeColor = T.Dim };
            caption.SetBounds(18, 14, 444, 28);
            caption.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(caption);
            profiles = new ListBox { BackColor = T.Surface2, ForeColor = T.Text, BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false, HorizontalScrollbar = true, AccessibleName = L.Tr("ui.profiles_2") };
            profiles.SetBounds(18, 49, 444, 205);
            profiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(profiles);
            profiles.DrawMode = DrawMode.OwnerDrawFixed;
            profiles.ItemHeight = 32;
            profiles.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= profiles.Items.Count)return;
                bool selected = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush brush = new SolidBrush(selected ? T.Selected : T.Surface2))e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics, profiles.Items[e.Index].ToString(), T.Mono, new Rectangle(e.Bounds.X+10,e.Bounds.Y,e.Bounds.Width-20,e.Bounds.Height), selected ? T.Accent : T.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                e.DrawFocusRectangle();
            };
            profiles.BeginUpdate();
            try
            {
                foreach (NamedProfile entry in store.Profiles)
                {
                    int index = profiles.Items.Add(entry);
                    if (String.Equals(entry.Name, store.Active, StringComparison.OrdinalIgnoreCase))profiles.SelectedIndex = index;
                }
            }
            finally { profiles.EndUpdate(); }
            load = AddButton("ui.load_profile", 18, 264, 216, ProfileCommand.Load);
            load.Primary = true;
            AddButton("ui.save_as_new_profile", 244, 264, 218, ProfileCommand.New);
            AddButton("ui.update_active_profile", 18, 306, 216, ProfileCommand.Update).Enabled = !String.IsNullOrEmpty(store.Active);
            FlatButton delete = AddButton("ui.delete_active_profile", 244, 306, 218, ProfileCommand.Delete);
            delete.Destructive = true;
            delete.Enabled = !String.IsNullOrEmpty(store.Active);
            AddButton("ui.import_profile", 18, 348, 216, ProfileCommand.Import);
            FlatButton export = AddButton("ui.export_profile", 244, 348, 218, ProfileCommand.Export);
            export.Enabled=SelectedProfile!=null;
            FlatButton close = new FlatButton { Text = L.Tr("ui.close"), DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            close.SetBounds(352, 390, 110, 29);
            Controls.Add(close);
            CancelButton = close;
            AcceptButton = load;
            profiles.SelectedIndexChanged += delegate { load.Enabled = export.Enabled = SelectedProfile != null; };
            profiles.DoubleClick += delegate { if (SelectedProfile != null)Complete(ProfileCommand.Load); };
            load.Enabled = SelectedProfile != null;
            Shown += delegate { DesktopLayout.Fit(this); DarkFrame.Apply(this); profiles.Focus(); };
        }

        FlatButton AddButton(string label, int x, int y, int width, ProfileCommand command)
        {
            FlatButton button = new FlatButton { Text = L.Tr(label), Anchor = AnchorStyles.Bottom | (x < 100 ? AnchorStyles.Left : AnchorStyles.Right) };
            button.SetBounds(x, y, width, 36);
            button.Click += delegate { Complete(command); };
            Controls.Add(button);
            return button;
        }

        void Complete(ProfileCommand command)
        {
            if ((command == ProfileCommand.Load || command == ProfileCommand.Export) && SelectedProfile == null)return;
            Command = command;
            DialogResult = DialogResult.OK;
        }
    }
}
