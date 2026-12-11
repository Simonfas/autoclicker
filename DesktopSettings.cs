using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace SfAutoClicker
{
    [DataContract] public sealed class DesktopSettings
    {
        [DataMember] public string Language = "en";
        [OnDeserializing] void Defaults(StreamingContext context) { Language="en"; }
        [DataMember] public bool Tray, Top, StartMinimized;
        [DataMember] public bool CheckUpdatesAtStartup;
        public static bool Portable { get { return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.flag")); } }
        public static string FolderFor(string baseFolder, string appData)
        {
            return File.Exists(Path.Combine(baseFolder, "portable.flag")) ? Path.Combine(baseFolder, "data") : Path.Combine(appData, "SF Autoclicker");
        }
        public static string Folder
        {
            get
            {
                return FolderFor(AppDomain.CurrentDomain.BaseDirectory, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            }
        }
        public static DesktopSettings Load()
        {
            try
            {
                return Disk.Load<DesktopSettings>(Path.Combine(Folder, "desktop.json")) ?? new DesktopSettings();
            }
            catch
            {
                return new DesktopSettings();
            }
        }
        public void Save()
        {
            Disk.Save(Path.Combine(Folder, "desktop.json"), this);
        }
    }
    static class Disk
    {
        public static T Load<T>(string path) where T:class
        {
            if (!File.Exists(path))return null;
            using (FileStream f = File.OpenRead(path))return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(f);
        }
        public static void Save<T>(string path, T value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path+".tmp";
            using (FileStream f = File.Create(temp))new DataContractJsonSerializer(typeof(T)).WriteObject(f, value);
            if (File.Exists(path))File.Replace(temp, path, path+".bak");
            else File.Move(temp, path);
        }
    }
}
