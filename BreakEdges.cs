using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// 0.91.0: a closed, torn face where two sections part, and a cockpit that leaves
// with its own section.
public partial class Driver {
 // Pieces that are not cut by region but belong to one section.
 static readonly string[] cockpitPieces={"F35_Canopy","F35_LM 16 ","F35_LM 17 ","F35_LM 19 ","F35_LM 20 ",
  "F35_LM 58 ","F35_LM 59 ","F35_LM 60 ","F35_LM 61 ","F35_LM 62 ","F35_LM 63 ","Vector_Stick","Vector_Throttle",
  "F35_NosePanel","F35_Nose_Unresolved","F35_NoseRemainingLinkage"};
 static bool Interior(string n)=>cockpitPieces.Any(p=>n.StartsWith(p,StringComparison.Ordinal));
 // The sensor window under the chin goes with the nose.
 static string Carrier(string n)=>Interior(n)?"cockpit":n.StartsWith("F35_LM 02 ",StringComparison.Ordinal)?"nose":null;

 bool CockpitLost(){
  var z=zones.Find(x=>x.name=="cockpit");
  return z!=null&&(z.lost||!z.part||Broken(z.part));
 }

 // ---------- Seams: the edges two sections share (measured once) ----------
 class Seam { public Vector3 a,b,third,normal; public Vector2 ua,ub; public string piece; }
 static Dictionary<string,Dictionary<string,List<Seam>>> seams;
 class Edge { public int count; public int low,high; public Seam seam; }
 static void FindSeams(GameObject model){
  if(seams!=null)return;
  seams=new Dictionary<string,Dictionary<string,List<Seam>>>();
  var ids=new Dictionary<Vector3Int,int>();
  var owners=new List<HashSet<string>>();
  var edges=new Dictionary<string,Dictionary<long,Edge>>();
  foreach(Transform t in model.transform){
   int at=t.name.LastIndexOf('@');
   var filter=t.GetComponent<MeshFilter>();
   if(at<0||!filter||!filter.sharedMesh)continue;
   var key=t.name.Substring(at+1);
   Dictionary<long,Edge> own;
   if(!edges.TryGetValue(key,out own))edges[key]=own=new Dictionary<long,Edge>();
   var mesh=filter.sharedMesh;
   var v=mesh.vertices;var n=mesh.normals;var uv=mesh.uv;var tris=mesh.triangles;
   var id=new int[v.Length];
   for(int i=0;i<v.Length;i++){
    var spot=Vector3Int.RoundToInt(v[i]*1000);
    if(!ids.TryGetValue(spot,out id[i])){ids[spot]=id[i]=owners.Count;owners.Add(new HashSet<string>());}
    owners[id[i]].Add(key);
   }
   for(int i=0;i+2<tris.Length;i+=3)for(int e=0;e<3;e++){
    int a=tris[i+e],b=tris[i+(e+1)%3],c=tris[i+(e+2)%3];
    int low=Math.Min(id[a],id[b]),high=Math.Max(id[a],id[b]);
    long edge=((long)low<<32)|(uint)high;
    Edge found;
    if(!own.TryGetValue(edge,out found))own[edge]=found=new Edge{low=low,high=high,
     seam=new Seam{a=v[a],b=v[b],third=v[c],normal=n[a],ua=uv[a],ub=uv[b],piece=t.name}};
    found.count++;
   }
  }
  foreach(var section in edges){
   var by=seams[section.Key]=new Dictionary<string,List<Seam>>();
   foreach(var edge in section.Value.Values){
    // Used by one triangle only: on the rim of this section.
    if(edge.count!=1)continue;
    foreach(var other in owners[edge.low]){
     if(other==section.Key||!owners[edge.high].Contains(other))continue;
     List<Seam> list;
     if(!by.TryGetValue(other,out list))by[other]=list=new List<Seam>();
     list.Add(edge.seam);
    }
   }
  }
 }

