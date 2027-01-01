using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// The donor's colliders do not reach where the F-35's tailplanes and fins are, so
// rounds and obstacles passed through them. Each gets a hull made from its own skin.
public partial class Driver {
 void TailColliders(){
  if(preview||shellParts==null)return;
  try{
   // Taken before adding: the new hulls must never push against the aircraft itself.
   var own=new HashSet<Collider>(GetComponentsInChildren<Collider>(true));
   foreach(var p in boundParts)if(p)own.UnionWith(p.GetComponentsInChildren<Collider>(true));
   int made=0;
   foreach(var side in new[]{"_L","_R"}){
    int i=Array.IndexOf(shellKeys,"wing1b"+side);
    if(i<0||!shellParts[i])continue;
    var part=shellParts[i];
    var tailplane=new List<Vector3>();var fin=new List<Vector3>();
    foreach(var pair in attached){
     if(pair.Value!=part||!pair.Key)continue;
     var filter=pair.Key.GetComponent<MeshFilter>();
     if(!filter||!filter.sharedMesh)continue;
     foreach(var v in filter.sharedMesh.vertices){
      var at=transform.InverseTransformPoint(pair.Key.TransformPoint(v));
      if(at.z>-2.6f||Mathf.Abs(at.x)<1f)continue;
      (at.y>.3f?fin:tailplane).Add(at);
     }
    }
    foreach(var points in new[]{tailplane,fin}){
     var hull=Hull(part,points,own);
     if(hull){own.Add(hull);made++;}
    }
   }
   Plugin.trace?.LogInfo("Vector tail colliders: "+made+" of 4");
   WingColliders(own);
  }catch(Exception e){Plugin.log.LogWarning("Tail colliders: "+e);}
 }
 // The donor's wing colliders reach well past the F-35 wing. Each wing section
 // gets a hull from its own skin, and only then are the donor's switched off.
 void WingColliders(HashSet<Collider> own){
  int made=0,off=0;
  foreach(var name in new[]{"wing1a","wing2","wingtip","flap","aileron"})foreach(var side in new[]{"_L","_R"}){
   int i=Array.IndexOf(shellKeys,name+side);
   if(i<0||!shellParts[i])continue;
   var part=shellParts[i];
   var points=new List<Vector3>();
   foreach(var pair in attached){
    if(pair.Value!=part||!pair.Key)continue;
    // Gear doors and the hidden tip rails are not part of the wing's outline.
    string n=pair.Key.name;
    if(n.StartsWith("F35_Panel_Main")||n.StartsWith("F35_Wingtip_"))continue;
    var filter=pair.Key.GetComponent<MeshFilter>();
    if(!filter||!filter.sharedMesh)continue;
    foreach(var v in filter.sharedMesh.vertices){
     var at=transform.InverseTransformPoint(pair.Key.TransformPoint(v));
     if(Mathf.Abs(at.x)>1.75f&&at.z>-3.6f&&at.z<2.2f)points.Add(at);
    }
   }
   var old=part.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled&&!c.isTrigger&&!(c is WheelCollider)&&
    c.GetComponentInParent<UnitPart>()==part&&!c.GetComponentInParent<LandingGear>()).ToArray();
   var hull=Hull(part,points,own);
   if(!hull)continue;
   own.Add(hull);made++;
   if(name=="wingtip")WatchStrikes(part,hull,name+side,own);
   var body=part.GetComponentInParent<Rigidbody>();
   var mass=body?body.centerOfMass:Vector3.zero;
   var inertia=body?body.inertiaTensor:Vector3.one;
   var turned=body?body.inertiaTensorRotation:Quaternion.identity;
   foreach(var c in old){c.enabled=false;off++;}
   if(body){body.centerOfMass=mass;body.inertiaTensor=inertia;body.inertiaTensorRotation=turned;}
  }
  Plugin.trace?.LogInfo("Vector wing colliders: "+made+" added, "+off+" donor colliders off");
 }
 Collider Hull(UnitPart part,List<Vector3> points,HashSet<Collider> own){
  if(points.Count<4)return null;
  // The outermost points in many directions give the same outline with few corners.
  var corners=new HashSet<Vector3>();
  for(int k=0;k<96;k++){
   float y=1-2*(k+.5f)/96,r=Mathf.Sqrt(1-y*y),a=k*2.39996f;
   var way=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
   var best=points[0];
   foreach(var p in points)if(Vector3.Dot(p,way)>Vector3.Dot(best,way))best=p;
   corners.Add(best);
  }
  if(corners.Count<4)return null;
  // On the part's own object, so hits are counted against that part.
  var v=corners.Select(p=>part.transform.InverseTransformPoint(transform.TransformPoint(p))).ToArray();
  var t=new int[(v.Length-2)*3];
  for(int i=0;i<v.Length-2;i++){t[i*3]=0;t[i*3+1]=i+1;t[i*3+2]=i+2;}
  var mesh=new Mesh{name="Vector tail hull",vertices=v,triangles=t};
  // Keep the balance of the body as it was, so handling does not change.
  var body=part.GetComponentInParent<Rigidbody>();
  var mass=body?body.centerOfMass:Vector3.zero;
  var inertia=body?body.inertiaTensor:Vector3.one;
  var turned=body?body.inertiaTensorRotation:Quaternion.identity;
  var solid=part.gameObject.AddComponent<MeshCollider>();
  solid.convex=true;
  solid.sharedMesh=mesh;
  var donor=part.GetComponents<Collider>().FirstOrDefault(c=>c!=solid&&!c.isTrigger);
  if(donor)solid.sharedMaterial=donor.sharedMaterial;
  if(body){body.centerOfMass=mass;body.inertiaTensor=inertia;body.inertiaTensorRotation=turned;}
  foreach(var other in own)
   if(other&&other!=solid&&other.enabled&&other.gameObject.activeInHierarchy)Physics.IgnoreCollision(solid,other,true);
  return solid;
 }
}
}
