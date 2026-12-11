using System;
using System.Diagnostics;
using System.Threading;
namespace SfAutoClicker
{
    internal sealed partial class ClickEngine
    {
        void Work(long token)
        {
            using (var timer = new HighResolutionWait(ExperimentalHighResolutionWait))
            try
            {
                while (true)
                {
                    double spinUntil = 0;
                    lock (gate)
                    {
                        if (!running || token != ticket || CheckLimits())return;
                        if (!Guard())
                        {
                            if (!running)return;
                            Monitor.Wait(gate, 15);
                            continue;
                        }
                        double remaining = Due()-Now;
                        if (remaining>SpinMs)
                        {
                            int wait = Double.IsPositiveInfinity(remaining)?Timeout.Infinite:(int)Math.Max(1, Math.Min(Int32.MaxValue, Math.Floor(remaining-SpinMs)));
                            if (options.Allowed != null || options.Safety != null)wait = wait == Timeout.Infinite?15:Math.Min(15, wait);
                            if (timer.Available)
                            {
                                bool waited;
                                // Bound the unlocked wait to 15 ms so stop/reconfigure remains responsive.
                                Monitor.Exit(gate);
                                try { waited = timer.Wait(Double.IsPositiveInfinity(remaining)?15:remaining-SpinMs); }
                                finally { Monitor.Enter(gate); }
                                if (!running || token != ticket)return;
                                if (waited)HighResolutionWaitUsed = true;
                                else Monitor.Wait(gate, Math.Min(15, wait == Timeout.Infinite ? 15 : wait));
                            }
                            else Monitor.Wait(gate, wait);
                            continue;
                        }
                        if (remaining>0)
                        {
                            spinUntil = Stopwatch.GetTimestamp()+remaining*Stopwatch.Frequency/1000.0;
                        }
                        else
                        {
                            int burst = 0;
                            // Catch up at most eight instant clicks per wake, never replay a long stall.
                            if (!hold && !options.Sequence && !down && !secondPending && Now-nextDue>Math.Max(50, interval*MaxBurst))
                            {
                                long lost = (long)Math.Floor((Now-nextDue)/interval);
                                skipped += lost;
                                nextDue = Now;
                            }
                            do
                            {
                                if (!Guard())break;
                                Step();
                                burst++;
                                if (!running || paused || hold || options.Sequence || down || doubleClick || pressMs>0 || CheckLimits())break;
                            }while (burst<MaxBurst && Due() <= Now);
                            if (running && !options.Sequence && !hold && !down && !secondPending && burst == MaxBurst && nextDue <= Now)
                            {
                                skipped += (long)Math.Floor((Now-nextDue)/interval)+1;
                                nextDue = Now+NextDelay();
                            }
                            // Timed presses cannot overlap; skip elapsed slots instead of building debt.
                            if (running && !options.Sequence && !hold && !down && !secondPending && (pressMs>0 || doubleClick) && nextDue<earliest)
                            {
                                nextDue = earliest;
                            }
                            continue;
                        }
                    }
                    // Spin only the final fraction of a millisecond, outside the settings lock.
                    while (Stopwatch.GetTimestamp()<spinUntil)Thread.SpinWait(20);
                }
            }
            catch (Exception ex)
            {
                lock (gate)
                {
                    if (running && token == ticket)StopCore(L.Tr("ui.engine_error")+ex.Message, true);
                }
            }
        }
    }
}