 // ---------- Faces: bulkhead, torn teeth and snapped stringers ----------
 readonly HashSet<string> capped=new HashSet<string>();
 // Both sides of every seam of a section that has just come away.
 void CapBreak(Zone lost){
  if(!DamageHoles||seams==null||TooFarForDetail())return;
  Dictionary<string,List<Seam>> by;
  if(!seams.TryGetValue(lost.name,out by))return;
  foreach(var pair in by){
   var other=zones.Find(x=>x.name==pair.Key);
   if(other==null)continue;
   try{
    Cap(lost,other,pair.Value);
    Dictionary<string,List<Seam>> back;
    List<Seam> list;
    if(seams.TryGetValue(other.name,out back)&&back.TryGetValue(lost.name,out list))Cap(other,lost,list);
   }catch(Exception e){Plugin.log.LogWarning("Break face "+lost.name+": "+e.Message);}
  }
 }
 void Cap(Zone owner,Zone other,List<Seam> list){
  if(list.Count<3||!capped.Add(owner.name+">"+other.name))return;
  var piece=owner.pieces.FirstOrDefault(p=>p&&p.name==list[0].piece);
  if(!piece||!piece.parent||!piece.parent.name.StartsWith("Vector skin "))return;
  var source=piece.GetComponent<MeshRenderer>();
  if(!source||!source.sharedMaterial)return;
  var centre=Vector3.zero;
  foreach(var s in list)centre+=(s.a+s.b)*.5f;
  centre/=list.Count;
  // A shallow lip that follows the skin round the break. Nothing spans the opening,
  // so no flat slab can cut across the cockpit or stick out of the hull.
  var inward=(owner.middle-centre).normalized;
  var web=new Build();var frame=new Build();var teeth=new Build();
  // One sample of the paint for the whole face, so markings do not smear across it.
  var tone=list[0].ua;
  int rods=0;
  foreach(var s in list){
   var down=-s.normal;
   Vector3 a=s.a+down*.004f,b=s.b+down*.004f,ma=a+down*.025f,mb=b+down*.025f,ia=a+down*.09f,ib=b+down*.09f;
   var face=-inward;
   frame.Tri(a,b,mb,face,tone,tone,tone);
   frame.Tri(a,mb,ma,face,tone,tone,tone);
   web.Tri(ma,mb,ib,face,tone,tone,tone);
   web.Tri(ma,ib,ia,face,tone,tone,tone);
   var middle=(s.a+s.b)*.5f;
   var along=(s.b-s.a).normalized;
   var out_=Vector3.ProjectOnPlane(middle-s.third,along).normalized;
   if(UnityEngine.Random.value<.3f){
    var tip=middle+out_*UnityEngine.Random.Range(.03f,.11f)+s.normal*UnityEngine.Random.Range(-.03f,.03f);
    teeth.Tri(s.a,s.b,tip,s.normal,s.ua,s.ub,(s.ua+s.ub)*.5f);
   }
   // Snapped stringers, just under the skin.
   if(rods<9&&UnityEngine.Random.value<9f/list.Count){
    rods++;
    var from=middle+down*.04f;
    var end=from+out_*UnityEngine.Random.Range(.08f,.22f)+down*UnityEngine.Random.Range(0f,.05f);
    var wide=along*.012f;
    frame.Tri(from-wide,from+wide,end,face,tone,tone,tone);
   }
  }
  var block=new MaterialPropertyBlock();
  source.GetPropertyBlock(block);
  var paint=source.sharedMaterial;
  foreach(var layer in new[]{new{b=web,m=Primer()},new{b=frame,m=Alloy()},new{b=teeth,m=paint}}){
   if(layer.b.t.Count==0)continue;
   var g=new GameObject("Vector break face");
   g.layer=skin.layer;
   g.transform.SetParent(piece.parent,false);
   g.AddComponent<MeshFilter>().sharedMesh=layer.b.Mesh();
   var r=g.AddComponent<MeshRenderer>();
   r.sharedMaterial=layer.m;
   if(layer.m==paint)r.SetPropertyBlock(block);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
 }
 // A point on the break line, for the ragged bite out of the falling piece.
 Vector3 BreakPoint(Zone z){
  Dictionary<string,List<Seam>> by;
  if(seams==null||!seams.TryGetValue(z.name,out by))return z.root;
  var all=by.Values.SelectMany(l=>l).ToList();
  if(all.Count==0)return z.root;
  var s=all[UnityEngine.Random.Range(0,all.Count)];
  return (s.a+s.b)*.5f;
 }
}
}
