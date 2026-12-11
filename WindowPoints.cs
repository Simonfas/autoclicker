using System; using System.Drawing; using System.Diagnostics; using System.Runtime.InteropServices;
namespace SfAutoClicker { static class WindowPoints {
 [StructLayout(LayoutKind.Sequential)] struct P { public int X,Y; }
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref P p);
 [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr hwnd,ref P p);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(P p);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RectangleNative rect);
 [StructLayout(LayoutKind.Sequential)] struct RectangleNative { public int L,T,R,B; }
 internal static Point Capture(Point point,string target,ref IntPtr bound) {
  P p=new P{X=point.X,Y=point.Y}; IntPtr h=GetAncestor(WindowFromPoint(p),2); RectangleNative r;
  if(h==IntPtr.Zero || !ScreenToClient(h,ref p) || !GetClientRect(h,out r) || p.X<r.L || p.Y<r.T || p.X>=r.R || p.Y>=r.B)throw new InvalidOperationException("Point must be inside the target client area");
  if(bound!=IntPtr.Zero && bound!=h)throw new InvalidOperationException("Select points in the same target window");
  if(bound==IntPtr.Zero) {
   uint pid; GetWindowThreadProcessId(h,out pid); string name=target.Trim(); if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
   try { using(Process process=Process.GetProcessById((int)pid)) if(!String.Equals(process.ProcessName,name,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Point must be in the configured target process"); }
   catch(ArgumentException) {throw new InvalidOperationException("Target process disappeared");}
   bound=h;
  }
  return new Point(p.X,p.Y);
 }
 internal static string Move(int x,int y) { IntPtr h=GetForegroundWindow(); P p=new P{X=x,Y=y}; RectangleNative r; if(h==IntPtr.Zero || !GetClientRect(h,out r) || x<r.L || y<r.T || x>=r.R || y>=r.B || !ClientToScreen(h,ref p) || GetForegroundWindow()!=h)return "Relative point is outside the foreground client area"; return InputSender.MoveCursor(p.X,p.Y); }
} }