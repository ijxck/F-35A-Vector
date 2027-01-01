using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// 0.73.0: battle damage leaks fuel, weakens the controls and raises radar cross-section.
public partial class Driver {
 internal static float LeakRate=1f,DamageRcsScale=1f;
 internal static bool DamageHydraulics=true;
 // Share of the tank lost per second.
 const float LeakPerSection=.0012f,LeakPerLostSection=.0025f,MaxLeak=.006f;
 // Radar cross-section added, game units. Clean is 0.0010.
 const float RcsPerDamagedSection=.004f,RcsPerLostSection=.006f;
 // Control authority left with the hydraulics shot out.
 const float LeastAuthority=.45f;

 float nextLeak,lastLeak,tankSize=-1,authority=1;
 bool leaking,hydraulicsHit;

 static bool Named(Zone z,params string[] keys)=>keys.Contains(z.name.Split('_',' ')[0]);
 // The game's engine fire throws spark dots. Only that layer is hidden; its flames and smoke stay.
 // One scene search shared by every jet, at most twice a second.
 static readonly List<ParticleSystemRenderer> fireSparks=new List<ParticleSystemRenderer>();
 static float nextSparkSearch;
 void HideFireSparks(){
  var engine=hosts.Find(h=>h.name=="engine");
  if(!ac.disabled&&!zones.Any(z=>z.lost||z.shown<1f)&&(engine==null||HealthOf(engine)>=1))return;
  // The game's parts are not children of the aircraft in flight, so search by name nearby.
  if(Time.time>=nextSparkSearch){
   nextSparkSearch=Time.time+.5f;
   fireSparks.Clear();
   foreach(var r in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
    if(r.name=="engineFire1Sparks")fireSparks.Add(r);
  }
  foreach(var r in fireSparks)
   if(r&&!r.forceRenderingOff&&(r.transform.position-transform.position).sqrMagnitude<225)r.forceRenderingOff=true;
 }
 void Leaks(){
  if(preview||Time.time<nextLeak)return;
  nextLeak=Time.time+.5f;
  HideFireSparks();
  float dt=lastLeak>0?Mathf.Min(Time.time-lastLeak,1f):0;
  lastLeak=Time.time;
  float leak=0,pressure=1,roll=1;
  foreach(var z in zones){
   if(Named(z,"fuselage","Fighter1","wing","wing1a","wing1b","wing2"))
    leak+=z.lost?LeakPerLostSection:LeakPerSection*Mathf.Clamp01((.75f-z.shown)/.75f);
   if(!z.lost&&Named(z,"fuselage","Fighter1","tail"))pressure=Mathf.Min(pressure,z.shown);
   if(Named(z,"aileron","flap"))roll-=z.lost?.12f:.08f*Mathf.Clamp01((.6f-z.shown)/.6f);
  }
  leak=Mathf.Min(leak,MaxLeak)*LeakRate;
  authority=DamageHydraulics?Output(pressure,LeastAuthority)*Mathf.Clamp(roll,.6f,1):1;

  bool nowLeaking=leak>0&&!ac.disabled&&ac.GetFuelQuantity()>0;
  if(nowLeaking){
   if(tankSize<0)tankSize=ac.GetFuelTanks().Where(t=>t).Sum(t=>t.FuelCapacity);
   if(dt>0&&tankSize>0)ac.UseFuel(Mathf.Min(leak*tankSize*dt,ac.GetFuelQuantity()));
  }
  bool nowHit=authority<.95f;
  if(GameManager.IsLocalAircraft(ac)){
   if(nowLeaking&&!leaking)Say("FUEL LEAK");
   if(nowHit&&!hydraulicsHit)Say("HYDRAULICS DAMAGED");
  }
  leaking=nowLeaking;hydraulicsHit=nowHit;
 }
 // Torn and missing skin reflects more radar energy.
 static float DamageSignature(Aircraft a){
  var d=a.GetComponent<Driver>();
  if(!d||d.preview||DamageRcsScale<=0)return 0;
  float added=0;
  foreach(var z in d.zones)
   added+=z.lost?RcsPerLostSection:z.shown<.97f?RcsPerDamagedSection*(1-z.shown):0;
  return added*DamageRcsScale;
 }
}
}
