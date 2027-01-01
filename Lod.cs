using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Level of detail. Meshes are swapped by distance rather than through a LODGroup,
// because the skin is split across parts that can break away from the aircraft.
public class Lod:MonoBehaviour {
 public Mesh full,mid,far;
 // Damage cutting needs the full mesh, and keeps whatever it makes from it.
 public static void Restore(MeshFilter f){
  var l=f?f.GetComponent<Lod>():null;
  if(l&&f.sharedMesh&&(f.sharedMesh==l.mid||f.sharedMesh==l.far))f.sharedMesh=l.full;
 }
 public static void Add(GameObject g,Mesh full,Mesh mid,Mesh far){
  var l=g.AddComponent<Lod>();l.full=full;l.mid=mid;l.far=far;
 }
 // A copy of the mesh holding only the vertices these triangles use.
 public static Mesh Reduce(Mesh source,IList<int> tris,string name){
  var v=source.vertices;var n=source.normals;var uv=source.uv;
  var map=new Dictionary<int,int>();
  var pv=new List<Vector3>();var pn=new List<Vector3>();var pu=new List<Vector2>();
  var t=new int[tris.Count];
  for(int i=0;i<t.Length;i++){
   int from=tris[i],to;
   if(!map.TryGetValue(from,out to)){map[from]=to=pv.Count;pv.Add(v[from]);pn.Add(n[from]);pu.Add(uv[from]);}
   t[i]=to;
  }
  var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
  m.SetVertices(pv);m.SetNormals(pn);m.SetUVs(0,pu);m.SetTriangles(t,0);m.RecalculateBounds();
  return m;
 }
 public static Dictionary<string,int[][]> Read(){
  var result=new Dictionary<string,int[][]>();
  using(var r=new BinaryReader(typeof(Plugin).Assembly.GetManifestResourceStream("Lod"))){
   int count=r.ReadInt32();
   for(int i=0;i<count;i++){
    var name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    var levels=new int[2][];
    for(int k=0;k<2;k++){
     levels[k]=new int[r.ReadInt32()];
     for(int j=0;j<levels[k].Length;j++)levels[k][j]=r.ReadInt32();
    }
    result[name]=levels;
   }
  }
  return result;
 }
}
public partial class Driver {
 // Distances in metres at a 60 degree field of view. Zooming in brings detail back.
 internal static bool UseLod=true;
 internal static float LodMid=80,LodFar=350;
 Lod[] lods;Renderer[] lodRenderers;bool[] culled;
 int level;float nextLod;

 void SetupLod(){
  lods=skin.GetComponentsInChildren<Lod>(true);
  lodRenderers=skin.GetComponentsInChildren<Renderer>(true);
  culled=new bool[lodRenderers.Length];
 }
 // Not worth drawing from far away: the pilot, cockpit interior and tiny pieces.
 bool Minor(Renderer r){
  if(!r)return false;
  if(pilot.Contains(r))return true;
  var n=r.name;
  if(n.Contains("Seat")||n.Contains("Cockpit tub")||n.StartsWith("F35_Hydraulics"))return true;
  var f=r.GetComponent<MeshFilter>();
  return f&&f.sharedMesh&&f.sharedMesh.bounds.extents.magnitude<.25f;
 }
 // In the cockpit everything is full detail, from the very first frame of the switch.
 void UpdateLod(bool cockpit){
  if(!UseLod||preview||lods==null)return;
  if(cockpit){SetLod(0);return;}
  if(Time.unscaledTime<nextLod)return;
  nextLod=Time.unscaledTime+.25f;
  var cam=Camera.main;
  if(!cam)return;
  float d=Vector3.Distance(cam.transform.position,transform.position)
   *Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)/Mathf.Tan(30*Mathf.Deg2Rad);
  // 10% margin on the way back, so it does not flicker at a boundary.
  int wanted=d>LodFar*(level==2?.9f:1)?2:d>LodMid*(level>0?.9f:1)?1:0;
  SetLod(wanted);
 }
 void SetLod(int wanted){
  if(wanted==level)return;
  level=wanted;
  foreach(var l in lods){
   if(!l)continue;
   var f=l.GetComponent<MeshFilter>();
   var m=f?f.sharedMesh:null;
   // Leave damaged (replaced) meshes alone.
   if(!m||(m!=l.full&&m!=l.mid&&m!=l.far))continue;
   f.sharedMesh=level==2?l.far:level==1?l.mid:l.full;
  }
  for(int i=0;i<lodRenderers.Length;i++){
   var r=lodRenderers[i];
   if(!r)continue;
   bool hide=level==2&&Minor(r);
   if(hide&&!r.forceRenderingOff){r.forceRenderingOff=true;culled[i]=true;}
   else if(!hide&&culled[i]){r.forceRenderingOff=false;culled[i]=false;}
  }
 }
}
}
