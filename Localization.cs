using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
namespace SfAutoClicker {
 static class L {
  static readonly Dictionary<string,string> en=Embedded("en"), da=Embedded("da");
  static Dictionary<string,string> selected=en;
  internal static string Language {get;private set;}
  static L(){Language="en";}
  static Dictionary<string,string> Read(Stream stream) {
   var result=new Dictionary<string,string>(StringComparer.Ordinal);
   using(var reader=new StreamReader(stream,Encoding.UTF8,true)) {string line;while((line=reader.ReadLine())!=null){int tab=line.IndexOf('\t');if(tab>0&&!line.StartsWith("#"))result.Add(line.Substring(0,tab),line.Substring(tab+1));}}
   return result;
  }
  static Dictionary<string,string> Embedded(string language) {
   using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("lang."+language)){if(stream==null)throw new InvalidOperationException("Missing embedded language: "+language);return Read(stream);}
  }
  static string Folder {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"languages");}}
  static bool Valid(string code){return !String.IsNullOrEmpty(code)&&Regex.IsMatch(code,@"\A[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8}){0,3}\z");}
  internal static string[] Available() {
   var codes=new SortedSet<string>(StringComparer.OrdinalIgnoreCase){"en","da"};
   try {if(Directory.Exists(Folder))foreach(string path in Directory.GetFiles(Folder,"*.lang")){string code=Path.GetFileNameWithoutExtension(path);if(Valid(code))codes.Add(code);}}catch(IOException){}catch(UnauthorizedAccessException){}
   var list=new string[codes.Count];codes.CopyTo(list);return list;
  }
  internal static string Name(string code){try{return CultureInfo.GetCultureInfo(code).NativeName;}catch(CultureNotFoundException){return code;}}
  internal static void Select(string code) {
   Language="en";selected=en;
   if(!Valid(code))return;
   code=code.ToLowerInvariant();
   if(code=="da"){Language="da";selected=da;}else if(code=="en"){Language="en";selected=en;}
   try {string path=Path.Combine(Folder,code+".lang");if(File.Exists(path)){
    // External files may be partial. Start with the embedded fallback for Danish, then English for all others.
    var merged=new Dictionary<string,string>(code=="da"?da:en,StringComparer.Ordinal);
    using(var stream=File.OpenRead(path))foreach(var pair in Read(stream))if(!String.IsNullOrEmpty(pair.Value))merged[pair.Key]=pair.Value;
    Language=code;selected=merged;
   }}catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  }
  public static string Tr(string key) {if(key==null)return "";string value;if(selected.TryGetValue(key,out value))return value;if(en.TryGetValue(key,out value))return value;
   foreach(var pair in da)if(pair.Value==key && selected.TryGetValue(pair.Key,out value))return value;return key;}
  public static string Mode(string key){switch(key){case "cycle":case "hold":case "sequence":case "click":return Tr("mode."+key);default:return key??"";}}
  public static string Reason(string key){if(key==null)return "";if(key=="stopped")return Tr("reason.stopped");if(key=="UIPI: Higher integrity foreground window")return Tr("ui.uipi_higher_integrity_level");return Tr(key);}
 }
}
