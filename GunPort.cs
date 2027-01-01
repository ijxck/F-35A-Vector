using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Holds the internal gun's firing point in the gun port. It is checked every
// frame and before every round, so anything that resets the gun is corrected.
public partial class Driver {
 // Aircraft space: x is negative to the left, z is forward. Measured from
 // F35_GunPort_Interior, just inside its forward lip.
 internal static Vector3 MuzzlePoint=new Vector3(-1.42f,.265f,3.72f);
 // Where the flash shows. Rounds never start here: it is inside the airframe.
 internal static Vector3 FlashPoint=new Vector3(-1.45f,.29f,3.75f);
 public Gun[] boundGuns;
 class GunFit { public Transform[] muzzles,movers,flashes; public ParticleSystem[] pinned; public Vector3 clear; public int checks; public float nextCheck; }
 readonly Dictionary<Gun,GunFit> gunFits=new Dictionary<Gun,GunFit>();
 float nextGunScan;

 void AlignGuns(){
  if(preview)return;
  if(Time.time>=nextGunScan){
   nextGunScan=Time.time+1f;
   if(boundGuns!=null)foreach(var gun in boundGuns)if(gun)AlignGun(gun);
   var sets=ac.weaponManager?.hardpointSets;
   if(sets!=null)foreach(var set in sets){
    if(set?.hardpoints==null)continue;
    foreach(var hp in set.hardpoints){
     var item=hp?.GetSpawnedPrefab();
     if(item)foreach(var gun in item.GetComponentsInChildren<Gun>(true))AlignGun(gun);
    }
   }
  }
  foreach(var fit in gunFits.Values)Hold(fit);
 }
 internal void AlignGun(Gun gun){
  if(preview||!gun)return;
  GunFit fit;
  if(!gunFits.TryGetValue(gun,out fit)){
   // A null entry means "looked at, leave alone".
   gunFits[gun]=null;
   try{gunFits[gun]=fit=Measure(gun);}catch(Exception e){Plugin.log.LogWarning(e);}
  }
  // Only the internal gun has a fit, so wing pods stay as they are.
  if(fit!=null)try{Convert25(gun);}catch(Exception e){Plugin.log.LogWarning("25mm: "+e);}
  Hold(fit);
 }
 void Hold(GunFit fit){
  if(fit==null)return;
  // Rounds pass through our own aircraft (BulletPass.cs), so they start at the port.
  // Without that patch they start clear of everything of ours in their path.
  if(RoundsPassSelf)fit.clear=MuzzlePoint;
  else if(Time.time>=fit.nextCheck&&(fit.checks==0||Time.time<gunUntil)){fit.nextCheck=Time.time+.25f;// Searching casts many rays, so the last point is kept while it stays clear.
   if(fit.checks++%8==0||Blocker(fit.clear)!=null)fit.clear=ClearPoint();}
  var spawn=fit.clear;
  var centre=Vector3.zero;int count=0;
  foreach(var m in fit.muzzles)if(m){centre+=m.position;count++;}
  if(count==0)return;
  var move=transform.TransformPoint(spawn)-centre*(1f/count);
  if(move.sqrMagnitude>=.0001f)foreach(var t in fit.movers)if(t)t.position+=move;
  var flash=transform.TransformPoint(FlashPoint);
  foreach(var t in fit.flashes)if(t)t.position=flash;
  // A flash on the muzzle object itself cannot move without moving the rounds,
  // so only the place it emits from is moved.
  foreach(var ps in fit.pinned)if(ps){var shape=ps.shape;shape.position=ps.transform.InverseTransformPoint(flash);}
 }
 // The point nearest the port with none of our own colliders ahead of it. It
 // moves out and up from the port, and never forward, so the gun stays put.
 Vector3 ClearPoint(){
  float side=MuzzlePoint.x<0?-1:1;
  for(int step=0;step<=12;step++)for(int up=0;up<=step;up++){
   var p=MuzzlePoint+new Vector3(side*.05f*(step-up),.05f*up,0);
   if(Blocker(p)==null)return p;
  }
  return MuzzlePoint;
 }
 // The name of one of our colliders in the 20 m ahead of this point, or null.
 string Blocker(Vector3 p){
  const float reach=20f,radius=.05f;
  var from=transform.TransformPoint(p+new Vector3(0,0,reach));
  foreach(var hit in Physics.SphereCastAll(from,radius,-transform.forward,reach,~0,QueryTriggerInteraction.Ignore))
   if(OnOwnParts(hit.collider.transform))return hit.collider.name;
  return null;
 }
 // Safe to move on its own: moving it cannot drag structure or physics along.
 bool Movable(Transform t){
  return t&&t!=transform&&t.IsChildOf(transform)&&
   !t.GetComponentInChildren<UnitPart>(true)&&!t.GetComponentInChildren<Rigidbody>(true)&&
   !t.GetComponentInChildren<Collider>(true);
 }
 string Place(Transform t)=>t?t.name+" "+transform.InverseTransformPoint(t.position).ToString("F2"):"none";
 // This aircraft and every part it was built with, separated or not.
 IEnumerable<Transform> OwnRoots(){
  yield return transform;
  foreach(var list in new[]{boundParts,shellParts})
   if(list!=null)foreach(var part in list)if(part)yield return part.transform;
 }
 bool OnOwnParts(Transform t){
  foreach(var root in OwnRoots())if(t.IsChildOf(root))return true;
  return false;
 }
 static Transform AsTransform(object item){
  var t=item as Transform;
  if(t)return t;
  var c=item as Component;
  if(c)return c.transform;
  var g=item as GameObject;
  if(g)return g.transform;
  if(item==null||item is UnityEngine.Object||item.GetType().IsPrimitive||item is string)return null;
  // A plain class holding the muzzle's transform.
  foreach(var f in item.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
   if(typeof(Transform).IsAssignableFrom(f.FieldType)){var inner=f.GetValue(item) as Transform;if(inner)return inner;}
  return null;
 }
 GunFit Measure(Gun gun){
  // Only the internal cannon: wing and tip pods stay where they are.
  bool internalGun=boundGuns!=null&&Array.IndexOf(boundGuns,gun)>=0;
  for(var t=gun.transform;t&&!internalGun;t=t.parent)internalGun=t.name.StartsWith(Cannon25Key);
  if(!internalGun)return null;
  var found=new List<Transform>();
  var field=AccessTools.Field(typeof(Gun),"muzzles");
  var value=field==null?null:field.GetValue(gun);
  var many=value as System.Collections.IEnumerable;
  if(many!=null&&!(value is Transform))foreach(var item in many){var t=AsTransform(item);if(t)found.Add(t);}
  else if(value!=null){var t=AsTransform(value);if(t)found.Add(t);}
  // The flash the game draws hangs on the muzzle object.
  foreach(var root in OwnRoots())foreach(var ps in root.GetComponentsInChildren<ParticleSystem>(true)){
   var parent=ps.transform.parent;
   if(ps.name.StartsWith("muzzleFlash")&&parent&&parent.name.StartsWith("muzzle"))found.Add(parent);
  }
  var muzzles=found.Distinct().Where(t=>t!=transform&&!t.GetComponentInChildren<UnitPart>(true)&&!t.GetComponentInChildren<Rigidbody>(true)).ToArray();
  if(muzzles.Length==0){Plugin.log.LogWarning("Gun not moved: no muzzle found for "+gun.name);return null;}
  List<Transform> flashes;List<ParticleSystem> pinned;
  FindFlashes(gun,muzzles,out flashes,out pinned);
  return new GunFit{muzzles=muzzles,movers=muzzles.Where(t=>!muzzles.Any(p=>p!=t&&t.IsChildOf(p))).ToArray(),flashes=flashes.OrderBy(Depth).ToArray(),pinned=pinned.ToArray()};
 }
 static int Depth(Transform t){int d=0;for(;t;t=t.parent)d++;return d;}
 // The game's flash and gun smoke: the gun's own list, anything under a muzzle,
 // and any effect left where the donor's muzzle was. Call before the muzzle moves.
 void FindFlashes(Gun gun,Transform[] muzzles,out List<Transform> flashes,out List<ParticleSystem> pinned){
  var found=new HashSet<ParticleSystem>();
  var field=AccessTools.Field(typeof(Gun),"muzzleParticles");
  var value=field==null?null:field.GetValue(gun);
  var many=value as System.Collections.IEnumerable;
  var items=new List<object>();
  if(many!=null&&!(value is Component))foreach(var item in many)items.Add(item);else items.Add(value);
  foreach(var item in items){var t=AsTransform(item);if(t)foreach(var ps in t.GetComponentsInChildren<ParticleSystem>(true))found.Add(ps);}
  foreach(var m in muzzles)foreach(var ps in m.GetComponentsInChildren<ParticleSystem>(true))found.Add(ps);
  foreach(var root in OwnRoots())foreach(var ps in root.GetComponentsInChildren<ParticleSystem>(true))
   if(muzzles.Any(m=>(ps.transform.position-m.position).sqrMagnitude<2.25f))found.Add(ps);
  flashes=new List<Transform>();pinned=new List<ParticleSystem>();
  foreach(var ps in found){
   var t=ps.transform;
   if(t.GetComponentInChildren<UnitPart>(true)||t.GetComponentInChildren<Rigidbody>(true))continue;
   bool holdsMuzzle=muzzles.Any(m=>m==t||m.IsChildOf(t));
   var shape=ps.shape;
   if(holdsMuzzle)pinned.Add(ps);
   else{shape.position=Vector3.zero;flashes.Add(t);}
  }
  if(found.Count==0)Plugin.log.LogWarning("Gun flash: no effect found for "+gun.name);
 }
}
}
