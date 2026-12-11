using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SfAutoClicker
{
    // Native frame retains Windows dragging, system menu, snap and minimize behavior.
    sealed class DarkSlider : Control
    {
        int min = 0, max = 100, value;
        bool dragging;
        public event EventHandler ValueChanged;
        public int Minimum
        {
            get
            {
                return min;
            }
            set
            {
                min = value;
                if (max<min)max = min;
                Value = this.value;
                Invalidate();
            }
        }
        public int Maximum
        {
            get
            {
                return max;
            }
            set
            {
                max = Math.Max(min, value);
                Value = this.value;
                Invalidate();
            }
        }
        public int Value
        {
            get
            {
                return value;
            }
            set
            {
                int n = Math.Max(min, Math.Min(max, value));
                if (n == this.value)return;
                this.value = n;
                Invalidate();
                if (ValueChanged != null)ValueChanged(this, EventArgs.Empty);
            }
        }
        public DarkSlider()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = T.Surface;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
        }
        int Pad
        {
            get
            {
                return Math.Max(8, Height/3);
            }
        }
        int Span
        {
            get
            {
                return Math.Max(1, Width-Pad*2-1);
            }
        }
        void SetAt(int x)
        {
            Value = min+(int)Math.Round((max-min)*Math.Max(0.0, Math.Min(1.0, (double)(x-Pad)/Span)));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int y = Height/2;
            int x = Pad+(int)Math.Round(Span*(max == min?0:(double)(value-min)/(max-min)));
            int r = Math.Max(6, Height/4);
            using (Pen p = new Pen(T.Surface3, 5))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, Pad, y, Pad+Span, y);
            }
            using (Pen p = new Pen(Enabled?T.Accent:T.Line, 5))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, Pad, y, x, y);
            }
            using (SolidBrush b = new SolidBrush(Enabled?T.Accent:T.Dim))g.FillEllipse(b, x-r, y-r, r*2, r*2);
            if (Focused && Enabled)
            {
                using (Pen p = new Pen(T.AccentDim, 1))g.DrawEllipse(p, x-r-3, y-r-3, r*2+6, r*2+6);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                dragging = true;
                Capture = true;
                SetAt(e.X);
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && Capture)SetAt(e.X);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                dragging = false;
                Capture = false;
            }
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            dragging = false;
            base.OnMouseCaptureChanged(e);
        }
        protected override bool IsInputKey(Keys key)
        {
            switch (key&Keys.KeyCode)
            {
                case Keys.Left:case Keys.Right:case Keys.Up:case Keys.Down:case Keys.Home:case Keys.End:case Keys.PageUp:case Keys.PageDown:return true;
            }
            return base.IsInputKey(key);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:case Keys.Down:Value--;
                break;
                case Keys.Right:case Keys.Up:Value++;
                break;
                case Keys.Home:Value = min;
                break;
                case Keys.End:Value = max;
                break;
                case Keys.PageUp:Value += Math.Max(1, (max-min)/10);
                break;
                case Keys.PageDown:Value -= Math.Max(1, (max-min)/10);
                break;
                default:base.OnKeyDown(e);
                return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Focused)Value += Math.Sign(e.Delta);
            base.OnMouseWheel(e);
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
    }
    // Keep the native numeric editor for validation, locale, precision and keyboard input.
    // Draw the frame and stepper ourselves, rather than relying on light Windows buttons.
}
