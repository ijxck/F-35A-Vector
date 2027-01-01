using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// A broken-off or destroyed part that hits the ground explodes, then shatters.
public class DebrisPart:MonoBehaviour {
 public UnitPart part;public Aircraft ac;public int layer;
 bool hit;float shatterAt;Vector3 point,velocity;
 static Vector3 lastBurst;static float lastBurstTime=-10;

 void OnCollisionEnter(Collision c){Touch(c);}
 void OnCollisionStay(Collision c){Touch(c);}
 void Touch(Collision c){
  if(hit||!part||!GetComponent<Rigidbody>())return;
  // Ground, buildings and vehicle hulls count. Other aircraft parts do not.
  if(!c.collider||c.collider.GetComponentInParent<UnitPart>())return;
  float speed=c.relativeVelocity.magnitude;
  if(speed>Driver.CrashSpeed&&ac&&(!c.rigidbody||ac.disabled)){
   var driver=ac.GetComponent<Driver>();
   if(driver)driver.Crash(c.contactCount>0?c.GetContact(0).point:transform.position);
  }
  bool loose=part.IsDetached();
  bool dead=!ac||ac.disabled;
  // A whole wreck needs a real crash, so a parked or landed one stays.
  if(!(loose&&speed>3f)&&!(dead&&speed>12f))return;
  if(!Driver.Disintegrate)return;
  hit=true;
  point=c.contactCount>0?c.GetContact(0).point:transform.position;
  velocity=GetComponent<Rigidbody>().linearVelocity;
  try{Explode(point);}catch(Exception e){Plugin.log.LogWarning(e);}
  shatterAt=Time.time+.15f;
 }
 static int shatterFrame;
 void Update(){
  // One part per frame, so several landing together do not stall one frame.
  if(!hit||shatterAt<=0||Time.time<shatterAt||Time.frameCount==shatterFrame)return;
  shatterFrame=Time.frameCount;
  shatterAt=0;
  try{Shatter();}catch(Exception e){Plugin.log.LogWarning(e);}
 }
 void Explode(Vector3 at){
  // Many parts landing together share one blast.
  if(Time.time-lastBurstTime<.4f&&(at-lastBurst).sqrMagnitude<36)return;
  lastBurst=at;lastBurstTime=Time.time;
  var root=new GameObject("Vector debris blast");
  root.transform.position=at;
  var origin=Driver.Origin();
  if(origin)root.transform.SetParent(origin,true);
  // The render pipeline won't let a Light be removed alone, so give it its own object.
  var flash=new GameObject("Vector debris flash");
  flash.transform.SetParent(root.transform,false);
  var light=flash.AddComponent<Light>();
  light.color=new Color(1,.6f,.2f);light.range=25;light.intensity=6;
  Destroy(flash,.15f);
  Destroy(root,6);
 }
 // Throws this part's largest skin pieces as they are and hides the rest. No mesh is
 // cut or copied, which is what stalled the frame on impact.
 const int MaxShards=24,ShardsPerPart=4;
 static readonly List<float> shardEnds=new List<float>();
 void Shatter(){
  var body=GetComponentInParent<Rigidbody>();
  var found=new List<MeshFilter>();
  foreach(var filter in GetComponentsInChildren<MeshFilter>(false)){
   var r=filter.GetComponent<MeshRenderer>();
   if(!r||!filter.sharedMesh||!r.enabled||r.forceRenderingOff||!OurSkin(filter.transform))continue;
   // Skin belonging to a child that flies on its own is left to that child.
   if(filter.GetComponentInParent<Rigidbody>()!=body)continue;
   var name=filter.gameObject.name;
   if(name=="Vector world copy")continue;
   found.Add(filter);
  }
  found.Sort((x,y)=>y.sharedMesh.bounds.size.sqrMagnitude.CompareTo(x.sharedMesh.bounds.size.sqrMagnitude));
  shardEnds.RemoveAll(end=>Time.time>end);
  var driver=ac?ac.GetComponent<Driver>():null;
  int count=driver&&driver.DebrisDetail()?Mathf.Min(ShardsPerPart,MaxShards-shardEnds.Count):0;
  foreach(var filter in found){
   var name=filter.gameObject.name;
   if(count>0&&name!="Vector damage hole"&&name!="Vector break face"){Fly(filter);count--;}
  }
  foreach(var filter in found)filter.gameObject.SetActive(false);
 }
 static bool OurSkin(Transform t){
  for(;t;t=t.parent)if(t.name.StartsWith("Vector skin ")||t.name.StartsWith("Vector exterior"))return true;
  return false;
 }
 void Fly(MeshFilter filter){
  var r=filter.GetComponent<MeshRenderer>();
  var t=filter.transform;
  var lod=filter.GetComponent<Lod>();
  // The reduced mesh is plenty for something tumbling through a blast.
  var mesh=lod&&lod.mid?lod.mid:filter.sharedMesh;
  var centre=r.bounds.center;
  var piece=new GameObject("Vector shard");
  piece.transform.position=centre;
  var origin=Driver.Origin();
  if(origin)piece.transform.SetParent(origin,true);
  var skin=new GameObject("Vector shard skin");
  skin.layer=layer;
  skin.transform.SetPositionAndRotation(t.position,t.rotation);
  skin.transform.localScale=t.lossyScale;
  skin.transform.SetParent(piece.transform,true);
  skin.AddComponent<MeshFilter>().sharedMesh=mesh;
  var copy=skin.AddComponent<MeshRenderer>();
  copy.sharedMaterial=r.sharedMaterial;
  var block=new MaterialPropertyBlock();
  r.GetPropertyBlock(block);copy.SetPropertyBlock(block);
  copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  var rb=piece.AddComponent<Rigidbody>();
  var away=centre-point;away.y=Mathf.Abs(away.y)+1;
  rb.linearVelocity=velocity*.35f+away.normalized*UnityEngine.Random.Range(6f,14f);
  rb.angularVelocity=UnityEngine.Random.insideUnitSphere*7;
  shardEnds.Add(Time.time+1.8f);
  Destroy(piece,1.8f);
 }
}
public partial class Driver {
 internal static bool Disintegrate=true;
 void ArmDebris(){
  if(preview||shellParts==null)return;
  var all=new HashSet<UnitPart>(GetComponentsInChildren<UnitPart>(true));
  // The game moves the cockpit out from under the aircraft, so take the skinned parts too.
  foreach(var p in shellParts)if(p)all.UnionWith(p.GetComponentsInChildren<UnitPart>(true));
  foreach(var part in all){
   var d=part.gameObject.AddComponent<DebrisPart>();
   d.part=part;d.ac=ac;d.layer=skin.layer;
  }
 }
}
}
