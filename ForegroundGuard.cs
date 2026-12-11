using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SfAutoClicker
{
    sealed class ForegroundGuard
    {
        readonly string name;
        readonly bool bindWindow;
        IntPtr boundWindow;
        uint lastPid;
        bool lastAllowed;
        public ForegroundGuard(string target, bool bindWindow=false)
        {
            this.bindWindow=bindWindow;
            name = target.Trim();
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))name = name.Substring(0, name.Length-4);
        }
        public bool Allowed()
        {
            IntPtr h = GetForegroundWindow();
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            if (pid == 0)return false;
            if (pid == lastPid)return CheckWindow(h,lastAllowed);
            lastPid = pid;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))lastAllowed = String.Equals(p.ProcessName, name, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                lastAllowed = false;
            }
            return CheckWindow(h,lastAllowed);
        }
        bool CheckWindow(IntPtr hwnd,bool allowed) { if(!allowed)return false; if(!bindWindow)return true; if(boundWindow==IntPtr.Zero)boundWindow=hwnd; return boundWindow==hwnd; }
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    }
}
