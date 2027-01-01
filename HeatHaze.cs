using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using HarmonyLib;

namespace Vector2080 {
// F135 exhaust: a refracting heat plume and the light the afterburner throws on the jet.
// The plume bends the picture behind it and adds no colour. It is only used after a
// render test shows that this game build can draw it; otherwise the game's effects stay.
public partial class Driver {
 internal static bool HeatHazeOn=true,BurnerLightOn=true;
 internal static float HeatHazeStrength=1f;
 const float HazeRange=900f,LightRange=400f,HazeBend=.02f;
 static readonly Vector3 NozzleMouth=new Vector3(0,-.067f,-5.1f);

 static Material hazeMaterial;
 static int hazeState; // 0 untested, 1 testing, 2 works, -1 unavailable
 static int hazeTestFrame;
 static Driver hazeTester;
 static Camera hazeTestCamera;
 static RenderTexture hazeTestTarget;
 static readonly List<UnityEngine.Object> hazeTestObjects=new List<UnityEngine.Object>();
 static readonly HashSet<Renderer> hazeRenderers=new HashSet<Renderer>();
 static bool hazeHooked;

 class Plume { public ParticleSystem ps; public Renderer r; public float speed,life,size,rate,radius,alpha; }
 Plume hazeCore,hazeWake;
 GameObject hazeRoot;
 Light burnerLight;
 Renderer[] burnerFlames;
 float spool,burner,burnerFrom=.9f;
 bool hazeReady,hazeBroken;

 void HeatEffects(float dt){
  if(preview||hazeBroken||!ac)return;
  try{
   var view=Camera.main;
   if(!view)return;
   if(!hazeReady){hazeReady=true;ReadBurnerThreshold();}
   float throttle=Mathf.Clamp01(inputs?.throttle??0);
   bool running=!gone&&!ac.disabled&&!engineGone;
   var engine=hosts.Find(h=>h.name=="engine");
   float health=engine!=null?HealthOf(engine):1;
   if(health<=0)running=false;
   // The engine takes a moment to spool up and down.
   spool=Mathf.MoveTowards(spool,running?.25f+.75f*throttle:0,dt/1.4f);
   bool lit=running&&throttle>=burnerFrom&&FlameShowing();
   NozzleHeat(lit,dt);
   burner=Mathf.MoveTowards(burner,lit?1:0,dt*(lit?4:6));
   float distance=(view.transform.position-transform.position).magnitude;
   BurnerGlow(distance);
   if(!HeatHazeOn||!HazeAvailable())return;
   if(!hazeRoot)BuildHaze();
   OpaquePicture(view);
   // Not the root rigidbody: without one the jet would read as standing still.
   float airspeed=airVelocity.magnitude;
   float fast=Mathf.InverseLerp(20,280,airspeed);
   float power=distance<HazeRange?Mathf.Clamp01(spool*health):0;
   // Strongest standing still; fast air mixes the plume away sooner.
   float fade=Mathf.Lerp(1,.5f,fast)*Mathf.InverseLerp(HazeRange,HazeRange*.6f,distance);
   Drive(hazeCore,power,fade,1+burner*.7f,Mathf.Lerp(1,.8f,fast));
   Drive(hazeWake,power,fade,1+burner*.5f,Mathf.Lerp(1,.6f,fast));
  }catch(Exception e){
   hazeBroken=true;HeatEnd();Plugin.log.LogWarning("Haze: switched off: "+e);
  }
 }
 void Drive(Plume p,float power,float fade,float boost,float length){
  if(p==null||!p.ps)return;
  var main=p.ps.main;var emission=p.ps.emission;
  emission.rateOverTime=power>.02f?p.rate*(.5f+.5f*power)*(1+burner*.4f):0;
  main.startSpeed=p.speed*(.4f+.6f*power)*(1+burner*.5f);
  main.startLifetime=p.life*length;
  main.startSize=p.size*(.85f+.15f*power)*(1+burner*.2f);
  main.startColor=new Color(1,1,1,Mathf.Clamp01(p.alpha*fade*boost*Mathf.Sqrt(power)));
 }
 bool FlameShowing(){
  if(burnerFlames==null||burnerFlames.Length==0){
   var found=new List<Renderer>();
   foreach(var e in exhausts)if(e.flame&&e.t){var r=e.t.GetComponent<Renderer>();if(r)found.Add(r);}
   burnerFlames=found.ToArray();
  }
  if(burnerFlames.Length==0)return true;
  foreach(var r in burnerFlames)if(r&&r.enabled&&r.gameObject.activeInHierarchy)return true;
  return false;
 }
 // The throttle setting at which the game's first afterburner stage lights.
 void ReadBurnerThreshold(){
  float lowest=2;
  foreach(var nozzle in boundNozzles){
   if(!nozzle)continue;
   var stages=AccessTools.Field(typeof(JetNozzle),"afterburners")?.GetValue(nozzle) as Array;
   if(stages==null)continue;
   foreach(var stage in stages){
    if(stage==null)continue;
    foreach(var f in stage.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
     if(f.FieldType!=typeof(float)||f.Name.ToLowerInvariant().IndexOf("thresh",StringComparison.Ordinal)<0)continue;
     float v=(float)f.GetValue(stage);
     if(v>.3f&&v<=1)lowest=Mathf.Min(lowest,v);
    }
   }
  }
  if(lowest<=1)burnerFrom=lowest;
  Plugin.trace?.LogInfo("Haze: afterburner from throttle "+burnerFrom);
 }
 void BurnerGlow(float distance){
  bool on=BurnerLightOn&&burner>.01f&&distance<LightRange;
  if(!on){if(burnerLight)burnerLight.enabled=false;return;}
  if(!burnerLight){
   var g=new GameObject("Vector afterburner light");
   g.transform.SetParent(transform,false);
   g.transform.localPosition=NozzleMouth+new Vector3(0,0,-.8f);
   burnerLight=g.AddComponent<Light>();
   burnerLight.type=LightType.Point;burnerLight.shadows=LightShadows.None;
   burnerLight.color=new Color(1f,.52f,.24f);burnerLight.range=10;
  }
  float flicker=.85f+.3f*Mathf.PerlinNoise(Time.time*17,GetInstanceID()*.013f);
  burnerLight.intensity=4.5f*burner*flicker;
  burnerLight.enabled=true;
 }

