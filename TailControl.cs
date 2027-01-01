using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Once the tail section has gone there is no flight control left: pitch, roll
// and yaw are held at zero for the pilot, the AI and the fly-by-wire.
public partial class Driver {
 static readonly HashSet<object> deadControls=new HashSet<object>();
 static bool filterPatched;
 bool controlsLost;

 internal void WatchTail(){
  PatchFilter();
  if(!GetComponent<TailControl>())gameObject.AddComponent<TailControl>().driver=this;
 }
 internal void TailStep(){
  if(preview||!ac||inputs==null)return;
  if(!controlsLost){
   var tail=zones.Find(x=>x.name=="tail");
   if(tail==null||!(tail.lost||!tail.part||Broken(tail.part)))return;
   controlsLost=true;
   deadControls.RemoveWhere(x=>x==null);
   deadControls.Add(inputs);
   if(GameManager.IsLocalAircraft(ac))Say("FLIGHT CONTROLS LOST");
   Plugin.trace?.LogInfo("Vector tail lost: flight controls off");
  }
  Neutral(inputs);
 }
 static void Neutral(ControlInputs c){c.pitch=0;c.roll=0;c.yaw=0;}
 // The fly-by-wire writes its own commands, so they are cleared as it returns.
 static void PatchFilter(){
  if(filterPatched)return;
  filterPatched=true;
  try{
   var type=AccessTools.TypeByName("ControlsFilter");
   int count=0;
   if(type!=null){
    var harmony=new Harmony("vector2080.fs12.tailcontrol");
    var after=new HarmonyMethod(typeof(Driver),"AfterFilter");
    // Subclasses may override the method, so each declared one is patched.
    foreach(var t in type.Assembly.GetTypes().Where(type.IsAssignableFrom))
     foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
      if(!m.IsAbstract&&!m.ContainsGenericParameters&&m.GetParameters().Any(p=>p.ParameterType==typeof(ControlInputs))){
       harmony.Patch(m,postfix:after);count++;
      }
   }
   Plugin.log.LogInfo("Tail control: fly-by-wire methods patched: "+count);
  }catch(Exception e){Plugin.log.LogWarning("Tail control: "+e);}
 }
 static void AfterFilter(object[] __args){
  if(deadControls.Count==0)return;
  foreach(var a in __args){
   var c=a as ControlInputs;
   if(c!=null&&deadControls.Contains(c))Neutral(c);
  }
 }
}
// Runs after the pilot has written this physics step's inputs.
[DefaultExecutionOrder(10000)]
public class TailControl:MonoBehaviour {
 internal Driver driver;
 void FixedUpdate(){if(driver&&driver.enabled)driver.TailStep();}
}
}
