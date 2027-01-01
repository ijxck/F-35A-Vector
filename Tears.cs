using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// 0.18.0: the F-35's own damage model. Own toughness and break point per section,
// and the skin itself is cut open where it is hit, with peeled edges and ribs inside.
public partial class Driver {
 // section, toughness (1 = 100 points of damage), health at which it breaks off
 static readonly Dictionary<string,float[]> Sections=new Dictionary<string,float[]>{
  {"fuselage",new[]{1.6f,-120f}},{"Fighter1",new[]{1.4f,-80f}},{"tail",new[]{1.2f,-60f}},
  {"cockpit",new[]{1f,-60f}},{"nose",new[]{.6f,-20f}},{"cheek",new[]{1.1f,-60f}},{"intake",new[]{1f,-40f}},
  {"wing1a",new[]{1.5f,-80f}},{"wing2",new[]{1.2f,-50f}},{"wingtip",new[]{.8f,-20f}},{"wing1b",new[]{1f,-40f}},
  {"aileron",new[]{1.5f,25f}},{"flap",new[]{1.5f,25f}},{"weaponbay",new[]{1.2f,-60f}}};

 // Scales how much damage each section takes. 1 = this version's standard.
 internal static float Survivability=1;
 const float ToughnessBoost=1f,BreakBoost=1f;
 void Toughen(string key,UnitPart part){
  float[] s;
  if(!Sections.TryGetValue(key.Split('_')[0],out s))return;
  try{
   AccessTools.Field(typeof(UnitPart),"structuralThreshold").SetValue(part,s[1]<0?s[1]*BreakBoost:0);
   var field=AccessTools.Field(typeof(UnitPart),"armorProperties");
   var armor=field.GetValue(part);
   // Copy first: the object can be shared with the donor aircraft.
   var copy=AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(armor,null);
   foreach(var n in new[]{"pierceTolerance","blastTolerance","fireTolerance"}){
    var f=AccessTools.Field(copy.GetType(),n);
    f.SetValue(copy,Mathf.Max((float)f.GetValue(copy),.01f)*s[0]*ToughnessBoost*Survivability);
   }
   field.SetValue(part,copy);
  }catch(Exception e){Plugin.log.LogWarning("F-35 toughness "+key+": "+e.Message);}
 }
 // Flight loads cannot break a flap joint while the flap is above half condition.
 // Below that the joint can fail again, at four times the game's strength.
 readonly Dictionary<Joint,Vector2> flapJoints=new Dictionary<Joint,Vector2>();
 void StrengthenFlap(string key,UnitPart part){
  if(!key.StartsWith("flap")&&!key.StartsWith("aileron"))return;
  bool sound=health==null||Condition(part,(float)health.GetValue(part))>.5f;
  foreach(var joint in part.GetComponents<Joint>()){
   Vector2 limit;
   if(!flapJoints.TryGetValue(joint,out limit)){
    flapJoints[joint]=limit=new Vector2(joint.breakForce,joint.breakTorque);
    Plugin.trace?.LogInfo("Flap joint "+key+": force "+limit.x+" torque "+limit.y);
   }
   joint.breakForce=sound?float.PositiveInfinity:limit.x*4;
   joint.breakTorque=sound?float.PositiveInfinity:limit.y*4;
  }
 }
 // 1 = untouched, 0 = about to break off.
 static System.Reflection.FieldInfo breakPoint;
 static float Condition(UnitPart part,float hp){
  if(breakPoint==null)breakPoint=AccessTools.Field(typeof(UnitPart),"structuralThreshold");
  float limit=(float)breakPoint.GetValue(part);
  return Mathf.Clamp01((hp-limit)/(100-limit));
 }

 // ---------- Where the hits landed (aircraft space) ----------
 internal readonly List<Vector3> hitMarks=new List<Vector3>();
 internal void Hit(Vector3 local){lastHit=local;lastHitAt=Time.time;hitMarks.Add(local);if(hitMarks.Count>24)hitMarks.RemoveAt(0);}
 public static void AfterRegisterHit(Unit hitUnit,Vector3 relativePos){
  var d=hitUnit?hitUnit.GetComponent<Driver>():null;
  if(d)d.Hit(relativePos);
 }
 public static void BeforeFrag(Vector3 origin,Collider fragTarget){
  var d=fragTarget?fragTarget.GetComponentInParent<Driver>():null;
  if(d)d.Hit(d.transform.InverseTransformPoint(fragTarget.ClosestPoint(origin)));
 }

