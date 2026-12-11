using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace SfAutoClicker
{
    [DataContract] public sealed class ProfileStore
    {
        internal const int CurrentSchema = 1;
        [DataMember] public int SchemaVersion = CurrentSchema;
        sealed class FutureSchemaException : SerializationException { public FutureSchemaException() : base("Unsupported profile schema; use a compatible newer version.") {} }
        [DataMember] public Settings Last = new Settings();
        [DataMember] public List<NamedProfile> Profiles = new List<NamedProfile>();
        [DataMember] public string Active = "";
        public bool RecoveredFromBackup { get; private set; }
        public static string Location
        {
            get
            {
                return Path.Combine(DesktopSettings.Folder, "profiles.json");
            }
        }
        public static T Clone<T>(T value)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream ms = new MemoryStream())
            {
                serializer.WriteObject(ms, value);
                ms.Position = 0;
                return (T)serializer.ReadObject(ms);
            }
        }
        public static ProfileStore Load()
        {
            return Load(Location);
        }
        public static ProfileStore Load(string path)
        {
            string backup = path+".bak";
            if (!File.Exists(path) && !File.Exists(backup))return new ProfileStore();
            try
            {
                return Read(path);
            }
            catch (FutureSchemaException) { throw; }
            catch
            {
                if (!File.Exists(backup))throw;
                ProfileStore recovered = Read(backup);
                recovered.RecoveredFromBackup = true;
                return recovered;
            }
        }
        static ProfileStore Read(string path)
        {
            using (FileStream f = File.OpenRead(path))
            {
                ProfileStore s = (ProfileStore)new DataContractJsonSerializer(typeof(ProfileStore)).ReadObject(f);
                if (s == null)throw new SerializationException("Empty profile store");
                if (s.SchemaVersion < 0 || s.SchemaVersion > CurrentSchema)throw new FutureSchemaException();
                s.SchemaVersion = CurrentSchema;
                if (s.Last == null)s.Last = new Settings();
                s.Last.Normalize();
                if (s.Profiles == null)s.Profiles = new List<NamedProfile>();
                s.Profiles.RemoveAll(delegate(NamedProfile n)
                {
                    return n == null || String.IsNullOrWhiteSpace(n.Name) || n.Settings == null;
                });
                foreach (NamedProfile n in s.Profiles)n.Settings.Normalize();
                NamedProfile active = s.Profiles.Find(delegate(NamedProfile n)
                {
                    return String.Equals(n.Name, s.Active, StringComparison.OrdinalIgnoreCase);
                });
                s.Active = active == null ? "" : active.Name;
                return s;
            }
        }
        public void Save()
        {
            Save(Location);
        }
        public void Save(string path)
        {
            SchemaVersion = CurrentSchema;
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using (FileStream f = File.Create(temp))new DataContractJsonSerializer(typeof(ProfileStore)).WriteObject(f, this);
                // Preserve both the last good backup and the unreadable primary when recovering.
                string backup = RecoveredFromBackup ? path+".corrupt-"+Guid.NewGuid().ToString("N") : path+".bak";
                if (File.Exists(path))File.Replace(temp, path, backup);
                else File.Move(temp, path);
                RecoveredFromBackup = false;
            }
            finally
            {
                if (File.Exists(temp))try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
    [DataContract] public sealed class NamedProfile
    {
        [DataMember] public string Name;
        [DataMember] public Settings Settings;
        public override string ToString()
        {
            return Name;
        }
    }
}
