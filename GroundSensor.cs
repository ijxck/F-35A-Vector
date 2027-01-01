using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// EOTS / APG-85 ground search: hostile vehicles and buildings in line of sight
// are reported through the game's own detection call, well past visual range.
public partial class Driver {
 internal static float GroundKm=35;
 readonly Queue<Unit> groundQueue=new Queue<Unit>();
 float groundNext;
 Component groundDetector;
 MethodInfo groundDetect;
 bool groundFailed;

 static bool OnGround(Unit u){
  for(var t=u.GetType();t!=null;t=t.BaseType)if(t.Name=="GroundVehicle"||t.Name=="Building")return true;
  return false;
 }
 bool GroundReady(){
  if(groundDetect!=null&&groundDetector)return true;
  var type=AccessTools.TypeByName("TargetDetector");
  if(type!=null){
   groundDetector=ac.GetComponentsInChildren(type,true).FirstOrDefault();
   if(groundDetector)groundDetect=groundDetector.GetType()
    .GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.FlattenHierarchy)
    .Concat(type.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic))
    .FirstOrDefault(m=>m.Name=="DetectTarget"&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.IsAssignableFrom(typeof(Unit)));
  }
  if(groundDetect!=null)return true;
  groundFailed=true;
  Plugin.log.LogWarning("Ground sensor off: TargetDetector.DetectTarget not found");
  return false;
 }

 // Called every frame. The units are spread over frames to keep the cost low.
 void GroundSense(){
  if(groundFailed||GroundKm<=0||preview||!ac||ac.disabled||ac.NetworkHQ==null||!GameManager.IsLocalAircraft(ac))return;
  try{
   if(!GroundReady())return;
   if(groundQueue.Count==0){
    if(Time.time<groundNext)return;
    groundNext=Time.time+1;
    float reach=GroundKm*1000;
    foreach(var unit in UnitRegistry.allUnits)
     if(Hostile(unit)&&OnGround(unit)&&Range(unit)<=reach)groundQueue.Enqueue(unit);
    if(groundQueue.Count>0&&Time.frameCount%600==0)Plugin.trace?.LogInfo("Ground sensor: "+groundQueue.Count+" units in range");
    return;
   }
   for(int i=0;i<8&&groundQueue.Count>0;i++){
    var unit=groundQueue.Dequeue();
    // Terrain still hides targets.
    if(Hostile(unit)&&unit.LineOfSight(ac.transform.position,1000f))groundDetect.Invoke(groundDetector,new object[]{unit});
   }
  }catch(Exception e){groundFailed=true;Plugin.log.LogWarning("Ground sensor off: "+e);}
 }
}
}
