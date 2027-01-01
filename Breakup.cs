using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// What a hit or a break looks like: torn metal thrown off, a crack of sound, and no
// broken section left hanging on the jet. Solid pieces only, no smoke or flame.
public partial class Driver {
 internal static bool Fragments=true;
 const int MaxFragments=160;
 static readonly List<float> fragmentEnds=new List<float>();
 static Mesh[] fragmentShapes;
 Material[] fragmentSkins;
 class Hang { public Zone zone; public float at; }
 readonly List<Hang> hanging=new List<Hang>();

 // Jagged, slightly bent plates, shared by every fragment.
 static void ShapeFragments(){
  if(fragmentShapes!=null&&fragmentShapes[0])return;
  fragmentShapes=new Mesh[6];
  for(int k=0;k<fragmentShapes.Length;k++){
   int corners=UnityEngine.Random.Range(4,8);
   var v=new Vector3[corners+1];var n=new Vector3[corners+1];var t=new int[corners*3];
   n[0]=Vector3.up;
   for(int i=0;i<corners;i++){
    float a=(i+UnityEngine.Random.Range(-.3f,.3f))*6.283f/corners,r=UnityEngine.Random.Range(.35f,1f);
    v[i+1]=new Vector3(Mathf.Cos(a)*r,UnityEngine.Random.Range(-.18f,.18f),Mathf.Sin(a)*r*.6f);
    n[i+1]=Vector3.up;
    t[i*3]=0;t[i*3+1]=(i+1)%corners+1;t[i*3+2]=i+1;
   }
   fragmentShapes[k]=new Mesh{name="Vector fragment",vertices=v,normals=n,triangles=t};
  }
 }
 // Throws plates from a point on the jet. They carry the jet's speed, then drag strips it.
 void Throw(Vector3 at,Vector3 outward,int count,float size,float speed,float spread){
  if(!Fragments||crashed||preview||!skin||exterior.Length==0||TooFarForDetail())return;
  fragmentEnds.RemoveAll(end=>Time.time>end);
  count=Mathf.Min(count,MaxFragments-fragmentEnds.Count);
  if(count<=0)return;
  ShapeFragments();
  // Outer paint, with pieces of primed and bare inner structure.
  if(fragmentSkins==null||!fragmentSkins[0])fragmentSkins=new[]{Paint(new Color(.27f,.28f,.3f)),Paint(new Color(.27f,.28f,.3f)),Primer(),Alloy()};
  var body=ac.GetComponent<Rigidbody>();
  var carried=body?body.GetPointVelocity(at):Vector3.zero;
  var origin=Driver.Origin();
  for(int i=0;i<count;i++){
   var g=new GameObject("Vector fragment");
   g.layer=skin.layer;
   g.transform.position=at+UnityEngine.Random.insideUnitSphere*spread;
   g.transform.rotation=UnityEngine.Random.rotation;
   // Mostly small flakes, with the odd large sheet.
   float roll=UnityEngine.Random.value;
   g.transform.localScale=Vector3.one*size*(.4f+1.6f*roll*roll*roll);
   if(origin)g.transform.SetParent(origin,true);
   g.AddComponent<MeshFilter>().sharedMesh=fragmentShapes[UnityEngine.Random.Range(0,fragmentShapes.Length)];
   var r=g.AddComponent<MeshRenderer>();
   r.sharedMaterial=fragmentSkins[UnityEngine.Random.Range(0,fragmentSkins.Length)];
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   var rb=g.AddComponent<Rigidbody>();
   rb.mass=1;rb.linearDamping=.7f;rb.angularDamping=.1f;
   rb.linearVelocity=carried+(outward+UnityEngine.Random.insideUnitSphere*.9f)*speed*UnityEngine.Random.Range(.5f,1.3f);
   rb.angularVelocity=UnityEngine.Random.insideUnitSphere*18;
   float life=UnityEngine.Random.Range(2.5f,4.5f);
   fragmentEnds.Add(Time.time+life);
   Destroy(g,life);
  }
 }
 // Called once when a section leaves the aircraft.
 void BreakBurst(Zone z){
  if(preview||!z.part)return;
  var at=transform.TransformPoint(z.root);
  var outward=(at-transform.position).normalized;
  Throw(at,outward,34,.19f,12,.6f);
  Throw(transform.TransformPoint(z.middle),outward,14,.32f,7,.8f);
  // The falling piece gets a ragged edge to match the hole it leaves.
  if(DamageHoles&&!TooFarForDetail()){
   breakTears.Enqueue(new BreakTear{zone=z,at=BreakPoint(z),fallen=true});
  }
  hanging.Add(new Hang{zone=z,at=Time.time+.6f});
 }
 // The game sometimes lets a section go without moving it, which left the broken nose
 // floating in front of the jet. Any piece still in place after a moment is dropped.
 void Hanging(){
  if(crashed){hanging.Clear();return;}
  for(int i=hanging.Count-1;i>=0;i--){
   var h=hanging[i];
   if(Time.time<h.at)continue;
   hanging.RemoveAt(i);
   Transform holder=null;
   foreach(var piece in h.zone.pieces)if(piece&&piece.parent&&piece.parent.name.StartsWith("Vector skin ")){holder=piece.parent;break;}
   if(!holder||(holder.parent&&holder.parent.name.StartsWith("Vector lost")))continue;
   var now=transform.InverseTransformPoint(holder.TransformPoint(h.zone.middle));
   if((now-h.zone.middle).sqrMagnitude>2.25f)continue;
   held.RemoveAll(x=>x.holder==holder);
   DropLoose(holder,h.zone);
   Plugin.trace?.LogInfo("Vector dropped hanging "+h.zone.name);
  }
 }
 // A section's skin falls as its own tumbling body.
 void DropLoose(Transform holder,Zone z){
  // In a crash the skin stays on its part and shatters with it.
  if(crashed){if(z.part)holder.SetParent(z.part.transform,true);return;}
  var drawn=holder.GetComponentsInChildren<Renderer>(true);
  var centre=holder.position;
  if(drawn.Length>0){
   var box=drawn[0].bounds;
   foreach(var r in drawn)box.Encapsulate(r.bounds);
   centre=box.center;
  }
  var loose=new GameObject("Vector lost "+z.name);
  looseBits.Add(loose);
  loose.transform.position=centre;
  loose.layer=z.part?z.part.gameObject.layer:ac.gameObject.layer;
  // Solid enough to land on the ground instead of sinking through it.
  var size=Vector3.one;
  if(drawn.Length>0){
   var all=drawn[0].bounds;
   foreach(var r in drawn)all.Encapsulate(r.bounds);
   size=Vector3.Max(all.size*.6f,Vector3.one*.15f);
  }
  var solid=loose.AddComponent<BoxCollider>();
  solid.size=size;
  foreach(var other in GetComponentsInChildren<Collider>(true))Physics.IgnoreCollision(solid,other);
  foreach(var p in shellParts??new UnitPart[0])if(p)foreach(var other in p.GetComponentsInChildren<Collider>(true))if(other!=solid)Physics.IgnoreCollision(solid,other);
  var origin=Driver.Origin();
  if(origin)loose.transform.SetParent(origin,true);
  holder.SetParent(loose.transform,true);
  foreach(var child in holder.GetComponentsInChildren<Transform>(true)){
   child.gameObject.layer=skin.layer;
   if(child.name=="Vector world copy")child.gameObject.SetActive(false);
  }
  var body=loose.AddComponent<Rigidbody>();
  // Bigger sections are heavier.
  body.mass=Mathf.Clamp(size.x*size.y*size.z*40f,20f,250f);body.linearDamping=.15f;
  var own=ac.GetComponent<Rigidbody>();
  var away=(centre-transform.position).normalized;
  if(own)body.linearVelocity=own.GetPointVelocity(centre)+away*5f-transform.up*1.5f;
  body.angularVelocity=UnityEngine.Random.insideUnitSphere*5f;
  // A torn panel catches the air on its flat side and flutters down.
  loose.AddComponent<VectorFlutter>().face=loose.transform.InverseTransformDirection(transform.up);
  Destroy(loose,60f);
 }

