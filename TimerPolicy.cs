using System; using System.Runtime.InteropServices;
namespace SfAutoClicker { static class TimerPolicy {
 internal static bool OptOut=true; internal static bool Applied;
 [StructLayout(LayoutKind.Sequential)] struct State { public uint Version,ControlMask,StateMask; }
 [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll", SetLastError=true)] static extern bool SetProcessInformation(IntPtr process,int cls,ref State state,uint size);
 internal static void Set(bool active) { if(active && !OptOut)return; if(!active && !Applied)return; try { State s=new State {Version=1,ControlMask=active?4u:0u,StateMask=0}; bool ok=SetProcessInformation(GetCurrentProcess(),4,ref s,12); if(active)Applied=ok; else if(ok)Applied=false; } catch(EntryPointNotFoundException){} catch(DllNotFoundException){} }
} }