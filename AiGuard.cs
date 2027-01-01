using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Vector2080 {
// The game's AI missile targeting can throw on every physics step for one
// aircraft and weapon, and each throw is written to the log. After a failure that
// pair rests for a few seconds. Also holds the Submarine Pack's updater back while
// no units exist, where it logs an error every frame.
static class AiGuard {
 const float Rest=5f;
 static readonly Dictionary<long,float> resting=new Dictionary<long,float>();
 static readonly HashSet<string> named=new HashSet<string>();

 internal static void Targeting(){
  try{
   var type=AccessTools.TypeByName("CombatAI");
   var method=type==null?null:AccessTools.Method(type,"LookForMissileTargets");
   if(method==null){Plugin.log.LogWarning("AI guard: LookForMissileTargets not found");return;}
   new Harmony("vector2080.fs12.aiguard").Patch(method,
    prefix:new HarmonyMethod(typeof(AiGuard),"Before"),finalizer:new HarmonyMethod(typeof(AiGuard),"After"));
   Plugin.trace?.LogInfo("AI guard: missile targeting guarded");
  }catch(Exception e){Plugin.log.LogWarning("AI guard not applied: "+e.Message);}
 }
 internal static void Submarines(){
  try{
   var type=AccessTools.TypeByName("Akula941.FactionSubDirector");
   var method=type==null?null:AccessTools.Method(type,"Update");
   if(method==null)return; // the pack is not installed
   new Harmony("vector2080.fs12.subquiet").Patch(method,prefix:new HarmonyMethod(typeof(AiGuard),"UnitsExist"));
   Plugin.trace?.LogInfo("AI guard: Submarine Pack director waits for units");
  }catch(Exception e){Plugin.log.LogWarning("Submarine Pack quieting not applied: "+e.Message);}
 }
 static bool UnitsExist(){
  var units=UnitRegistry.allUnits;
  if(units!=null)foreach(var unit in units)return true;
  return false;
 }
 static long Pair(object aircraft,object station){
  return ((long)(aircraft==null?0:aircraft.GetHashCode())<<32)^(uint)(station==null?0:station.GetHashCode());
 }
 // Arguments: aircraft, current target, weapon station, targets found.
 static bool Before(object __0,object __2,object __3){
  float until;
  if(resting.Count==0||!resting.TryGetValue(Pair(__0,__2),out until)||Time.time>=until||until-Time.time>Rest)return true;
  var found=__3 as IList;if(found!=null)found.Clear();
  return false;
 }
 static Exception After(Exception __exception,object __0,object __2,object __3){
  if(!(__exception is NullReferenceException))return __exception;
  if(resting.Count>500)resting.Clear();
  resting[Pair(__0,__2)]=Time.time+Rest;
  var found=__3 as IList;if(found!=null)found.Clear();
  if(named.Count<10){
   // Name the aircraft and weapon once, so the faulty mod can be traced.
   try{
    var plane=__0 as Component;
    string weapon="no weapon";
    var station=__2 as WeaponStation;
    if(station!=null&&station.Weapons!=null)foreach(object item in station.Weapons){
     var w=item as Component;if(w){weapon=w.name;break;}
    }
    var text=(plane?plane.name:"unknown aircraft")+" with "+weapon;
    if(named.Add(text))Plugin.log.LogWarning("AI guard: missile targeting failed for "+text+"; it retries every "+Rest+" s. "+__exception.StackTrace);
   }catch(Exception e){named.Add("unknown");Plugin.log.LogWarning("AI guard: "+e.Message);}
  }
  return null;
 }
}
}
