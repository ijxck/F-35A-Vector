using System;
using HarmonyLib;
using UnityEngine;

namespace Vector2080 {
// A weapon that throws while attaching stops the rest of an aircraft's spawn,
// and its autopilot then fails every physics frame. Report it and carry on.
static class SpawnGuard {
 static int reported;
 internal static void Start(){
  try{
   var type=AccessTools.TypeByName("MountedMissile");
   var method=type==null?null:AccessTools.Method(type,"AttachToHardpoint");
   if(method==null){Plugin.log.LogWarning("Spawn guard: AttachToHardpoint not found");return;}
   new Harmony("vector2080.fs12").Patch(method,finalizer:new HarmonyMethod(typeof(SpawnGuard),"Caught"));
  }catch(Exception e){Plugin.log.LogWarning("Spawn guard not applied: "+e.Message);}
 }
 static Exception Caught(Exception __exception,object __instance){
  if(__exception!=null&&reported++<20){
   var weapon=__instance as Component;
   Plugin.log.LogWarning("Spawn guard: weapon "+(weapon?weapon.name+" on "+weapon.transform.root.name:"unknown")+" failed to attach: "+__exception);
  }
  return null;
 }
}
}
