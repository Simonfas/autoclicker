using System;

namespace SfAutoClicker
{
    internal enum RunState
    {
        Idle,
        Scheduled,
        Running,
        Hold
    }

    // Mutations are made on the UI thread; hooks may read State from another thread.
    // Hold means a run owned by a held trigger, not a held output mouse button.
    internal sealed class RunStateMachine
    {
        private volatile RunState state = RunState.Idle;

        public RunState State { get { return state; } }
        public bool IsActive
        {
            get
            {
                RunState current = state;
                return current == RunState.Running || current == RunState.Hold;
            }
        }

        public bool Schedule()
        {
            if (state != RunState.Idle) return false;
            state = RunState.Scheduled;
            return true;
        }

        public bool CancelSchedule()
        {
            if (state != RunState.Scheduled) return false;
            state = RunState.Idle;
            return true;
        }

        public bool Start(bool heldTrigger)
        {
            if (state != RunState.Idle) return false;
            state = heldTrigger ? RunState.Hold : RunState.Running;
            return true;
        }

        public bool Finish()
        {
            if (!IsActive) return false;
            state = RunState.Idle;
            return true;
        }
    }
}
