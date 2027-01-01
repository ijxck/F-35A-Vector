using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// 0.91.1: a ground crash breaks every section at once. Building damage detail then
// stalled the frame, and none of it can be seen inside the blast.
public partial class Driver {
 internal const float CrashSpeed=25; // impact speed, metres per second
 bool crashed;
 readonly Queue<Zone> breakWork=new Queue<Zone>();

 internal void Crash(Vector3 at){
  if(crashed||preview)return;
  // One burst of metal for the whole aircraft, thrown before the rest is shut off.
  Throw(at+Vector3.up*.5f,Vector3.up,24,.2f,14,1.5f);
  crashed=true;
  breakWork.Clear();breakTears.Clear();pending.Clear();shoves.Clear();
  Plugin.trace?.LogInfo("Vector crash: damage detail off for this wreck");
 }
 internal bool DebrisDetail()=>!TooFarForDetail();
 // One section's torn faces and fragments each frame.
 void BreakWork(){
  if(crashed)return;
  if(breakWork.Count==0){
   if(breakTears.Count>0)try{TearNext();}catch(Exception e){Plugin.log.LogWarning("Break tear: "+e.Message);}
   return;
  }
  var z=breakWork.Dequeue();
  var watch=System.Diagnostics.Stopwatch.StartNew();
  try{CapBreak(z);TearAtBreak(z);BreakBurst(z);}catch(Exception e){Plugin.log.LogWarning("Break "+z.name+": "+e.Message);}
  Timed("break of "+z.name,watch);
 }
}
}
