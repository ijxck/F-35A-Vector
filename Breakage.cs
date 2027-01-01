using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Gear legs that break off with the game's gear, and a shove for parts that come away.
public partial class Driver {
 class Leg { public Tire tire; public UnitPart part; public bool broke; }
 class Shove { public UnitPart part; public float until; }
 List<Leg> legs;
 float legsAt;
 readonly List<Shove> shoves=new List<Shove>();
 internal static bool GearBreakage=true;

 void Breakage(){
  if(preview)return;
  // Let the spawn settle first: what is already true then is not damage.
  if(legsAt==0)legsAt=Time.time+3f;
  if(legs==null&&Time.time>=legsAt)BindLegs();
  for(int i=legs==null?-1:legs.Count-1;i>=0;i--){
   var leg=legs[i];
   if(!leg.broke)continue;
   legs.RemoveAt(i);
   tires.Remove(leg.tire);
   if(leg.tire.hub.z>0)noseGearLost=true;
   if(crashed)continue;
   try{DropLeg(leg);}catch(Exception e){Plugin.log.LogWarning("Gear breakage: "+e);}
  }
  for(int i=shoves.Count-1;i>=0;i--){
   var s=shoves[i];
   if(!s.part||Time.time>s.until){shoves.RemoveAt(i);continue;}
   // The game may give the part its own body a moment after it lets go.
   var body=s.part.GetComponent<Rigidbody>();
   if(!body||body==ac.GetComponent<Rigidbody>())continue;
   var away=(s.part.transform.position-transform.position).normalized;
   body.linearVelocity+=away*4f-transform.up*1.5f;
   body.angularVelocity+=UnityEngine.Random.insideUnitSphere*3f;
   shoves.RemoveAt(i);
  }
 }
 void ShoveLater(UnitPart part){
  if(part)shoves.Add(new Shove{part=part,until=Time.time+.5f});
 }
 // Only the game's own gear break event counts. Guessing from the gear's state
 // dropped sound legs.
 void BindLegs(){
  legs=new List<Leg>();
  if(!GearBreakage)return;
  var field=typeof(LandingGear).GetField("onGearBreak",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
  if(field==null||!field.FieldType.IsGenericType||field.FieldType.GetGenericTypeDefinition()!=typeof(Action<>)){
   Plugin.log.LogWarning("Gear breakage off: the game's gear break event was not found");
   return;
  }
  var hook=typeof(Driver).GetMethod("GearHook",BindingFlags.Static|BindingFlags.NonPublic)
   .MakeGenericMethod(field.FieldType.GetGenericArguments()[0]);
  foreach(var tire in tires){
   if(!tire.contact)continue;
   var leg=new Leg{tire=tire,part=tire.contact.GetComponentInParent<UnitPart>()};
   var handler=(Delegate)hook.Invoke(null,new object[]{leg});
   field.SetValue(tire.contact,Delegate.Combine((Delegate)field.GetValue(tire.contact),handler));
   legs.Add(leg);
  }
  Plugin.trace?.LogInfo("Gear break event bound on "+legs.Count+" legs");
 }
 static Action<T> GearHook<T>(Leg leg){
  return _=>{leg.broke=true;Plugin.trace?.LogInfo("Gear broke: "+(leg.tire.hub.z>0?"nose":leg.tire.hub.x>0?"main right":"main left"));};
 }
 // Wheel, strut and linkages fall away as one loose body.
 void DropLeg(Leg leg){
  bool nose=leg.tire.hub.z>0;
  string side=leg.tire.hub.x>0?"_R":"_L";
  var wanted=nose?new[]{"F35_Wheel_Nose","F35_NoseFork","F35_NosePiston","F35_NoseCentralLinkage","F35_NoseUpperStrut"}
   :new[]{"F35_Wheel_Main"+side,"F35_Strut_Main"+side,"F35_Hydraulics_Main"+side};
  var pieces=poses.Where(p=>p&&wanted.Contains(p.name)&&Ours(p.transform)).Select(p=>p.transform).ToArray();
  if(pieces.Length==0)return;
  var wheel=leg.tire.wheel.GetComponentInChildren<Renderer>(true);
  var loose=new GameObject("Vector lost gear");
  looseBits.Add(loose);
  loose.layer=leg.part?leg.part.gameObject.layer:ac.gameObject.layer;
  loose.transform.position=wheel?wheel.bounds.center:leg.tire.wheel.position;
  var origin=Driver.Origin();
  if(origin)loose.transform.SetParent(origin,true);
  foreach(var piece in pieces){
   piece.SetParent(loose.transform,true);
   foreach(var child in piece.GetComponentsInChildren<Transform>(true)){
    child.gameObject.layer=skin.layer;
    if(child.name=="Vector world copy")child.gameObject.SetActive(false);
   }
  }
  var ball=loose.AddComponent<SphereCollider>();
  ball.radius=leg.tire.radius;
  foreach(var other in GetComponentsInChildren<Collider>(true))if(other!=ball)Physics.IgnoreCollision(ball,other);
  var body=loose.AddComponent<Rigidbody>();
  body.mass=nose?60:130;
  var own=ac.GetComponent<Rigidbody>();
  var outward=nose?transform.forward:transform.right*Mathf.Sign(leg.tire.hub.x);
  if(own)body.linearVelocity=own.GetPointVelocity(loose.transform.position)+outward*3f+transform.up*2f;
  body.angularVelocity=UnityEngine.Random.insideUnitSphere*6f;
  Destroy(loose,30f);
  Plugin.trace?.LogInfo("Vector lost "+(nose?"nose gear":"main gear"+side));
 }
}
}
