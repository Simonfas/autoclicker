using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Diagnostics;
namespace SfAutoClicker {
 internal static class BenchmarkIntervals {
  internal static double Quantile(double[] sorted,double q) { if(sorted.Length==0)return Double.NaN; return sorted[Math.Max(0,(int)Math.Ceiling(q*sorted.Length)-1)]; }
  internal static string F(double value){return Double.IsNaN(value)?"":value.ToString("0.000000",CultureInfo.InvariantCulture);}
  internal static string Summary(List<long> stamps,int cps,string path) {
   var values=new List<double>(); var errors=new List<double>();
   using(var output=new StreamWriter(path,false)) { output.WriteLine("event_index,elapsed_ms,interval_ms,absolute_error_ms"); for(int i=0;i<stamps.Count;i++) {
    double elapsed=(stamps[i]-stamps[0])*1000.0/Stopwatch.Frequency;
    if(i==0){output.WriteLine("1,0,,");continue;}
    double ms=(stamps[i]-stamps[i-1])*1000.0/Stopwatch.Frequency, error=Math.Abs(ms-1000.0/cps); values.Add(ms); errors.Add(error);
    output.WriteLine((i+1).ToString(CultureInfo.InvariantCulture)+","+F(elapsed)+","+F(ms)+","+F(error));
   }}
   values.Sort();errors.Sort();var a=values.ToArray();var b=errors.ToArray();
   return String.Join(",",new[]{F(Quantile(a,.50)),F(Quantile(a,.95)),F(Quantile(a,.99)),F(Quantile(a,1)),F(Quantile(b,.99)),F(Quantile(b,1))});
  }
 }
}
