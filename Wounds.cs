using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Impact wounds: torn paint over the inner airframe. The game gives no caliber, so a hit is sorted by its
// pierce and blast damage. Each wound is a decal shaped to the skin where it landed.
public partial class Driver {
 internal static bool DamageWounds=true;
 internal static float CannonPierce=30f;
 const int SmallHit=0,CannonHit=1,BlastHit=2,MaxWounds=48,Variants=4;
 class Pending { public UnitPart part; public int kind; public float at; }
 readonly List<Pending> pending=new List<Pending>();
 class WoundMark { public Zone zone; public GameObject decal; public Transform on; public Vector3 at; public int kind; }
 readonly List<WoundMark> wounds=new List<WoundMark>();
 Vector3 lastHit;float lastHitAt=-10,nextWound;
 static Material[] woundPaint;
 static int hitsLogged;

 internal static void PatchWounds(Harmony h){
  var post=new HarmonyMethod(typeof(Driver),"AfterPartDamage");
  foreach(var name in new[]{"UnitPart","AeroPart"}){
   var type=AccessTools.TypeByName(name);
   var method=type==null?null:AccessTools.DeclaredMethod(type,"TakeDamage");
   if(method==null)continue;
   var p=method.GetParameters();
   if(p.Length<4||p[0].ParameterType!=typeof(float)||p[1].ParameterType!=typeof(float)||p[3].ParameterType!=typeof(float)){
    Plugin.log.LogWarning("Wounds: "+name+".TakeDamage has other parameters, not patched");continue;}
   h.Patch(method,postfix:post);
   Plugin.trace?.LogInfo("Wounds: patched "+name+".TakeDamage");
  }
 }
 static void AfterPartDamage(object __instance,float __0,float __1,float __3){
  var part=__instance as UnitPart;
  var d=part&&DamageWounds?part.GetComponentInParent<Driver>():null;
  if(!d||d.preview||d.pending.Count>=8||(__0<=0&&__1<=0&&__3<=0))return;
  if(Plugin.Verbose&&hitsLogged<60){hitsLogged++;Plugin.trace?.LogInfo("Hit on "+part.name+": pierce "+__0+" blast "+__1+" fire "+__3);}
  // Slow burning repeats every tick; only real hits and blasts leave a mark.
  if(__0<=0&&__1<=0&&UnityEngine.Random.value>.02f)return;
  int kind=__1>__0||__0<=0?BlastHit:__0>=CannonPierce?CannonHit:SmallHit;
  d.pending.Add(new Pending{part=part,kind=kind,at=Time.time});
 }

