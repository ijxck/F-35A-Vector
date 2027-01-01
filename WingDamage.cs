using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
namespace Vector2080 {
public partial class Driver {
 // F35A_Registration wing boxes in aircraft space. Root to tip.
 static readonly Vector3[] centres={
  new Vector3(2.19828f,-.10913f,-.51081f),new Vector3(3.09729f,.05066f,-1.23330f),
  new Vector3(3.99630f,.06017f,-1.38091f),new Vector3(4.89531f,.07896f,-1.87194f)};
 static readonly Vector3[] sizes={
  new Vector3(.89901f,.59918f,4.89582f),new Vector3(.89901f,.23676f,2.97433f),
  new Vector3(.89901f,.188f,2.23608f),new Vector3(.89901f,.14692f,1.69367f)};
 public UnitPart[] wingParts;
 internal void WingTemplate(Aircraft aircraft){
  wingParts=new UnitPart[2];
  var parts=GetComponentsInChildren<UnitPart>(true);
  foreach(var set in aircraft.weaponManager.hardpointSets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!hp.transform.name.StartsWith(Marker)||!hp.part)continue;
    var i=hp.transform.name.EndsWith("L")?0:1;
    if(hp.part.name.ToLowerInvariant().Contains("wing"))wingParts[i]=hp.part;
   }
  }
  for(int i=0;i<2;i++){
   int sign=i==0?-1:1;
   if(!wingParts[i])wingParts[i]=parts.Where(x=>x is AeroPart&&x.name.ToLowerInvariant().Contains("wing")&&transform.InverseTransformPoint(x.transform.position).x*sign>.3f).OrderByDescending(x=>x.mass).FirstOrDefault();
  }
  Plugin.trace?.LogInfo("Wing mapping "+string.Join(", ",wingParts.Select(p=>p?p.name:"unbound")));
  if(!wingParts[0]||!wingParts[1]||wingParts[0]==wingParts[1]){wingParts=null;return;}
  Plugin.trace?.LogInfo("Checking Unity wing box compatibility. Native boxes remain unless activation is logged."); foreach(var part in wingParts){
   if(!part.transform.IsChildOf(transform)||part.transform==transform||part==aircraft.cockpit)return;
   if(Quaternion.Angle(part.transform.rotation,transform.rotation)>1f)return;
   if((part.transform.lossyScale-Vector3.one).sqrMagnitude>.001f)return;
   if(!part.GetComponents<BoxCollider>().Any(c=>c.enabled&&!c.isTrigger))return;
  }
  for(int i=0;i<2;i++){
   var part=wingParts[i];
   var old=part.GetComponents<BoxCollider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
   for(int j=0;j<4;j++){
    var v=centres[j];if(i==0)v.x=-v.x;
    var box=part.gameObject.AddComponent<BoxCollider>();
    box.center=part.transform.InverseTransformPoint(transform.TransformPoint(v));box.size=sizes[j];
    box.sharedMaterial=old[0].sharedMaterial;
   }
   foreach(var c in old)c.enabled=false;
  }
  Plugin.trace?.LogInfo("Unity wing boxes active: 4 per side");
 }
 class Exhaust {
  public Transform t;
  public Vector3 centre;
  public bool flame;
 }
 readonly List<Exhaust> exhausts=new List<Exhaust>();
 void RegisterExhaust(Renderer r,bool flame){
  var t=r.transform;
  if(t==transform||t.GetComponent<Collider>()||t.GetComponent<UnitPart>()||t.GetComponent<JetNozzle>())return;
  var b=r.localBounds;
  var mf=r.GetComponent<MeshFilter>();
  if(mf&&mf.sharedMesh)b=mf.sharedMesh.bounds;
  // The mouth of the flame is the forward end of its mesh in aircraft space.
  Vector3 centre=b.center;
  if(flame){
   Vector3 f=t.InverseTransformDirection(transform.forward);
   int axis=Mathf.Abs(f.x)>Mathf.Abs(f.y)?0:1;
   if(Mathf.Abs(f.z)>Mathf.Abs(f[axis]))axis=2;
   centre[axis]+=Mathf.Sign(f[axis])*b.extents[axis];
  }
  exhausts.Add(new Exhaust{t=t,centre=centre,flame=flame});
  Plugin.trace?.LogInfo("Vector exhaust "+r.name+" anchor "+centre+" bounds "+b.size);
 }
 void AlignExhaust(){
  if(boundNozzles.Length==0||!boundNozzles[0])return;
  foreach(var e in exhausts)if(e.t){
   // Recess both effects within the lip. Run after native flame scaling.
   var anchor=transform.TransformPoint(new Vector3(0,-.067f,e.flame?-5.04f:-5.105f));
   e.t.position+=anchor-e.t.TransformPoint(e.centre);
  }
 }
}
}

