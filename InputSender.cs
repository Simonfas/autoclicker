using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SfAutoClicker
{
    static class InputSender
    {
        internal const uint InputTag = 0x53464143;
        const uint INPUT_MOUSE = 0;
        internal static string SendAction(int code) { return code < 256 ? SendMouseClick(code) : SendKeyClick(code-256); }
        internal static string TransitionAction(int code, bool down) { return code < 256 ? SendMouseTransition(code, down) : SendKey(code-256, down); }
        static INPUT KeyInput(int key, bool down) {
            INPUT a = new INPUT(); a.type=1; a.u.ki.vk=(ushort)key;
            bool extended = key==33 || key==34 || key==35 || key==36 || (key>=37 && key<=40) || key==45 || key==46 || key==91 || key==92 || key==93 || key==111 || key==163 || key==165;
            a.u.ki.flags=(down?0u:2u)|(extended?1u:0u); a.u.ki.extra=new UIntPtr(InputTag); return a;
        }
        static string SendKey(int key, bool down) { return SendInput(1,new[]{KeyInput(key,down)},Marshal.SizeOf(typeof(INPUT)))==1?null:String.Format(L.Tr("input.keyboard_failed_code"),Marshal.GetLastWin32Error()); }
        static string SendKeyClick(int key) { uint n=SendInput(2,new[]{KeyInput(key,true),KeyInput(key,false)},Marshal.SizeOf(typeof(INPUT))); if(n==2)return null; if(n==1 && SendKey(key,false)!=null && SendKey(key,false)!=null)return L.Tr("input.keyboard_partial"); return L.Tr("input.keyboard_failed"); }
        internal static string MoveCursor(int x, int y)
        {
            Rectangle bounds = SystemInformation.VirtualScreen;
            x = Math.Max(bounds.Left, Math.Min(bounds.Right-1, x));
            y = Math.Max(bounds.Top, Math.Min(bounds.Bottom-1, y));
            INPUT[] a = new INPUT[1];
            a[0].type = INPUT_MOUSE;
            a[0].u.mi.dx = (int)Math.Round((x-bounds.Left)*65535.0/Math.Max(1, bounds.Width-1));
            a[0].u.mi.dy = (int)Math.Round((y-bounds.Top)*65535.0/Math.Max(1, bounds.Height-1));
            a[0].u.mi.flags = 0xC001;
            a[0].u.mi.extra = new UIntPtr(InputTag);
            return SendInput(1, a, Marshal.SizeOf(typeof(INPUT))) == 1?null:L.Tr("ui.could_not_move_cursor");
        }
        internal static string SendMouseClick(int button)
        {
            INPUT[] a = new INPUT[2];
            a[0].type = a[1].type = INPUT_MOUSE;
            a[0].u.mi.flags = MouseFlags(button, true);
            a[1].u.mi.flags = MouseFlags(button, false);
            a[0].u.mi.data = a[1].u.mi.data = MouseData(button);
            a[0].u.mi.extra = a[1].u.mi.extra = new UIntPtr(InputTag);
            uint sent = SendInput(2, a, Marshal.SizeOf(typeof(INPUT)));
            if (sent == 2)return null;
            int error = Marshal.GetLastWin32Error();
            if (sent == 1)
            {
                INPUT[] release = new INPUT[]
                {
                    a[1]
                };
                if (SendInput(1, release, Marshal.SizeOf(typeof(INPUT))) != 1 && SendInput(1, release, Marshal.SizeOf(typeof(INPUT))) != 1)return L.Tr("ui.partial_mouse_input_could_not_release_button_press_and_release_it_physicall");
            }
            return L.Tr("ui.sendinput_rejected_click")+sent+L.Tr("ui.2_error_code")+error+L.Tr("ui.check_target_application_permissions");
        }
        internal static string SendMouseTransition(int button, bool pressed)
        {
            INPUT[] a = new INPUT[1];
            a[0].type = INPUT_MOUSE;
            a[0].u.mi.flags = MouseFlags(button, pressed);
            a[0].u.mi.data = MouseData(button);
            a[0].u.mi.extra = new UIntPtr(InputTag);
            uint sent = SendInput(1, a, Marshal.SizeOf(typeof(INPUT)));
            return sent == 1?null:L.Tr("ui.sendinput_rejected_mouse_input_error_code")+Marshal.GetLastWin32Error()+L.Tr("ui.check_target_application_permissions");
        }
        internal static int MouseVirtualKey(int b)
        {
            return b == 0?1:b == 1?2:b == 2?4:b == 3?5:6;
        }
        static uint MouseFlags(int b, bool pressed)
        {
            switch (b)
            {
                case 0:return pressed?2u:4u;
                case 1:return pressed?8u:16u;
                case 2:return pressed?32u:64u;
                default:return pressed?128u:256u;
            }
        }
        static uint MouseData(int b)
        {
            return b == 3?1u:b == 4?2u:0u;
        }
        [StructLayout(LayoutKind.Sequential)]struct INPUT
        {
            public uint type;
            public INPUTUNION u;

        }
        [StructLayout(LayoutKind.Explicit)]struct INPUTUNION { [FieldOffset(0)]public MOUSEINPUT mi; [FieldOffset(0)]public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)]struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]struct MOUSEINPUT
        {
            public int dx, dy;
            public uint data, flags, time;
            public UIntPtr extra;
        }
        [DllImport("user32.dll", SetLastError = true)]static extern uint SendInput(uint n, INPUT[] a, int size);
    }
}
