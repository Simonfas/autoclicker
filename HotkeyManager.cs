using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace SfAutoClicker
{
    // Physical input only: injected events are never used as triggers or manual motion.
    sealed class HotkeyManager : IDisposable
    {
        delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);
        readonly HookProc keyboardProc, mouseProc;
        IntPtr keyboard, mouse;
        readonly HashSet<int> held = new HashSet<int>();
        readonly object heldGate = new object();
        bool swallowLeftUp;
        readonly Thread worker;
        readonly ManualResetEvent initialized = new ManualResetEvent(false);
        uint threadId;
        volatile bool ready, disposed;
        public volatile Action<int, bool, int> Key;
        public volatile Func<int,int,bool> Suppress;
        public volatile Action<Point,int> RecordClick;
        readonly HashSet<int> suppressed = new HashSet<int>();
        public volatile Action<Point> Move;
        public volatile Func<Point, bool> Pick;
        public bool Ready
        {
            get
            {
                return ready;
            }
        }
        public int Mods
        {
            get
            {
                lock (heldGate)return (Has(17, 162, 163)?1:0)|(Has(18, 164, 165)?2:0)|(Has(16, 160, 161)?4:0);
            }
        }
        bool Has(int a, int b, int c)
        {
            return held.Contains(a) || held.Contains(b) || held.Contains(c);
        }
        public bool IsDown(int k)
        {
            lock (heldGate)return held.Contains(k);
        }
        public HotkeyManager()
        {
            keyboardProc = Keyboard;
            mouseProc = Mouse;
            worker = new Thread(Pump);
            worker.IsBackground = true;
            worker.Name = "SF physical input";
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
            if (!initialized.WaitOne(3000))Dispose();
        }
        void Pump()
        {
            try
            {
                threadId = GetCurrentThreadId();
                MSG message;
                PeekMessage(out message, IntPtr.Zero, 0, 0, 0);
                IntPtr module = GetModuleHandle(null);
                keyboard = SetWindowsHookEx(13, keyboardProc, module, 0);
                mouse = SetWindowsHookEx(14, mouseProc, module, 0);
                ready = keyboard != IntPtr.Zero && mouse != IntPtr.Zero && !disposed;
                initialized.Set();
                if (ready)while (!disposed && GetMessage(out message, IntPtr.Zero, 0, 0)>0)
                {
                    TranslateMessage(ref message);
                    DispatchMessage(ref message);
                }
            }
            catch
            {
                ready = false;
                initialized.Set();
            }
            finally
            {
                ready = false;
                if (keyboard != IntPtr.Zero)UnhookWindowsHookEx(keyboard);
                if (mouse != IntPtr.Zero)UnhookWindowsHookEx(mouse);
                keyboard = mouse = IntPtr.Zero;
                lock (heldGate)held.Clear();
            }
        }
        void Event(int key, bool down)
        {
            int mods;
            lock (heldGate)
            {
                if (down)
                {
                    if (!held.Add(key))return;
                }
                else held.Remove(key);
                mods = Mods;
            }
            Action<int, bool, int> handler = Key;
            if (handler != null)handler(key, down, mods);
        }
        IntPtr Keyboard(int n, IntPtr w, IntPtr l)
        {
            try
            {
                if (n >= 0)
                {
                    K data = (K)Marshal.PtrToStructure(l, typeof(K));
                    if ((data.flags&0x10) == 0)
                    {
                        int msg = w.ToInt32();
                        int key=(int)data.vk;
                        if (msg == 0x100 || msg == 0x104) { if(!IsDown(key)) { var rule=Suppress; if(rule!=null && rule(key,Mods))suppressed.Add(key); } Event(key,true); if(suppressed.Contains(key))return new IntPtr(1); }
                        else if (msg == 0x101 || msg == 0x105) { Event(key,false); if(suppressed.Remove(key))return new IntPtr(1); }
                    }
                }
            }
            catch
            {
            }
            return CallNextHookEx(keyboard, n, w, l);
        }
        IntPtr Mouse(int n, IntPtr w, IntPtr l)
        {
            try
            {
                if (n >= 0)
                {
                    M data = (M)Marshal.PtrToStructure(l, typeof(M));
                    if ((data.flags&1) == 0)
                    {
                        int msg = w.ToInt32();
                        Point p = new Point(data.x, data.y);
                        Action<Point> move = Move;
                        Func<Point, bool> pick = Pick;
                        if (msg == 0x200 && move != null)move(p);
                        if (msg == 0x201 && pick != null && pick(p))
                        {
                            swallowLeftUp = true;
                            return new IntPtr(1);
                        }
                        if (msg == 0x202 && swallowLeftUp)
                        {
                            swallowLeftUp = false;
                            return new IntPtr(1);
                        }
                        int k = msg == 0x207 || msg == 0x208?4:msg == 0x20B || msg == 0x20C?((data.data>>16) == 1?5:6):0;
                        var record=RecordClick;
                        if(record!=null) { int b=msg==0x201?0:msg==0x204?1:msg==0x207?2:msg==0x20B?(k==5?3:4):-1; if(b>=0)record(p,b); }
                        if (k != 0) { bool down=msg == 0x207 || msg == 0x20B; if(down && !IsDown(k)) { var rule=Suppress; if(rule!=null && rule(k,Mods))suppressed.Add(k); } Event(k,down); if(down?suppressed.Contains(k):suppressed.Remove(k))return new IntPtr(1); }
                    }
                }
            }
            catch
            {
            }
            return CallNextHookEx(mouse, n, w, l);
        }
        public void Dispose()
        {
            disposed = true;
            ready = false;
            Key = null;
            Move = null;
            Pick = null;
            Suppress = null; RecordClick = null;
            if (threadId != 0)PostThreadMessage(threadId, 0x12, IntPtr.Zero, IntPtr.Zero);
            if (worker != null && Thread.CurrentThread != worker)worker.Join(1000);
        }
        [StructLayout(LayoutKind.Sequential)]struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public UIntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int x, y;
            public uint priv;
        }
        [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")]static extern bool PeekMessage(out MSG m, IntPtr h, uint min, uint max, uint remove);
        [DllImport("user32.dll")]static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
        [DllImport("user32.dll")]static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")]static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")]static extern bool PostThreadMessage(uint id, uint msg, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)]struct K
        {
            public uint vk, scan, flags, time;
            public UIntPtr extra;
        }
        [StructLayout(LayoutKind.Sequential)]struct M
        {
            public int x, y;
            public uint data, flags, time;
            public UIntPtr extra;
        }
        [DllImport("user32.dll", SetLastError = true)]static extern IntPtr SetWindowsHookEx(int type, HookProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]static extern IntPtr GetModuleHandle(string name);
    }
}
