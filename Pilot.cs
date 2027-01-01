using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// The game's own pilot, taken from the donor aircraft and moved into the F-35 seat.
public partial class Driver {
 // The donor's cockpit view point, saved on the prefab before it is replaced.
 public Vector3 donorEye;
 public bool hasDonorEye;
 readonly List<Renderer> pilot=new List<Renderer>();
 // The donor's ejection seat: hidden while seated, as the F-35 model has its own.
 readonly List<Renderer> donorSeat=new List<Renderer>();
 Transform pilotCockpit;
 readonly Dictionary<Transform,Vector3> pilotSeat=new Dictionary<Transform,Vector3>();

 static bool Named(UnityEngine.Object o){return o&&o.name.IndexOf("pilot",StringComparison.OrdinalIgnoreCase)>=0;}
 bool IsPilot(Renderer r){
  var skinned=r as SkinnedMeshRenderer;
  var filter=r.GetComponent<MeshFilter>();
  if(Named(skinned?skinned.sharedMesh:filter?filter.sharedMesh:null))return true;
  for(var t=r.transform;t&&t!=transform;t=t.parent)if(Named(t))return true;
  return false;
 }
 static float MeshSize(Renderer r){
  var skinned=r as SkinnedMeshRenderer;
  var filter=r.GetComponent<MeshFilter>();
  var mesh=skinned?skinned.sharedMesh:filter?filter.sharedMesh:null;
  return mesh?Vector3.Scale(mesh.bounds.size,r.transform.lossyScale).magnitude:0;
 }
 float pilotSearchAt;
 bool pilotSearched;
 static bool pilotListed;
 // The object to move: the whole pilot, including the bones of a skinned model.
 // Never the cockpit itself or anything holding it.
 bool Holds(Transform t){return t==transform||(pilotCockpit&&pilotCockpit.IsChildOf(t));}
 Transform PilotRoot(Renderer r){
  var root=r.transform;
  while(root.parent&&!Holds(root.parent)&&Named(root.parent))root=root.parent;
  var skinned=r as SkinnedMeshRenderer;
  if(skinned&&skinned.rootBone)
   while(root&&!Holds(root)&&!skinned.rootBone.IsChildOf(root))root=root.parent;
  return !root||Holds(root)?null:root;
 }
 void BuildPilot(){
  pilot.Clear();pilotSeat.Clear();donorSeat.Clear();
  pilotSearched=false;pilotSearchAt=Time.time+3f;
  FindPilot();
 }
 // Records every mesh around the old and new seats, so a missed pilot can be named.
 void ListCockpit(){
  if(pilotListed||preview||!Plugin.Verbose)return;
  pilotListed=true;
  var seats=new[]{pilotEye.position,transform.TransformPoint(hasDonorEye?donorEye:pilotEye.localPosition)};
  int count=0;
  foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   var skinned=r as SkinnedMeshRenderer;
   if(!(r is MeshRenderer||skinned)||r.transform.IsChildOf(skin.transform))continue;
   if(!r.transform.IsChildOf(transform)&&!seats.Any(s=>(r.bounds.center-s).sqrMagnitude<6.25f))continue;
   var path=r.name;
   for(var t=r.transform.parent;t;t=t.parent)path=t.name+"/"+path;
   Plugin.trace?.LogInfo("Pilot list: "+path+" skinned="+(bool)skinned+" size="+MeshSize(r).ToString("F2")
    +" at="+transform.InverseTransformPoint(r.bounds.center)+" enabled="+r.enabled+" active="+r.gameObject.activeInHierarchy);
   if(++count>=250)break;
  }
 }
 void FindPilot(){
  // The game separates the cockpit from the aircraft's own object at spawn,
  // and the pilot goes with it, so both are searched.
  var part=ac?ac.cockpit as UnitPart:null;
  pilotCockpit=part?part.transform:null;
  var found=GetComponentsInChildren<Renderer>(true).AsEnumerable();
  if(pilotCockpit)found=found.Concat(pilotCockpit.GetComponentsInChildren<Renderer>(true)).Distinct();
  var all=found
   .Where(r=>(r is MeshRenderer||r is SkinnedMeshRenderer)&&!r.transform.IsChildOf(skin.transform)&&!attached.ContainsKey(r.transform)).ToArray();
  var oldSeat=transform.TransformPoint(donorEye);
  foreach(var r in all){
   float size=MeshSize(r);
   if(pilot.Contains(r)||size<.3f||size>3.5f)continue;
   // By name, or a skinned model sitting where the donor's pilot looked out from.
   bool seated=hasDonorEye&&r is SkinnedMeshRenderer&&(r.bounds.center-oldSeat).sqrMagnitude<1.7f;
   if(r.name.IndexOf("EjectionSeat",StringComparison.OrdinalIgnoreCase)>=0){
    if(!donorSeat.Contains(r))donorSeat.Add(r);
   }else if(IsPilot(r)||seated)pilot.Add(r);
  }
  if(pilot.Count==0){Plugin.log.LogWarning("Pilot: the game's pilot was not found among "+all.Length+" meshes");return;}
  original=original.Except(pilot).Except(donorSeat).ToArray();
  var shift=hasDonorEye?pilotEye.localPosition-donorEye:Vector3.zero;
  foreach(var r in pilot){
   r.forceRenderingOff=false;
   var root=PilotRoot(r);
   if(!root){Plugin.log.LogWarning("Pilot: cannot move "+r.name);continue;}
   // A part inside another pilot part moves with it.
   if(pilotSeat.Keys.Any(k=>root.IsChildOf(k)))continue;
   foreach(var k in pilotSeat.Keys.Where(k=>k.IsChildOf(root)).ToArray()){k.position-=transform.rotation*shift;pilotSeat.Remove(k);}
   root.position+=transform.rotation*shift;
   pilotSeat[root]=root.localPosition;
  }
  Plugin.trace?.LogInfo("Pilot: game pilot "+string.Join(", ",pilot.Select(r=>r.name).ToArray())+", moved by "+shift);
 }
 // Hidden from the pilot's own camera. After ejection the game handles it.
 void ShowPilot(bool cockpit){
  // The game may add its pilot after the aircraft starts, so look once more.
  if(!pilotSearched&&!preview&&!gone&&Time.time>=pilotSearchAt){
   pilotSearched=true;
   ListCockpit();
   if(pilot.Count==0)FindPilot();
  }
  foreach(var r in pilot)if(r)r.forceRenderingOff=cockpit&&!gone;
  foreach(var r in donorSeat)if(r)r.forceRenderingOff=!gone;
  if(!gone)foreach(var seat in pilotSeat)if(seat.Key)seat.Key.localPosition=seat.Value;
 }
}
}
