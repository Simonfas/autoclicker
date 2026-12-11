using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace SfAutoClicker {
 static class Benchmark {
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  static string F(double n){return n.ToString("0.000",CultureInfo.InvariantCulture);}
  static int Option(string[] a,string name,int fallback) { int i=Array.IndexOf(a,name); return i<0?fallback:Int32.Parse(a[i+1],CultureInfo.InvariantCulture); }
  internal static int Run(string[] args) {
   int repeats=Option(args,"--repeats",3), seconds=Option(args,"--seconds",10); bool live=Array.IndexOf(args,"--live")>=0, highres=Array.IndexOf(args,"--highres")>=0;
   if(repeats<1 || repeats>10 || seconds<5 || seconds>120)throw new ArgumentException("Repeats 1-10, seconds 5-120");
   string path=Path.GetFullPath(args[1]); if(File.Exists(path))throw new IOException("CSV already exists");
   string intervalsDir=path+".intervals"; if(Directory.Exists(intervalsDir))throw new IOException("Interval output already exists"); Directory.CreateDirectory(intervalsDir);
   int exit=0; using(var form=new Form{Text="SF Benchmark (Escape to abort)",Size=new Size(370,140),StartPosition=FormStartPosition.Manual,Location=new Point(20,20)}) {
    var label=new Label{Dock=DockStyle.Fill,Text="Benchmark running. Do not touch the mouse during live tests.",TextAlign=ContentAlignment.MiddleCenter}; form.Controls.Add(label);
    var cancelEvent=new ManualResetEvent(false); bool finished=false; form.FormClosing+=delegate(object s,FormClosingEventArgs e){if(!finished){cancelEvent.Set();e.Cancel=true;}};
    form.Shown+=delegate { var worker=new Thread(delegate(){try {
     using(var writer=new StreamWriter(path,false)) { writer.WriteLine("version,os,logical_cpus,mode,target_cps,window,optout_requested,optout_applied,repeat,elapsed_seconds,completed,received,actual_cps,deviation_pct,cpu_core_pct,cpu_total_pct,skipped,error,highres_requested,highres_used,p50_interval_ms,p95_interval_ms,p99_interval_ms,max_interval_ms,p99_abs_error_ms,max_abs_error_ms,lost_events,unexpected_events"); writer.Flush();
      foreach(int cps in new[]{10,100,500,1000}) foreach(bool minimized in new[]{false,true}) foreach(bool optout in new[]{false,true}) for(int run=1;run<=repeats;run++) {
       if(cancelEvent.WaitOne(0) || (GetAsyncKeyState(27)&0x8000)!=0)throw new OperationCanceledException();
       form.Invoke((Action)delegate{form.WindowState=minimized?FormWindowState.Minimized:FormWindowState.Normal; label.Text="Target "+cps+" CPS / "+(minimized?"minimized":"visible");});
       Thread.Sleep(500); TimerPolicy.OptOut=optout; string folder=null; Process sink=null; IntPtr hwnd=IntPtr.Zero; Point previous=Cursor.Position;
       try {
        if(live) {
         folder=Path.Combine(Path.GetTempPath(),"sf-bench-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
         sink=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"benchmark-receiver \""+folder+"\""){UseShellExecute=false,CreateNoWindow=true});
         string ready=Path.Combine(folder,"ready.txt"); var deadline=Stopwatch.StartNew(); while(!File.Exists(ready)&&deadline.ElapsedMilliseconds<8000&&!cancelEvent.WaitOne(0))Thread.Sleep(30);
         string[] parts=File.ReadAllText(ready).Split(','); hwnd=new IntPtr(Int64.Parse(parts[0])); SetForegroundWindow(hwnd); Thread.Sleep(300);
         if(GetForegroundWindow()!=hwnd)throw new InvalidOperationException("Benchmark receiver did not get focus; no input sent");
         Cursor.Position=new Point(Int32.Parse(parts[1]),Int32.Parse(parts[2]));
        }
        var stamps=new List<long>(); Func<int,string> sender=live?(Func<int,string>)InputSender.SendMouseClick:delegate(int b){stamps.Add(Stopwatch.GetTimestamp());return null;};
        var engine=new ClickEngine(sender); engine.ExperimentalHighResolutionWait=highres; engine.Configure(1000.0/cps,0,0,false,0,seconds,false);
        engine.ConfigureOptions(new ClickEngine.RunOptions { Safety=delegate { if(cancelEvent.WaitOne(0) || (GetAsyncKeyState(27)&0x8000)!=0)return "Aborted"; if(live && (GetForegroundWindow()!=hwnd || GetAncestor(WindowFromPoint(Cursor.Position),2)!=hwnd))return "Receiver lost focus or cursor"; return null; } });
        TimeSpan cpu0; using(var p=Process.GetCurrentProcess())cpu0=p.TotalProcessorTime;
        engine.Start(); bool applied=TimerPolicy.Applied; ClickEngine.Status status;
        try { do { Thread.Sleep(50); status=engine.GetStatus(); }while(status.Running); } finally {engine.Stop();}
        double cpu; using(var p=Process.GetCurrentProcess())cpu=(p.TotalProcessorTime-cpu0).TotalSeconds;
        long received=-1; if(live) { Thread.Sleep(500); File.WriteAllText(Path.Combine(folder,"stop.txt"),"stop"); if(!sink.WaitForExit(5000))throw new IOException("Receiver did not exit"); received=Int64.Parse(File.ReadAllText(Path.Combine(folder,"count.txt"))); foreach(string line in File.ReadAllLines(Path.Combine(folder,"timestamps.txt")))stamps.Add(Int64.Parse(line,CultureInfo.InvariantCulture)); }
        double elapsed=Math.Max(0.001,status.Seconds), actual=(live?received:status.Clicks)/elapsed, core=100*cpu/elapsed;
        string error=status.Reason??""; error=error.Replace("\"","\"\"");
        string name=cps+"-"+(minimized?"minimized":"visible")+"-"+(optout?"on":"off")+"-"+run+".csv"; string stats=BenchmarkIntervals.Summary(stamps,cps,Path.Combine(intervalsDir,name));
        writer.WriteLine(String.Join(",",new[]{AppRelease.VersionText,"\""+Environment.OSVersion.VersionString+"\"",Environment.ProcessorCount.ToString(),live?"sendinput":"scheduler",cps.ToString(),minimized?"minimized":"visible",optout.ToString(),applied.ToString(),run.ToString(),F(elapsed),status.Clicks.ToString(),live?received.ToString():"",F(actual),F(100*(actual/cps-1)),F(core),F(core/Environment.ProcessorCount),status.Skipped.ToString(),"\""+error+"\"",highres.ToString(),engine.HighResolutionWaitUsed.ToString(),stats,live?Math.Max(0,status.Clicks-received).ToString(CultureInfo.InvariantCulture):"",live?Math.Max(0,received-status.Clicks).ToString(CultureInfo.InvariantCulture):""})); writer.Flush();
        Console.WriteLine(cps+" CPS / "+(minimized?"minimized":"visible")+" / optout="+optout+": "+F(actual));
        if(status.Error || elapsed<seconds-0.1 || (live && stamps.Count!=received))throw new InvalidOperationException("Benchmark stopped early: "+status.Reason);
       } finally { if(sink!=null){try{if(!sink.HasExited){File.WriteAllText(Path.Combine(folder,"stop.txt"),"stop"); if(!sink.WaitForExit(2000))sink.Kill();}}finally{sink.Dispose();}} if(folder!=null){try{Directory.Delete(folder,true);}catch(IOException){} } if(live)Cursor.Position=previous; }
      }
     }
    } catch(Exception ex){Console.Error.WriteLine(ex.Message); exit=1;} finally {TimerPolicy.OptOut=true; if(!form.IsDisposed)try{form.BeginInvoke((Action)delegate{finished=true;form.Close();});}catch(InvalidOperationException){} } }); worker.IsBackground=false; worker.Start(); };
    Application.Run(form);
    cancelEvent.Dispose();
   } return exit;
  }
  sealed class Receiver:Form {
   long count; readonly List<long> stamps=new List<long>(); readonly string directory; readonly System.Windows.Forms.Timer timer;
   internal Receiver(string dir) { directory=dir; Text="SF Benchmark receiver — safe click area"; StartPosition=FormStartPosition.CenterScreen; ClientSize=new Size(420,240); TopMost=true; BackColor=Color.DarkSlateGray; ForeColor=Color.White; DoubleBuffered=true;
    timer=new System.Windows.Forms.Timer{Interval=100}; timer.Tick+=delegate{if(File.Exists(Path.Combine(directory,"stop.txt")))Close();};
    Shown+=delegate { Activate(); Point p=PointToScreen(new Point(ClientSize.Width/2,ClientSize.Height/2)); File.WriteAllText(Path.Combine(directory,"ready.tmp"),Handle.ToInt64()+","+p.X+","+p.Y); File.Move(Path.Combine(directory,"ready.tmp"),Path.Combine(directory,"ready.txt")); timer.Start();};
    FormClosed+=delegate {timer.Dispose();using(var writer=new StreamWriter(Path.Combine(directory,"timestamps.txt")))foreach(long stamp in stamps)writer.WriteLine(stamp.ToString(CultureInfo.InvariantCulture));File.WriteAllText(Path.Combine(directory,"count.txt"),count.ToString(CultureInfo.InvariantCulture));};
   }
   protected override void WndProc(ref Message m){if(m.Msg==0x202 && GetMessageExtraInfo().ToInt64()==InputSender.InputTag){stamps.Add(Stopwatch.GetTimestamp());count++;} base.WndProc(ref m);}
   protected override void OnPaint(PaintEventArgs e){base.OnPaint(e); TextRenderer.DrawText(e.Graphics,"Dedicated benchmark click receiver",Font,ClientRectangle,ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
  }
  internal static void Receive(string dir){Application.Run(new Receiver(dir));}
 }
}
