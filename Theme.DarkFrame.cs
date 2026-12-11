using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace SfAutoClicker
{
    // Native frame retains Windows dragging, system menu, snap and minimize behavior.
    static class DarkFrame
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        static int ColorRef(Color c)
        {
            return c.R|(c.G<<8)|(c.B<<16);
        }
        public static void Apply(Form form)
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(form.Handle, 20, ref dark, 4) != 0)DwmSetWindowAttribute(form.Handle, 19, ref dark, 4);
                int caption = ColorRef(T.Surface), text = ColorRef(T.Text), border = ColorRef(T.Line);
                DwmSetWindowAttribute(form.Handle, 35, ref caption, 4);
                DwmSetWindowAttribute(form.Handle, 36, ref text, 4);
                DwmSetWindowAttribute(form.Handle, 34, ref border, 4);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}
