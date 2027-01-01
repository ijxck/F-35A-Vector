using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// The F-35 skin, split across the game's own parts so it breaks away with them.
public partial class Driver {
 internal static bool OwnAirframe=true;
 // Filled on the prefab, copied to every aircraft. rest = part position in aircraft space.
 public UnitPart[] shellParts;
 public string[] shellKeys;
 public Vector3[] shellRest;
 public Quaternion[] shellTurn;

 // Where the outer wing rips off, metres from the centre line.
 internal const float OuterWing=3.5f;
 static bool Splits(string n)=>n.StartsWith("F35_Surface_Flaperon")||n.StartsWith("F35_Surface_LeadingEdge");
 static bool Fixed(string n){ // stays on the skin, not on any one part
  foreach(var p in new[]{"F35_Canopy","F35_Flare","F35_Door_GunPort","F35_GunPort","F35_Tailhook","F35_Wheel","F35_Strut","F35_Nose","F35_Hydraulics","F35_Main_","Vector_",
    "F35_LM 02 ","F35_LM 16 ","F35_LM 17 ","F35_LM 19 ","F35_LM 20 ","F35_LM 58 ","F35_LM 59 ","F35_LM 60 ","F35_LM 61 ","F35_LM 62 ","F35_LM 63 "})
   if(n.StartsWith(p))return true;
  return false;
 }
 // Moving pieces go whole to one part.
 static string WholeKey(string n){
  // Not Contains("_L"): "_LeadingEdge_R" has that too.
  var side=n.EndsWith("_L")||n.Contains("_L_")?"_L":"_R";
  if(n.StartsWith("F35_Surface_Flaperon"))return "aileron"+side;
  if(n.StartsWith("F35_Surface_LeadingEdge"))return "flap"+side;
  if(n.StartsWith("F35_Surface_Rudder"))return "wing1b"+side;
  if(n.StartsWith("F35_Surface_Stabilator"))return "wing1b"+side;
  if(n.StartsWith("F35_Wingtip_"))return "wingtip"+side;
  if(n.StartsWith("F35_Panel_Main"))return "wing1a"+side;
  if(n.StartsWith("F35_Bay_")||n.StartsWith("F35_E02_"))return "weaponbay"+side;
  return null;
 }
 // Where a triangle of fixed skin belongs, by its centre in aircraft space.
 static string Region(Vector3 c){
  float a=Mathf.Abs(c.x),y=c.y,z=c.z;
  var side=c.x<0?"_L":"_R";
  if(y>.3f&&a>1.1f&&z<-2.6f)return "wing1b"+side;
  if(a>1.75f&&y>-.5f&&z>-3.1f&&z<2.2f)return (a<2.6f?"wing1a":a<OuterWing?"wing2":"wingtip")+side;
  if(a>1f&&z<-3f)return "wing1b"+side;
  if(z<-3.6f&&a<.8f)return "Fighter1";
  if(z<-1.5f)return "tail";
  if(y<-.55f&&z<3.2f&&a>.15f)return "weaponbay"+side;
  if(z>6.8f)return "nose";
  if(z>3.2f)return a>.65f?"cheek"+side:"cockpit";
  if(z>1f&&a>.65f)return "intake"+side;
  if(a>1.2f)return "wing1a"+side;
  return "fuselage";
 }

