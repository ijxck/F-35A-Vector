using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Work done once when the model loads, so that a hit costs little in flight.
public partial class Driver {
 // Triangles sorted into cells by their middle. Shared by a mesh and its torn copies.
 class TriGrid { public float cell,widest; public readonly Dictionary<Vector3Int,List<int>> cells=new Dictionary<Vector3Int,List<int>>(); }

 static TriGrid Sort(Shape s,float scale){
  var grid=new TriGrid{cell=.4f/scale};
  for(int i=0;i+2<s.t.Length;i+=3){
   Vector3 a=s.v[s.t[i]],b=s.v[s.t[i+1]],c=s.v[s.t[i+2]],m=(a+b+c)/3;
   grid.widest=Mathf.Max(grid.widest,Mathf.Max((a-m).magnitude,Mathf.Max((b-m).magnitude,(c-m).magnitude)));
   var key=Vector3Int.FloorToInt(m/grid.cell);
   List<int> list;
   if(!grid.cells.TryGetValue(key,out list))grid.cells[key]=list=new List<int>();
   list.Add(i);
  }
  return grid;
 }
 // Offsets of the triangles that can lie within reach of a point (mesh space).
 static IEnumerable<int> Near(Shape s,Vector3 point,float reach,float scale){
  if(s.grid==null)s.grid=Sort(s,scale);
  var grid=s.grid;
  var spread=Vector3.one*(reach+grid.widest);
  Vector3Int low=Vector3Int.FloorToInt((point-spread)/grid.cell),high=Vector3Int.FloorToInt((point+spread)/grid.cell);
  for(int x=low.x;x<=high.x;x++)for(int y=low.y;y<=high.y;y++)for(int z=low.z;z<=high.z;z++){
   List<int> list;
   if(grid.cells.TryGetValue(new Vector3Int(x,y,z),out list))foreach(int i in list)yield return i;
  }
 }

 // Longest edge of holeable skin, in metres. Smaller gives finer holes and costs more to draw.
 const float SkinEdge=.18f;
 static bool divided;
 static void Divide(GameObject model){
  if(divided)return;
  divided=true;
  int before=0,after=0;
  foreach(Transform child in model.transform){
   var name=child.name;
   var filter=child.GetComponent<MeshFilter>();
   if(!filter||!filter.sharedMesh||KeyOf(name)==null)continue;
   if(name.Contains("Seat")||name.Contains("Cockpit")||name.Contains("Canopy")||name.Contains("Hydraulics")||name.Contains("Strut"))continue;
   var mesh=filter.sharedMesh;
   var old=Read(mesh);
   int count=old.v.Length;
   if(old.n.Length!=count||old.u.Length!=count)continue;
   float limit=SkinEdge/ScaleOf(child);
   var v=new List<Vector3>(old.v);var n=new List<Vector3>(old.n);var u=new List<Vector2>(old.u);
   var halves=new Dictionary<long,int>();
   var tris=new List<int>();var open=new List<int>();
   var outer=new HashSet<int>(old.open??new int[0]);
   bool seen=false;
   // The middle of an edge, or -1 if it is short enough. Both neighbours decide alike, so no cracks.
   Func<int,int,int> mid=(a,b)=>{
    if((v[a]-v[b]).sqrMagnitude<=limit*limit)return -1;
    long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
    int m;
    if(!halves.TryGetValue(key,out m)){
     halves[key]=m=v.Count;
     v.Add((v[a]+v[b])/2);n.Add((n[a]+n[b]).normalized);u.Add((u[a]+u[b])/2);
    }
    return m;
   };
   Action<int,int,int,int> split=null;
   split=(a,b,c,depth)=>{
    int ab=depth<8?mid(a,b):-1,bc=depth<8?mid(b,c):-1,ca=depth<8?mid(c,a):-1;
    int d=depth+1;
    if(ab<0&&bc<0&&ca<0){
     if(seen)open.Add(tris.Count);
     tris.Add(a);tris.Add(b);tris.Add(c);
     return;
    }
    if(ab>=0&&bc>=0&&ca>=0){split(a,ab,ca,d);split(ab,b,bc,d);split(ca,bc,c,d);split(ab,bc,ca,d);return;}
    // Turn the triangle until the edge a-b is split and c-a is not.
    for(int turn=0;turn<2&&!(ab>=0&&ca<0);turn++){
     int x=a;a=b;b=c;c=x;
     x=ab;ab=bc;bc=ca;ca=x;
    }
    if(bc<0){split(a,ab,c,d);split(ab,b,c,d);}
    else{split(ab,b,bc,d);split(a,ab,bc,d);split(a,bc,c,d);}
   };
   for(int i=0;i+2<old.t.Length;i+=3){seen=outer.Contains(i);split(old.t[i],old.t[i+1],old.t[i+2],0);}
   before+=old.t.Length/3;after+=tris.Count/3;
   mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,u);mesh.SetTriangles(tris,0);
   var shape=new Shape{v=v.ToArray(),n=n.ToArray(),u=u.ToArray(),t=tris.ToArray(),box=mesh.bounds,open=old.open==null?null:open.ToArray()};
   shape.grid=Sort(shape,ScaleOf(child));
   meshData.Remove(mesh);meshData.Add(mesh,shape);
  }
  Plugin.trace?.LogInfo("Skin triangles "+before+" -> "+after);
 }
}
}
