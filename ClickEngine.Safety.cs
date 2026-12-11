using System;
namespace SfAutoClicker
{
    internal sealed partial class ClickEngine
    {
        bool Guard()
        {
            string stop = options.Safety == null?null:options.Safety();
            if (stop != null)
            {
                StopCore(stop, false);
                return false;
            }
            if (options.Allowed != null && !options.Allowed())
            {
                if (!paused)
                {
                    string failure = Release();
                    if (failure != null)
                    {
                        StopCore(failure, true);
                        return false;
                    }
                    paused = true;
                    secondPending = false;
                    recent.Clear();
                }
                return false;
            }
            if (paused)
            {
                paused = false;
                nextDue = earliest = Now;
                recent.Clear();
            }
            return true;
        }
        bool CheckLimits()
        {
            if ((!hold || options.Cycle) && limit>0 && clicks >= limit && (!hold || !down))
            {
                StopCore(L.Tr("ui.click_limit_reached"), false);
                return true;
            }
            if (duration>0 && Now >= duration*1000)
            {
                StopCore(L.Tr("ui.duration_limit_reached"), false);
                return true;
            }
            return false;
        }
        string Release()
        {
            if (!down)return null;
            string failure = Change(downButton, false);
            if (failure != null)failure = Change(downButton, false);
            if (failure == null)down = false;
            return failure;
        }
        string Change(int b, bool pressed)
        {
            try
            {
                return transition == null?L.Tr("ui.mouse_button_control_missing"):transition(b, pressed);
            }
            catch (Exception ex)
            {
                return L.Tr("ui.mouse_input_error")+ex.Message;
            }
        }
    }
}
