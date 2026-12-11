using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
namespace SfAutoClicker
{
    internal sealed partial class ClickEngine
    {
        internal struct Status
        {
            public bool Running, Error, ButtonDown, Paused;
            public long Clicks, Skipped;
            public double Seconds, ActualCps, TargetCps, P99ErrorMs;
            public string Reason;
        }
        internal sealed class PointStep
        {
            public int X, Y, DelayMs, ButtonOverride, Count, Variation;
            public PointStep()
            {
            }
            public PointStep(int x, int y, int delay)
            {
                X = x;
                Y = y;
                DelayMs = delay;
            }
        }
        internal sealed class RunOptions
        {
            public Func<bool> Allowed;
            public Func<string> Safety;
            public Func<int, int, string> Move;
            public PointStep[] Points;
            public int Offset, HoldMs, RestMs;
            public bool Sequence, Cycle;
        }
        internal bool ExperimentalHighResolutionWait;
        internal volatile bool HighResolutionWaitUsed;
        RunOptions options = new RunOptions();
        int pointIndex, pointClicks;
        bool paused;
        const int MaxBurst = 8;
        const double MinInterval = 1.0, SpinMs = 0.25, WindowMs = 2000;
        readonly object gate = new object();
        readonly Stopwatch watch = new Stopwatch();
        readonly Random random = new Random();
        readonly Queue<double> recent = new Queue<double>();
        readonly Func<int, string> send;
        readonly Func<int, bool, string> transition;
        long ticket, clicks, limit, skipped;
        int jitter, button, pairButton, pressMs, downButton;
        bool running, doubleClick, secondPending, error, hold, down, downWasSecond, highResolution;
        double interval = 100, duration, nextDue, releaseDue, pairDue, earliest;
        double p99Error = Double.NaN, lastP99At = -1000;
        string reason;
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint period);
        public ClickEngine(Func<int, string> sender):this(sender, null)
        {
        }
        public ClickEngine(Func<int, string> sender, Func<int, bool, string> change)
        {
            send = sender;
            transition = change;
        }
        double Now
        {
            get
            {
                return watch.ElapsedTicks*(1000.0/Stopwatch.Frequency);
            }
        }
        // Capture only normalized values; no UI control or profile reference is retained.
        public void Configure(Settings settings, bool reschedule)
        {
            if (settings == null)throw new ArgumentNullException("settings");
            Settings snapshot = settings;
            // caller supplies a normalized, privately owned snapshot
            Configure((double)snapshot.Interval, snapshot.PositionMode == 2?0:snapshot.Jitter,
            snapshot.AutoKey == 0 ? snapshot.Button : 256+snapshot.AutoKey, snapshot.PositionMode != 2 && snapshot.Double, (long)snapshot.Limit,
            (double)snapshot.Duration, reschedule, snapshot.Hold && snapshot.PositionMode != 2, snapshot.Press);
        }
        public void Configure(double ms, int variation, int mouse, bool pair, long maxClicks, double maxSeconds, bool reschedule)
        {
            Configure(ms, variation, mouse, pair, maxClicks, maxSeconds, reschedule, false, 0);
        }
        public void Configure(double ms, int variation, int mouse, bool pair, long maxClicks, double maxSeconds, bool reschedule, bool holdButton, int pressDuration)
        {
            lock (gate)
            {
                if (running && (hold != holdButton || button != mouse))StopCore(null, false);
                bool pairChanged = doubleClick != pair;
                interval = Math.Max(MinInterval, Math.Min(86400000, ms));
                jitter = Math.Max(0, Math.Min(60, variation));
                button = mouse;
                doubleClick = pair;
                limit = maxClicks;
                duration = maxSeconds;
                hold = holdButton;
                pressMs = Math.Max(0, Math.Min(5000, pressDuration));
                if (!running)return;
                if (CheckLimits())return;
                if (!hold && (reschedule || pairChanged))
                {
                    secondPending = false;
                    nextDue = Now+interval;
                    recent.Clear(); p99Error=Double.NaN; lastP99At=-1000;
                }
                Monitor.PulseAll(gate);
            }
        }
        public void ConfigureOptions(RunOptions value)
        {
            // Delegates are intentionally shared; mutable point data belongs to the engine.
            RunOptions copy = new RunOptions();
            if (value != null)
            {
                copy.Allowed = value.Allowed;
                copy.Safety = value.Safety;
                copy.Move = value.Move;
                copy.Offset = value.Offset;
                copy.HoldMs = value.HoldMs;
                copy.RestMs = value.RestMs;
                copy.Sequence = value.Sequence;
                copy.Cycle = value.Cycle;
                if (value.Points != null)
                {
                    copy.Points = new PointStep[value.Points.Length];
                    for (int i = 0; i<copy.Points.Length; i++)
                    {
                        PointStep point = value.Points[i];
                        if (point == null)throw new ArgumentException("Null sequence point", "value");
                        copy.Points[i] = new PointStep(point.X, point.Y, point.DelayMs) { ButtonOverride=point.ButtonOverride, Count=point.Count, Variation=point.Variation };
                    }
                }
            }
            lock (gate)
            {
                if (running)StopCore(null, false);
                options = copy;
            }
        }
        public void Start()
        {
            lock (gate)
            {
                StopCore(null, false);
                if (down)return;
                clicks = skipped = 0;
                pointIndex = pointClicks = 0;
                paused = false;
                recent.Clear();
                p99Error = Double.NaN; lastP99At = -1000;
                HighResolutionWaitUsed = false;
                reason = null;
                error = false;
                secondPending = false;
                running = true;
                nextDue = earliest = 0;
                watch.Restart();
                if (!hold || options.Cycle)try
                {
                    TimerPolicy.Set(true);
                    highResolution = timeBeginPeriod(1) == 0;
                }
                catch (DllNotFoundException)
                {
                }
                catch (EntryPointNotFoundException)
                {
                }
                long token = ++ticket;
                Thread worker = new Thread(delegate()
                {
                    Work(token);
                });
                worker.IsBackground = true;
                worker.Name = "SF click scheduler";
                try
                {
                    worker.Start();
                }
                catch (Exception ex)
                {
                    StopCore(L.Tr("ui.could_not_start_click_engine")+ex.Message, true);
                }
            }
        }
        public void Stop()
        {
            lock (gate)
            {
                if (running || down)StopCore(null, false);
            }
        }
        void Trim(double now)
        {
            while (recent.Count>0 && recent.Peek() <= now-WindowMs)recent.Dequeue();
        }
        public Status GetStatus()
        {
            lock (gate)
            {
                if (running)CheckLimits();
                double now = Now;
                Trim(now);
                if (hold || doubleClick || options.Sequence || jitter!=0 || paused || recent.Count<2) { p99Error=Double.NaN; lastP99At=-1000; }
                else if (now-lastP99At>=1000) {
                    lastP99At=now;
                    double[] data=recent.ToArray(); double[] errors=new double[data.Length-1];
                    for(int i=1;i<data.Length;i++)errors[i-1]=Math.Abs(data[i]-data[i-1]-interval);
                    Array.Sort(errors); p99Error=BenchmarkIntervals.Quantile(errors,.99);
                }
                return new Status
                {
                    P99ErrorMs = p99Error, Running = running, Clicks = clicks, Skipped = skipped, Seconds = now/1000, Reason = reason, Error = error, ButtonDown = down, Paused = paused, ActualCps = hold?0:recent.Count*1000.0/Math.Max(1, Math.Min(now, WindowMs)), TargetCps = hold?0:options.Sequence && options.Points != null && options.Points.Length>0?SequenceCps():1000.0/interval
                };
            }
        }
        void StopCore(string why, bool failed)
        {
            running = false;
            paused = false;
            ticket++;
            secondPending = false;
            watch.Stop();
            string failure = Release();
            if (highResolution)
            {
                highResolution = false;
                timeEndPeriod(1);
            }
            TimerPolicy.Set(false);
            reason = failure == null?why:((why == null?"":why+"; ")+L.Tr("ui.could_not_release_mouse_button")+failure);
            error = failed || failure != null;
            Monitor.PulseAll(gate);
        }
        // Box-Muller, truncated at +/- 3 sigma. The slider is the maximum variation.
        internal static double GaussianDelay(Random rng, double ms, int variation)
        {
            if (variation == 0)return ms;
            double z;
            do
            {
                z = Math.Sqrt(-2*Math.Log(1-rng.NextDouble()))*Math.Cos(2*Math.PI*rng.NextDouble());
            }while (Math.Abs(z)>3);
            return Math.Max(MinInterval, ms*(1+z*variation/300.0));
        }
        double SequenceCps()
        {
            double total = 0;
            int count=0; foreach (PointStep p in options.Points) { int n=Math.Max(1,p.Count); count+=n; total += n*Math.Max(1,p.DelayMs+pressMs); }
            return 1000.0*count/Math.Max(1, total);
        }
        string MoveToPoint()
        {
            if (options.Points == null || options.Points.Length == 0 || options.Move == null)return null;
            PointStep p = options.Points[pointIndex];
            int r = Math.Max(0, Math.Min(100, options.Offset));
            return options.Move(p.X+random.Next(-r, r+1), p.Y+random.Next(-r, r+1));
        }
        double NextDelay()
        {
            return GaussianDelay(random, interval, jitter);
        }
        double Due()
        {
            double due = hold?(down?(options.Cycle?releaseDue:Double.PositiveInfinity):nextDue):down?releaseDue:Math.Max(earliest, secondPending?pairDue:nextDue);
            return duration>0?Math.Min(due, duration*1000):due;
        }
        void Record()
        {
            clicks++;
            double now = Now;
            recent.Enqueue(now);
            Trim(now);
        }
        void CompleteClick(bool second, int selected)
        {
            Record();
            if (CheckLimits())return;
            if (options.Sequence && options.Points != null && options.Points.Length>0)
            {
                PointStep step=options.Points[pointIndex];
                nextDue = Now+GaussianDelay(random, Math.Max(1,step.DelayMs), step.Variation);
                if (++pointClicks >= Math.Max(1,step.Count)) { pointClicks=0; pointIndex=(pointIndex+1)%options.Points.Length; }
                return;
            }
            if (!second && doubleClick)
            {
                pairButton = selected;
                secondPending = true;
                pairDue = Now+35;
            }
            else
            {
                secondPending = false;
                if (second)earliest = Now+1;
            }
        }
        void Step()
        {
            if (down && hold && options.Cycle)
            {
                string err = Release();
                if (err != null)
                {
                    StopCore(err, true);
                    return;
                }
                Record();
                if (CheckLimits())return;
                nextDue = Now+Math.Max(1, options.RestMs);
                return;
            }
            if (down)
            {
                bool second = downWasSecond;
                int selected = downButton;
                string failure = Release();
                if (failure != null)
                {
                    StopCore(failure, true);
                    return;
                }
                earliest = Now+1;
                CompleteClick(second, selected);
                return;
            }
            bool secondClick = secondPending;
            int selectedButton = secondClick?pairButton:button;
            if (options.Sequence && options.Points != null && options.Points.Length>0 && options.Points[pointIndex].ButtonOverride>0)selectedButton=options.Points[pointIndex].ButtonOverride-1;
            if (!secondClick)
            {
                string movement = MoveToPoint();
                if (movement != null)
                {
                    StopCore(movement, true);
                    return;
                }
                if (!Guard())return;
            }
            if (!hold && !secondClick && !options.Sequence)
            {
                nextDue += NextDelay();
                if (doubleClick)nextDue += NextDelay();
            }
            string result;
            if (hold || pressMs>0)
            {
                result = Change(selectedButton, true);
                if (result != null)
                {
                    StopCore(result, true);
                    return;
                }
                down = true;
                downButton = selectedButton;
                downWasSecond = secondClick;
                releaseDue = Now+(hold && options.Cycle?Math.Max(1, options.HoldMs):pressMs);
                if (hold && !options.Cycle)clicks = 1;
                return;
            }
            try
            {
                result = send(selectedButton);
            }
            catch (Exception ex)
            {
                result = L.Tr("ui.click_error")+ex.Message;
            }
            if (result != null)
            {
                StopCore(result, true);
                return;
            }
            CompleteClick(secondClick, selectedButton);
        }
    }
}
