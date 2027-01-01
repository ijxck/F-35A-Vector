using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Vector2080 {
public partial class Driver {
 public Transform[] landingLamps,tipLamps;
 public float[] tipSides;
 Transform stick,throttle,piston;
 Vector3 lampLocal;
 float stickPitch,stickRoll,lever;
 bool controlsReady;
 static object LightField(object item,string key){
  return HarmonyLib.AccessTools.Field(item.GetType(),key)?.GetValue(item);
 }
 void LocateLights(){
  // Work on the inactive cloned aircraft, before UnitPart detaches for physics.
  var nose=new HashSet<Transform>();
  var wing=new HashSet<Transform>();
  var managers=GetComponentsInChildren<NavLights>(true);
  foreach(var manager in managers){
   var entries=Field<NavLights>("navLights").GetValue(manager) as Array;
   if(entries==null)continue;
   foreach(var entry in entries){
    if(entry==null)continue;
    var linked=LightField(entry,"gear") as LandingGear;
    var objects=LightField(entry,"objects") as GameObject[];
    if(objects==null)continue;
    foreach(var obj in objects){
     if(!obj)continue;
     var t=obj.transform;
     if(t==transform||!t.IsChildOf(transform)||obj.GetComponent<UnitPart>()||obj.GetComponent<LandingGear>()||obj.GetComponent<Rigidbody>())continue;
     var pos=transform.InverseTransformPoint(t.position);
     Plugin.trace?.LogInfo("Vector light "+obj.name+" at "+pos+" gear="+(bool)linked);
     if(Mathf.Abs(pos.x)>3.8f)wing.Add(t);
     else if(linked||(pos.z>3.3f&&pos.y<-.45f))nose.Add(t);
    }
   }
  }
  // Include standalone spotlights and flare objects outside the switch arrays.
  foreach(var t in GetComponentsInChildren<Transform>(true)){
   if(t==transform||t.GetComponent<UnitPart>()||t.GetComponent<LandingGear>()||t.GetComponent<Rigidbody>())continue;
   var id=t.name.ToLowerInvariant().Replace("_","").Replace(" ","");
   if(!id.Contains("navlight")&&!id.Contains("landinglight")&&!id.Contains("taxilight")&&!id.Contains("winglight")&&!t.GetComponent<Light>())continue;
   var p=transform.InverseTransformPoint(t.position);
   if(Mathf.Abs(p.x)>3.8f)wing.Add(t);
   else if(p.z>3.3f&&p.y<-.45f)nose.Add(t);
  }
  // Keep nested beam and halo transforms together.
  foreach(var t in wing.Where(t=>!wing.Any(parent=>parent!=t&&t.IsChildOf(parent))).ToArray()){
   float side=Mathf.Sign(transform.InverseTransformPoint(t.position).x);
   t.position=transform.TransformPoint(new Vector3(5.34f*side,.07f,-1.46f));
  }
  // Nested flare emitters can have authored offsets independent of the light group.
  tipLamps=wing.SelectMany(t=>t.GetComponentsInChildren<Transform>(true))
   .Distinct().Where(t=>!t.GetComponent<Rigidbody>()&&!t.GetComponent<UnitPart>())
   .OrderBy(t=>t.GetComponentsInParent<Transform>(true).Length).ToArray();
  tipSides=tipLamps.Select(t=>Mathf.Sign(transform.InverseTransformPoint(t.position).x)).ToArray();
  landingLamps=nose.Where(t=>!nose.Any(parent=>parent!=t&&t.IsChildOf(parent))).ToArray();
  Plugin.trace?.LogInfo("Vector lights: wing="+wing.Count+" nose="+landingLamps.Length);
 }
 // ---------- Landing gear handle ----------
 // The knob and its stem are part of the cockpit mesh; they are split off once
 // on the model so they can slide in their slot.
 const string GearHandleName="F35_LM 60 | Gear handle";
 const float GearHandleTravel=.04f; // metres, down the tilted panel
 static readonly Vector3 gearSlot=new Vector3(-.025f,.963f,.269f);
 static readonly Bounds[] gearPieces={Span(-.325f,.487f,6.067f,-.305f,.525f,6.123f),Span(-.324f,.504f,6.036f,-.299f,.545f,6.078f)};
 static Bounds Span(float x,float y,float z,float X,float Y,float Z){var b=new Bounds();b.SetMinMax(new Vector3(x,y,z),new Vector3(X,Y,Z));return b;}
 // Removes the handle's triangles from a mesh and returns them.
 static List<int> TakeHandle(Mesh mesh){
  var v=mesh.vertices;var t=mesh.triangles;
  var handle=new List<int>();var rest=new List<int>(t.Length);
  for(int i=0;i+2<t.Length;i+=3){
   bool ours=gearPieces.Any(b=>b.Contains(v[t[i]])&&b.Contains(v[t[i+1]])&&b.Contains(v[t[i+2]]));
   var to=ours?handle:rest;to.Add(t[i]);to.Add(t[i+1]);to.Add(t[i+2]);
  }
  if(handle.Count>0)mesh.triangles=rest.ToArray();
  return handle;
 }
 static void CutGearHandle(GameObject model){
  var tub=model.transform.Cast<Transform>().FirstOrDefault(x=>x.name.StartsWith("F35_LM 60 "));
  var filter=tub?tub.GetComponent<MeshFilter>():null;
  if(!filter){Plugin.log.LogWarning("Gear handle: cockpit mesh not found");return;}
  var full=filter.sharedMesh;var lod=tub.GetComponent<Lod>();
  // The reduced copies are made from the same vertices, so take it out of them too.
  if(lod){if(lod.mid&&lod.mid!=full)TakeHandle(lod.mid);if(lod.far&&lod.far!=full)TakeHandle(lod.far);}
  var tris=TakeHandle(full);
  if(tris.Count==0){Plugin.log.LogWarning("Gear handle: not found in the cockpit mesh");return;}
  var g=new GameObject(GearHandleName);
  g.transform.SetParent(model.transform,false);
  g.transform.localPosition=tub.localPosition;g.transform.localRotation=tub.localRotation;g.transform.localScale=tub.localScale;
  g.AddComponent<MeshFilter>().sharedMesh=Lod.Reduce(full,tris,GearHandleName);
  g.AddComponent<MeshRenderer>().sharedMaterial=tub.GetComponent<MeshRenderer>().sharedMaterial;
 }
 Transform gearHandle,gearHandleParent;
 Vector3 gearHandleRest,gearHandleSlide;
 float gearHandleDown;
 // The model is built with the handle up.
 void MoveGearHandle(float dt){
  if(!gearHandle)return;
  float want=ac.gearDeployed?1:0;
  if(!gearHandleParent){
   // Read on the first frame, after the skin has been hung on the airframe.
   gearHandleParent=gearHandle.parent;
   gearHandleRest=gearHandle.localPosition;
   gearHandleSlide=gearHandleParent.InverseTransformVector(skin.transform.TransformVector(-gearSlot.normalized*GearHandleTravel));
   gearHandleDown=want;
  }
  // Broken off with the cockpit: leave it where it fell.
  if(gearHandle.parent!=gearHandleParent)return;
  gearHandleDown=Mathf.MoveTowards(gearHandleDown,want,dt/.35f);
  gearHandle.localPosition=gearHandleRest+gearHandleSlide*Mathf.SmoothStep(0,1,gearHandleDown);
 }
 void SetupDetails(){
  gearHandle=skin.transform.Find(GearHandleName);
  stick=skin.transform.Find("Vector_Stick");
  throttle=skin.transform.Find("Vector_Throttle");
  var p=poses.FirstOrDefault(x=>x.name=="F35_NosePiston");
  if(p){
   piston=p.transform;
   lampLocal=Quaternion.Inverse(p.rot[30])*(new Vector3(.006f,-1.65f,5.03f)-p.pos[30]);
  }
 }
 // Nose gear gone: its lamps go dark and stay where they are.
 bool noseGearLost;
 Light[] lostLights;Renderer[] lostGlows;
 void LampsOut(){
  if(lostLights==null){
   var lamps=(landingLamps??new Transform[0]).Where(t=>t).ToArray();
   lostLights=lamps.SelectMany(t=>t.GetComponentsInChildren<Light>(true)).ToArray();
   lostGlows=lamps.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
  }
  // Every frame, in case the game switches them back on.
  foreach(var light in lostLights)if(light)light.enabled=false;
  foreach(var glow in lostGlows)if(glow)glow.enabled=false;
 }
 void AnimateDetails(float dt,float pitch,float roll){
  float s=controlsReady?1-Mathf.Exp(-18f*dt):1;
  controlsReady=true;
  stickPitch=Mathf.Lerp(stickPitch,Mathf.Clamp(pitch,-1,1),s);
  stickRoll=Mathf.Lerp(stickRoll,Mathf.Clamp(roll,-1,1),s);
  lever=Mathf.Lerp(lever,Mathf.Clamp01(inputs?.throttle??0),s);
  if(stick){
   var q=Quaternion.Euler(-12*stickPitch,0,-12*stickRoll);
   var pivot=new Vector3(.336f,.305f,5.816f);
   stick.localRotation=q;
   stick.localPosition=pivot-q*pivot;
  }
  Swing(throttle,new Vector3(-.353f,.255f,5.72f),Vector3.right,(lever-.5f)*30);
  MoveGearHandle(dt);
  if(tipLamps!=null)for(int i=0;i<tipLamps.Length;i++){
   var lamp=tipLamps[i]; if(!lamp)continue;
   var side=tipSides[i];
   if(IsLost(side))continue;
   lamp.position=transform.TransformPoint(new Vector3(side*5.303f,.079f,-1.62f));
  }
  if(noseGearLost)LampsOut();
  else if(piston&&landingLamps!=null){
   Vector3 point=piston.TransformPoint(lampLocal);
   foreach(var lamp in landingLamps)if(lamp)lamp.position=point;
  }
 }
}
}