 void BuildHaze(){
  hazeRoot=new GameObject("Vector heat haze");
  hazeRoot.transform.SetParent(transform,false);
  hazeRoot.transform.localPosition=NozzleMouth+new Vector3(0,0,-.35f);
  hazeRoot.transform.localRotation=Quaternion.Euler(0,180,0);
  // Core: tight, quick shimmer at the nozzle. Wake: slow, widening turbulence behind it.
  hazeCore=MakePlume("core",26,.14f,.8f,120,.3f,.9f,1.6f,.06f,2.4f);
  hazeWake=MakePlume("wake",17,.26f,1.1f,70,.36f,.55f,2f,.15f,.9f);
  HideGameHaze();
 }
 Plume MakePlume(string name,float speed,float life,float size,float rate,float radius,float alpha,float growth,float turbulence,float frequency){
  var g=new GameObject(name);g.transform.SetParent(hazeRoot.transform,false);
  var ps=g.AddComponent<ParticleSystem>();
  ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=ps.main;
  main.loop=true;main.playOnAwake=false;main.maxParticles=120;
  // Local space: the plume stays on the nozzle at any speed and through origin shifts.
  main.simulationSpace=ParticleSystemSimulationSpace.Local;
  main.startRotation=new ParticleSystem.MinMaxCurve(0,6.283f);
  var emission=ps.emission;emission.rateOverTime=0;
  var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=3;shape.radius=radius;
  var grow=ps.sizeOverLifetime;grow.enabled=true;
  grow.size=new ParticleSystem.MinMaxCurve(growth,new AnimationCurve(new Keyframe(0,1/growth),new Keyframe(1,1)));
  var colour=ps.colorOverLifetime;colour.enabled=true;
  var ramp=new Gradient();
  ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
   new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.55f,.6f),new GradientAlphaKey(0,1)});
  colour.color=ramp;
  var spin=ps.rotationOverLifetime;spin.enabled=true;spin.z=new ParticleSystem.MinMaxCurve(-2.5f,2.5f);
  var noise=ps.noise;noise.enabled=true;noise.strength=turbulence;noise.frequency=frequency;noise.scrollSpeed=3;noise.damping=false;
  var r=g.GetComponent<ParticleSystemRenderer>();
  r.sharedMaterial=hazeMaterial;r.renderMode=ParticleSystemRenderMode.Billboard;r.maxParticleSize=3;
  r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
  r.forceRenderingOff=true;
  hazeRenderers.Add(r);
  ps.Play();
  return new Plume{ps=ps,r=r,speed=speed,life=life,size=size,rate=rate,radius=radius,alpha=alpha};
 }
 // The donor's own haze sits where its nozzles were. Hidden only once ours is running.
 void HideGameHaze(){
  var wanted=new Regex("haze|distort|refract|heat.?(wave|blur|shimmer)",RegexOptions.IgnoreCase);
  foreach(var r in ac.GetComponentsInChildren<Renderer>(true)){
   if(!r||hazeRenderers.Contains(r))continue;
   var m=r.sharedMaterial;
   string text=r.name+" "+(m?m.name+" "+(m.shader?m.shader.name:""):"");
   bool match=wanted.IsMatch(text);
   if(match)r.forceRenderingOff=true;
   if(match||r is ParticleSystemRenderer)Plugin.trace?.LogInfo("Haze: game effect "+text+(match?" (hidden)":""));
  }
 }
 void HeatEnd(){
  foreach(var p in new[]{hazeCore,hazeWake})if(p!=null&&p.r)hazeRenderers.Remove(p.r);
  if(hazeRoot)Destroy(hazeRoot);
  if(burnerLight)Destroy(burnerLight.gameObject);
  if(nozzleGlow)Destroy(nozzleGlow);
  if(nozzleGlowPaint)Destroy(nozzleGlowPaint);
  hazeCore=hazeWake=null;
  if(hazeTester==this&&hazeState==1){EndHazeTest();hazeState=0;}
 }

 // Refraction needs a copy of the opaque picture, and only the main view is given one.
 static Camera opaqueCamera;
 static void OpaquePicture(Camera camera){
  if(opaqueCamera==camera)return;
  if(RequestOpaque(camera))opaqueCamera=camera;
 }
 static bool RequestOpaque(Camera camera){
  var type=AccessTools.TypeByName("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
  if(type==null)return false;
  var data=camera.GetComponent(type)??camera.gameObject.AddComponent(type);
  var property=type.GetProperty("requiresColorTexture");
  if(property==null)return false;
  property.SetValue(data,true,null);
  return true;
 }
 // Without the picture copy the plume would draw as grey patches, so other cameras skip it.
 static void HazeCamera(ScriptableRenderContext context,Camera camera){
  bool show=camera==Camera.main;
  hazeRenderers.RemoveWhere(r=>!r);
  foreach(var r in hazeRenderers)r.forceRenderingOff=!show;
 }

 bool HazeAvailable(){
  if(hazeState==2&&hazeMaterial)return true;
  if(hazeState==-1)return false;
  if(hazeState==0)StartHazeTest();
  else if(hazeTester==this&&Time.frameCount>=hazeTestFrame+4)FinishHazeTest();
  else if(!hazeTester)hazeState=0;
  return false;
 }
 static Texture2D HazeTexture(int n,Func<float,float,Color> pixel){
  // Linear, so the normals are read as written.
  var t=new Texture2D(n,n,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp};
  for(int y=0;y<n;y++)for(int x=0;x<n;x++)t.SetPixel(x,y,pixel((x+.5f)/n*2-1,(y+.5f)/n*2-1));
  t.Apply();
  return t;
 }
 static float HazeSoft(float x,float y){
  float a=Mathf.Clamp01(1-Mathf.Sqrt(x*x+y*y));
  return a*a*(3-2*a);
 }
 static Material MakeHazeMaterial(Shader shader){
  var mask=HazeTexture(64,(x,y)=>new Color(1,1,1,Mathf.Clamp01(HazeSoft(x,y)*1.6f)));
  // Small turbulent cells that die away towards the rim.
  var ripple=HazeTexture(128,(x,y)=>{
   float fade=HazeSoft(x,y);
   float a=Mathf.PerlinNoise(x*3.5f+11,y*3.5f+3)+.5f*Mathf.PerlinNoise(x*8+5,y*8+17);
   float b=Mathf.PerlinNoise(x*3.5f+29,y*3.5f+41)+.5f*Mathf.PerlinNoise(x*8+37,y*8+23);
   float nx=Mathf.Clamp((a-.72f)*1.6f,-1,1)*fade,ny=Mathf.Clamp((b-.72f)*1.6f,-1,1)*fade;
   float nz=Mathf.Sqrt(Mathf.Clamp01(1-nx*nx-ny*ny));
   return new Color(nx*.5f+.5f,ny*.5f+.5f,nz*.5f+.5f,1);
  });
  var m=new Material(shader){name="Vector heat haze"};
  m.SetTexture("_BaseMap",mask);m.SetTexture("_BumpMap",ripple);
  m.SetColor("_BaseColor",Color.white);
  m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_Cull",0);m.SetFloat("_ZWrite",0);
  m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
  m.SetFloat("_DistortionEnabled",1);m.SetFloat("_DistortionBlend",1);
  m.SetFloat("_DistortionStrengthScaled",HazeBend*Mathf.Clamp(HeatHazeStrength,0,3));
  m.SetOverrideTag("RenderType","Transparent");
  m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_DISTORTION_ON");
  m.SetShaderPassEnabled("ShadowCaster",false);m.SetShaderPassEnabled("DepthOnly",false);
  // Before other transparent effects, so flame and smoke draw over it and are not erased.
  m.renderQueue=2950;
  return m;
 }
 static void TestQuad(string name,float left,float right,float depth,Material material,int layer,Vector3 origin){
  var mesh=new Mesh{name=name};
  mesh.vertices=new[]{new Vector3(left,-1,0),new Vector3(left,1,0),new Vector3(right,1,0),new Vector3(right,-1,0)};
  mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
  mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};
  mesh.triangles=new[]{0,1,2,0,2,3};
  var g=new GameObject(name){layer=layer};
  g.transform.position=origin+new Vector3(0,0,depth);
  g.AddComponent<MeshFilter>().sharedMesh=mesh;
  g.AddComponent<MeshRenderer>().sharedMaterial=material;
  hazeTestObjects.Add(g);hazeTestObjects.Add(mesh);
 }
 // A white wall fills the right half of a black view. A test quad that shifts the picture
 // sideways must pull white into the left half without painting over all of it.
 void StartHazeTest(){
  var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
  var flat=Shader.Find("Universal Render Pipeline/Unlit");
  if(!shader||!flat){hazeState=-1;Plugin.log.LogWarning("Haze: unavailable, shader missing");return;}
  if(!hazeHooked){RenderPipelineManager.beginCameraRendering+=HazeCamera;hazeHooked=true;}
  hazeMaterial=MakeHazeMaterial(shader);
  int layer=31,free=0;
  // The thermal view takes the highest unused layer, so take the next one.
  for(int i=31;i>=8;i--)if(LayerMask.LayerToName(i)==""&&++free==2){layer=i;break;}
  var origin=new Vector3(0,-20000,0);
  var test=new Material(hazeMaterial);
  var tilt=HazeTexture(4,(x,y)=>new Color(1,.5f,.5f,1));
  var solid=HazeTexture(4,(x,y)=>Color.white);
  test.SetTexture("_BumpMap",tilt);test.SetTexture("_BaseMap",solid);
  test.SetFloat("_DistortionStrengthScaled",.25f);
  var wall=new Material(flat){color=Color.white};
  wall.SetFloat("_Cull",0);
  TestQuad("Vector haze test wall",0,2,3,wall,layer,origin);
  TestQuad("Vector haze test quad",-1,1,2,test,layer,origin);
  hazeTestTarget=new RenderTexture(64,64,24,RenderTextureFormat.ARGB32);
  var g=new GameObject("Vector haze test camera");
  g.transform.position=origin;
  hazeTestCamera=g.AddComponent<Camera>();
  hazeTestCamera.orthographic=true;hazeTestCamera.orthographicSize=1;
  hazeTestCamera.nearClipPlane=.1f;hazeTestCamera.farClipPlane=10;
  hazeTestCamera.clearFlags=CameraClearFlags.SolidColor;hazeTestCamera.backgroundColor=Color.black;
  hazeTestCamera.cullingMask=1<<layer;hazeTestCamera.targetTexture=hazeTestTarget;
  hazeTestCamera.allowHDR=false;hazeTestCamera.allowMSAA=false;hazeTestCamera.depth=-100;
  hazeTestObjects.AddRange(new UnityEngine.Object[]{g,test,wall,tilt,solid});
  if(!RequestOpaque(hazeTestCamera)){EndHazeTest();hazeState=-1;Plugin.log.LogWarning("Haze: unavailable, no camera data");return;}
  hazeTester=this;hazeTestFrame=Time.frameCount;hazeState=1;
 }
 void FinishHazeTest(){
  var previous=RenderTexture.active;
  var read=new Texture2D(64,64,TextureFormat.RGBA32,false);
  RenderTexture.active=hazeTestTarget;
  read.ReadPixels(new Rect(0,0,64,64),0,0);read.Apply();
  RenderTexture.active=previous;
  float shifted=read.GetPixel(24,32).g,far=read.GetPixel(8,32).g,wallSide=read.GetPixel(40,32).g;
  Destroy(read);
  EndHazeTest();
  bool works=shifted>.5f&&far<.3f;
  hazeState=works?2:-1;
  Plugin.trace?.LogInfo("Haze: refraction "+(works?"works":"unavailable, game effects left alone")+" (test "+shifted.ToString("F2")+" "+far.ToString("F2")+" "+wallSide.ToString("F2")+")");
 }
 static void EndHazeTest(){
  if(hazeTestCamera)hazeTestCamera.targetTexture=null;
  foreach(var o in hazeTestObjects)if(o)Destroy(o);
  hazeTestObjects.Clear();
  if(hazeTestTarget){hazeTestTarget.Release();Destroy(hazeTestTarget);}
  hazeTestTarget=null;hazeTestCamera=null;
 }
}
}
