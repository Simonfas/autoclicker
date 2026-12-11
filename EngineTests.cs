using System;
using System.Threading;
using SfAutoClicker;
internal static class EngineTests
{
    static void Assert(bool ok, string name)
    {
        if (!ok)throw new Exception(name);
        Console.WriteLine("PASS: "+name);
    }
    static ClickEngine.Status WaitStopped(ClickEngine e, int timeout)
    {
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
        ClickEngine.Status s = e.GetStatus();
        while (s.Running && w.ElapsedMilliseconds<timeout)
        {
            Thread.Sleep(10);
            s = e.GetStatus();
        }
        if (s.Running)
        {
            e.Stop();
            throw new Exception("Timeout");
        }
        return s;
    }
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            L.Select("da");
            if (Array.IndexOf(args, "--ui") >= 0)
            {
                TestProfileDialog();
                TestThemeControls();
                return 0;
            }
            TestNewAutomation();
            TestFoundation();
            Version releaseVersion = new Version(AppRelease.VersionText);
            Assert(AppRelease.IsNewer("v" + releaseVersion.Major + "." + releaseVersion.Minor + "." + (releaseVersion.Build + 1)), "Newer stable release");
            Assert(!AppRelease.IsNewer(AppRelease.VersionText) && !AppRelease.IsNewer("0.0.0"), "Same or older release");
            Assert(!AppRelease.IsNewer("v2.0.0-beta") && !AppRelease.IsNewer("invalid"), "Reject prerelease and malformed version");
            Assert(AppRelease.ValidRepository("owner/sf-autoclicker") && !AppRelease.ValidRepository("https://example.com/a") && !AppRelease.ValidRepository("owner/.."), "Validate update repository");
            Assert(AppRelease.ReleasesUrl("owner/repo") == "https://github.com/owner/repo/releases/latest", "Fixed release host");
            // Verify that the compiler-warning fix preserves the GitHub JSON contract.
            var releaseSerializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(AppRelease.Release));
            using (var json = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"tag_name\":\"v2.0.0\",\"draft\":true,\"prerelease\":true}")))
            {
                var release = (AppRelease.Release)releaseSerializer.ReadObject(json);
                Assert(release.Tag == "v2.0.0" && release.Draft && release.Prerelease, "GitHub release JSON properties preserve metadata");
            }
            int calls = 0, lastButton = -1;
            ClickEngine e = new ClickEngine(delegate(int button)
            {
                Interlocked.Increment(ref calls);
                lastButton = button;
                return null;
            });
            e.Configure(10, 0, 1, true, 3, 0, false);
            e.Start();
            ClickEngine.Status s = WaitStopped(e, 3000);
            Assert(s.Clicks == 3 && calls == 3 && lastButton == 1, "Exact odd click limit in double-click mode / right click");
            e.Start();
            s = WaitStopped(e, 3000);
            Assert(s.Clicks == 3 && calls == 6, "Click limit resets on new run");
            e.Configure(15, 0, 0, false, 0, 0, false);
            e.Start();
            Thread.Sleep(120);
            e.Stop();
            int stopped = calls;
            Thread.Sleep(100);
            Assert(calls == stopped && !e.GetStatus().Running, "No clicks after stop");
            e.Configure(20000, 0, 0, false, 0, 0.12, false);
            e.Start();
            s = WaitStopped(e, 3000);
            Assert(s.Clicks == 1 && s.Reason == "Varighedsgrænse nået", "Duration limit with long interval");
            e.Configure(20000, 0, 0, false, 0, 0, false);
            e.Start();
            Thread.Sleep(100);
            e.Configure(15, 0, 0, false, 4, 0, true);
            s = WaitStopped(e, 3000);
            Assert(s.Clicks == 4, "Rescheduling long interval while running");
            ClickEngine failed = new ClickEngine(delegate(int button)
            {
                return "test error";
            });
            failed.Start();
            s = WaitStopped(failed, 3000);
            Assert(s.Error && s.Clicks == 0 && s.Reason == "test error", "Failed injection not counted");
            for (int i = 0; i<20; i++)
            {
                e.Configure(10, 0, 0, true, 0, 0, false);
                e.Start();
                e.Stop();
            }
            stopped = calls;
            Thread.Sleep(100);
            Assert(calls == stopped, "Stale timers cannot restart after rapid start/stop");
            int presses = 0, releases = 0, heldButton = -1, releasedButton = -1;
            ManualResetEvent pressed = new ManualResetEvent(false);
            ClickEngine h = new ClickEngine(delegate(int b)
            {
                throw new Exception("Unexpected instant click");
            }, delegate(int b, bool isDown)
            {
                if (isDown)
                {
                    heldButton = b;
                    Interlocked.Increment(ref presses);
                    pressed.Set();
                }
                else
                {
                    releasedButton = b;
                    Interlocked.Increment(ref releases);
                }
                return null;
            });
            h.Configure(10, 0, 1, true, 1, 0, false, true, 25);
            h.Start();
            Assert(pressed.WaitOne(2000), "Hold starts");
            Thread.Sleep(100);
            Assert(h.GetStatus().Running && h.GetStatus().ButtonDown && presses == 1 && releases == 0, "Continuous hold is one down event, ignores click limit and double click");
            h.Stop();
            Assert(!h.GetStatus().ButtonDown && releases == 1 && heldButton == 1 && releasedButton == 1, "Stop releases the correct mouse button");
            pressed.Reset();
            h.Configure(100, 0, 0, false, 0, 0.2, false, true, 25);
            h.Start();
            Assert(pressed.WaitOne(2000), "Timed hold starts");
            s = WaitStopped(h, 3000);
            Assert(!s.ButtonDown && releases == 2 && releasedButton == 0 && s.Reason == "Varighedsgrænse nået", "Duration releases held left button");
            pressed.Reset();
            h.Configure(100, 0, 0, false, 2, 0, false, false, 25);
            h.Start();
            s = WaitStopped(h, 3000);
            Assert(s.Clicks == 2 && presses == 4 && releases == 4 && !s.ButtonDown, "Timed clicks deliver individual down and up events");
            pressed.Reset();
            h.Configure(5000, 0, 1, false, 0, 0, false, false, 2000);
            h.Start();
            Assert(pressed.WaitOne(2000), "Long press starts");
            h.Stop();
            Assert(!h.GetStatus().ButtonDown && releases == 5 && releasedButton == 1, "Stop releases a partially completed click");
            pressed.Reset();
            h.Configure(10, 0, 0, false, 0, 0, false, true, 0);
            h.Start();
            Assert(pressed.WaitOne(2000), "Hold starts before mode switch");
            h.Configure(10, 0, 0, false, 0, 0, false, false, 25);
            Assert(!h.GetStatus().Running && !h.GetStatus().ButtonDown && releases == 6, "Changing action releases held mouse button");
            pressed.Dispose();
            // Fractional period and high CPS: exact limit even after scheduler catch-up.
            int fastCalls = 0;
            ClickEngine fast = new ClickEngine(delegate(int b)
            {
                Interlocked.Increment(ref fastCalls);
                return null;
            });
            fast.Configure(1.25, 0, 0, false, 257, 0, false);
            fast.Start();
            s = WaitStopped(fast, 8000);
            Assert(s.Clicks == 257 && fastCalls == 257 && Math.Abs(s.TargetCps-800)<0.001, "Fractional interval, high CPS and exact burst limit");
            fast.Configure(10, 0, 0, false, 0, 0, false);
            fast.Start();
            Thread.Sleep(2400);
            s = fast.GetStatus();
            fast.Stop();
            Assert(s.ActualCps>0 && s.TargetCps == 100 && s.Clicks>0, "Rolling CPS uses completed events");
            Console.WriteLine("Measured scheduler throughput (100 CPS target): "+s.ActualCps.ToString("0.0"));
            // Fake sender adds work; absolute scheduling should not add it to every interval.
            ClickEngine drift = new ClickEngine(delegate(int b)
            {
                var w = System.Diagnostics.Stopwatch.StartNew();
                while (w.Elapsed.TotalMilliseconds<5)Thread.SpinWait(20);
                return null;
            });
            drift.Configure(20, 0, 0, false, 51, 0, false);
            drift.Start();
            s = WaitStopped(drift, 6000);
            Assert(s.Clicks == 51 && s.Seconds >= 0.95 && s.Seconds <= 1.20, "Absolute scheduler does not accumulate 5 ms sender work per click");
            Console.WriteLine("Elapsed for 51 clicks, 20 ms period + 5 ms sender (ideal ~1.005s): "+s.Seconds.ToString("0.000"));
            Random rng = new Random(12345);
            double sum = 0, squares = 0;
            int central = 0;
            for (int i = 0; i<20000; i++)
            {
                double d = ClickEngine.GaussianDelay(rng, 100, 30);
                if (d<70 || d>130)throw new Exception("Gaussian bounds");
                sum += d;
                squares += (d-100)*(d-100);
                if (Math.Abs(d-100) <= 10)central++;
            }
            Assert(Math.Abs(sum/20000-100)<0.5 && Math.Sqrt(squares/20000)>9 && Math.Sqrt(squares/20000)<11 && central>12500 && central<15000, "Gaussian jitter distribution, mean and bounds");
            Assert(ClickEngine.GaussianDelay(rng, 1.25, 0) == 1.25, "No jitter preserves fractional interval");
            var sequence = new System.Collections.Generic.List<string>();
            var sequencer = new ClickEngine(delegate(int b)
            {
                sequence.Add("click"+b);
                return null;
            });
            sequencer.ConfigureOptions(new ClickEngine.RunOptions
            {
                Sequence = true, Points = new[]
                {
                    new ClickEngine.PointStep(10, 20, 15), new ClickEngine.PointStep(-5, 25, 30)
                }, Move = delegate(int x, int y)
                {
                    sequence.Add(x+","+y);
                    return null;
                }
            });
            sequencer.Configure(100, 0, 4, false, 3, 0, false);
            sequencer.Start();
            s = WaitStopped(sequencer, 3000);
            Assert(s.Clicks == 3 && String.Join(";", sequence.ToArray()) == "10,20;click4;-5,25;click4;10,20;click4", "Point sequence loops in order with X2 input");
            int offsetMoves = 0;
            sequencer.ConfigureOptions(new ClickEngine.RunOptions
            {
                Offset = 3, Points = new[]
                {
                    new ClickEngine.PointStep(40, -20, 1)
                }, Move = delegate(int x, int y)
                {
                    if (Math.Abs(x-40)>3 || Math.Abs(y+20)>3)return "Offset outside bounds";
                    offsetMoves++;
                    return null;
                }
            });
            sequencer.Configure(10, 0, 2, false, 12, 0, false);
            sequencer.Start();
            s = WaitStopped(sequencer, 3000);
            Assert(!s.Error && offsetMoves == 12 && s.Clicks == 12, "Fixed point offsets are bounded");
            int cycleDown = 0, cycleUp = 0;
            var cycleEngine = new ClickEngine(delegate(int b)
            {
                return "Unexpected click";
            }, delegate(int b, bool down)
            {
                if (b != 3)return "Wrong button";
                if (down)cycleDown++;
                else cycleUp++;
                return null;
            });
            cycleEngine.ConfigureOptions(new ClickEngine.RunOptions
            {
                Cycle = true, HoldMs = 30, RestMs = 25
            });
            cycleEngine.Configure(10, 0, 3, false, 3, 0, false, true, 0);
            cycleEngine.Start();
            s = WaitStopped(cycleEngine, 3000);
            Assert(!s.Error && cycleDown == 3 && cycleUp == 3 && s.Clicks == 3 && !s.ButtonDown && s.Seconds >= 0.13, "Three X1 hold/release cycles and exact count");
            int allowed = 1;
            string stopReason = null;
            int pressedCount = 0, releasedCount = 0;
            var guarded = new ClickEngine(delegate(int b)
            {
                return "Unexpected click";
            }, delegate(int b, bool down)
            {
                if (down)Interlocked.Increment(ref pressedCount);
                else Interlocked.Increment(ref releasedCount);
                return null;
            });
            guarded.ConfigureOptions(new ClickEngine.RunOptions
            {
                Allowed = delegate
                {
                    return Interlocked.CompareExchange(ref allowed, 0, 0) == 1;
                }, Safety = delegate
                {
                    return Interlocked.CompareExchange(ref stopReason, null, null);
                }
            });
            guarded.Configure(100, 0, 2, false, 0, 0, false, true, 0);
            guarded.Start();
            Thread.Sleep(100);
            Assert(guarded.GetStatus().ButtonDown, "Foreground hold starts");
            Interlocked.Exchange(ref allowed, 0);
            Thread.Sleep(100);
            s = guarded.GetStatus();
            Assert(s.Paused && !s.ButtonDown && releasedCount == 1, "Focus loss pauses and releases mouse");
            Thread.Sleep(100);
            Assert(pressedCount == 1, "No clicks in wrong foreground process");
            Interlocked.Exchange(ref allowed, 1);
            Thread.Sleep(100);
            Assert(guarded.GetStatus().ButtonDown && pressedCount == 2, "Focus return resumes hold");
            Interlocked.Exchange(ref stopReason, "Test emergency stop");
            s = WaitStopped(guarded, 3000);
            Assert(!s.ButtonDown && releasedCount == 2 && s.Reason == "Test emergency stop", "Emergency stop releases held mouse");
            Settings settings = new Settings
            {
                Button = 4, PositionMode = 2, Offset = 3, Start = new HotkeyConfig
                {
                    Key = 5, Mods = 1
                }, ProcessName = "notepad", Interval = 1.25m
            };
            settings.Points.Add(new PointConfig
            {
                X = -125, Y = 80, DelayMs = 333
            });
            Settings copy = ProfileStore.Clone(settings);
            Assert(copy.Start.Key == 5 && copy.Start.Mods == 1 && copy.Points.Count == 1 && copy.Points[0].X == -125 && copy.Points[0].DelayMs == 333 && copy.Interval == 1.25m && copy.ProcessName == "notepad" && copy.Button == 4, "Profile JSON round-trip preserves settings and sequence");
            copy.Points[0].X = 9;
            Assert(settings.Points[0].X == -125, "Profile snapshots are independent");
            Settings quickCopy = settings.Copy();
            quickCopy.Start.Key = 120;
            quickCopy.Points[0].X = 900;
            Assert(settings.Start.Key == 5 && settings.Points[0].X == -125, "Fast profile snapshot does not share hotkeys or points");
            Assert(settings.Start.Matches(5, 1) && !settings.Start.Matches(5, 0) && !settings.Start.Matches(5, 3), "Physical trigger requires configured modifiers");
            var stats = new SessionStats();
            stats.Sessions.Add(new SessionEntry
            {
                StartedUtc = DateTime.UtcNow, Seconds = 120, Clicks = 42, Profile = "=formula", Mode = "click"
            });
            stats.Sessions.Add(new SessionEntry
            {
                StartedUtc = DateTime.UtcNow, Seconds = 360, Clicks = 0, Cycles = 4, Mode = "cycle"
            });
            var roundtrip = ProfileStore.Clone(stats);
            Assert(roundtrip.Total == 42 && roundtrip.Longest == 360 && roundtrip.Sessions[1].Cycles == 4, "Session JSON totals and separate cycle counts");
            Assert(SessionStats.Cell("=1+1") == "\"'=1+1\"" && SessionStats.Cell("a,b") == "\"a,b\"" && SessionStats.Cell("a\"b") == "\"a\"\"b\"", "CSV quoting and spreadsheet formula protection");
            string csv = System.IO.Path.GetTempFileName();
            try
            {
                stats.Export(csv);
                string content = System.IO.File.ReadAllText(csv);
                Assert(content.Contains("started_utc,seconds,clicks,cycles,profile,mode,reason") && content.Contains("'=formula"), "CSV session export");
            }
            finally
            {
                System.IO.File.Delete(csv);
            }
            L.Select("en");
            Assert(L.Tr("PROFILER") == "PROFILES" && L.Tr("not translated") == "not translated", "English localization and fallback");
            L.Select("da");
            TestLifecycle();
            TestLongDrift();
            TestConfigureRace();
            TestProfileFiles();
            TestOptionsSnapshot();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
    static void TestLifecycle()
    {
        var fsm = new RunStateMachine();
        Assert(fsm.State == RunState.Idle && !fsm.IsActive, "Initial state is Idle");
        Assert(fsm.Schedule() && fsm.State == RunState.Scheduled && !fsm.Schedule() && !fsm.Start(false), "Scheduled cannot be scheduled or started twice");
        Assert(fsm.CancelSchedule() && fsm.State == RunState.Idle && !fsm.CancelSchedule(), "Cancel schedule is idempotent");
        Assert(fsm.Start(false) && fsm.State == RunState.Running && !fsm.Start(true) && !fsm.Schedule() && !fsm.CancelSchedule(), "Running cannot transition to a duplicate run");
        Assert(fsm.Finish() && !fsm.Finish() && fsm.State == RunState.Idle, "Finish occurs once per session");
        Assert(fsm.Start(true) && fsm.State == RunState.Hold && fsm.IsActive && fsm.Finish() && !fsm.IsActive, "Hold trigger releases to Idle");
    }
    static void TestFoundation()
    {
        string dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"sf-foundation-"+Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        try {
            Assert(DesktopSettings.FolderFor(dir,dir)==System.IO.Path.Combine(dir,"SF Autoclicker"),"Installed storage path");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir,"portable.flag"),"");
            Assert(DesktopSettings.FolderFor(dir,dir)==System.IO.Path.Combine(dir,"data"),"Portable storage path");
            string path=System.IO.Path.Combine(dir,"profiles.json");
            System.IO.File.WriteAllText(path,"{\"Last\":{\"Interval\":20,\"Press\":25},\"Profiles\":[],\"Active\":\"\"}");
            var legacy=ProfileStore.Load(path); Assert(legacy.SchemaVersion==1 && legacy.Last.Press==25 && legacy.Last.Interval==20,"Legacy 1.0.4 profile migration preserves rate and press");
            System.IO.File.WriteAllText(path,"{\"Last\":{\"Interval\":10,\"Press\":0,\"AutoKey\":65,\"RelativePoints\":true,\"Points\":[{\"X\":10,\"Y\":20,\"DelayMs\":5,\"Count\":3,\"ButtonOverride\":2}]},\"Profiles\":[]}");
            var modern=ProfileStore.Load(path); Assert(modern.Last.AutoKey==65 && modern.Last.RelativePoints && modern.Last.Points[0].Count==3,"Legacy 1.1.0 profile migration preserves extended fields");
            modern.Save(path); Assert(ProfileStore.Load(path).SchemaVersion==1,"Profile schema persisted");
            System.IO.File.WriteAllText(path,"{\"SchemaVersion\":999}");
            bool rejected=false; try{ProfileStore.Load(path);}catch(System.Runtime.Serialization.SerializationException){rejected=true;}
            Assert(rejected && System.IO.File.ReadAllText(path).Contains("999"),"Future schema rejected without replacing from backup");
            Assert(BenchmarkIntervals.Quantile(new double[]{1,2,3,4},0.99)==4 && Double.IsNaN(BenchmarkIntervals.Quantile(new double[0],0.99)),"Benchmark percentile calculation");
            L.Select("da"); Assert(L.Tr("input.keyboard_failed")=="Tastaturinput mislykkedes","Danish keyboard error translation");
            L.Select("en"); Assert(L.Tr("input.keyboard_failed")=="Keyboard injection failed","English keyboard error translation"); L.Select("da");
        } finally {System.IO.Directory.Delete(dir,true);}
    }
    static void TestNewAutomation()
    {
        Assert(new Settings().Press==0 && new DesktopSettings().Language=="en", "New profiles use instant press and English desktop default");
        var sequence=new Settings { PositionMode=2, RelativePoints=true, ProcessName="notepad", SwallowHotkeys=true };
        sequence.Points.Add(new PointConfig { X=10,Y=20,DelayMs=3,Count=2,ButtonOverride=2,Variation=10 });
        var clone=ProfileStore.Clone(sequence); clone.Normalize();
        Assert(clone.RelativePoints && clone.SwallowHotkeys && clone.Points[0].Count==2 && clone.Points[0].ButtonOverride==2 && clone.Points[0].Variation==10, "Extended profile round-trip");
        var copy=clone.Copy(); copy.Points[0].Count=9; Assert(clone.Points[0].Count==2,"Extended point snapshot is independent");
        var seen=new System.Collections.Generic.List<int>();
        var engine=new ClickEngine(delegate(int button){seen.Add(button);return null;});
        engine.Configure(5,0,0,false,3,0,false);
        engine.ConfigureOptions(new ClickEngine.RunOptions { Sequence=true, Points=new[]{new ClickEngine.PointStep(1,2,3){ButtonOverride=2,Count=2},new ClickEngine.PointStep(2,3,3){ButtonOverride=5,Count=1}} });
        engine.Start(); var result=WaitStopped(engine,3000);
        Assert(result.Clicks==3 && seen.Count==3 && seen[0]==1 && seen[1]==1 && seen[2]==4,"Sequence respects per-step button and count");
        seen.Clear(); engine.ConfigureOptions(null); var key=new Settings{ AutoKey=65,Interval=5,Limit=3 }; key.Normalize(); engine.Configure(key,false); engine.Start(); result=WaitStopped(engine,3000);
        Assert(result.Clicks==3 && seen.Count==3 && seen[0]==321 && seen[2]==321,"Keyboard automation dispatches encoded key");
        int down=0,up=0; var held=new ClickEngine(delegate(int button){return null;},delegate(int code,bool pressed){if(code==321){if(pressed)System.Threading.Interlocked.Increment(ref down);else System.Threading.Interlocked.Increment(ref up);}return null;});
        key.Hold=true; key.Limit=0; key.Duration=0.1m; held.Configure(key,false); held.Start(); result=WaitStopped(held,3000); Assert(down==1 && up==1 && !result.ButtonDown,"Keyboard hold releases on duration stop");
        L.Select("en"); Assert(L.Tr("ui.profiles")=="PROFILES","Stable English locale key"); L.Select("da");
    }
    static void TestLongDrift()
    {
        const int count = 501;
        int calls = 0;
        var engine = new ClickEngine(delegate(int button)
        {
            var busy = System.Diagnostics.Stopwatch.StartNew();
            while (busy.Elapsed.TotalMilliseconds < 4) Thread.SpinWait(20);
            Interlocked.Increment(ref calls);
            return null;
        });
        engine.Configure(20, 0, 0, false, count, 0, false);
        try
        {
            engine.Start();
            ClickEngine.Status result = WaitStopped(engine, 18000);
            // 500 absolute 20 ms slots + final 4 ms of sender work. Allow for CI scheduling noise.
            double ideal = 10.004;
            double drift = result.Seconds - ideal;
            Console.WriteLine("10 s drift: " + (drift * 1000).ToString("0.0") + " ms; skipped: " + result.Skipped);
            Assert(result.Clicks == count && calls == count && !result.Error, "10-second run completes every requested click");
            Assert(drift >= -0.10 && drift <= 0.75, "10-second drift stays below 750 ms (relative scheduling would add ~2 s)");
        }
        finally
        {
            engine.Stop();
        }
    }
    static void TestConfigureRace()
    {
        int downs = 0, ups = 0, invalid = 0, held = -1;
        var engine = new ClickEngine(delegate(int b)
        {
            return null;
        }, delegate(int b, bool down)
        {
            if (down)
            {
                if (held != -1) Interlocked.Increment(ref invalid);
                held = b;
                Interlocked.Increment(ref downs);
            }
            else
            {
                if (held != b) Interlocked.Increment(ref invalid);
                held = -1;
                Interlocked.Increment(ref ups);
            }
            return null;
        });
        Exception failure = null;
        using (var entered = new ManualResetEvent(false))
        {
            engine.Configure(8, 0, 1, false, 0, 0, false, false, 3);
            engine.Start();
            Assert(SpinWait.SpinUntil(delegate { return Interlocked.CompareExchange(ref downs, 0, 0) > 0; }, 2000), "Initial timed press begins before race");
            Thread modifier = new Thread(delegate()
            {
                try
                {
                    entered.Set();
                    for (int i = 0; i < 160; i++)
                    {
                        var settings = new Settings
                        {
                            Interval = 8 + i % 4, Button = 1, Press = 2 + i % 3, Jitter = i % 5
                        };
                        engine.Configure(settings, i % 2 == 0);
                        Thread.Sleep(2);
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            modifier.IsBackground = true;
            modifier.Start();
            try
            {
                Assert(entered.WaitOne(2000), "Configure worker started");
                for (int i = 0; i < 15; i++)
                {
                    engine.GetStatus();
                    Thread.Sleep(10);
                    if (i % 3 == 0)
                    {
                        engine.Stop();
                        engine.Start();
                    }
                }
                Assert(modifier.Join(5000) && failure == null, "Concurrent Configure/Start/Stop finishes without deadlock");
            }
            finally
            {
                engine.Stop();
            }
            int finished = downs + ups;
            Thread.Sleep(80);
            Assert(downs > 0 && downs == ups && invalid == 0 && held == -1 && !engine.GetStatus().ButtonDown, "Concurrent reconfiguration leaves matching down/up events");
            Assert(finished == downs + ups && !engine.GetStatus().Running, "No stale worker events after final stop");
        }
    }
    // Optional interactive Windows regression test; no global hooks or actual clicks.
    static void TestProfileDialog()
    {
        System.Windows.Forms.Application.EnableVisualStyles();
        System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        var store = new ProfileStore();
        using (var dialog = new ProfileDialog(store))
        {
            Assert(dialog.SelectedProfile == null && !((System.Windows.Forms.Control)dialog.AcceptButton).Enabled, "Empty profile list disables Load");
            dialog.Shown += delegate { dialog.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { dialog.DialogResult = System.Windows.Forms.DialogResult.Cancel; }); };
            Assert(dialog.ShowDialog() == System.Windows.Forms.DialogResult.Cancel, "Empty profile dialog opens and closes");
        }
        store.Profiles.Add(new NamedProfile { Name = "Test", Settings = new Settings() });
        store.Active = "Test";
        for (int i = 0; i < 10; i++)
        {
            using (var dialog = new ProfileDialog(store))
            {
                Assert(dialog.SelectedProfile == store.Profiles[0], "Active profile preselected");
                dialog.Shown += delegate { dialog.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { dialog.AcceptButton.PerformClick(); }); };
                Assert(dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK && dialog.Command == ProfileCommand.Load, "Profile dialog loads selected item without a dropdown");
            }
        }
    }
    static void TestThemeControls()
    {
        using (var form = new System.Windows.Forms.Form())
        using (var button = new FlatButton { Text = "Profiles", Width = 120, Height = 34 })
        using (var bitmap = new System.Drawing.Bitmap(120, 34))
        {
            form.Controls.Add(button);
            int clicks = 0;
            button.Click += delegate { clicks++; };
            button.CreateControl();
            button.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0,0,120,34));
            button.Selected = true;
            button.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0,0,120,34));
            button.Primary = true;
            button.DrawToBitmap(bitmap, new System.Drawing.Rectangle(0,0,120,34));
            button.PerformClick();
            // PerformClick requires a visible parent; verify behavior in the message loop.
            form.Shown += delegate { form.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate { button.PerformClick(); form.Close(); }); };
            form.ShowDialog();
            Assert(clicks >= 1, "Styled button retains normal click behavior");
        }
    }
    static void TestProfileFiles()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sf-profiles-" + Guid.NewGuid().ToString("N"));
        string path = System.IO.Path.Combine(dir, "profiles.json");
        try
        {
            var store = new ProfileStore();
            store.Active = "Arbejde";
            store.Last = new Settings
            {
                Interval = 2.5m, Button = 4, PositionMode = 2, ProcessName = "notepad"
            };
            store.Last.Points.Add(new PointConfig
            {
                X = -200, Y = 40, DelayMs = 600
            });
            store.Profiles.Add(new NamedProfile
            {
                Name = "Arbejde", Settings = ProfileStore.Clone(store.Last)
            });
            store.Save(path);
            var loaded = ProfileStore.Load(path);
            Assert(loaded.Active == "Arbejde" && loaded.Last.Interval == 2.5m && loaded.Profiles[0].Settings.Points[0].X == -200 && loaded.Last.ProcessName == "notepad", "Named profile disk serialization preserves settings");
            loaded.Last.Interval = 17;
            loaded.Save(path);
            var replacement = ProfileStore.Load(path);
            Assert(replacement.Last.Interval == 17 && replacement.Profiles[0].Settings.Interval == 2.5m && System.IO.File.Exists(path + ".bak"), "Atomic profile overwrite keeps backup and named snapshot");
            System.IO.File.WriteAllText(path, "invalid JSON");
            var recovered = ProfileStore.Load(path);
            Assert(recovered.RecoveredFromBackup && recovered.Active == "Arbejde" && recovered.Last.Interval == 2.5m, "Recover damaged profile file from last good backup");
            recovered.Save(path);
            Assert(!ProfileStore.Load(path).RecoveredFromBackup && System.IO.Directory.GetFiles(dir, "profiles.json.corrupt-*").Length == 1 && System.IO.File.Exists(path + ".bak"), "Recovery preserves damaged original and good backup");
            recovered.Active = "missing";
            recovered.Save(path);
            Assert(ProfileStore.Load(path).Active == "", "Missing active profile is cleared safely");
            System.IO.File.WriteAllText(path, "invalid primary");
            System.IO.File.WriteAllText(path + ".bak", "invalid backup");
            bool refused = false;
            try { ProfileStore.Load(path); } catch { refused = true; }
            Assert(refused && System.IO.File.ReadAllText(path) == "invalid primary", "Unreadable primary and backup are never silently reset");
        }
        finally
        {
            if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        }
    }
    static void TestOptionsSnapshot()
    {
        int seen = 0;
        var e = new ClickEngine(delegate(int b)
        {
            return null;
        });
        var point = new ClickEngine.PointStep(10, 20, 1);
        var opts = new ClickEngine.RunOptions
        {
            Points = new[]
            {
                point
            }, Move = delegate(int x, int y)
            {
                if (x != 10 || y != 20) return "Mutable point leaked into engine";
                seen++;
                return null;
            }
        };
        e.ConfigureOptions(opts);
        point.X = 999;
        opts.Points[0] = new ClickEngine.PointStep(99, 99, 99);
        e.Configure(10, 0, 0, false, 3, 0, false);
        e.Start();
        ClickEngine.Status result = WaitStopped(e, 3000);
        Assert(!result.Error && seen == 3 && result.Clicks == 3, "Engine options own independent sequence point snapshots");
    }
}
