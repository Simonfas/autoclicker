using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
namespace SfAutoClicker {
 static class Cli {
  [STAThread] public static int Main(string[] args) {
   try {
    L.Select("en");
    if(args.Length==0 || args[0]=="help" || args[0]=="--help") { Console.WriteLine("SF Autoclicker CLI\nlist\nexport <name> <json-file>\nimport <json-file> [--replace]\nbenchmark <csv-file> [--live] [--highres] [--repeats N] [--seconds N]\nversion"); return 0; }
    if(args[0]=="version") { Console.WriteLine(AppRelease.VersionText); return 0; }
    if(args[0]=="benchmark-receiver" && args.Length==2) { Application.EnableVisualStyles(); Benchmark.Receive(args[1]); return 0; }
    using(var mutex=new Mutex(false,@"Local\SF.Autoclicker.SingleInstance")) {
     bool locked=false; try { try { locked=mutex.WaitOne(0); } catch(AbandonedMutexException){locked=true;} if(!locked)throw new InvalidOperationException("Close the GUI (including the tray) before accessing profiles.");
      if(args[0]=="benchmark" && args.Length>=2) { Application.EnableVisualStyles(); return Benchmark.Run(args); }
      ProfileStore store=ProfileStore.Load();
      if(args[0]=="list" && args.Length==1) { foreach(var p in store.Profiles)Console.WriteLine(p.Name); return 0; }
      if(args[0]=="export" && args.Length==3) { var p=Find(store,args[1]); if(p==null)throw new ArgumentException("Profile not found"); string path=Path.GetFullPath(args[2]); if(File.Exists(path))throw new IOException("Export destination already exists"); Disk.Save(path,p); return 0; }
      if(args[0]=="import" && (args.Length==2 || args.Length==3 && args[2]=="--replace")) { var p=Disk.Load<NamedProfile>(Path.GetFullPath(args[1])); if(p==null || p.Settings==null || String.IsNullOrWhiteSpace(p.Name) || p.Name.Length>100)throw new ArgumentException("Invalid profile"); p.Settings.Normalize(); var old=Find(store,p.Name); if(old!=null) { if(args.Length!=3)throw new ArgumentException("Profile exists; use --replace"); old.Settings=p.Settings; } else store.Profiles.Add(p); store.Save(); return 0; }
      throw new ArgumentException("Unknown command; use help");
     } finally { if(locked)mutex.ReleaseMutex(); }
    }
   } catch(Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
  }
  static NamedProfile Find(ProfileStore s,string name) { return s.Profiles.Find(delegate(NamedProfile p){return String.Equals(name,p.Name,StringComparison.OrdinalIgnoreCase);}); }
 }
}
