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
    static class T
    {
        public static readonly Color Bg = Color.FromArgb(18, 21, 26), Surface = Color.FromArgb(25, 30, 37), Surface2 = Color.FromArgb(34, 41, 50), Surface3 = Color.FromArgb(48, 57, 68), Line = Color.FromArgb(61, 70, 82), Accent = Color.FromArgb(255, 174, 87), AccentDim = Color.FromArgb(119, 77, 42), Text = Color.FromArgb(241, 244, 249), Dim = Color.FromArgb(167, 179, 194), Danger = Color.FromArgb(255, 111, 111);
        public static readonly Color Selected = Color.FromArgb(65, 46, 31), AccentInk = Color.FromArgb(34, 24, 15);
        public static readonly Font Mono = new Font("Segoe UI", 9), Small = new Font("Segoe UI", 8.5f), Button = new Font("Segoe UI Semibold", 9);
        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius*2, Math.Min(r.Width, r.Height));
            if (d <= 0) return path;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right-d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom-d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        public static void Shape(Graphics g, RectangleF r, float radius, Color fill, Color border)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Rounded(r, radius))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border))
            { g.FillPath(brush, path); g.DrawPath(pen, path); }
        }
    }
    sealed class FlatButton : Button
    {
        [DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();
        public bool AllowEngineClicks { get; set; }
        public bool Primary { get; set; }
        public bool Destructive { get; set; }
        protected override void WndProc(ref Message m)
        {
            if (!AllowEngineClicks && (m.Msg == 0x0201 || m.Msg == 0x0202 || m.Msg == 0x0203) && GetMessageExtraInfo().ToInt64() == InputSender.InputTag)return;
            base.WndProc(ref m);
        }
        bool selected, hover, pressed;
        public bool Selected
        {
            get { return selected; }
            set { if (selected == value)return; selected = value; Invalidate(); }
        }
        public FlatButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = T.Button;
            ForeColor = T.Text;
            BackColor = T.Surface2;
            UseVisualStyleBackColor = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? T.Surface : Parent.BackColor);
            Color fill = T.Surface2, border = T.Line, ink = T.Text;
            if (selected) { fill = T.Selected; border = T.Accent; ink = T.Accent; }
            if (Primary) { fill = T.Accent; border = T.Accent; ink = T.AccentInk; }
            if (Destructive) { ink = T.Danger; }
            if (hover && Enabled) { fill = Primary ? Color.FromArgb(255, 194, 129) : selected ? Color.FromArgb(85, 59, 36) : T.Surface3; border = selected || Primary ? T.Accent : T.Dim; }
            if (pressed && Enabled) fill = Primary ? Color.FromArgb(231, 145, 62) : T.Bg;
            if (!Enabled) { fill = T.Surface; border = T.Line; ink = Color.FromArgb(112, 124, 139); }
            T.Shape(g, new RectangleF(0.5f, 0.5f, Width-2, Height-2), Math.Max(4, Height/5f), fill, border);
            if (Focused && ShowFocusCues && Enabled && Width>8 && Height>8)
            {
                using (GraphicsPath path = T.Rounded(new RectangleF(3,3,Width-7,Height-7), 4))
                using (Pen pen = new Pen(Primary ? T.AccentInk : T.Accent)) { pen.DashStyle = DashStyle.Dot; g.DrawPath(pen,path); }
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(7, 0, Math.Max(1, Width-14), Height), ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button == MouseButtons.Left)pressed=true; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed=false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); pressed=false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }
    sealed class PowerSwitch : Control
    {
        // Ignore clicks generated by our own engine on the on/off switch.
        [DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();
        protected override void WndProc(ref Message m)
        {
            if ((m.Msg == 0x0201 || m.Msg == 0x0202 || m.Msg == 0x0203) && GetMessageExtraInfo().ToInt64() == InputSender.InputTag)return;
            base.WndProc(ref m);
        }
        bool check;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get
            {
                return check;
            }
            set
            {
                if (check == value)return;
                check = value;
                Invalidate();
                if (CheckedChanged != null)CheckedChanged(this, EventArgs.Empty);
            }
        }
        public PowerSwitch()
        {
            AccessibleName = L.Tr("ui.start_or_stop_autoclicker");
            Size = new Size(64, 34);
            AccessibleRole = AccessibleRole.CheckButton;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? T.Surface : Parent.BackColor);
            float h = Height-5, w = Width-3;
            T.Shape(g, new RectangleF(1,2,w,h), h/2, check?T.Accent:T.Surface3, check?T.Accent:T.Line);
            float d = h-8, x = check? w-d-3:5;
            using (SolidBrush b = new SolidBrush(check?T.AccentInk:T.Dim))g.FillEllipse(b,x,6,d,d);

        }
    }
    sealed class PulsePanel : Panel
    {
        readonly List<double> samples = new List<double>();
        double actual, target;
        bool active, holding;
        public PulsePanel()
        {
            BackColor = T.Surface2;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer, true);
        }
        public void Sample(double measured, double goal, bool run, bool hold)
        {
            actual = measured;
            target = goal;
            active = run;
            holding = hold;
            if (run && !hold && goal>0)
            {
                samples.Add(measured/goal);
                if (samples.Count>80)samples.RemoveAt(0);
            }
            Invalidate();
        }
        public void Clear()
        {
            samples.Clear();
            actual = target = 0;
            active = false;
            holding = false;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int top = 20, bottom = Height-4;
            float mid = (top+bottom)/2f;
            using (Pen p = new Pen(T.Line))
            {
                for (int x = 12; x<Width; x += 12)g.DrawLine(p, x, top, x, bottom);
                g.DrawRectangle(p, 0, 0, Width-1, Height-1);
            }
            using (Pen p = new Pen(T.Dim))
            {
                p.DashStyle = DashStyle.Dot;
                g.DrawLine(p, 1, mid, Width-2, mid);
            }
            string label = holding?L.Tr("ui.mouse_hold_cps_not_applicable"):!active?L.Tr("ui.pulse_target_deviation"):String.Format(L.Tr("ui.actual_0_0_0_1_0_0_cps_2_0_0_0_0_0_0"), actual, target, target>0?(actual/target-1)*100:0);
            TextRenderer.DrawText(g, label, T.Small, new Rectangle(8, 3, Width-16, 17), T.Dim, TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
            if (samples.Count>1)
            {
                using (Pen p = new Pen(T.Accent, 1.5f))
                {
                    for (int i = 1; i<samples.Count; i++)
                    {
                        float x0 = Width-3-(samples.Count-i)*(Width-6)/79f, x1 = x0+(Width-6)/79f;
                        float y0 = bottom-(float)Math.Max(0, Math.Min(2, samples[i-1]))*(bottom-top)/2f, y1 = bottom-(float)Math.Max(0, Math.Min(2, samples[i]))*(bottom-top)/2f;
                        g.DrawLine(p, x0, y0, x1, y1);
                    }
                }
            }
        }
    }
}
