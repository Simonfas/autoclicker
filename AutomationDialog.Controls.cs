using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Collections.Generic; using System.Windows.Forms;
namespace SfAutoClicker { sealed partial class AutomationDialog {
        sealed class DarkTextBox:UserControl
        {
            readonly TextBox box;
            bool hover;
            public override string Text
            {
                get { return box==null?base.Text:box.Text; }
                set { if(box==null)base.Text=value; else box.Text = value ?? ""; }
            }
            public DarkTextBox()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw, true);
                BackColor = T.Surface2;
                ForeColor = T.Text;
                Padding = new Padding(10, 7, 10, 7);
                box = new TextBox();
                box.BorderStyle = BorderStyle.None;
                box.BackColor = T.Surface2;
                box.ForeColor = T.Text;
                box.Font = T.Mono;
                box.Location = new Point(10, 7);
                box.Width = Math.Max(10, Width - 20);
                box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                box.TextChanged += delegate { base.Text = box.Text; };
                box.GotFocus += delegate { Invalidate(); };
                box.LostFocus += delegate { Invalidate(); };
                box.MouseEnter += delegate { hover = true; Invalidate(); };
                box.MouseLeave += delegate { hover = false; Invalidate(); };
                Controls.Add(box);
                Height = 30;
            }
            public void SetSuggestions(string[] values) { box.AutoCompleteMode=AutoCompleteMode.SuggestAppend; box.AutoCompleteSource=AutoCompleteSource.CustomSource; box.AutoCompleteCustomSource.AddRange(values); }
            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                if (box != null)
                {
                    box.Location = new Point(10, Math.Max(6, (Height - box.PreferredHeight) / 2));
                    box.Width = Math.Max(10, Width - 20);
                }
            }
            protected override void OnEnter(EventArgs e)
            {
                base.OnEnter(e);
                box.Focus();
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(Parent == null ? T.Surface : Parent.BackColor);
                T.Shape(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 6, hover ? T.Surface3 : T.Surface2, box.Focused ? T.Accent : T.Line);
            }
        }
        sealed class DarkCheckBox:CheckBox
        {
            bool hover;
            public DarkCheckBox()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw, true);
                Cursor = Cursors.Hand;
                ForeColor = T.Text;
                Font = T.Mono;
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(Parent == null ? T.Surface : Parent.BackColor);
                Rectangle boxRect = new Rectangle(0, Math.Max(1, (Height - 18) / 2), 18, 18);
                T.Shape(e.Graphics, new RectangleF(boxRect.X + 0.5f, boxRect.Y + 0.5f, boxRect.Width - 1, boxRect.Height - 1), 5, Checked ? T.Selected : (hover ? T.Surface3 : T.Surface2), Checked ? T.Accent : T.Line);
                if (Checked)
                {
                    using (Pen p = new Pen(T.Accent, 2f))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        e.Graphics.DrawLines(p, new[] { new Point(boxRect.Left + 4, boxRect.Top + 10), new Point(boxRect.Left + 8, boxRect.Top + 13), new Point(boxRect.Left + 14, boxRect.Top + 5) });
                    }
                }
                Rectangle textRect = new Rectangle(26, 0, Math.Max(10, Width - 26), Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, textRect, Enabled ? T.Text : T.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                if (Focused && ShowFocusCues)
                {
                    using (Pen p = new Pen(T.Accent)) { p.DashStyle = DashStyle.Dot; e.Graphics.DrawRectangle(p, 24, 3, Math.Max(10, Width - 28), Height - 7); }
                }
            }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
            protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        }

} }