 // ---------- Tears ----------
 class Torn {
  public readonly Dictionary<MeshFilter,Mesh> originals=new Dictionary<MeshFilter,Mesh>();
  public readonly List<GameObject> extra=new List<GameObject>();
  public int count,want;
  public readonly Dictionary<MeshFilter,Inside> insides=new Dictionary<MeshFilter,Inside>();
  public readonly HashSet<long> edges=new HashSet<long>(); // edges of triangles already removed
  public readonly List<Vector3> spots=new List<Vector3>();
 }
 readonly Dictionary<Zone,Torn> torn=new Dictionary<Zone,Torn>();

 Material Paint(Color colour){
  var m=new Material(exterior[0].sharedMaterial);
  m.mainTexture=null;m.color=colour;
  m.SetFloat("_Smoothness",.08f);m.SetFloat("_Metallic",0);m.SetFloat("_Cull",0);
  return m;
 }
 void Holes(Zone z,float left){
  if(!DamageHoles||z.lost)return;
  Torn state;
  if(!torn.TryGetValue(z,out state))torn[z]=state=new Torn();
  if(left>.97f){Mend(state);return;}
  state.want=Mathf.CeilToInt((1-left)*7);
 }
 internal static float HoleSize=1;
 // ---------- Cost control ----------
 // Reading a mesh from Unity copies all of it, so each one is read once.
 class Shape { public Vector3[] v,n; public Vector2[] u; public int[] t; public Bounds box; public int[] open; public TriGrid grid; }
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Mesh,Shape> meshData=new System.Runtime.CompilerServices.ConditionalWeakTable<Mesh,Shape>();
 static Shape Read(Mesh mesh)=>meshData.GetValue(mesh,m=>new Shape{v=m.vertices,n=m.normals,u=m.uv,t=m.triangles,box=m.bounds});
 static float ScaleOf(Transform t)=>Mathf.Max(.0001f,Mathf.Abs(t.lossyScale.x));
 // Other aircraft too far off to show detail. The distance allows for zoom.
 bool TooFarForDetail(){
  if(GameManager.IsLocalAircraft(ac))return false;
  var cam=Camera.main;
  if(!cam)return false;
  return Vector3.Distance(cam.transform.position,transform.position)
   *Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)/Mathf.Tan(30*Mathf.Deg2Rad)>LodFar;
 }
 static int slowLogged;
 static void Timed(string what,System.Diagnostics.Stopwatch watch){
  double ms=watch.Elapsed.TotalMilliseconds;
  if(ms<4||slowLogged>=40)return;
  slowLogged++;
  Plugin.trace?.LogInfo("DamagePerf: "+what+" took "+ms.ToString("F1")+" ms");
 }
 // The nearest skin triangle to any of these world points, closer than best (metres squared).
 bool Nearest(MeshFilter[] filters,Vector3[] targets,float best,out MeshFilter found,out int triangle,out int target)=>
  Search(filters,targets,best,true,out found,out triangle,out target)||Search(filters,targets,best,false,out found,out triangle,out target);
 bool Search(MeshFilter[] filters,Vector3[] targets,float best,bool outer,out MeshFilter found,out int triangle,out int target){
  found=null;triangle=0;target=-1;
  var local=new Vector3[targets.Length];var near=new int[targets.Length];
  foreach(var f in filters){
   var s=Read(f.sharedMesh);var tf=f.transform;float square=ScaleOf(tf)*ScaleOf(tf);
   int count=0;
   for(int k=0;k<targets.Length;k++){
    var p=tf.InverseTransformPoint(targets[k]);
    // Nothing in this mesh can beat the best if its whole box is farther away.
    if(s.box.SqrDistance(p)*square>=best)continue;
    local[count]=p;near[count++]=k;
   }
   if(count==0)continue;
   var v=s.v;var t=s.t;
   var open=outer?Open(f,transform):null;
   int total=outer?open.Length:t.Length/3;
   for(int j=0;j<total;j++){
    int i=outer?open[j]:j*3;
    if(t[i]==t[i+1])continue; // removed by a tear
    var c=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;
    for(int k=0;k<count;k++){
     float d=(c-local[k]).sqrMagnitude*square;
     if(d<best){best=d;found=f;triangle=i;target=near[k];}
    }
   }
  }
  return found;
 }
 bool AnyTriangle(MeshFilter[] filters,out MeshFilter found,out int triangle){
  found=null;triangle=0;
  bool outer=true;int total=0;
  foreach(var f in filters)total+=Open(f,transform).Length;
  if(total==0){outer=false;foreach(var f in filters)total+=Read(f.sharedMesh).t.Length/3;}
  if(total==0)return false;
  // A few tries, in case the one picked has already been torn out.
  for(int go=0;go<8;go++){
   int pick=UnityEngine.Random.Range(0,total);
   foreach(var f in filters){
    var s=Read(f.sharedMesh);
    var open=outer?Open(f,transform):null;
    int n=outer?open.Length:s.t.Length/3;
    if(pick<n){
     int i=outer?open[pick]:pick*3;
     if(s.t[i]==s.t[i+1])break;
     found=f;triangle=i;return true;
    }
    pick-=n;
   }
  }
  return false;
 }
 static Vector3 Middle(MeshFilter f,int triangle){
  var s=Read(f.sharedMesh);
  return f.transform.TransformPoint((s.v[s.t[triangle]]+s.v[s.t[triangle+1]]+s.v[s.t[triangle+2]])/3);
 }
 // One tear a frame for all aircraft together. The rest wait for a later check.
 static int tearFrame=-1;
 const int MaxHoles=10; // per aircraft; later hits still leave wound marks
 int holesMade;
 void TearStep(Zone z){
  Torn state;
  if(!DamageHoles||z.lost||!torn.TryGetValue(z,out state)||state.count>=state.want||holesMade>=MaxHoles||Time.frameCount==tearFrame||TooFarForDetail())return;
  tearFrame=Time.frameCount;int spots=state.spots.Count;
  float radius=(.28f+.52f*(1-z.shown)*UnityEngine.Random.Range(.5f,1f))*HoleSize;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  if(!Rip(z,state,null,radius))state.want=state.count;
  holesMade+=state.spots.Count-spots;
  Timed("tear on "+z.name,watch);
 }
 void Mend(Torn state){
  foreach(var pair in state.originals)if(pair.Key){
   var old=pair.Key.sharedMesh;
   Swap(pair.Key,pair.Value);
   Free(old);
  }
  foreach(var g in state.extra)if(g){Destroy(g.GetComponent<MeshFilter>().sharedMesh);Destroy(g);}
  holesMade=Math.Max(0,holesMade-state.spots.Count);
  state.originals.Clear();state.extra.Clear();state.insides.Clear();state.edges.Clear();state.spots.Clear();state.count=0;state.want=0;
 }
 // Unity does not free replaced meshes by itself. Only the ones made here.
 static void Free(Mesh mesh){if(mesh&&mesh.name=="Vector torn")Destroy(mesh);}
 static void Swap(MeshFilter filter,Mesh mesh){
  filter.sharedMesh=mesh;
  var twin=filter.transform.Find("Vector world copy");
  if(twin)twin.GetComponent<MeshFilter>().sharedMesh=mesh;
 }
 static bool Usable(MeshFilter f)=>f&&f.sharedMesh&&f.sharedMesh.isReadable&&f.gameObject.name!="Vector damage hole"&&f.gameObject.name!="Vector world copy";

 // Picks the centre: the given point, else a recorded hit on this section, else anywhere on it.
 bool Centre(Zone z,Vector3? near,out Vector3 centre){
  centre=Vector3.zero;
  foreach(var skinPiece in z.skins)if(skinPiece)Lod.Restore(skinPiece.GetComponent<MeshFilter>());
  var filters=z.skins.Where(r=>r).Select(r=>r.GetComponent<MeshFilter>()).Where(Usable).ToArray();
  if(filters.Length==0)return false;
  var targets=near.HasValue?new[]{transform.TransformPoint(near.Value)}:hitMarks.Select(h=>transform.TransformPoint(h)).ToArray();
  MeshFilter found;int triangle,used;
  if(targets.Length>0&&Nearest(filters,targets,near.HasValue?float.MaxValue:2.25f,out found,out triangle,out used)){
   centre=Middle(found,triangle);
   if(!near.HasValue)hitMarks.RemoveAt(used);
   return true;
  }
  // The tail section is mostly rear fuselage, so take its tears in turn across the
  // fin, rudder and tailplane, where they can be seen.
  if(z.name.StartsWith("wing1b")){
   var surface=new[]{"Stabilator","FinSkin","Rudder"}[tailTurn++%3];
   var panel=filters.Where(f=>f.name.Contains(surface)).ToArray();
   if(panel.Length>0)filters=panel;
  }
  if(!AnyTriangle(filters,out found,out triangle))return false;
  centre=Middle(found,triangle);return true;
 }
 int tailTurn;
 static bool Thin(string name)=>name.Contains("FinSkin")||name.Contains("Rudder")||name.Contains("Stabilator");
 bool Rip(Zone z,Torn state,Vector3? near,float radius){
  Vector3 centre;
  if(!Centre(z,near,out centre))return false;
  state.count++;
  // A hit on skin that is already torn does not pile another tear on top.
  var spot=transform.InverseTransformPoint(centre);
  if(!near.HasValue&&state.spots.Any(s=>(s-spot).magnitude<radius*2))return true;
  state.spots.Add(spot);
  // One connected hole, stretched along the airflow, with a toothed rim. The rim
  // depends only on the direction from the centre, so no loose islands are left.
  float seed=UnityEngine.Random.value*100;
  int teeth=UnityEngine.Random.Range(9,14);
  Vector3 along=transform.forward;
  Vector3 side=Vector3.Cross(along,Vector3.ProjectOnPlane(centre-transform.position,along)).normalized;
  if(side.sqrMagnitude<.5f)side=transform.right;
  Func<Vector3,float> distance=p=>{
   var d=p-centre;
   float a=Vector3.Dot(d,along);
   return Mathf.Sqrt(a*a/3f+(d-along*a).sqrMagnitude);
  };
  Func<Vector3,bool> inside=p=>{
   var d=p-centre;
   float turn=Mathf.Atan2(Vector3.Dot(d,side),Vector3.Dot(d,along)/1.7f);
   float wobble=Mathf.Clamp01(Mathf.PerlinNoise(seed+Mathf.Cos(turn)*1.7f,seed+Mathf.Sin(turn)*1.7f));
   float tooth=Mathf.PingPong(turn*teeth/Mathf.PI+seed+wobble*1.5f,1);
   return distance(p)<radius*(.72f+.36f*wobble+.22f*tooth);
  };
  foreach(var r in z.skins){
   var f=r?r.GetComponent<MeshFilter>():null;
   if(!Usable(f))continue;
   var bounds=r.bounds;bounds.Expand(radius*4);
   if(bounds.Contains(centre))Cut(f,state,centre,radius,inside);
  }
  return true;
 }

 static int Spot(Vector3 p)=>unchecked(Mathf.RoundToInt(p.x*10000)*73856093^Mathf.RoundToInt(p.y*10000)*19349663^Mathf.RoundToInt(p.z*10000)*83492791);
 class Build {
  public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
  public readonly List<Vector2> u=new List<Vector2>();
  public readonly List<int> t=new List<int>();
  public int Add(Vector3 p,Vector3 normal,Vector2 uv){v.Add(p);n.Add(normal);u.Add(uv);return v.Count-1;}
  public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,Vector2 ua,Vector2 ub,Vector2 uc){t.Add(Add(a,normal,ua));t.Add(Add(b,normal,ub));t.Add(Add(c,normal,uc));}
  public Mesh Mesh(){
   var m=new UnityEngine.Mesh{name="Vector torn",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,u);m.SetTriangles(t,0);m.RecalculateBounds();
   return m;
  }
 }
 // One interior and one edge object for each torn skin piece, however many holes it has.
 class Inside { public readonly Build floor=new Build(),edge=new Build(); public GameObject floorObject,edgeObject; }

 // Removes whole triangles only. The vertices are never read, moved or added again.
 void Cut(MeshFilter filter,Torn state,Vector3 centre,float radius,Func<Vector3,bool> inside){
  var mesh=filter.sharedMesh;var tf=filter.transform;float scale=ScaleOf(tf);
  var local=tf.InverseTransformPoint(centre);
  float reach=radius*2.4f/scale;
  var shape=Read(mesh);
  if(shape.box.SqrDistance(local)>reach*reach)return;
  var v=shape.v;var n=shape.n;var t=shape.t;
  if(n.Length!=v.Length)return;
  var gone=new List<int[]>();var at=new List<int>();
  foreach(int i in Near(shape,local,reach,scale)){
   if(t[i]==t[i+1])continue;
   if(!inside(tf.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3)))continue;
   gone.Add(new[]{t[i],t[i+1],t[i+2]});at.Add(i);
  }
  if(gone.Count==0)return;
  if(!state.originals.ContainsKey(filter)){
   // The first hole in this piece takes its own copy; the shared mesh stays whole.
   state.originals[filter]=mesh;
   var own=UnityEngine.Object.Instantiate(mesh);own.name="Vector torn";
   shape=new Shape{v=v,n=n,u=shape.u,t=(int[])t.Clone(),box=shape.box,open=shape.open,grid=shape.grid};
   meshData.Add(own,shape);
   Swap(filter,own);mesh=own;t=shape.t;
  }
  // A removed triangle is collapsed to a point, so every offset stays valid.
  foreach(int i in at)t[i+1]=t[i+2]=t[i];
  mesh.SetTriangles(t,0,false);

  var source=filter.GetComponent<MeshRenderer>();
  if(!source)return;
  Inside part;
  if(!state.insides.TryGetValue(filter,out part))state.insides[filter]=part=new Inside();
  // Tail panels are a few centimetres thick, so you see straight through them.
  bool thin=Thin(filter.name);
  float unit=1/scale,depth=.08f;
  var uv=shape.u.Length==v.Length?shape.u:new Vector2[v.Length];
  var outline=new Dictionary<long,int[]>();var normals=new Dictionary<long,Vector3>();
  var fresh=new List<long>();
  foreach(var g in gone){
   var normal=(n[g[0]]+n[g[1]]+n[g[2]]).normalized;
   if(!thin){
    var sink=-normal*depth*unit;
    Vector2 a=Ribbed(tf,v[g[0]]),b=Ribbed(tf,v[g[1]]),c=Ribbed(tf,v[g[2]]);
    part.floor.Tri(v[g[0]]+sink,v[g[1]]+sink,v[g[2]]+sink,normal,a,b,c);
   }
   for(int i=0;i<3;i++){
    int a=g[i],b=g[(i+1)%3];
    int ka=Spot(v[a]),kb=Spot(v[b]);
    long key=((long)Math.Min(ka,kb)<<32)|(uint)Math.Max(ka,kb);
    fresh.Add(key);
    if(state.edges.Contains(key))continue;
    if(!outline.Remove(key)){outline[key]=new[]{a,b,g[(i+2)%3]};normals[key]=normal;}
   }
  }
  state.edges.UnionWith(fresh);
  // Torn bare metal round the rim, with teeth that hide the stepped outline.
  foreach(var pair in outline){
   var e=pair.Value;var normal=normals[pair.Key];
   Vector3 a=v[e[0]],b=v[e[1]],middle=(a+b)/2,into=(v[e[2]]-middle).normalized;
   // Skip joins between skin pieces that lie inside the hole.
   if(inside(tf.TransformPoint(middle-into*.1f*unit)))continue;
   var lift=normal*.004f*unit;
   var outward=Vector3.ProjectOnPlane(-into,b-a).normalized*unit;
   Vector3 oa=a+outward*UnityEngine.Random.Range(.02f,.09f),ob=b+outward*UnityEngine.Random.Range(.02f,.09f);
   part.edge.Tri(a+lift,b+lift,ob+lift,normal,uv[e[0]],uv[e[1]],uv[e[1]]);
   part.edge.Tri(a+lift,ob+lift,oa+lift,normal,uv[e[0]],uv[e[1]],uv[e[0]]);
   var tip=middle+into*UnityEngine.Random.Range(.04f,.14f)*unit+normal*UnityEngine.Random.Range(0f,.05f)*unit;
   part.edge.Tri(a+lift,b+lift,tip,normal,uv[e[0]],uv[e[1]],uv[e[0]]);
   if(thin)continue;
   var sink=-normal*depth*unit;
   Vector2 ra=Ribbed(tf,a),rb=Ribbed(tf,b);
   part.floor.Tri(a,b,b+sink,normal,ra,rb,rb);
   part.floor.Tri(a,b+sink,a+sink,normal,ra,rb,ra);
  }
  Show(state,filter,part.floor,ref part.floorObject,Floor());
  Show(state,filter,part.edge,ref part.edgeObject,Alloy());
 }
 void Show(Torn state,MeshFilter filter,Build build,ref GameObject g,Material material){
  if(build.t.Count==0)return;
  if(!g){
   g=new GameObject("Vector damage hole");
   g.layer=skin.layer;g.transform.SetParent(filter.transform,false);
   g.AddComponent<MeshFilter>();
   var r=g.AddComponent<MeshRenderer>();
   r.sharedMaterial=material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   state.extra.Add(g);
  }
  var holder=g.GetComponent<MeshFilter>();
  var old=holder.sharedMesh;
  holder.sharedMesh=build.Mesh();
  if(old)Destroy(old);
 }
 // Frames and stringers are painted on the floor instead of being built.
 Vector2 Ribbed(Transform from,Vector3 p){
  var w=transform.InverseTransformPoint(from.TransformPoint(p));
  return new Vector2((w.x+w.y)/.55f,w.z/.34f);
 }
 static Material floorPaint;
 Material Floor(){
  if(floorPaint)return floorPaint;
  const int size=64;
  var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat};
  Color primer=new Color(.40f,.42f,.45f),metal=new Color(.66f,.68f,.70f);
  for(int y=0;y<size;y++)for(int x=0;x<size;x++)
   tex.SetPixel(x,y,x<5||y<6||x%16==0?metal:primer);
  tex.Apply();
  floorPaint=Paint(Color.white);floorPaint.mainTexture=tex;floorPaint.SetFloat("_Smoothness",.25f);
  return floorPaint;
 }
 // The airframe under the paint: bare aluminium and grey primer.
 static Material alloyPaint,primerPaint;
 Material Alloy(){
  if(!alloyPaint)alloyPaint=Metal(new Color(.66f,.68f,.70f),.45f);
  return alloyPaint;
 }
 Material Primer(){
  if(!primerPaint){primerPaint=Paint(new Color(.40f,.42f,.45f));primerPaint.SetFloat("_Smoothness",.25f);}
  return primerPaint;
 }
 // Rips the surviving sections along the line where one has just broken away.
 class BreakTear { public Zone zone; public Vector3 at; public bool wound,fallen; }
 readonly Queue<BreakTear> breakTears=new Queue<BreakTear>();
 void TearAtBreak(Zone lost){
  if(!DamageHoles||TooFarForDetail())return;
  Throw(transform.TransformPoint(lost.root),transform.up,10,.14f,8,.4f);
  int queued=0;
  Dictionary<string,List<Seam>> by;
  if(seams!=null&&seams.TryGetValue(lost.name,out by))
   foreach(var pair in by.OrderByDescending(p=>p.Value.Count)){
    var other=zones.FirstOrDefault(x=>x.name==pair.Key&&!x.lost&&x.part&&!Broken(x.part));
    if(other==null)continue;
    var seam=pair.Value[UnityEngine.Random.Range(0,pair.Value.Count)];
    breakTears.Enqueue(new BreakTear{zone=other,at=(seam.a+seam.b)*.5f});
    if(++queued==3)break;
   }
  var body=zones.FirstOrDefault(x=>!x.lost&&x.name=="fuselage");
  if(queued==0&&body!=null)breakTears.Enqueue(new BreakTear{zone=body,at=lost.root});
 }
 void TearNext(){
  if(Time.frameCount==tearFrame)return;
  var next=breakTears.Dequeue();var z=next.zone;
  // The piece that fell away gets its ragged edge here too, in its turn.
  if(!next.fallen&&(z.lost||!z.part))return;
  if(next.wound){
   Wound(z,transform.TransformPoint(next.at+UnityEngine.Random.insideUnitSphere*.7f),CannonHit);return;
  }
  Torn state;
  if(!torn.TryGetValue(z,out state))torn[z]=state=new Torn();
  tearFrame=Time.frameCount;
  int count=state.count;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  Rip(z,state,next.at,.6f);
  state.count=count; // does not use up this section's own tears
  if(DamageWounds&&!next.fallen)for(int i=0;i<2;i++)breakTears.Enqueue(new BreakTear{zone=z,at=next.at,wound=true});
  Timed("break tear on "+z.name,watch);
 }
}
}
namespace Vector2080 {
// Lights removed with the donor skin stayed listed and threw while a part was breaking off.
public static class NavFix {
 public static void Before(object __instance){
  var f=HarmonyLib.AccessTools.Field(__instance.GetType(),"objects");
  var list=f.GetValue(__instance) as UnityEngine.GameObject[];
  var live=new System.Collections.Generic.List<UnityEngine.GameObject>();
  if(list!=null)foreach(var o in list)if(o)live.Add(o);
  f.SetValue(__instance,live.ToArray());
 }
}
}
