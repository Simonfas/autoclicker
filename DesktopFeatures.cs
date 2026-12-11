using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
namespace SfAutoClicker
{
    static class DesktopLayout
    {
        public static void Fit(Form f)
        {
            Rectangle a = Screen.FromControl(f).WorkingArea;
            if (f.MinimumSize.Height>a.Height || f.MinimumSize.Width>a.Width) f.MinimumSize = new Size(Math.Min(f.MinimumSize.Width, a.Width), Math.Min(f.MinimumSize.Height, a.Height));
            f.Size = new Size(Math.Min(f.Width, a.Width), Math.Min(f.Height, a.Height));
            f.Location = new Point(Math.Max(a.Left, Math.Min(f.Left, a.Right-f.Width)), Math.Max(a.Top, Math.Min(f.Top, a.Bottom-f.Height)));
        }
    }
    static class Integrity
    {
        static readonly int own = Read(GetCurrentProcess());
        static readonly object gate = new object();
        static uint cachedPid;
        static int cachedLevel = -1;
        static long checkedAt;
        public static bool Elevated
        {
            get
            {
                return own >= 0x3000;
            }
        }
        public static bool HigherForeground()
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            if (pid == 0 || own<0)return false;
            lock (gate)
            {
                long now = Stopwatch.GetTimestamp();
                if (pid != cachedPid || now-checkedAt>Stopwatch.Frequency)
                {
                    cachedPid = pid;
                    checkedAt = now;
                    IntPtr p = OpenProcess(0x1000, false, pid);
                    try
                    {
                        cachedLevel = p == IntPtr.Zero?-1:Read(p);
                    }
                    finally
                    {
                        if (p != IntPtr.Zero)CloseHandle(p);
                    }
                }
                return cachedLevel>own;
            }
        }
        static int Read(IntPtr process)
        {
            IntPtr token;
            if (!OpenProcessToken(process, 8, out token))return -1;
            IntPtr buffer = IntPtr.Zero;
            try
            {
                int len;
                GetTokenInformation(token, 25, IntPtr.Zero, 0, out len);
                if (len <= 0)return -1;
                buffer = Marshal.AllocHGlobal(len);
                if (!GetTokenInformation(token, 25, buffer, len, out len))return -1;
                IntPtr sid = Marshal.ReadIntPtr(buffer);
                if (sid == IntPtr.Zero || !IsValidSid(sid))return -1;
                IntPtr count = GetSidSubAuthorityCount(sid);
                if (count == IntPtr.Zero || Marshal.ReadByte(count) == 0)return -1;
                IntPtr rid = GetSidSubAuthority(sid, (uint)(Marshal.ReadByte(count)-1));
                return rid == IntPtr.Zero?-1:Marshal.ReadInt32(rid);
            }
            finally
            {
                if (buffer != IntPtr.Zero)Marshal.FreeHGlobal(buffer);
                CloseHandle(token);
            }
        }
        [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)]static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("advapi32.dll", SetLastError = true)]static extern bool OpenProcessToken(IntPtr p, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)]static extern bool GetTokenInformation(IntPtr t, int cls, IntPtr info, int size, out int needed);
        [DllImport("advapi32.dll")]static extern bool IsValidSid(IntPtr sid);
        [DllImport("advapi32.dll")]static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
        [DllImport("advapi32.dll")]static extern IntPtr GetSidSubAuthority(IntPtr sid, uint index);
    }
}
