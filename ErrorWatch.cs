using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// Copies Unity's own errors into LogOutput.log, once each with a stack trace,
// so a per-frame error can be traced to the mod that causes it. During a burst
// it also names the errors arriving most often.
static class ErrorWatch {
 static readonly HashSet<string> seen=new HashSet<string>();
 static readonly Dictionary<string,int> recent=new Dictionary<string,int>();
 static readonly HashSet<string> floods=new HashSet<string>();
 static DateTime windowStart=DateTime.UtcNow;
 static int total,reports;
 static bool writing;
 internal static void Start(){Application.logMessageReceived+=Heard;}
 // Unity gives no stack for these errors in a release game, so read the code that
 // is running now. Each line starts with the file (mod) the method belongs to.
 static string Callers(){
  try{
   var text=new System.Text.StringBuilder();
   var frames=new System.Diagnostics.StackTrace(false).GetFrames();
   int lines=0;
   if(frames!=null)foreach(var frame in frames){
    var method=frame.GetMethod();
    var type=method==null?null:method.DeclaringType;
    if(type==typeof(ErrorWatch))continue;
    var file=type==null?"(patched or generated)":type.Assembly.GetName().Name;
    text.Append("  ").Append(file).Append(": ").Append(type==null?"":type.FullName+".").Append(method==null?"?":method.Name).Append('\n');
    if(++lines==25)break;
   }
   return text.ToString();
  }catch(Exception e){return "  (no stack: "+e.Message+")";}
 }
 static void Heard(string message,string stack,LogType type){
  if(writing||(type!=LogType.Error&&type!=LogType.Exception&&type!=LogType.Assert))return;
  writing=true;
  try{
   // Missing units from an incomplete mod pack are one-offs and fill the log.
   bool missing=message.Contains("not found in Encyclopedia");
   string key=message+"\n"+stack;
   if((DateTime.UtcNow-windowStart).TotalSeconds>=5){recent.Clear();total=0;windowStart=DateTime.UtcNow;}
   int count;recent.TryGetValue(key,out count);
   if(count>0||recent.Count<200)recent[key]=count+1;
   total++;
   if(!missing&&seen.Count<150&&seen.Add(key))Plugin.log.LogWarning("Unity error (from the game or any mod): "+message+"\n"+(string.IsNullOrEmpty(stack)?Callers():stack));
   // 100 errors within 5 seconds is a flood.
   if(total==100&&reports<10&&floods.Add(message)){
    reports++;
    foreach(var top in recent.OrderByDescending(x=>x.Value).Take(3))
     Plugin.log.LogWarning("FLOOD: "+top.Value+" of the last 100 errors were: "+top.Key);
    Plugin.log.LogWarning("FLOOD: the latest one was raised by:\n"+Callers());
   }
  }finally{writing=false;}
 }
}
}