 // ---------- Nose: DIRCM goes with it ----------
 bool dircmLost;
 // Nose condition (1 = untouched) at which the DIRCM starts to suffer, and at which it stops.
 const float NoseHurt=.9f,NoseDead=.35f;
 bool dircmHurt;
 // 1 = healthy nose, 0 = about to fail.
 float NoseFit{get{
  var z=zones.Find(x=>x.name=="nose");
  return z==null?1:Mathf.InverseLerp(NoseDead,NoseHurt,z.shown);
 }}
 // A damaged nose window halves the reach at worst.
 float DircmReach=>DircmRange*Mathf.Lerp(.5f,1,NoseFit);
 bool NoseDestroyed(){
  var z=zones.Find(x=>x.name=="nose");
  if(z!=null)return z.lost||!z.part||Broken(z.part)||z.shown<=NoseDead;
  return noseHost!=null&&HealthOf(noseHost)<.3f;
 }
 bool DircmDestroyed(){
  bool destroyed=NoseDestroyed();
  if(destroyed&&!dircmLost&&!ac.disabled&&GameManager.IsLocalAircraft(ac))Say("DIRCM DESTROYED");
  dircmLost=destroyed;
  bool hurt=!destroyed&&NoseFit<1;
  if(hurt&&!dircmHurt&&!ac.disabled&&GameManager.IsLocalAircraft(ac))Say("DIRCM DEGRADED");
  dircmHurt=hurt;
  return destroyed;
 }
}
public class VectorFlutter:MonoBehaviour {
 public Vector3 face;
 Rigidbody body;float phase;
 void Start(){body=GetComponent<Rigidbody>();phase=UnityEngine.Random.value*6.283f;}
 void FixedUpdate(){
  if(!body||body.IsSleeping())return;
  var v=body.linearVelocity;
  if(v.sqrMagnitude<25)return;
  var n=transform.TransformDirection(face);
  float into=Vector3.Dot(v,n);
  body.AddForce(-n*Mathf.Clamp(into*Mathf.Abs(into)*.008f,-25f,25f),ForceMode.Acceleration);
  body.AddTorque(transform.right*Mathf.Sin(Time.time*5f+phase)*2.5f,ForceMode.Acceleration);
 }
}
}
