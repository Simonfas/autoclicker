using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Text;

namespace SfAutoClicker
{
    [DataContract] public sealed class SessionEntry
    {
        [DataMember] public DateTime StartedUtc;
        [DataMember] public double Seconds;
        [DataMember] public long Clicks, Cycles;
        [DataMember] public string Profile, Mode, Reason;
    }
    [DataContract] public sealed class SessionStats
    {
        [DataMember] public List<SessionEntry> Sessions = new List<SessionEntry>();
        public static SessionStats Load()
        {
            SessionStats s = Disk.Load<SessionStats>(Path.Combine(DesktopSettings.Folder, "sessions.json")) ?? new SessionStats();
            if (s.Sessions == null)s.Sessions = new List<SessionEntry>();
            s.Sessions.RemoveAll(delegate(SessionEntry e)
            {
                return e == null;
            });
            return s;
        }
        public void Save()
        {
            Disk.Save(Path.Combine(DesktopSettings.Folder, "sessions.json"), this);
        }
        public long Total
        {
            get
            {
                long n = 0;
                foreach (SessionEntry e in Sessions)n += e.Clicks;
                return n;
            }
        }
        public double Longest
        {
            get
            {
                double n = 0;
                foreach (SessionEntry e in Sessions)n = Math.Max(n, e.Seconds);
                return n;
            }
        }
        public static string Cell(string text)
        {
            text = text ?? "";
            string trimmed = text.TrimStart();
            if ((trimmed.Length>0 && "=+-@".IndexOf(trimmed[0]) >= 0) || text.StartsWith("\t") || text.StartsWith("\r") || text.StartsWith("\n"))text = "'"+text;
            return "\""+text.Replace("\"", "\"\"")+"\"";
        }
        public void Export(string path)
        {
            using (StreamWriter w = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                w.WriteLine("started_utc,seconds,clicks,cycles,profile,mode,reason");
                foreach (SessionEntry e in Sessions)w.WriteLine(e.StartedUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)+","+e.Seconds.ToString("0.000", CultureInfo.InvariantCulture)+","+e.Clicks.ToString(CultureInfo.InvariantCulture)+","+e.Cycles.ToString(CultureInfo.InvariantCulture)+","+Cell(e.Profile)+","+Cell(e.Mode)+","+Cell(e.Reason));
            }
        }
    }
}
