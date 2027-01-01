using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// Wing vapor and wingtip streaks, made for the F-35 wing. The vapor is a copy of the
// game's own wing effect, so it keeps that look. When it shows, and where each puff
// starts, is decided here. The donor's copies are hidden.
public partial class Driver {
 internal static float VaporG=3.5f,VaporAoa=10f,VaporHeight=.22f;
 // Right wing planform (mirrored for the left): out, leading edge, trailing edge.
 static readonly Vector3[] WingPlan={new Vector3(1.6f,2.3f,-1.9f),new Vector3(2.5f,.9f,-2f),new Vector3(3.5f,-.1f,-2.1f),new Vector3(4.5f,-.8f,-2.2f),new Vector3(5.2f,-1.2f,-2.3f)};
 static readonly Vector3 TipPoint=new Vector3(5.3f,.12f,-2.2f);
 const float StreakSeconds=1.8f;
 const int StreakPoints=100;
 // Load at which the tip trails start and are at full strength.
 const float TipFromG=2f,TipFullG=4.5f;
 bool trailLogged;
 struct Dot { public Vector3 at,drift; public float time,strength; }
 class Streak {
  public LineRenderer line,halo; public float nextSample;
  public readonly Vector3[] points=new Vector3[StreakPoints+1];
  public readonly GradientAlphaKey[] soft=new GradientAlphaKey[8];
  public readonly List<Dot> dots=new List<Dot>(StreakPoints+1);
  public readonly Gradient gradient=new Gradient();
  public readonly GradientAlphaKey[] alpha=new GradientAlphaKey[8];
 }
 // Other aircraft further than this from the camera get no vapor work.
 const float VaporRange=1500f;
 int vaporScans;
 readonly HashSet<Transform> effectsSeen=new HashSet<Transform>();
 readonly List<Renderer> donorEffects=new List<Renderer>();
 ParticleSystem vaporSource;
 readonly ParticleSystem[] sheets=new ParticleSystem[2];
 readonly Streak[] streaks=new Streak[2];
 static Material streakMaterial;
 float tipLevel,tipWanted;
 float nextVaporLook,flightTime,vaporLevel,loadG,owed;
 Vector3 lastVelocity;

