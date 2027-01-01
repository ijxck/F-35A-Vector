using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// When the aft airframe is destroyed, the F135 leaves as one piece: the model's own
// nozzle, joined to an engine body built here (the model has no engine inside).
public partial class Driver {
 bool engineGone;
 // Worked out at spawn and shared by every F-35, so losing the engine builds nothing.
 class NozzleSplit { public Mesh rest; public int[] go; }
 static readonly Dictionary<Mesh,NozzleSplit> nozzles=new Dictionary<Mesh,NozzleSplit>();
 static readonly List<KeyValuePair<Mesh,Material>> engineCore=new List<KeyValuePair<Mesh,Material>>();
 static readonly Vector3 engineCentre=new Vector3(0,-.067f,-2.3f); // balance point, aircraft space

 void EngineOut(){
  if((engineGone&&rearGone)||crashed||preview||shellParts==null||!skin||exterior.Length==0)return;
  // Wait until the torn sections have had their frames.
  if(breakWork.Count>0||Time.frameCount==tearFrame)return;
  var tail=zones.Find(x=>x.name=="tail");
  bool tailGone=tail!=null&&(tail.lost||!tail.part||Broken(tail.part));
  if(tailGone&&!rearGone){
   try{DropRear();}catch(Exception e){Plugin.log.LogWarning("Rear separation: "+e);}
  }
  if(engineGone||(!tailGone&&!(ac.disabled&&zones.Count(z=>z.lost)>=3)))return;
  engineGone=true;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  try{DropEngine();}catch(Exception e){Plugin.log.LogWarning("Engine separation: "+e);}
  tearFrame=Time.frameCount;
  Timed("engine drop",watch);
 }
 void DropEngine(){
  var engine=new GameObject("Vector lost engine");
  engine.layer=ac.gameObject.layer;
  PrepareEngine();
  engine.transform.SetPositionAndRotation(transform.TransformPoint(engineCentre),transform.rotation);
  var origin=Driver.Origin();
  if(origin)engine.transform.SetParent(origin,true);

  TakeNozzle(engine.transform);
  if(nozzleGlow)nozzleGlow.transform.SetParent(engine.transform,true);
  foreach(var part in engineCore)Piece(engine.transform,"Vector engine case",part.Key,part.Value);
  // The flame belongs to the nozzle that has just left.
  foreach(var e in exhausts)if(e.t)foreach(var r in e.t.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;

  var body=engine.AddComponent<Rigidbody>();
  body.mass=1700;body.linearDamping=.05f;body.angularDamping=.05f;
  var own=ac.GetComponent<Rigidbody>();
  // Slides out of the back, with a slow tumble.
  body.linearVelocity=(own?own.GetPointVelocity(engine.transform.position):Vector3.zero)-transform.forward*7f-transform.up*1.5f;
  body.angularVelocity=(own?own.angularVelocity:Vector3.zero)+transform.right*.7f+transform.up*.3f;
  var solid=engine.AddComponent<CapsuleCollider>();
  solid.direction=2;solid.radius=.6f;solid.height=5.4f;
  solid.enabled=false;
  engine.AddComponent<LateSolid>().solid=solid;
  Destroy(engine,45f);
  Throw(transform.TransformPoint(new Vector3(0,0,-3.8f)),-transform.forward,18,.15f,9,.5f);
  Plugin.trace?.LogInfo("Vector engine separated");
 }
 void PrepareEngine(){
  if(shapes!=null)foreach(var source in shapes)if(source&&source.sharedMesh)Split(source);
  if(engineCore.Count>0&&engineCore[0].Key&&engineCore[0].Value)return;
  engineCore.Clear();
  // Build the engine once, then join its fifty or so pieces into one mesh per material.
  var temp=new GameObject("Vector engine build");
  BuildCore(temp.transform,engineCentre);
  var groups=new Dictionary<Material,List<CombineInstance>>();
  foreach(var f in temp.GetComponentsInChildren<MeshFilter>()){
   var material=f.GetComponent<MeshRenderer>().sharedMaterial;
   List<CombineInstance> list;
   if(!groups.TryGetValue(material,out list))groups[material]=list=new List<CombineInstance>();
   list.Add(new CombineInstance{mesh=f.sharedMesh,transform=temp.transform.worldToLocalMatrix*f.transform.localToWorldMatrix});
  }
  foreach(var group in groups){
   var joined=new Mesh{name="Vector engine core",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   joined.CombineMeshes(group.Value.ToArray(),true,true);
   engineCore.Add(new KeyValuePair<Mesh,Material>(joined,group.Key));
   foreach(var piece in group.Value)Destroy(piece.mesh);
  }
  Destroy(temp);
 }
 // Which triangles of a skinned mesh belong to the nozzle.
 void Split(SkinnedMeshRenderer source){
  var mesh=source.sharedMesh;
  if(nozzles.ContainsKey(mesh))return;
  var baked=new Mesh();
  source.BakeMesh(baked);
  var v=baked.vertices;var tris=mesh.triangles;
  var stay=new List<int>();var go=new List<int>();
  if(v.Length==mesh.vertexCount){
   var at=new Vector3[v.Length];
   for(int i=0;i<v.Length;i++)at[i]=transform.InverseTransformPoint(source.transform.TransformPoint(v[i]));
   for(int i=0;i+2<tris.Length;i+=3){
    var c=(at[tris[i]]+at[tris[i+1]]+at[tris[i+2]])/3f;
    float y=c.y+.067f;
    var list=c.z<-3.75f&&c.x*c.x+y*y<.49f?go:stay;
    list.Add(tris[i]);list.Add(tris[i+1]);list.Add(tris[i+2]);
   }
  }
  Destroy(baked);
  var split=new NozzleSplit{go=go.ToArray()};
  if(go.Count>0){split.rest=Instantiate(mesh);split.rest.triangles=stay.ToArray();}
  nozzles[mesh]=split;
 }
 // The nozzle shares its meshes with other skin, so its triangles are cut out of them.
 void TakeNozzle(Transform engine){
  foreach(var source in shapes){
   if(!source||!source.sharedMesh)continue;
   var mesh=source.sharedMesh;
   NozzleSplit split;
   if(!nozzles.TryGetValue(mesh,out split)||split.go.Length==0||!split.rest)continue;
   var baked=new Mesh();
   source.BakeMesh(baked);
   var v=baked.vertices;var n=baked.normals;var uv=mesh.uv;
   Destroy(baked);
   source.sharedMesh=split.rest;
   // Only the nozzle's own corners are moved across.
   var map=new Dictionary<int,int>();
   var cv=new List<Vector3>();var cn=new List<Vector3>();var cu=new List<Vector2>();var ct=new int[split.go.Length];
   for(int i=0;i<ct.Length;i++){
    int from=split.go[i],to;
    if(!map.TryGetValue(from,out to)){
     map[from]=to=cv.Count;
     cv.Add(engine.InverseTransformPoint(source.transform.TransformPoint(v[from])));
     cn.Add(n.Length==v.Length?engine.InverseTransformDirection(source.transform.TransformDirection(n[from])):Vector3.up);
     cu.Add(uv.Length==v.Length?uv[from]:Vector2.zero);
    }
    ct[i]=to;
   }
   var cut=new Mesh{name="Vector nozzle",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   cut.SetVertices(cv);cut.SetNormals(cn);cut.SetUVs(0,cu);cut.SetTriangles(ct,0);
   Piece(engine,"Vector nozzle",cut,source.sharedMaterial);
   Destroy(cut,45f);
  }
 }
 void Piece(Transform parent,string name,Mesh mesh,Material material){
  var g=new GameObject(name);
  g.layer=skin.layer;
  g.transform.SetParent(parent,false);
  g.AddComponent<MeshFilter>().sharedMesh=mesh;
  g.AddComponent<MeshRenderer>().sharedMaterial=material;
 }
 Material Metal(Color colour,float shine){
  var m=Paint(colour);
  m.SetFloat("_Metallic",.7f);m.SetFloat("_Smoothness",shine);
  return m;
 }
 void BuildCore(Transform engine,Vector3 centre){
  var steel=Metal(new Color(.30f,.30f,.31f),.42f);
  var dark=Metal(new Color(.11f,.10f,.095f),.3f);
  var hot=Metal(new Color(.22f,.16f,.11f),.38f);
  float z0=-centre.z;
  // Aft to front: distance along the aircraft, radius. Augmentor, turbine, core, fan case.
  Action<Material,float[]> turn=(material,p)=>{
   for(int i=0;i+3<p.Length;i+=2)Piece(engine,"Vector engine case",Band(p[i]+z0,p[i+1],p[i+2]+z0,p[i+3]),material);
  };
  turn(hot,new[]{-4.2f,.50f,-4.05f,.56f,-3.2f,.55f,-2.5f,.54f});
  turn(dark,new[]{-2.5f,.54f,-2.42f,.60f,-2.3f,.60f,-2.22f,.48f,-1.55f,.45f});
  turn(steel,new[]{-1.55f,.45f,-1.47f,.55f,-1.36f,.55f,-1.3f,.50f,-.55f,.52f,-.48f,.59f,-.38f,.59f,-.32f,.56f,.28f,.56f,.34f,.60f,.44f,.60f,.46f,.54f});
  // Dark face behind the fan, the blades and the spinner.
  turn(dark,new[]{.28f,.54f,.281f,.01f});
  turn(steel,new[]{.32f,.18f,.50f,.13f,.66f,.001f});
  for(int i=0;i<22;i++){
   var blade=Box(new Vector3(.055f,.36f,.015f),dark);
   blade.transform.SetParent(engine,false);
   var round=Quaternion.AngleAxis(i*360f/22,Vector3.forward);
   blade.transform.localRotation=round*Quaternion.AngleAxis(32,Vector3.up);
   blade.transform.localPosition=round*new Vector3(0,.35f,0)+new Vector3(0,0,.37f+z0);
  }
  // Gearbox underneath and the pipes that run along the case.
  var box=Box(new Vector3(.45f,.2f,.8f),steel);
  box.transform.SetParent(engine,false);
  box.transform.localPosition=new Vector3(0,-.55f,-.85f+z0);
  for(int i=0;i<7;i++){
   var pipe=Box(new Vector3(.035f,.035f,2.4f-.2f*(i%3)),i%2==0?dark:hot);
   pipe.transform.SetParent(engine,false);
   var round=Quaternion.AngleAxis(25+i*49,Vector3.forward);
   pipe.transform.localPosition=round*new Vector3(0,.565f,0)+new Vector3(0,0,-1.3f+.1f*i+z0);
  }
 }
 GameObject Box(Vector3 size,Material material){
  var h=size*.5f;
  var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
  foreach(var out1 in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
   var a=new Vector3(out1.y,out1.z,out1.x);var b=Vector3.Cross(out1,a);
   int first=v.Count;
   foreach(var corner in new[]{out1-a-b,out1+a-b,out1+a+b,out1-a+b}){v.Add(Vector3.Scale(corner,h));n.Add(out1);}
   t.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
  }
  var g=new GameObject("Vector engine fitting");
  g.layer=skin.layer;
  var mesh=new Mesh{name=g.name};
  mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTriangles(t,0);
  g.AddComponent<MeshFilter>().sharedMesh=mesh;
  g.AddComponent<MeshRenderer>().sharedMaterial=material;
  return g;
 }
 // One ring of the engine case, between two stations.
 static Mesh Band(float za,float ra,float zb,float rb){
  const int sides=32;
  var v=new Vector3[(sides+1)*2];var n=new Vector3[v.Length];var t=new int[sides*6];
  float dz=zb-za,dr=rb-ra;
  for(int i=0;i<=sides;i++){
   float angle=i*Mathf.PI*2/sides;
   var out1=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
   v[i*2]=out1*ra+Vector3.forward*za;
   v[i*2+1]=out1*rb+Vector3.forward*zb;
   n[i*2]=n[i*2+1]=(out1*dz-Vector3.forward*dr).normalized;
   if(i==sides)continue;
   int a=i*2,k=i*6;
   t[k]=a;t[k+1]=a+2;t[k+2]=a+1;t[k+3]=a+1;t[k+4]=a+2;t[k+5]=a+3;
  }
  return new Mesh{name="Vector engine band",vertices=v,normals=n,triangles=t};
 }
}
// Turns the engine's collider on once it is clear of the airframe.
public class LateSolid:MonoBehaviour {
 public Collider solid;
 float at;
 void Start(){at=Time.time+1.2f;}
 void Update(){if(Time.time<at)return;if(solid)solid.enabled=true;enabled=false;}
}
}