 // ---------- Model: cut the fixed skin into per-part meshes (done once) ----------
 static bool cut;
 static void CutModel(GameObject model){
  if(cut)return;
  cut=true;
  CutGearHandle(model);
  foreach(var t in model.transform.Cast<Transform>().ToArray()){
   var filter=t.GetComponent<MeshFilter>();
   bool surface=Splits(t.name);
   if(!filter||(!surface&&(t.GetComponent<Pose>()||Fixed(t.name)||WholeKey(t.name)!=null)))continue;
   var pose=surface?t.GetComponent<Pose>():null;
   // A moving surface is only divided at the break line, the rest by region.
   Func<Vector3,string> place=c=>!surface?Region(c):Mathf.Abs(c.x)>OuterWing?(c.x<0?"wingtip_L":"wingtip_R"):WholeKey(t.name);
   var mesh=filter.sharedMesh;
   var v=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var tris=mesh.triangles;
   CutAtLine(ref v,ref normals,ref uv,ref tris);
   if(!surface)Ragged(ref v,ref normals,ref uv,ref tris);
   var buckets=new Dictionary<string,List<int>>();
   for(int i=0;i+2<tris.Length;i+=3){
    var key=place((v[tris[i]]+v[tris[i+1]]+v[tris[i+2]])/3f);
    List<int> list;
    if(!buckets.TryGetValue(key,out list))buckets[key]=list=new List<int>();
    list.Add(tris[i]);list.Add(tris[i+1]);list.Add(tris[i+2]);
   }
   var material=t.GetComponent<MeshRenderer>().sharedMaterial;
   // Reduced levels are split by the same rule as the full mesh.
   var lod=t.GetComponent<Lod>();
   var reduced=new Dictionary<string,List<int>>[2];
   var source=new Mesh[2];
   if(lod)for(int k=0;k<2;k++){
    source[k]=k==0?lod.mid:lod.far;
    var rv=source[k].vertices;var rt=source[k].triangles;
    reduced[k]=new Dictionary<string,List<int>>();
    for(int i=0;i+2<rt.Length;i+=3){
     var key=place((rv[rt[i]]+rv[rt[i+1]]+rv[rt[i+2]])/3f);
     List<int> list;
     if(!reduced[k].TryGetValue(key,out list))reduced[k][key]=list=new List<int>();
     list.Add(rt[i]);list.Add(rt[i+1]);list.Add(rt[i+2]);
    }
   }
   foreach(var pair in buckets){
    var map=new Dictionary<int,int>();
    var pv=new List<Vector3>();var pn=new List<Vector3>();var pu=new List<Vector2>();
    var pt=new int[pair.Value.Count];
    for(int i=0;i<pt.Length;i++){
     int from=pair.Value[i],to;
     if(!map.TryGetValue(from,out to)){map[from]=to=pv.Count;pv.Add(v[from]);pn.Add(normals[from]);pu.Add(uv[from]);}
     pt[i]=to;
    }
    var g=new GameObject(t.name+"@"+pair.Key);
    g.transform.SetParent(model.transform,false);
    var m=new Mesh{name=g.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    m.vertices=pv.ToArray();m.normals=pn.ToArray();m.uv=pu.ToArray();m.triangles=pt;
    g.AddComponent<MeshFilter>().sharedMesh=m;
    g.AddComponent<MeshRenderer>().sharedMaterial=material;
    if(pose){var copy=g.AddComponent<Pose>();copy.pos=pose.pos;copy.rot=pose.rot;}
    if(lod){
     var levels=new Mesh[2];
     for(int k=0;k<2;k++){
      List<int> list;
      levels[k]=reduced[k].TryGetValue(pair.Key,out list)?Lod.Reduce(source[k],list,g.name+" "+k):m;
     }
     Lod.Add(g,m,levels[0],levels[1]);
    }
   }
   t.SetParent(null,false);
   Destroy(t.gameObject);
  }
 }
 // Large triangles on a section boundary are divided, so a lost section leaves a
 // finely ragged edge instead of big stair steps.
 const float RagEdge=.18f;
 static void Ragged(ref Vector3[] v,ref Vector3[] n,ref Vector2[] uv,ref int[] tris){
  var pv=v.ToList();var pn=n.ToList();var pu=uv.ToList();var result=new List<int>(tris.Length);
  var halves=new Dictionary<long,int>();
  Action<int,int,int,int> split=null;
  split=(a,b,c,depth)=>{
   Vector3 pa=pv[a],pb=pv[b],pc=pv[c];
   float ab=(pa-pb).magnitude,bc=(pb-pc).magnitude,ca=(pc-pa).magnitude;
   float longest=Mathf.Max(ab,Mathf.Max(bc,ca));
   if(depth<12&&longest>RagEdge){
    string at=Region((pa+pb+pc)/3f);
    if(Region(pa)!=at||Region(pb)!=at||Region(pc)!=at){
     if(bc>=longest){int x=a;a=b;b=c;c=x;}
     else if(ca>=longest){int x=a;a=c;c=b;b=x;}
     long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
     int m;
     if(!halves.TryGetValue(key,out m)){
      halves[key]=m=pv.Count;
      pv.Add((pv[a]+pv[b])/2);pn.Add((pn[a]+pn[b]).normalized);pu.Add((pu[a]+pu[b])/2);
     }
     split(a,m,c,depth+1);split(m,b,c,depth+1);
     return;
    }
   }
   result.Add(a);result.Add(b);result.Add(c);
  };
  for(int i=0;i+2<tris.Length;i+=3)split(tris[i],tris[i+1],tris[i+2],0);
  v=pv.ToArray();n=pn.ToArray();uv=pu.ToArray();tris=result.ToArray();
 }
 // Splits the wing's triangles exactly on the break line, so the edge is straight.
 static void CutAtLine(ref Vector3[] v,ref Vector3[] n,ref Vector2[] uv,ref int[] tris){
  var pv=v.ToList();var pn=n.ToList();var pu=uv.ToList();var result=new List<int>(tris.Length);
  foreach(int side in new[]{-1,1}){
   result.Clear();
   for(int i=0;i+2<tris.Length;i+=3){
    var ids=new[]{tris[i],tris[i+1],tris[i+2]};
    var d=ids.Select(k=>pv[k].x*side-OuterWing).ToArray();
    var z=(pv[ids[0]].z+pv[ids[1]].z+pv[ids[2]].z)/3;
    if(z<-3.6f||z>2.2f||d.All(a=>a<=0)||d.All(a=>a>=0)){result.AddRange(ids);continue;}
    var inner=new List<int>();var outer=new List<int>();
    for(int e=0;e<3;e++){
     int next=(e+1)%3,a=ids[e],b=ids[next];
     if(d[e]<=0)inner.Add(a);
     if(d[e]>=0)outer.Add(a);
     if(d[e]*d[next]>=0)continue;
     float t=d[e]/(d[e]-d[next]);
     pv.Add(Vector3.Lerp(pv[a],pv[b],t));pn.Add(Vector3.Lerp(pn[a],pn[b],t).normalized);pu.Add(Vector2.Lerp(pu[a],pu[b],t));
     inner.Add(pv.Count-1);outer.Add(pv.Count-1);
    }
    foreach(var part in new[]{inner,outer})for(int k=1;k+1<part.Count;k++){result.Add(part[0]);result.Add(part[k]);result.Add(part[k+1]);}
   }
   tris=result.ToArray();
  }
  v=pv.ToArray();n=pn.ToArray();uv=pu.ToArray();
 }
 static string KeyOf(string name){
  var carried=Carrier(name);
  if(carried!=null)return carried;
  int at=name.LastIndexOf('@');
  if(at>=0)return name.Substring(at+1);
  return Fixed(name)?null:WholeKey(name);
 }

 // ---------- Prefab: decide which part carries which skin ----------
 // Nothing physical is touched. Colliders, joints, masses and part positions stay
 // exactly the donor's: parts become separate bodies in flight, and any extra or
 // moved collider pushes against its neighbours and tears the aircraft apart.
 internal void BuildAirframe(Aircraft aircraft,GameObject model){
  var named=new Dictionary<string,UnitPart>();
  foreach(var p in GetComponentsInChildren<UnitPart>(true))named[p==GetComponent<UnitPart>()?"Fighter1":p.name]=p;
  if(!named.ContainsKey("tail")||!named.ContainsKey("wing1b_L"))throw new Exception("Airframe: donor parts changed");
  CutModel(model);
  try{var clock=System.Diagnostics.Stopwatch.StartNew();FindOuterSkin(model);Plugin.trace?.LogInfo("Outer skin found in "+clock.ElapsedMilliseconds+" ms");}catch(Exception e){Plugin.log.LogWarning("Outer skin: "+e);}
  try{FindSeams(model);}catch(Exception e){Plugin.log.LogWarning("Break seams: "+e);}
  try{var clock=System.Diagnostics.Stopwatch.StartNew();Divide(model);Plugin.trace?.LogInfo("Skin divided in "+clock.ElapsedMilliseconds+" ms");}catch(Exception e){Plugin.log.LogWarning("Skin divide: "+e);}
  var used=new HashSet<string>();
  foreach(Transform t in model.transform){
   var key=KeyOf(t.name);
   if(key!=null)used.Add(key);
  }
  var bound=new List<UnitPart>();var keys=new List<string>();var rest=new List<Vector3>();var turn=new List<Quaternion>();
  foreach(var key in used){
   UnitPart part;
   if(!named.TryGetValue(key,out part)){Plugin.log.LogWarning("Airframe: no part for "+key);continue;}
   bound.Add(part);keys.Add(key);rest.Add(transform.InverseTransformPoint(part.transform.position));
   turn.Add(Quaternion.Inverse(transform.rotation)*part.transform.rotation);
  }
  shellParts=bound.ToArray();shellKeys=keys.ToArray();shellRest=rest.ToArray();shellTurn=turn.ToArray();
  Plugin.trace?.LogInfo("Airframe: "+shellParts.Length+" skinned parts: "+string.Join(", ",shellKeys));
 }

 // ---------- Spawned aircraft: hang the skin on the parts ----------
 readonly Dictionary<Transform,UnitPart> attached=new Dictionary<Transform,UnitPart>();
 void AttachSkin(){
  if(preview||shellParts==null)return;
  var holders=new Dictionary<string,Transform>();
  foreach(var piece in skin.transform.Cast<Transform>().ToArray()){
   int i=Array.IndexOf(shellKeys,KeyOf(piece.name));
   if(i<0||!shellParts[i])continue;
   Transform holder;
   if(!holders.TryGetValue(shellKeys[i],out holder)){
    holder=new GameObject("Vector skin "+shellKeys[i]).transform;
    holder.gameObject.layer=skin.layer;
    // The skin hangs on the airframe, not on the part: whatever the game does to
    // an attached part (joint flex, its own flap travel) cannot move it. HoldSkin
    // hands it to the part when the part breaks off.
    holder.SetParent(transform,false);
    holder.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
    // Where it sits on the part once broken off, from the parts' rest pose.
    var back=Quaternion.Inverse(shellTurn[i]);
    holders[shellKeys[i]]=holder;
    held.Add(new Held{holder=holder,part=shellParts[i],key=shellKeys[i],rest=shellRest[i],turn=shellTurn[i],
     local=back*-shellRest[i],localRotation=back});
   }
   piece.SetParent(holder,false);
   attached[piece]=shellParts[i];
  }
 }
 // Parts bend on their joints under g, which opened gaps in the skin and made flaps
 // look about to tear off. An attached part's skin stays on the airframe; once the
 // part really breaks off, the skin moves to it and goes with it.
 class Held { public Transform holder; public UnitPart part; public string key; public Vector3 rest,local; public Quaternion turn,localRotation; }
 readonly List<Held> held=new List<Held>();
 float partReportAt;
 void HoldSkin(){
  bool wreck=!ac||ac.disabled;
  ReportParts();
  for(int i=held.Count-1;i>=0;i--){
   var h=held[i];
   if(!h.holder){held.RemoveAt(i);continue;}
   // A destroyed part used to take its skin with it.
   if(!h.part){h.holder.gameObject.SetActive(false);held.RemoveAt(i);continue;}
   if(wreck||Broken(h.part)){
    h.holder.SetParent(h.part.transform,false);
    h.holder.localPosition=h.local;h.holder.localRotation=h.localRotation;
    held.RemoveAt(i);
   }
  }
 }
 // Once, 5 s after spawn: how far the flap parts sit from where the skin expects them.
 void ReportParts(){
  if(partReportAt<0)return;
  if(partReportAt==0)partReportAt=Time.time+5;
  if(Time.time<partReportAt)return;
  partReportAt=-1;
  foreach(var h in held){
   if(!h.part||!(h.key.StartsWith("flap")||h.key.StartsWith("aileron")))continue;
   float moved=Vector3.Distance(transform.InverseTransformPoint(h.part.transform.position),h.rest);
   float turned=Quaternion.Angle(h.part.transform.rotation,transform.rotation*h.turn);
   if(Plugin.Verbose)Plugin.trace?.LogInfo("Part offset "+h.key+": "+moved.ToString("F3")+" m, "+turned.ToString("F1")+" degrees");
  }
 }
 // True while a piece still belongs to this aircraft.
 bool Ours(Transform piece){
  if(piece.IsChildOf(skin.transform))return true;
  for(var t=piece;t;t=t.parent){
   UnitPart part;
   if(attached.TryGetValue(t,out part))return part&&!Broken(part);
  }
  return false;
 }
}
}
