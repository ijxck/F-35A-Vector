using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// White-hot targets. A second small camera draws only the units, with their own
// materials, over flat magenta. Every pixel that is not magenta is painted white.
public partial class Driver {
 const float HotRange=15000f;
 class Hot { public Unit unit; public readonly List<Renderer> renderers=new List<Renderer>(); }
 readonly List<Hot> dasTargets=new List<Hot>();
 readonly List<Renderer> dasMoved=new List<Renderer>();
 readonly List<int> dasMovedFrom=new List<int>();
 // Searching a unit for its renderers is the costly part, so it is kept for a few seconds.
 class Parts3D { public Renderer[] all; public float until; public readonly Hot hot=new Hot(); }
 readonly Dictionary<Unit,Parts3D> dasParts=new Dictionary<Unit,Parts3D>();
 float nextDasPrune;
 Camera dasMask;
 RenderTexture dasMaskTarget;
 int dasHotLayer=-1;

 // Every aircraft, vehicle, ship and missile in range that terrain does not hide.
 void DasHotScan(){
  dasTargets.Clear();
  var main=Camera.main;
  if(!main)return;
  var eyePoint=main.transform.position;
  foreach(var unit in UnitRegistry.allUnits){
   if(!unit||unit==ac||unit.disabled)continue;
   var kind=unit.GetType().Name;
   if(kind.Contains("Building")||kind.Contains("Scenery"))continue;
   var centre=unit.transform.position+Vector3.up*2;
   if((centre-eyePoint).sqrMagnitude>HotRange*HotRange||DasBlocked(eyePoint,centre))continue;
   Parts3D known;
   if(!dasParts.TryGetValue(unit,out known))dasParts[unit]=known=new Parts3D();
   if(known.all==null||Time.time>=known.until){
    // Spread out, so the units are not all searched again in the same frame.
    known.until=Time.time+3+UnityEngine.Random.value*2;
    known.all=unit.GetComponentsInChildren<Renderer>(false);
   }
   var hot=known.hot;hot.unit=unit;hot.renderers.Clear();
   foreach(var r in known.all){
    if(!r||!(r is MeshRenderer||r is SkinnedMeshRenderer)||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)continue;
    var material=r.sharedMaterial;
    if(!material||material.renderQueue>=2500)continue;
    hot.renderers.Add(r);
   }
   dasTargets.Add(hot);
  }
  // Forget units that no longer exist.
  if(Time.time>=nextDasPrune){
   nextDasPrune=Time.time+30;
   var dead=new List<Unit>();
   foreach(var u in dasParts.Keys)if(!u||u.disabled)dead.Add(u);
   foreach(var u in dead)dasParts.Remove(u);
  }
 }
 // Blocked by something that is not a unit, such as ground or a hill.
 static bool DasBlocked(Vector3 from,Vector3 to){
  var step=(to-from).normalized*25;
  RaycastHit hit;
  return Physics.Linecast(from+step,to,out hit)&&!hit.collider.GetComponentInParent<Unit>();
 }
 void DasMaskBuild(){
  dasMaskTarget=new RenderTexture(dasSide,dasSide,24,RenderTextureFormat.ARGB32);
  dasMaskTarget.Create();
  dasMask=new GameObject("Vector thermal mask camera").AddComponent<Camera>();
  for(int i=31;i>=8;i--)if(LayerMask.LayerToName(i)==""){dasHotLayer=i;break;}
  if(dasHotLayer<0)dasHotLayer=31;
 }
 // Units sit on their own layer only while the mask camera draws.
 void DasMaskBefore(){
  DasAim(dasMask,dasMaskTarget);
  dasMask.clearFlags=CameraClearFlags.SolidColor;
  dasMask.backgroundColor=new Color(1,0,1,1);
  dasMask.cullingMask=1<<dasHotLayer;
  dasMask.allowHDR=false;dasMask.allowMSAA=false;
  foreach(var t in dasTargets)foreach(var r in t.renderers){
   if(!r)continue;
   dasMoved.Add(r);dasMovedFrom.Add(r.gameObject.layer);
   r.gameObject.layer=dasHotLayer;
  }
 }
 void DasMaskAfter(){
  for(int i=0;i<dasMoved.Count;i++)if(dasMoved[i])dasMoved[i].gameObject.layer=dasMovedFrom[i];
  dasMoved.Clear();dasMovedFrom.Clear();
 }
 static bool DasKeyedOut(Color32 m)=>m.r>200&&m.g<60&&m.b>200;
 // A small dot at each target too small to show, so distant ones are not lost.
 // Worked out on the main thread, while the camera still has the picture's pose.
 void DasDots(DasJob job){
  int n=job.n;
  foreach(var t in dasTargets){
   if(!t.unit)continue;
   var at=dasThermal.WorldToViewportPoint(t.unit.transform.position);
   if(at.z<=0||at.x<0||at.x>=1||at.y<0||at.y>=1)continue;
   job.dots.Add(new Vector2Int((int)(at.x*n),(int)(at.y*n)));
  }
 }
 void DasFindHot(DasJob job){
  int lit=0,n=job.n;
  var hot=job.hot;
  if(job.hasMask){
   for(int i=0;i<job.mask.Length;i++)if(!DasKeyedOut(job.mask[i])){hot[i]=true;lit++;}
   // A game effect that paints over the magenta would whiten everything, so skip it.
   if(lit>=hot.Length*6/10)Array.Clear(hot,0,hot.Length);
  }
  job.lit=lit;
  int size=Mathf.Max(1,n/450);
  foreach(var dot in job.dots)
   for(int dy=-size;dy<=size;dy++)for(int dx=-size;dx<=size;dx++){
    int px=dot.x+dx,py=dot.y+dy;
    if(px>=0&&py>=0&&px<n&&py<n)hot[py*n+px]=true;
   }
 }
}
}
