using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// The cockpit camera only suits geometry close to the pilot, so the wings and
// tail vanished when the whole exterior moved to its layer. Distant parts stay
// with the world camera. Meshes that are both near and far are drawn by both.
public partial class Driver {
 class Twin { public Renderer source,copy; }
 readonly List<Twin> twins=new List<Twin>();
 MaterialPropertyBlock twinBlock;
 bool camerasLogged;

 void LayerExterior(bool cockpit){
  bool inCockpit=cockpit&&source;
  if(inCockpit&&!camerasLogged){
   camerasLogged=true;
   foreach(var c in Camera.allCameras)Plugin.trace?.LogInfo("Vector camera "+c.name+" near="+c.nearClipPlane+" far="+c.farClipPlane+" mask="+c.cullingMask);
  }
  foreach(var t in twins)if(t.copy)t.copy.enabled=false;
  var head=eye?eye.position:transform.TransformPoint(new Vector3(0,.94f,5.53f));
  int moved=0,doubled=0;
  foreach(var r in exterior){
   if(!r)continue;
   r.gameObject.layer=skin.layer;
   if(!Ours(r.transform))continue;
   if(!inCockpit)continue;
   var box=r.bounds;
   var d=box.center-head;var e=box.extents;
   var near=new Vector3(Mathf.Max(Mathf.Abs(d.x)-e.x,0),Mathf.Max(Mathf.Abs(d.y)-e.y,0),Mathf.Max(Mathf.Abs(d.z)-e.z,0));
   var far=new Vector3(Mathf.Abs(d.x)+e.x,Mathf.Abs(d.y)+e.y,Mathf.Abs(d.z)+e.z);
   // Entirely clear of the pilot: leave it with the world camera.
   if(near.sqrMagnitude>2.25f){moved++;continue;}
   r.gameObject.layer=source.gameObject.layer;
   // Reaches well away from the pilot: the world camera draws it as well.
   if(far.sqrMagnitude>6.25f&&r!=glass){ShowTwin(r);doubled++;}
  }
  if(inCockpit)Plugin.trace?.LogInfo("Vector cockpit airframe: world="+moved+" both="+doubled);
 }
 void ShowTwin(Renderer r){
  foreach(var t in twins)if(t.source==r){if(t.copy)t.copy.enabled=true;return;}
  var filter=r.GetComponent<MeshFilter>();
  if(!filter)return;
  var g=new GameObject("Vector world copy");
  g.transform.SetParent(r.transform,false);
  g.layer=skin.layer;
  g.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
  var copy=g.AddComponent<MeshRenderer>();
  copy.sharedMaterial=r.sharedMaterial;
  copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  twins.Add(new Twin{source=r,copy=copy});
 }
 // Per-renderer settings are set on the original, so carry them over.
 void SyncTwins(){
  foreach(var t in twins){
   if(!t.source||!t.copy)continue;
   var from=t.source.GetComponent<MeshFilter>();var to=t.copy.GetComponent<MeshFilter>();
   if(from&&to&&to.sharedMesh!=from.sharedMesh)to.sharedMesh=from.sharedMesh;
   if(!t.source.HasPropertyBlock())continue;
   if(twinBlock==null)twinBlock=new MaterialPropertyBlock();
   t.source.GetPropertyBlock(twinBlock);
   t.copy.SetPropertyBlock(twinBlock);
  }
 }
}
}
