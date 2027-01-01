using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// The computer releases flares while an infrared missile is homing on the aircraft.
// It fires the flare station directly, so the pilot's selected countermeasure stays.
public partial class Driver {
 internal static KeyCode AutoFlareKey=KeyCode.Semicolon;
 internal static float AutoFlareRange=5000,AutoFlareInterval=.5f;
 static bool autoFlareOn=true,autoFlareBroken;
 float nextFlare;bool flareWarned;
 internal static bool IrStealthOn=true;
 internal static float IrHeatFactor=.4f;
 float irUntil,nextBurst,lastBurstStart;int burstLeft;bool irActive,irSearched;
 class Heat{public object source;public FieldInfo field;public IList list;public int index;public float normal,written=-1;}
 readonly List<Heat> heatSources=new List<Heat>();

 float InfraredArrival(){
  float soonest=float.MaxValue;
  var body=ac.GetComponent<Rigidbody>();
  var own=body?body.linearVelocity:Vector3.zero;
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(!m||m.disabled||!(m.targetID==ac.persistentID))continue;
   var to=transform.position-m.transform.position;
   float range=to.magnitude;
   if(range>AutoFlareRange||m.GetSeekerType()!="IR")continue;
   var rb=m.GetComponent<Rigidbody>();
   // With no velocity to read, assume a typical closing speed.
   float closing=rb?Vector3.Dot(rb.linearVelocity-own,to/Mathf.Max(range,1)):600;
   if(closing<=0)continue; // already past, or falling behind
   soonest=Mathf.Min(soonest,range/closing);
  }
  return soonest;
 }
 // Returns false when there is no flare station with rounds left.
 bool PopFlareStation(){
  var manager=AccessTools.Field(typeof(Aircraft),"countermeasureManager").GetValue(ac);
  var stations=(IList)AccessTools.Field(manager.GetType(),"countermeasureStations").GetValue(manager);
  foreach(var station in stations){
   var items=(IEnumerable)AccessTools.Field(station.GetType(),"countermeasures").GetValue(station);
   var ejectors=items.Cast<object>().Where(x=>x.GetType().Name=="FlareEjector").ToArray();
   if(ejectors.Length==0)continue;
   if(ejectors.Sum(x=>AmmoIn(x,"ammo"))<=0)return false;
   AccessTools.Method(station.GetType(),"Fire").Invoke(station,new object[]{ac});
   return true;
  }
  return false;
 }
 static int AmmoIn(object o,string name)=>Convert.ToInt32(AccessTools.Field(o.GetType(),name).GetValue(o));
 void AutoFlares(){
  if(preview||autoFlareBroken||!GameManager.IsLocalAircraft(ac))return;
  if(!GetComponent<IrStepper>())gameObject.AddComponent<IrStepper>().driver=this;
  if(Input.GetKeyDown(AutoFlareKey)){
   autoFlareOn=!autoFlareOn;
   Say(autoFlareOn?"Auto flares on":"Auto flares off");
   if(!autoFlareOn){irUntil=0;burstLeft=0;}
  }
  if(!autoFlareOn||gone||ac.disabled){irUntil=0;burstLeft=0;return;}
  if(Time.time<nextFlare)return;
  nextFlare=Time.time+.1f;
  try{
   float arrival=InfraredArrival();
   if(arrival==float.MaxValue){flareWarned=false;burstLeft=0;nextBurst=0;return;}
   if(IrStealthOn)irUntil=Time.time+1;
   // One flare while it is far out, pairs closer in, threes at the end.
   int size=arrival>5?1:arrival>2?2:3;
   float gap=AutoFlareInterval*(arrival>5?3:arrival>2?2.4f:2);
   if(burstLeft==0){
    // A missile moving into a nearer band does not wait out the longer gap.
    if(Time.time<Mathf.Min(nextBurst,lastBurstStart+gap))return;
    burstLeft=size;lastBurstStart=Time.time;nextBurst=Time.time+gap;
   }
   if(PopFlareStation()){
    burstLeft--;
    flareUntil=Time.time+.45f; // open the flare doors
    if(!flareWarned){Say(IrStealthOn?"Auto flares, IR stealth":"Auto flares");flareWarned=true;}
   }else{
    burstLeft=0;
    if(!flareWarned){Say("FLARES EMPTY");flareWarned=true;}
   }
  }catch(Exception e){autoFlareBroken=true;irUntil=0;Plugin.log.LogWarning("Auto flares off: "+e);}
 }

 // Runs ahead of the engine each physics step.
 internal void IrStep(){
  if(preview||!ac)return;
  bool on=Time.time<irUntil&&!gone&&!ac.disabled;
  // Leave the throttle alone for take-off and landing.
  var body=ac.GetComponent<Rigidbody>();
  if(on&&inputs!=null&&!ac.gearDeployed&&body&&body.linearVelocity.magnitude>120)
   inputs.throttle=Mathf.Min(inputs.throttle,burnerFrom-.02f);
  if(!on&&!irActive)return;
  try{
   if(!irSearched)FindHeat();
   foreach(var h in heatSources){
    float now=(float)h.field.GetValue(h.source);
    // Anything other than our own last value is the game's current figure.
    if(h.written<0||!Mathf.Approximately(now,h.written))h.normal=now;
    h.written=on?h.normal*IrHeatFactor:-1;
    h.field.SetValue(h.source,on?h.written:h.normal);
    if(h.list!=null)h.list[h.index]=h.source;
   }
   irActive=on;
  }catch(Exception e){IrStealthOn=false;irActive=false;Plugin.log.LogWarning("IR stealth off: "+e);}
 }
 void FindHeat(){
  irSearched=true;
  const BindingFlags all=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
  var seen=new HashSet<object>();
  Action<object,IList,int> add=(source,list,index)=>{
   if(source==null||!seen.Add(source))return;
   var field=source.GetType().GetFields(all).FirstOrDefault(f=>f.FieldType==typeof(float)&&f.Name.ToLowerInvariant().Contains("intensity"));
   if(field!=null)heatSources.Add(new Heat{source=source,field=field,list=list,index=index});
  };
  foreach(var part in ac.GetComponentsInChildren<MonoBehaviour>(true)){
   if(!part)continue;
   for(var type=part.GetType();type!=null&&type!=typeof(MonoBehaviour);type=type.BaseType)
    foreach(var f in type.GetFields(all)){
     var value=f.GetValue(part);
     if(f.FieldType.Name=="IRSource")add(value,null,0);
     var list=value as IList;
     if(list==null)continue;
     for(int i=0;i<list.Count;i++)if(list[i]!=null&&list[i].GetType().Name=="IRSource")add(list[i],list,i);
    }
  }
  Plugin.trace?.LogInfo("IR stealth: "+heatSources.Count+" heat sources found"+(heatSources.Count==0?", afterburner cut only":""));
 }
}
}

namespace Vector2080 {
[DefaultExecutionOrder(-500)]
class IrStepper:MonoBehaviour{
 internal Driver driver;
 void FixedUpdate(){if(driver&&driver.enabled)driver.IrStep();}
}
}
