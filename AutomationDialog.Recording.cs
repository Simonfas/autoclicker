using System; using System.Drawing; using System.Diagnostics; using System.Collections.Concurrent; using System.Collections.Generic; using System.Windows.Forms;
namespace SfAutoClicker { sealed partial class AutomationDialog {
 volatile bool recording;
 sealed class Recorded { public Point Point; public int Button; public long Time; }
 readonly ConcurrentQueue<Recorded> recorded = new ConcurrentQueue<Recorded>();
 void RecordSequence() {
  if(input==null || !input.Ready || picking || recording) { message.Text=L.Tr("ui.could_not_activate_global_mouse_input"); return; }
  Recorded ignored; while(recorded.TryDequeue(out ignored)){} bool rel=relative.Checked; string target=process.Text; IntPtr bound=IntPtr.Zero;
  if(rel && String.IsNullOrWhiteSpace(target)){message.Text=L.Tr("ui.relative_points_require_a_target_process"); return;}
  Stopwatch clock=Stopwatch.StartNew(); recording=true; pickDeadline=DateTime.UtcNow.AddSeconds(15);
  message.Text=L.Tr("ui.recording_for_15_seconds_click_in_the_target_application");
  WindowState=FormWindowState.Minimized;
  input.RecordClick=delegate(Point p,int b) { if(!recording || clock.ElapsedMilliseconds<400 || clock.ElapsedMilliseconds>=15000 || recorded.Count>=1000)return; try { recorded.Enqueue(new Recorded{Point=rel?WindowPoints.Capture(p,target,ref bound):p,Button=b,Time=clock.ElapsedMilliseconds}); } catch(InvalidOperationException){} };
  pickTimer.Start();
 }
 void FinishRecording() {
  recording=false; input.RecordClick=null; pickTimer.Stop(); WindowState=FormWindowState.Normal; Activate();
  List<Recorded> entries=new List<Recorded>(); Recorded entry; while(recorded.TryDequeue(out entry))entries.Add(entry);
  for(int i=0;i<entries.Count;i++) { var r=entries[i]; points.Items.Add(new PointConfig { X=r.Point.X,Y=r.Point.Y,ButtonOverride=r.Button+1,Count=1,DelayMs=i+1<entries.Count?(int)Math.Max(1,entries[i+1].Time-r.Time):100 }); }
  if(entries.Count>0)position.SelectedIndex=2;
  message.Text=L.Tr("ui.recorded_clicks")+entries.Count;
 }
} }