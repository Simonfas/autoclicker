using System;
using System.Runtime.InteropServices;
namespace SfAutoClicker {
 // Experimental opt-in only. One handle per scheduler worker; never shared between runs.
 internal sealed class HighResolutionWait : IDisposable {
  IntPtr handle;
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
  [DllImport("kernel32.dll", SetLastError=true)] static extern bool SetWaitableTimer(IntPtr timer,ref long due,int period,IntPtr callback,IntPtr state,bool resume);
  [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle,uint timeout);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
  internal HighResolutionWait(bool enabled) { if(enabled)try { handle=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002); } catch(EntryPointNotFoundException){} catch(DllNotFoundException){} }
  internal bool Available { get {return handle!=IntPtr.Zero;} }
  internal bool Wait(double ms) { if(!Available)return false; long due=-(long)Math.Max(1,Math.Min(15,ms)*10000); return SetWaitableTimer(handle,ref due,0,IntPtr.Zero,IntPtr.Zero,false) && WaitForSingleObject(handle,30)==0; }
  public void Dispose(){if(handle!=IntPtr.Zero){CloseHandle(handle);handle=IntPtr.Zero;}}
 }
}
