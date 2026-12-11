using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Reflection;
using System.Text.RegularExpressions;

[assembly: AssemblyTitle("SF Autoclicker")]
[assembly: AssemblyProduct("SF Autoclicker")]
[assembly: AssemblyVersion(SfAutoClicker.AppRelease.VersionText + ".0")]
[assembly: AssemblyFileVersion(SfAutoClicker.AppRelease.VersionText + ".0")]
[assembly: AssemblyInformationalVersion(SfAutoClicker.AppRelease.VersionText)]

namespace SfAutoClicker
{
    internal static class AppRelease
    {
        public const string VersionText = "1.2.0";
        public static string Repository()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "release-repository.txt");
            if (!File.Exists(path)) return null;
            string value = File.ReadAllText(path).Trim();
            return ValidRepository(value) ? value : null;
        }
        public static bool ValidRepository(string value)
        {
            return !String.IsNullOrEmpty(value) && Regex.IsMatch(value, @"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]{1,100}\z")
                && !value.EndsWith("/.", StringComparison.Ordinal) && !value.EndsWith("/..", StringComparison.Ordinal);
        }
        public static bool IsNewer(string tag)
        {
            if (String.IsNullOrEmpty(tag)) return false;
            if (tag.StartsWith("v", StringComparison.OrdinalIgnoreCase)) tag = tag.Substring(1);
            if (!Regex.IsMatch(tag, @"\A\d+\.\d+\.\d+\z")) return false;
            Version candidate;
            return Version.TryParse(tag, out candidate) && candidate.CompareTo(new Version(VersionText)) > 0;
        }
        public static string ReleasesUrl(string repository)
        {
            if (!ValidRepository(repository)) throw new ArgumentException("Invalid repository");
            return "https://github.com/" + repository + "/releases/latest";
        }
        [DataContract] internal sealed class Release
        {
            [DataMember(Name = "tag_name")] public string Tag { get; set; }
            [DataMember(Name = "draft")] public bool Draft { get; set; }
            [DataMember(Name = "prerelease")] public bool Prerelease { get; set; }
        }
        // Only a public metadata request. No downloaded code or installer is executed.
        public static Release Check(string repository)
        {
            if (!ValidRepository(repository)) throw new ArgumentException("Invalid repository");
            // Legacy .NET Framework compiler/runtime: explicitly enable TLS 1.2.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + repository + "/releases/latest");
            request.Method = "GET";
            request.UserAgent = "SF-Autoclicker/" + VersionText;
            request.Accept = "application/vnd.github+json";
            request.AllowAutoRedirect = false;
            request.Timeout = 10000;
            request.ReadWriteTimeout = 10000;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (MemoryStream data = new MemoryStream())
            {
                if (response.StatusCode != HttpStatusCode.OK) throw new IOException("HTTP " + (int)response.StatusCode);
                byte[] buffer = new byte[8192];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (data.Length + n > 1024 * 1024) throw new IOException("Release metadata too large");
                    data.Write(buffer, 0, n);
                }
                data.Position = 0;
                Release result = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(data);
                if (result == null || result.Draft || result.Prerelease || String.IsNullOrEmpty(result.Tag)) throw new IOException("No stable release");
                return result;
            }
        }
    }
}