 void FindVapor(){
  var effects=new List<Component>();
  foreach(var root in OwnRoots()){
   effects.AddRange(root.GetComponentsInChildren<ParticleSystem>(true));
   effects.AddRange(root.GetComponentsInChildren<TrailRenderer>(true));
  }
  foreach(var effect in effects){
   var t=effect.transform;
   if(!effectsSeen.Add(t))continue;
   var at=transform.InverseTransformPoint(t.position);
   var name=t.name.ToLowerInvariant();
   bool wing=name.StartsWith("wingvapor");
   bool tip=!wing&&Mathf.Abs(at.x)>3.5f&&(effect is TrailRenderer||name.Contains("vortex"));
   if(!wing&&!tip){Plugin.trace?.LogInfo("Effect left alone: "+t.name+" "+at.ToString("F2"));continue;}
   var renderer=t.GetComponent<Renderer>();
   if(renderer){
    donorEffects.Add(renderer);
   }
   if(wing&&!vaporSource)vaporSource=effect as ParticleSystem;
   Plugin.trace?.LogInfo("Vapor replaced: "+t.name+" "+at.ToString("F2"));
  }
  if(ConeOn)foreach(var root in OwnRoots())foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
   var n=r.name.ToLowerInvariant();
   if((n.Contains("machcone")||n.Contains("mach_cone")||n.Contains("vaporcone")||n.Contains("shockcone")||n.Contains("sonic"))&&!donorEffects.Contains(r)){
    if(GameCone){
     // The game's own cone stays, and ours stands down.
     if(!gameConeFound)Plugin.log.LogInfo("Sonic boom: using the game's cone, "+r.name);
     gameConeFound=true;
    }else{donorEffects.Add(r);Plugin.trace?.LogInfo("Vapor replaced: "+r.name);}
   }
  }
  if(vaporSource&&!sheets[0])for(int i=0;i<2;i++)sheets[i]=CopySheet(i);
 }
 ParticleSystem CopySheet(int side){
  var g=Instantiate(vaporSource.gameObject,transform,false);
  g.name="Vector_vapor_"+side;
  g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;g.transform.localScale=Vector3.one;
  g.SetActive(true);
  // The donor's scripts and child effects would drive the copy from the wrong wing.
  foreach(var script in g.GetComponentsInChildren<MonoBehaviour>(true))script.enabled=false;
  for(int i=g.transform.childCount-1;i>=0;i--)g.transform.GetChild(i).gameObject.SetActive(false);
  foreach(var t in g.GetComponentsInChildren<Transform>(true))effectsSeen.Add(t);
  var ps=g.GetComponent<ParticleSystem>();
  ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.loop=true;main.maxParticles=220;main.startSpeedMultiplier=0;main.stopAction=ParticleSystemStopAction.None;
  var emission=ps.emission;emission.enabled=false;
  var shape=ps.shape;shape.enabled=false;
  var drift=ps.velocityOverLifetime;drift.enabled=false;
  var renderer=g.GetComponent<ParticleSystemRenderer>();
  if(renderer){renderer.enabled=true;renderer.forceRenderingOff=false;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;}
  ps.Play(false);
  return ps;
 }
 // Leading and trailing edge at this distance out.
 static void Edges(float x,out float front,out float back){
  int i=0;
  while(i<WingPlan.Length-2&&x>WingPlan[i+1].x)i++;
  float f=Mathf.InverseLerp(WingPlan[i].x,WingPlan[i+1].x,x);
  front=Mathf.Lerp(WingPlan[i].y,WingPlan[i+1].y,f);back=Mathf.Lerp(WingPlan[i].z,WingPlan[i+1].z,f);
 }
 // For an aircraft with no rigidbody on its root. Global position ignores origin shifts.
 double pathX,pathY,pathZ; float pathTime; Vector3 pathVelocity;
 Vector3 PathVelocity(){
  float dt=Time.time-pathTime;
  if(dt<.1f)return pathVelocity;
  var p=ac.GlobalPosition();
  var now=new Vector3((float)(p.x-pathX),(float)(p.y-pathY),(float)(p.z-pathZ))/dt;
  pathX=p.x;pathY=p.y;pathZ=p.z;pathTime=Time.time;
  return pathVelocity=dt>.5f||now.magnitude>1500?Vector3.zero:now;
 }
 Vector3 airVelocity;
 void ReadMotion(){
  var body=ac.GetComponent<Rigidbody>();
  flightTime+=Time.deltaTime;
  var path=PathVelocity();
  airVelocity=body&&body.linearVelocity.sqrMagnitude>1?body.linearVelocity:path;
  if(flightTime>=.1f){
   var push=(airVelocity-lastVelocity)/flightTime-Physics.gravity;
   loadG=Vector3.Dot(push,transform.up)/9.81f;
   lastVelocity=airVelocity;flightTime=0;
  }
 }
 // 0 to 1, from speed, load and angle of attack.
 float VaporStrength(){
  float speed=airVelocity.magnitude;
  if(speed<60){tipWanted=0;return 0;}
  var local=transform.InverseTransformDirection(airVelocity);
  float aoa=Mathf.Atan2(-local.y,local.z)*Mathf.Rad2Deg;
  float pull=Mathf.InverseLerp(VaporG,VaporG+3.5f,loadG);
  float angle=aoa>0&&aoa<60?Mathf.InverseLerp(VaporAoa,VaporAoa+10,aoa):0;
  // The tip vortices form before the sheet over the wing does.
  float tipPull=loadG>TipFromG?Mathf.Lerp(.6f,1,Mathf.InverseLerp(TipFromG,TipFullG,loadG)):0;
  tipWanted=Mathf.Max(tipPull,angle)*Mathf.InverseLerp(55,80,speed);
  return Mathf.Max(pull,angle)*Mathf.InverseLerp(60,120,speed);
 }
 void Sheet(ParticleSystem ps,float side,int count){
  var colour=ps.main.startColor;
  var tint=colour.mode==ParticleSystemGradientMode.Color?colour.color:Color.white;
  float alpha=tint.a*Mathf.Lerp(.35f,.85f,vaporLevel),light=SkyLevel();
  tint.r*=light;tint.g*=light;tint.b*=light;
  for(int n=0;n<count;n++){
   float x=Mathf.Lerp(WingPlan[0].x,WingPlan[WingPlan.Length-1].x,UnityEngine.Random.value),front,back;
   Edges(x,out front,out back);
   // Thickest along the front, thinning toward the trailing edge.
   float along=Mathf.Pow(UnityEngine.Random.value,1.6f),z=Mathf.Lerp(front,back,along);
   float life=UnityEngine.Random.Range(.12f,.2f);
   // Clumps that wander across the span, so the sheet is ragged rather than even.
   float clump=Mathf.PerlinNoise(x*1.4f+side*7,Time.time*5);
   tint.a=Mathf.Clamp01(alpha*Mathf.Lerp(.35f,1.5f,clump));
   var puffAt=new ParticleSystem.EmitParams();
   puffAt.position=new Vector3(side*x,VaporHeight+.15f*along*vaporLevel,z);
   puffAt.velocity=new Vector3(0,.6f*vaporLevel,-(z-back+.5f)/life*.6f);
   puffAt.startLifetime=life;
   puffAt.startSize=UnityEngine.Random.Range(1f,1.5f)*Mathf.Lerp(.7f,1.3f,vaporLevel)*Mathf.Lerp(.75f,1.3f,clump);
   puffAt.rotation=UnityEngine.Random.Range(0f,360f);
   puffAt.startColor=tint;
   ps.Emit(puffAt,1);
  }
 }
 // Points are kept as global positions, so they stay put when the game shifts its origin.
 void Trail(int i,float side,float strength){
  var s=streaks[i];
  if(s==null||!s.line){
   if(!streakMaterial)streakMaterial=SmoothStreak();
   if(!streakMaterial)return;
   s=streaks[i]=new Streak();
   // A dense narrow core inside a wide faint halo.
   s.line=StreakLine("Vector_streak_"+i,.16f,.7f,1.3f);
   s.halo=StreakLine("Vector_streak_halo_"+i,.45f,1.9f,3.6f);
  }
  var g0=ac.GlobalPosition();
  // Global minus world, this frame.
  var shift=new Vector3((float)g0.x,(float)g0.y,(float)g0.z)-ac.transform.position;
  var at=transform.TransformPoint(new Vector3(side*TipPoint.x,TipPoint.y,TipPoint.z))+shift;
  // A jump this long is a respawn or teleport, not flight.
  if(s.dots.Count>0&&(at-s.dots[0].at).sqrMagnitude>10000)s.dots.Clear();
  // A new point 40 times a second (less for other aircraft). Between those the leading end moves.
  if(s.dots.Count>1&&Time.time<s.nextSample){
   var head=s.dots[0];head.at=at;s.dots[0]=head;
  }else{
   s.nextSample=Time.time+(GameManager.IsLocalAircraft(ac)?.025f:.06f);
   float gust=.8f+.2f*Mathf.PerlinNoise(Time.time*9,i*5);
   s.dots.Insert(0,new Dot{at=at,drift=UnityEngine.Random.insideUnitSphere,time=Time.time,strength=strength*gust});
  }
  while(s.dots.Count>0&&(Time.time-s.dots[s.dots.Count-1].time>StreakSeconds||s.dots.Count>StreakPoints))s.dots.RemoveAt(s.dots.Count-1);
  bool any=false;
  for(int k=0;k<s.dots.Count;k++)if(s.dots[k].strength>.01f){any=true;break;}
  bool show=any&&s.dots.Count>1;
  s.line.enabled=show;if(s.halo)s.halo.enabled=show;
  if(show&&!trailLogged&&GameManager.IsLocalAircraft(ac)){trailLogged=true;Plugin.trace?.LogInfo("Wingtip trails shown at "+loadG.ToString("F1")+" G");}
  if(!show)return;
  int count=s.dots.Count;
  // Old air spreads and wobbles a little. The head stays on the wingtip.
  for(int k=0;k<count;k++){var d=s.dots[k];s.points[k]=d.at-shift+d.drift*(Time.time-d.time)*.8f;}
  float light=SkyLevel();
  for(int k=0;k<8;k++){
   float f=k/7f;
   var d=s.dots[Mathf.RoundToInt(f*(count-1))];
   float left=Mathf.Clamp01(1-(Time.time-d.time)/StreakSeconds);
   float a=d.strength*left*Mathf.Sqrt(left)*(k==7?0:1);
   s.alpha[k]=new GradientAlphaKey(a,f);
   s.soft[k]=new GradientAlphaKey(a*.34f,f);
  }
  var white=new Color(light,light,light,1);
  PaintStreak(s,s.line,s.alpha,white,count);
  if(s.halo)PaintStreak(s,s.halo,s.soft,white,count);
 }
 void PaintStreak(Streak s,LineRenderer line,GradientAlphaKey[] alpha,Color tint,int count){
  line.positionCount=count;
  line.SetPositions(s.points);
  s.gradient.SetKeys(new[]{new GradientColorKey(tint,0),new GradientColorKey(tint,1)},alpha);
  line.colorGradient=s.gradient;
 }
 LineRenderer StreakLine(string name,float tip,float middle,float end){
  var g=new GameObject(name);
  g.AddComponent<VectorStreak>().owner=transform;
  var line=g.AddComponent<LineRenderer>();
  line.useWorldSpace=true;line.sharedMaterial=streakMaterial;line.numCapVertices=2;
  line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
  line.widthCurve=new AnimationCurve(new Keyframe(0,tip),new Keyframe(.25f,middle),new Keyframe(1,end));
  return line;
 }
 // A ribbon that is densest along its middle and fades to nothing at both edges.
 static Material SmoothStreak(){
  var shader=Shader.Find("Sprites/Default")??Shader.Find("UI/Default");
  if(!shader){Plugin.log.LogWarning("Wingtip trails off: no shader found");return null;}
  const int across=32;
  var tex=new Texture2D(1,across,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
  for(int y=0;y<across;y++){
   float a=Mathf.Sin(Mathf.PI*y/(across-1f));
   tex.SetPixel(0,y,new Color(.95f,.97f,1f,a));
  }
  tex.Apply();
  return new Material(shader){mainTexture=tex};
 }
 void HideStreaks(){
  foreach(var s in streaks)if(s!=null){s.dots.Clear();if(s.line)s.line.enabled=false;if(s.halo)s.halo.enabled=false;}
 }
 float nextTrailReport;
 // One line every 5 s while pulling, to show which step the trails stop at.
 void ReportTrails(){
  if(Time.time<nextTrailReport||loadG<TipFromG||!GameManager.IsLocalAircraft(ac))return;
  nextTrailReport=Time.time+5;
  var s=streaks[1];
  Plugin.trace?.LogInfo("Wingtip trails: G="+loadG.ToString("F1")+" level="+tipLevel.ToString("F2")+" material="+(streakMaterial?streakMaterial.shader.name:"none")+" line="+(s==null||!s.line?"none":s.line.enabled+" points="+s.line.positionCount+" visible="+s.line.isVisible));
 }
 void AlignVapor(){
  if(preview||!ac)return;
  // Often just after spawning, then rarely: the search walks every part.
  if(Time.time>=nextVaporLook){nextVaporLook=Time.time+(++vaporScans<4?2:20);FindVapor();}
  foreach(var r in donorEffects)if(r)r.forceRenderingOff=true;
  if(Time.deltaTime<=0)return;
  ReadMotion();
  SonicEffects(Time.deltaTime);
  var view=Camera.main;
  if(view&&(view.transform.position-transform.position).sqrMagnitude>VaporRange*VaporRange){vaporLevel=tipLevel=0;HideStreaks();HideStrake();ClearSonic();return;}
  float wanted=VaporStrength();
  // Forms quickly, clears a little slower.
  vaporLevel=Mathf.MoveTowards(vaporLevel,wanted,Time.deltaTime*(wanted>vaporLevel?6:3));
  // Eased both ways, so the trails grow and thin out without popping.
  tipLevel=Mathf.MoveTowards(tipLevel,tipWanted,Time.deltaTime*(tipWanted>tipLevel?3:1.5f));
  int count=0;
  if(vaporLevel>.02f){
   owed+=Mathf.Lerp(150,450,vaporLevel)*Mathf.Min(Time.deltaTime,.05f);
   count=(int)owed;owed-=count;
  }
  StrakeVapor(Mathf.Min(Time.deltaTime,.05f));
  for(int i=0;i<2;i++){
   float side=i==0?-1:1;
   bool lost=IsLost(side);
   if(sheets[i]&&!lost&&count>0)Sheet(sheets[i],side,count);
   // Nothing to draw and nothing left fading.
   var s=streaks[i];
   if(tipLevel>.02f||(s!=null&&s.line&&s.line.enabled))Trail(i,side,lost?0:tipLevel);
   else if(s!=null)s.dots.Clear();
  }
  ReportTrails();
 }
}
// Removes a streak when its aircraft is gone.
public class VectorStreak:MonoBehaviour {
 public Transform owner;
 void Update(){if(!owner)Destroy(gameObject);}
}
}
