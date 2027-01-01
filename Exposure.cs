using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Most skin triangles are inside the jet (intake ducts, bay walls, inner linings).
// Tears and wounds placed on them could not be seen, so only outer skin is picked.
public partial class Driver {
 const float Cell=.06f,Skin=.07f;
 // For each of the three axes: the lowest and highest skin in every cell. Flat arrays,
 // as millions of samples are marked once at spawn.
 const int Across=400;const float Offset=12;
 static float[][] low,high;
 static int CellOf(Vector3 p,int axis)=>
  Mathf.Clamp((int)((p[(axis+1)%3]+Offset)/Cell),0,Across-1)*Across+Mathf.Clamp((int)((p[(axis+2)%3]+Offset)/Cell),0,Across-1);

 static Vector3[] Placed(MeshFilter f,Shape s,Transform aircraft){
  var to=aircraft.worldToLocalMatrix*f.transform.localToWorldMatrix;
  var v=new Vector3[s.v.Length];
  for(int i=0;i<v.Length;i++)v[i]=to.MultiplyPoint3x4(s.v[i]);
  return v;
 }

 // Once, on the prefab, where mesh space and aircraft space are known to agree.
 static void FindOuterSkin(GameObject model){
  if(low!=null)return;
  low=new float[3][];high=new float[3][];
  for(int k=0;k<3;k++){
   low[k]=new float[Across*Across];high[k]=new float[Across*Across];
   for(int i=0;i<low[k].Length;i++){low[k][i]=float.MaxValue;high[k][i]=float.MinValue;}
  }
  var filters=model.GetComponentsInChildren<MeshFilter>(true);
  foreach(var f in filters){
   if(!f.sharedMesh)continue;
   var s=Read(f.sharedMesh);var v=Placed(f,s,model.transform);
   for(int i=0;i+2<s.t.Length;i+=3){
    Vector3 a=v[s.t[i]],b=v[s.t[i+1]],c=v[s.t[i+2]];
    float longest=Mathf.Max((b-a).magnitude,Mathf.Max((c-a).magnitude,(c-b).magnitude));
    // A triangle much smaller than a cell needs only its middle.
    if(longest<.03f){MarkSkin((a+b+c)/3);continue;}
    int n=Mathf.Clamp(Mathf.CeilToInt(longest/.05f),1,40);
    for(int x=0;x<=n;x++)for(int y=0;x+y<=n;y++)MarkSkin(a+(b-a)*((float)x/n)+(c-a)*((float)y/n));
   }
  }
  foreach(var f in filters)if(f.sharedMesh)Open(f,model.transform);
 }
 static void MarkSkin(Vector3 p){
  for(int k=0;k<3;k++){
   int cell=CellOf(p,k);float at=p[k];
   if(at<low[k][cell])low[k][cell]=at;
   if(at>high[k][cell])high[k][cell]=at;
  }
 }
 // Offsets into the triangle list of the triangles that can be seen from outside.
 static int[] Open(MeshFilter f,Transform aircraft){
  var s=Read(f.sharedMesh);
  if(s.open!=null)return s.open;
  var found=new List<int>();
  var v=low!=null?Placed(f,s,aircraft):null;
  if(v!=null)for(int i=0;i+2<s.t.Length;i+=3){
   Vector3 a=v[s.t[i]],b=v[s.t[i+1]],c=v[s.t[i+2]];
   var middle=(a+b+c)/3;
   var normal=Vector3.Cross(b-a,c-a).normalized;
   for(int k=0;k<3;k++){
    if(Mathf.Abs(normal[k])<=.25f)continue;
    int cell=CellOf(middle,k);
    if(high[k][cell]>=low[k][cell]&&(middle[k]<=low[k][cell]+Skin||middle[k]>=high[k][cell]-Skin)){found.Add(i);break;}
   }
  }
  return s.open=found.ToArray();
 }
}
}
