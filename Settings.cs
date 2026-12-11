using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Windows.Forms;

namespace SfAutoClicker
{
    [DataContract] public sealed class PointConfig
    {
        [DataMember] public int ButtonOverride, Count, Variation; // 0 = inherit/default
        [DataMember] public int X
        {
            get;
            set;
        }
        [DataMember] public int Y
        {
            get;
            set;
        }
        [DataMember] public int DelayMs
        {
            get;
            set;
        }
        public override string ToString()
        {
            return X+", "+Y+"  /  "+DelayMs+" ms  ×"+Math.Max(1, Count)+"  ±"+Variation+"%"+(ButtonOverride>0?"  ["+ButtonOverride+"]":"");
        }
    }
    [DataContract] public sealed class HotkeyConfig
    {
        [DataMember] public int Key = 117;
        [DataMember] public int Mods;
        public override string ToString()
        {
            return Key == 0?L.Tr("ui.none"):((Mods&1) != 0?"Ctrl+":"")+((Mods&2) != 0?"Alt+":"")+((Mods&4) != 0?"Shift+":"")+KeyName(Key);
        }
        public static string KeyName(int key)
        {
            switch (key)
            {
                case 4:return L.Tr("ui.middle_click");
                case 5:return "X1";
                case 6:return "X2";
                default:return ((Keys)key).ToString();
            }
        }
        public bool Matches(int key, int mods)
        {
            return Key != 0 && Key == key && Mods == mods;
        }
        public bool IsMouse
        {
            get
            {
                return Key >= 4 && Key <= 6;
            }
        }
    }
    [DataContract(Name = "Profile")] public sealed class Settings
    {
        [DataMember] public decimal Interval = 100, Duration, Delay, Limit;
        [DataMember] public int Jitter, Button, Trigger, Press = 0, Unit;
        [DataMember] public bool Hold, Double, Sound;
        [DataMember] public HotkeyConfig Start = new HotkeyConfig(), Stop = new HotkeyConfig
        {
            Key = 0
        }, Emergency = new HotkeyConfig
        {
            Key = 27
        };
        [DataMember] public int PositionMode, X, Y, Offset, HoldMs = 2000, RestMs = 1000;
        [DataMember] public int AutoKey; // 0 = mouse, otherwise virtual-key code
        [DataMember] public bool RelativePoints, SwallowHotkeys;
        [DataMember] public bool ManualStop, Corner = true, Cycle;
        [DataMember] public string ProcessName = "";
        [DataMember] public List<PointConfig> Points = new List<PointConfig>();
        // Cheap independent snapshot for frequent UI changes; JSON remains the disk format.
        internal Settings Copy()
        {
            Settings copy = (Settings)MemberwiseClone();
            copy.Start = CopyKey(Start);
            copy.Stop = CopyKey(Stop);
            copy.Emergency = CopyKey(Emergency);
            copy.Points = new List<PointConfig>();
            if (Points != null)foreach (PointConfig p in Points)
                if (p != null)copy.Points.Add(new PointConfig { X = p.X, Y = p.Y, DelayMs = p.DelayMs, ButtonOverride = p.ButtonOverride, Count = p.Count, Variation = p.Variation });
            return copy;
        }
        static HotkeyConfig CopyKey(HotkeyConfig key)
        {
            return key == null ? null : new HotkeyConfig { Key = key.Key, Mods = key.Mods };
        }
        public void Normalize()
        {
            Interval = Math.Max(1, Math.Min(86400000, Interval));
            Duration = Math.Max(0, Math.Min(999999, Duration));
            Delay = Math.Max(0, Math.Min(999999, Delay));
            Limit = Math.Max(0, Math.Min(999999, Limit));
            Jitter = Math.Max(0, Math.Min(60, Jitter));
            Button = Math.Max(0, Math.Min(4, Button));
            Trigger = Trigger == 1?1:0;
            Unit = Unit == 1?1:0;
            Press = Math.Max(0, Math.Min(5000, Press));
            PositionMode = Math.Max(0, Math.Min(2, PositionMode));
            Offset = Math.Max(0, Math.Min(100, Offset));
            X = Math.Max(-100000, Math.Min(100000, X));
            Y = Math.Max(-100000, Math.Min(100000, Y));
            HoldMs = Math.Max(1, Math.Min(86400000, HoldMs));
            RestMs = Math.Max(1, Math.Min(86400000, RestMs));
            if (Start == null || Start.Key == 0)Start = new HotkeyConfig();
            if (Stop == null)Stop = new HotkeyConfig
            {
                Key = 0
            };
            if (Emergency == null || Emergency.Key == 0)Emergency = new HotkeyConfig
            {
                Key = 27
            };
            Start.Mods &= 7;
            Stop.Mods &= 7;
            Emergency.Mods &= 7;
            if (Points == null)Points = new List<PointConfig>();
            Points.RemoveAll(delegate(PointConfig p)
            {
                return p == null;
            });
            foreach (PointConfig p in Points) { p.DelayMs = Math.Max(1, Math.Min(86400000, p.DelayMs)); p.ButtonOverride = Math.Max(0, Math.Min(5, p.ButtonOverride)); p.Count = Math.Max(0, Math.Min(1000, p.Count)); p.Variation = Math.Max(0, Math.Min(60, p.Variation)); }
            AutoKey = AutoKey >= 8 && AutoKey <= 254 ? AutoKey : 0;
            if (PositionMode == 2)AutoKey = 0;
            if (ProcessName == null)ProcessName = "";
            if (PositionMode == 2)
            {
                Hold = false;
                Cycle = false;
                Double = false;
            }
            if (Cycle)Hold = true;
        }
    }
}