 void Wounds(){
  if(preview||!DamageWounds)return;
  LightWounds();
  if(crashed){pending.Clear();return;}
  // Forget marks whose section has been destroyed.
  for(int i=wounds.Count-1;i>=0;i--)if(!wounds[i].decal)DropWound(i);
  if(pending.Count==0||Time.time<nextWound||Time.time<pending[0].at+.05f)return;
  nextWound=Time.time+.1f;
  if(TooFarForDetail()){pending.Clear();return;}
  var hit=pending[0];pending.RemoveAt(0);
  var zone=zones.FirstOrDefault(z=>z.part==hit.part)??zones.FirstOrDefault(z=>z.name=="fuselage");
  if(zone==null)return;
  Vector3? near=Mathf.Abs(hit.at-lastHitAt)<.3f?transform.TransformPoint(lastHit):(Vector3?)null;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  try{Wound(zone,near,hit.kind);Timed("wound on "+zone.name,watch);}catch(Exception e){Plugin.log.LogWarning("Wound: "+e.Message);}
 }
 void DropWound(int i){
  var g=wounds[i].decal;
  if(g){Destroy(g.GetComponent<MeshFilter>().sharedMesh);Destroy(g);}
  wounds.RemoveAt(i);
 }
 void Wound(Zone z,Vector3? near,int kind){
  foreach(var r in z.skins)if(r)Lod.Restore(r.GetComponent<MeshFilter>());
  var filters=z.skins.Where(r=>r).Select(r=>r.GetComponent<MeshFilter>()).Where(Usable).ToArray();
  // Find the skin triangle struck: nearest to the hit, or any one on this section.
  MeshFilter struck;int at,unused;
  if(near.HasValue?!Nearest(filters,new[]{near.Value},float.MaxValue,out struck,out at,out unused):!AnyTriangle(filters,out struck,out at))return;
  var shape=Read(struck.sharedMesh);var verts=shape.v;var tris=shape.t;var tr=struck.transform;
  var centre=Middle(struck,at);
  var normal=tr.TransformDirection(Vector3.Cross(verts[tris[at+1]]-verts[tris[at]],verts[tris[at+2]]-verts[tris[at]])).normalized;
  float size=(kind==SmallHit?.13f:kind==CannonHit?.32f:.65f)*UnityEngine.Random.Range(.8f,1.2f)*HoleSize;
  // Skin flies off where the round or blast lands, even over an older mark.
  if(kind==CannonHit)Throw(centre,normal,7,.075f,9,.1f);
  else if(kind==BlastHit)Throw(centre,normal,16,.12f,14,.35f);
  else Throw(centre,normal,2,.035f,6,.03f);
  // A hit on top of a mark at least as heavy would not show.
  foreach(var old in wounds)
   if(old.zone==z&&old.on&&old.kind>=kind&&(old.on.TransformPoint(old.at)-centre).sqrMagnitude<size*size*.1f)return;
  // Paint peels back with the airflow from cannon hits and bursts.
  float stretch=kind==SmallHit?1f:kind==CannonHit?1.8f:1.5f;
  var along=Vector3.ProjectOnPlane(-transform.forward,normal);
  if(along.sqrMagnitude<.01f)along=Vector3.ProjectOnPlane(transform.up,normal);
  along.Normalize();
  var across=Vector3.Cross(normal,along);
  var middle=centre+along*size*(stretch-1)*.7f;
  var pos=new List<Vector3>();var uv=new List<Vector2>();var colour=new List<Color>();var index=new List<int>();
  float reach=size*stretch;
  // Reject most triangles in mesh space, before the costlier world-space work.
  var centreHere=tr.InverseTransformPoint(middle);
  float reachHere=reach*1.4f/ScaleOf(tr);
  foreach(int i in Near(shape,centreHere,reach*1.4f/ScaleOf(tr),ScaleOf(tr))){
   Vector3 la=verts[tris[i]],lb=verts[tris[i+1]],lc=verts[tris[i+2]],lm=(la+lb+lc)/3;
   float span=reachHere+Mathf.Sqrt(Mathf.Max((la-lm).sqrMagnitude,Mathf.Max((lb-lm).sqrMagnitude,(lc-lm).sqrMagnitude)));
   if((lm-centreHere).sqrMagnitude>span*span)continue;
   Vector3 a=tr.TransformPoint(verts[tris[i]]),b=tr.TransformPoint(verts[tris[i+1]]),c=tr.TransformPoint(verts[tris[i+2]]);
   var mid=(a+b+c)/3;
   float wide=Mathf.Max((a-mid).magnitude,Mathf.Max((b-mid).magnitude,(c-mid).magnitude));
   if((mid-middle).magnitude>reach*1.4f+wide||Mathf.Abs(Vector3.Dot(mid-centre,normal))>size*.6f+.03f)continue;
   var face=Vector3.Cross(b-a,c-a).normalized;
   if(Vector3.Dot(face,normal)<.35f)continue;
   foreach(var p in new[]{a,b,c}){
    pos.Add(tr.InverseTransformPoint(p+face*.004f));
    uv.Add(new Vector2(Vector3.Dot(p-middle,along)/(2*size*stretch)+.5f,Vector3.Dot(p-middle,across)/(2*size)+.5f));
    colour.Add(Color.white);index.Add(index.Count);
   }
  }
  if(pos.Count==0)return;
  if(woundPaint==null)PaintWounds();
  if(!woundPaint[0])return;
  var decal=new GameObject("Vector damage hole");
  decal.layer=skin.layer;decal.transform.SetParent(tr,false);
  var m=new Mesh{name="Vector wound",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
  m.SetVertices(pos);m.SetUVs(0,uv);m.SetColors(colour);m.SetTriangles(index,0);m.RecalculateBounds();
  decal.AddComponent<MeshFilter>().sharedMesh=m;
  var renderer=decal.AddComponent<MeshRenderer>();
  renderer.sharedMaterial=woundPaint[kind*Variants+UnityEngine.Random.Range(0,Variants)];
  renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  wounds.Add(new WoundMark{zone=z,decal=decal,on=tr,at=tr.InverseTransformPoint(centre),kind=kind});
  if(wounds.Count>MaxWounds)DropWound(0);
 }
 // The decals are unlit, so bare metal would glow at night. Match them to the daylight.
 static float nextLight,nextSearch;static Light daylight;
 static readonly Vector3[] skyward={Vector3.up};
 static readonly Color[] skylight=new Color[1];
 static void LightWounds(){
  if(woundPaint==null||!woundPaint[0]||Time.time<nextLight)return;
  nextLight=Time.time+.5f;
  if((!daylight||!daylight.isActiveAndEnabled)&&Time.time>=nextSearch){
   nextSearch=Time.time+10;
   daylight=RenderSettings.sun;
   if(!daylight)daylight=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
    .Where(l=>l.type==LightType.Directional).OrderByDescending(l=>l.intensity).FirstOrDefault();
  }
  RenderSettings.ambientProbe.Evaluate(skyward,skylight);
  float level=skylight[0].grayscale;
  if(daylight&&daylight.isActiveAndEnabled)level+=daylight.intensity*daylight.color.grayscale*Mathf.Clamp01(-daylight.transform.forward.y+.15f)*.7f;
  level=Mathf.Clamp(level,.04f,1f);
  foreach(var m in woundPaint)if(m)m.color=new Color(level,level,level,1);
 }
 // Light: small puncture. Cannon: ragged hole with paint torn back along the airflow.
 // Burst: patches of stripped paint and small punctures. No soot.
 static void PaintWounds(){
  woundPaint=new Material[3*Variants];
  var shader=Shader.Find("Sprites/Default");
  if(!shader){Plugin.log.LogWarning("Wounds off: no decal shader found");return;}
  const int n=128;
  var alloy=new Color(.66f,.68f,.70f,1);
  var primer=new Color(.40f,.42f,.45f,1);
  var inner=new Color(.30f,.32f,.35f,1);
  for(int shade=0;shade<3*Variants;shade++){
   int kind=shade/Variants,seed=shade%Variants*17;
   var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
   var pixels=new Color[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float u=(x+.5f)/n*2-1,w=(y+.5f)/n*2-1;
    // Cannon and burst marks have their centre forward of the torn tail.
    float cx=kind==SmallHit?0:kind==CannonHit?-.4f:-.25f,dx=(u-cx)*(kind==CannonHit?1.8f:kind==BlastHit?1.5f:1f);
    float r=Mathf.Sqrt(dx*dx+w*w),angle=Mathf.Atan2(w,dx);
    float ragged=Mathf.PerlinNoise(Mathf.Cos(angle)*4+kind*7+seed+5,Mathf.Sin(angle)*4+seed+5);
    float grain=Mathf.PerlinNoise(x*.11f+kind*13+seed,y*.11f+seed);
    float fine=Mathf.PerlinNoise(x*.23f+seed,y*.23f+seed);
    var metal=alloy*(.88f+.24f*grain);metal.a=1;
    // Clear pixels keep the primer colour, so smaller mip levels get no dark fringe.
    var colour=new Color(primer.r,primer.g,primer.b,0);
    // Where the paint is gone: a toothed edge, drawn out into strips toward the tail.
    float hole=kind==SmallHit?.3f:kind==CannonHit?.34f:.2f;
    float tooth=Mathf.PingPong(angle*(kind==SmallHit?2.5f:4f)+seed+ragged*3,1);
    float edge=hole*(1.25f+.7f*ragged+.45f*tooth);
    float tail=kind==SmallHit?0:Mathf.Clamp01((u-cx)/(1-cx));
    bool streak=tail>0&&Mathf.Abs(w)<.55f*(1-tail*.6f)
     &&Mathf.PerlinNoise(w*9+seed,u*1.3f+kind)>.48f+.3f*tail;
    if(r<edge*1.25f||(streak&&fine>.3f))colour=primer;
    if(r<edge||(streak&&fine>.48f))colour=metal;
    if(r<hole*(.75f+.5f*ragged)){
     // Through the skin: primed structure with bare ribs across it.
     colour=inner;
     if(Mathf.Repeat(u*2.6f+seed*.1f,1)<.14f||Mathf.Repeat(w*7+seed*.1f,1)<.1f)colour=metal;
    }
    // Burst fragments chip the paint and punch small holes around the strike.
    if(kind==BlastHit&&r<.85f){
     if(fine>.72f)colour=primer;
     if(fine>.77f)colour=metal;
     if(fine>.84f)colour=inner;
    }
    if(x<2||y<2||x>n-3||y>n-3)colour.a=0;
    pixels[y*n+x]=colour;
   }
   tex.SetPixels(pixels);tex.Apply();
   woundPaint[shade]=new Material(shader){mainTexture=tex};
  }
  nextLight=0;LightWounds();
 }
}
}
