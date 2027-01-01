using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// 0.4.0: countermeasure upgrades and nose wheel steering.
// Game fields are reached by name, and only the Vector's own copy is changed.
public partial class Driver {
 const int FlareTotal=128;
 const float JamStrength=2.5f;   // 150% more effective
 const float JamPowerUse=.1f;    // 90% less power
 float steerShown;

 internal void UpgradeTemplate(Aircraft aircraft){
  boundGuns=GetComponentsInChildren<Gun>(true);
  foreach(var gun in boundGuns)try{Convert25(gun);}catch(Exception e){Plugin.log.LogWarning("25mm: "+e);}
  try{Engines();}catch(Exception e){Plugin.log.LogWarning(e);}
  try{Radars();}catch(Exception e){Plugin.log.LogWarning(e);}
  try{Flares();}catch(Exception e){Plugin.log.LogWarning(e);}
  try{Jammers();}catch(Exception e){Plugin.log.LogWarning(e);}
  try{SteeringGear();}catch(Exception e){Plugin.log.LogWarning(e);}
 }
 object[] Parts(string typeName){
  var type=AccessTools.TypeByName(typeName);
  if(type==null){Plugin.log.LogWarning("Upgrade: "+typeName+" not found");return new object[0];}
  return gameObject.GetComponentsInChildren(type,true).Cast<object>().ToArray();
 }
 static float Number(object o,string name){
  return (float)AccessTools.Field(o.GetType(),name).GetValue(o);
 }
 static void Put(object o,string name,object value){
  AccessTools.Field(o.GetType(),name).SetValue(o,value);
 }
 void Flares(){
  var ejectors=Parts("FlareEjector");
  if(ejectors.Length==0){Plugin.log.LogWarning("Upgrade: no flare ejectors, flare count unchanged");return;}
  for(int i=0;i<ejectors.Length;i++){
   int share=FlareTotal/ejectors.Length+(i<FlareTotal%ejectors.Length?1:0);
   Put(ejectors[i],"ammo",share);
   if(AccessTools.Field(ejectors[i].GetType(),"maxAmmo")!=null)Put(ejectors[i],"maxAmmo",share);
  }
  Plugin.trace?.LogInfo("Upgrade: flares="+FlareTotal+" over "+ejectors.Length+" ejectors");
 }
 void Jammers(){
  var jammers=Parts("RadarJammer");
  if(jammers.Length==0)Plugin.log.LogWarning("Upgrade: no radar jammer found, ECM unchanged");
  foreach(var jammer in jammers){
   float strength=Number(jammer,"jammingIntensity"),power=Number(jammer,"powerUsage");
   Put(jammer,"jammingIntensity",strength*JamStrength);
   Put(jammer,"powerUsage",power*JamPowerUse);
   Plugin.trace?.LogInfo("Upgrade: ECM intensity "+strength+" -> "+strength*JamStrength+", power "+power+" -> "+power*JamPowerUse);
  }
 }
 void SteeringGear(){
  var gears=boundGear.Where(g=>g).ToArray();
  // The nose leg is the one furthest forward.
  var nose=gears.OrderByDescending(g=>transform.InverseTransformPoint(g.transform.position).z).FirstOrDefault();
  if(!nose){Plugin.log.LogWarning("Upgrade: no landing gear, steering unchanged");return;}
  bool steering=(bool)AccessTools.Field(typeof(LandingGear),"steering").GetValue(nose);
  float steerLock=Number(nose,"steeringLock"),speed=Number(nose,"steeringSpeed");
  Plugin.trace?.LogInfo("Upgrade: nose gear "+nose.name+" steering="+steering+" lock="+steerLock+" speed="+speed);
  // Keep the donor's tuning where it has any. Fill in only what is missing.
  Put(nose,"steering",true);
  if(Mathf.Abs(steerLock)<1)Put(nose,"steeringLock",30f);
  if(speed<=0)Put(nose,"steeringSpeed",40f);
 }

 // Turns the visible nose wheel, fork and strut with the game's steering angle.
 static System.Reflection.FieldInfo steeringAngle;
 void Steer(float dt){
  if(preview)return;
  var nose=tires.FirstOrDefault(t=>t.hub.z>0);
  if(nose==null)return;
  float target=0;
  var gearLeg=nose.contact;
  if(gearLeg&&gear>=.999f&&gearLeg.WeightOnWheel(0f)){
   if(steeringAngle==null)steeringAngle=AccessTools.Field(typeof(LandingGear),"steeringAngle");
   var angle=steeringAngle;
   float steerLock=Number(gearLeg,"steeringLock");
   // Positive here always means the wheel points right for right pedal.
   if(angle!=null)target=(float)angle.GetValue(gearLeg)*Mathf.Sign(steerLock);
   else target=Mathf.Clamp(inputs?.yaw??0,-1,1)*Mathf.Abs(steerLock);
  }
  steerShown=Mathf.MoveTowards(steerShown,target,90*dt);
  // Each part was re-posed this frame, so the turn does not accumulate.
  var turn=Quaternion.AngleAxis(steerShown,Vector3.up);
  var axis=new Vector3(0,0,4.976f); // centre line of the nose piston
  TurnAbout(nose.wheel,axis,turn);
  foreach(var leg in nose.legs)foreach(Transform part in leg)TurnAbout(part,axis,turn);
 }
 static void TurnAbout(Transform t,Vector3 pivot,Quaternion turn){
  t.localPosition=pivot+turn*(t.localPosition-pivot);
  t.localRotation=turn*t.localRotation;
 }
}
}
