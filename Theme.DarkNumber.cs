using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SfAutoClicker
{
    // Native frame retains Windows dragging, system menu, snap and minimize behavior.
    sealed class DarkNumber : UserControl
    {
        readonly NumericUpDown editor;
        readonly Stepper stepper;
        public event EventHandler ValueChanged;
        public decimal Minimum
        {
            get
            {
                return editor.Minimum;
            }
            set
            {
                editor.Minimum = value;
            }
        }
        public decimal Maximum
        {
            get
            {
                return editor.Maximum;
            }
            set
            {
                editor.Maximum = value;
            }
        }
        public decimal Value
        {
            get
            {
                return editor.Value;
            }
            set
            {
                editor.Value = value;
            }
        }
        public decimal Increment
        {
            get
            {
                return editor.Increment;
            }
            set
            {
                editor.Increment = value;
            }
        }
        public int DecimalPlaces
        {
            get
            {
                return editor.DecimalPlaces;
            }
            set
            {
                editor.DecimalPlaces = value;
            }
        }
        public DarkNumber()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw, true);
            BackColor = T.Surface2;
            ForeColor = T.Text;
            Font = T.Mono;
            TabStop = false;
            Size = new Size(140, 24);
            editor = new NumericUpDown();
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = T.Surface2;
            editor.ForeColor = T.Text;
            editor.Font = T.Mono;
            editor.TabIndex = 0;
            editor.ValueChanged += delegate
            {
                if (ValueChanged != null)ValueChanged(this, EventArgs.Empty);
            };
            editor.Enter += delegate
            {
                Invalidate();
            };
            editor.Leave += delegate
            {
                Invalidate();
            };
            Controls.Add(editor);
            stepper = new Stepper(editor);
            Controls.Add(stepper);
            stepper.BringToFront();
            LayoutChildren();
        }
        void LayoutChildren()
        {
            if (editor == null || stepper == null)return;
            int w = Math.Max(18, Height-4);
            editor.SetBounds(8, Math.Max(1, (Height-editor.PreferredHeight)/2), Math.Max(1, Width-12), editor.PreferredHeight);
            stepper.SetBounds(Math.Max(2, Width-w-1), 1, w, Math.Max(1, Height-2));
            stepper.BringToFront();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Enabled && ContainsFocus?T.AccentDim:T.Line))e.Graphics.DrawRectangle(p, 0, 0, Width-1, Height-1);
        }
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
            if (stepper != null)stepper.Invalidate();
        }
        sealed class Stepper:Control
        {
            readonly NumericUpDown editor;
            readonly Timer repeat;
            int active = -1, hover = -1;
            public Stepper(NumericUpDown editor)
            {
                this.editor = editor;
                TabStop = false;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw, true);
                repeat = new Timer();
                repeat.Interval = 400;
                repeat.Tick += delegate
                {
                    if (active<0 || !Capture)
                    {
                        repeat.Stop();
                        return;
                    }
                    repeat.Interval = 75;
                    Step();
                };
            }
            void Step()
            {
                if (active == 0)editor.UpButton();
                else if (active == 1)editor.DownButton();
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(T.Surface2);
                int h = Height/2;
                using (Pen p = new Pen(T.Line))
                {
                    g.DrawLine(p, 0, 0, 0, Height);
                    g.DrawLine(p, 1, h, Width, h);
                }
                for (int i = 0; i<2; i++)
                {
                    int top = i == 0?0:h+1;
                    int bottom = i == 0?h:Height;
                    if (Enabled && (hover == i || active == i))
                    {
                        using (SolidBrush b = new SolidBrush(T.Surface3))g.FillRectangle(b, 1, top, Width-1, bottom-top);
                    }
                    int x = Width/2, y = (top+bottom)/2;
                    using (Pen p = new Pen(Enabled?(hover == i || active == i?T.Accent:T.Dim):T.Line, 1.5f))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        if (i == 0)g.DrawLines(p, new[]
                        {
                            new Point(x-3, y+1), new Point(x, y-2), new Point(x+3, y+1)
                        });
                        else g.DrawLines(p, new[]
                        {
                            new Point(x-3, y-1), new Point(x, y+2), new Point(x+3, y-1)
                        });
                    }
                }
            }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left)return;
                editor.Focus();
                active = e.Y<Height/2?0:1;
                Capture = true;
                Step();
                repeat.Interval = 400;
                repeat.Start();
                Invalidate();
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                hover = ClientRectangle.Contains(e.Location)?(e.Y<Height/2?0:1):-1;
                Invalidate();
            }
            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hover = -1;
                Invalidate();
            }
            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                active = -1;
                repeat.Stop();
                Capture = false;
                Invalidate();
            }
            protected override void OnMouseCaptureChanged(EventArgs e)
            {
                base.OnMouseCaptureChanged(e);
                active = -1;
                repeat.Stop();
                Invalidate();
            }
            protected override void Dispose(bool disposing)
            {
                if (disposing)repeat.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
