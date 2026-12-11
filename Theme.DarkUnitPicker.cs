using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SfAutoClicker
{
    // Native frame retains Windows dragging, system menu, snap and minimize behavior.
    sealed class DarkUnitPicker : Control
    {
        readonly string[] items;
        readonly ContextMenuStrip menu;
        int index;
        bool hover;
        public event EventHandler SelectedIndexChanged;
        public int SelectedIndex
        {
            get
            {
                return index;
            }
            set
            {
                if (value<0 || value >= items.Length || index == value)return;
                index = value;
                Invalidate();
                if (SelectedIndexChanged != null)SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        public DarkUnitPicker(params string[] values)
        {
            items = values;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = T.Mono;
            AccessibleRole = AccessibleRole.ComboBox;
            AccessibleName = L.Tr("ui.click_interval_unit");
            menu = new ContextMenuStrip();
            menu.Font = T.Mono;
            menu.Padding = new Padding(4);
            menu.BackColor = T.Surface2;
            menu.ForeColor = T.Text;
            menu.ShowImageMargin = false;
            menu.Renderer = new MenuRenderer();
            for (int i = 0; i<items.Length; i++)
            {
                int n = i;
                ToolStripMenuItem item = new ToolStripMenuItem(items[i]);
                item.ForeColor = T.Text;
                item.Padding = new Padding(5);
                item.Click += delegate
                {
                    SelectedIndex = n;
                };
                menu.Items.Add(item);
            }
            menu.Closed += delegate
            {
                Invalidate();
            };
        }
        void Open()
        {
            if (!Enabled || menu.Visible)return;
            for (int i = 0; i<items.Length; i++)menu.Items[i].ForeColor = i == index?T.Accent:T.Text;
            menu.MinimumSize = new Size(Width, 0);
            menu.Show(this, new Point(0, Height));
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? T.Surface : Parent.BackColor);
            T.Shape(g, new RectangleF(0.5f,0.5f,Width-2,Height-2), 6, Enabled && hover?T.Surface3:T.Surface2, Enabled && (Focused || menu.Visible)?T.Accent:T.Line);
            Color c = Enabled?T.Text:T.Dim;
            TextRenderer.DrawText(g, items[index], Font, new Rectangle(10, 0, Math.Max(1, Width-31), Height), c, TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
            int x = Width-12, y = Height/2;
            using (Pen p = new Pen(Enabled?T.Accent:T.Dim, 1.5f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawLines(p, new[]
                {
                    new Point(x-4, y-2), new Point(x, y+2), new Point(x+4, y-2)
                });
            }
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                Open();
            }
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }
        protected override bool IsInputKey(Keys key)
        {
            switch (key&Keys.KeyCode)
            {
                case Keys.Up:case Keys.Down:case Keys.Home:case Keys.End:return true;
            }
            return base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.F4:case Keys.Space:case Keys.Enter:Open();
                break;
                case Keys.Down:if (e.Alt)Open();
                else SelectedIndex = Math.Min(items.Length-1, index+1);
                break;
                case Keys.Up:SelectedIndex = Math.Max(0, index-1);
                break;
                case Keys.Home:SelectedIndex = 0;
                break;
                case Keys.End:SelectedIndex = items.Length-1;
                break;
                default:base.OnKeyDown(e);
                return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && menu != null)menu.Dispose();
            base.Dispose(disposing);
        }
        internal sealed class MenuRenderer:ToolStripProfessionalRenderer
        {
            public MenuRenderer():base(new MenuColors())
            {
                RoundedEdges = false;
            }
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(e.Item.Selected?T.Surface3:T.Surface2))e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size));
            }
        }
        sealed class MenuColors:ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground
            {
                get
                {
                    return T.Surface2;
                }
            }
            public override Color MenuBorder
            {
                get
                {
                    return T.Line;
                }
            }
            public override Color ImageMarginGradientBegin
            {
                get
                {
                    return T.Surface2;
                }
            }
            public override Color ImageMarginGradientMiddle
            {
                get
                {
                    return T.Surface2;
                }
            }
            public override Color ImageMarginGradientEnd
            {
                get
                {
                    return T.Surface2;
                }
            }
        }
    }
}
