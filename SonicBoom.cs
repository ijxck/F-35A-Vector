using System;
using UnityEngine;

namespace Vector2080 {
// Strake vortices, the transonic vapor cone and the sonic boom.
public partial class Driver {
 internal static bool ConeOn=true,BoomOn=true,GameCone=true;
 bool gameConeFound;
 internal static float ConeStrength=1f,BoomVolume=.8f;

 static Material puffMaterial;
 static AudioClip boomClip;
 static float skyLevel=1,nextSkyLevel;

 // Unlit white would glow at night, so follow the sun's height.
 static float SkyLevel(){
  if(Time.time<nextSkyLevel)return skyLevel;
  nextSkyLevel=Time.time+1;
  var sun=RenderSettings.sun;
  return skyLevel=sun?Mathf.Lerp(.18f,1,Mathf.InverseLerp(-.08f,.3f,-sun.transform.forward.y)):1;
 }
 // A soft, uneven round puff.
 static Material Puff(){
  if(puffMaterial)return puffMaterial;
  var shader=Shader.Find("Sprites/Default")??Shader.Find("UI/Default");
  if(!shader)return null;
  const int size=64;
  var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   float dx=x/(size-1f)*2-1,dy=y/(size-1f)*2-1;
   float edge=Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy));
   float noise=.6f*Mathf.PerlinNoise(x*.09f,y*.09f)+.4f*Mathf.PerlinNoise(x*.23f+9,y*.23f+4);
   tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(edge*edge*(3-2*edge)*(.35f+1.3f*noise))));
  }
  tex.Apply();
  return puffMaterial=new Material(shader){mainTexture=tex};
 }
 ParticleSystem MakeCloud(string name,int most){
  var material=Puff();
  if(!material)return null;
  var g=new GameObject(name);
  g.transform.SetParent(transform,false);
  var ps=g.AddComponent<ParticleSystem>();
  ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.loop=true;main.playOnAwake=false;main.maxParticles=most;main.startSpeedMultiplier=0;
  var emission=ps.emission;emission.enabled=false;
  var shape=ps.shape;shape.enabled=false;
  var r=g.GetComponent<ParticleSystemRenderer>();
  r.sharedMaterial=material;r.sortMode=ParticleSystemSortMode.Distance;r.maxParticleSize=2;
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
  effectsSeen.Add(g.transform);
  ps.Play(false);
  return ps;
 }

 // Vortices off the chine when pulling hard: one unbroken stream each side, tight and
 // dense at the front, widening and thinning aft, breaking into wisps at the tail.
 static readonly Vector3[] Strake={new Vector3(1f,.4f,3.8f),new Vector3(1.4f,.55f,2f),new Vector3(1.8f,.7f,0),new Vector3(2.2f,.85f,-2f),new Vector3(2.5f,1f,-4.2f)};
 const int StrakePoints=48;
 ParticleSystem strakeCloud;
 float strakeOwed;
 readonly LineRenderer[] strakeCore=new LineRenderer[2],strakeHalo=new LineRenderer[2];
 readonly Vector3[] strakePath=new Vector3[StrakePoints];
 readonly Gradient strakeGradient=new Gradient();
 readonly GradientAlphaKey[] strakeAlpha=new GradientAlphaKey[8];
 static Vector3 StrakeAt(float u){
  float f=u*(Strake.Length-1);
  int i=Mathf.Min((int)f,Strake.Length-2);
  return Vector3.Lerp(Strake[i],Strake[i+1],f-i);
 }
 LineRenderer StrakeLine(string name,float front,float middle,float end){
  var g=new GameObject(name);
  g.transform.SetParent(transform,false);
  var line=g.AddComponent<LineRenderer>();
  line.useWorldSpace=false;line.sharedMaterial=streakMaterial;line.numCapVertices=2;line.positionCount=StrakePoints;
  line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
  line.widthCurve=new AnimationCurve(new Keyframe(0,front),new Keyframe(.55f,middle),new Keyframe(1,end));
  return line;
 }
 void HideStrake(){
  for(int i=0;i<2;i++){
   if(strakeCore[i])strakeCore[i].enabled=false;
   if(strakeHalo[i])strakeHalo[i].enabled=false;
  }
  if(strakeCloud)strakeCloud.Clear();
 }
 void PaintStrake(LineRenderer line,Color tint,float strength,int side){
  for(int k=0;k<8;k++){
   float u=k/7f;
   // Fades in at the root and out at the tail. The noise travels aft.
   float body=Mathf.Clamp01(u*6)*Mathf.Clamp01((1-u)*2.2f);
   float flow=.75f+.5f*Mathf.PerlinNoise(u*5-Time.time*11,side*3.7f);
   strakeAlpha[k]=new GradientAlphaKey(Mathf.Clamp01(strength*body*flow),u);
  }
  strakeGradient.SetKeys(new[]{new GradientColorKey(tint,0),new GradientColorKey(tint,1)},strakeAlpha);
  line.colorGradient=strakeGradient;
  line.SetPositions(strakePath);
  line.enabled=true;
 }
 void StrakeVapor(float dt){
  if(vaporLevel<=.02f){HideStrake();return;}
  if(!streakMaterial)streakMaterial=SmoothStreak();
  if(!streakMaterial)return;
  float light=SkyLevel();
  var white=new Color(light,light,light,1);
  // A stronger pull pushes the stream further aft before it breaks up.
  float reach=Mathf.Lerp(.7f,1f,vaporLevel);
  for(int i=0;i<2;i++){
   float side=i==0?-1:1;
   if(!strakeCore[i]){
    strakeCore[i]=StrakeLine("Vector_strake_"+i,.08f,.45f,.8f);
    strakeHalo[i]=StrakeLine("Vector_strake_halo_"+i,.22f,1.2f,2.1f);
   }
   if(IsLost(side)){strakeCore[i].enabled=strakeHalo[i].enabled=false;continue;}
   for(int k=0;k<StrakePoints;k++){
    float u=k/(StrakePoints-1f);
    var at=StrakeAt(u*reach);
    float turn=u*14-Time.time*22,wide=.02f+.16f*u*u;
    float sway=(Mathf.PerlinNoise(u*4-Time.time*7,i*5.3f)-.5f)*.35f*u;
    at.x=side*(at.x+Mathf.Cos(turn)*wide+sway);
    at.y+=Mathf.Sin(turn)*wide+sway*.5f;
    strakePath[k]=at;
   }
   PaintStrake(strakeCore[i],white,vaporLevel*.85f,i);
   PaintStrake(strakeHalo[i],white,vaporLevel*.3f,i);
  }
  // Small stretched wisps where the vortex bursts, toward the tail.
  if(!strakeCloud){
   strakeCloud=MakeCloud("Vector_strake",160);
   if(!strakeCloud)return;
   var r=strakeCloud.GetComponent<ParticleSystemRenderer>();
   r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=2.5f;r.velocityScale=0;
  }
  strakeOwed+=Mathf.Lerp(80,240,vaporLevel)*dt;
  int count=(int)strakeOwed;strakeOwed-=count;
  for(int n=0;n<count;n++){
   float side=(n&1)==0?-1:1;
   if(IsLost(side))continue;
   float u=UnityEngine.Random.Range(.6f,1f);
   var at=StrakeAt(u*reach);
   at.x*=side;
   var p=new ParticleSystem.EmitParams();
   p.position=at+UnityEngine.Random.insideUnitSphere*.2f*u;
   p.velocity=new Vector3(side*1.2f,.8f,-18)+UnityEngine.Random.insideUnitSphere*1.5f;
   p.startLifetime=UnityEngine.Random.Range(.08f,.16f);
   p.startSize=UnityEngine.Random.Range(.35f,.75f);
   p.startColor=new Color(light,light,light,vaporLevel*.3f);
   strakeCloud.Emit(p,1);
  }
 }

 // Each cone: where it starts and how far it runs along the nose, its height and radius.
 class Cone {
  public ParticleSystem ps; public ParticleSystem.Particle[] puffs;
  public float[] angle,along,out_,size,spin;
  public float front,depth,height,radius,puff,alpha; public bool upper,shown;
 }
 Cone[] cones;
 float coneLevel,boomFlash,machNow,lastMach;
 Cone MakeCone(string name,int count,float front,float depth,float height,float radius,float puff,float alpha,bool upper){
  var c=new Cone{ps=MakeCloud(name,count),front=front,depth=depth,height=height,radius=radius,puff=puff,alpha=alpha,upper=upper,
   puffs=new ParticleSystem.Particle[count],angle=new float[count],along=new float[count],out_=new float[count],size=new float[count],spin=new float[count]};
  var random=new System.Random(count);
  Func<float> next=()=>(float)random.NextDouble();
  for(int i=0;i<count;i++){
   c.angle[i]=(i+next())/count*(upper?Mathf.PI:2*Mathf.PI)*(upper?1:7);
   // Three in four form the flaring shell, the rest fill its flat rear face.
   bool face=i%4==0;
   c.along[i]=face?Mathf.Lerp(.82f,1,next()):Mathf.Sqrt(next());
   c.out_[i]=face?Mathf.Lerp(.35f,.85f,next()):Mathf.Lerp(.86f,1.05f,next());
   c.size[i]=Mathf.Lerp(.75f,1.3f,next());
   c.spin[i]=next()*360;
  }
  return c;
 }
 void DrawCone(Cone c,float level){
  if(c.ps==null)return;
  if(level<=.01f){if(c.shown){c.ps.Clear();c.shown=false;}return;}
  c.shown=true;
  float light=SkyLevel(),grow=1+.35f*boomFlash;
  for(int i=0;i<c.puffs.Length;i++){
   float a=c.angle[i],t=c.along[i];
   float noise=Mathf.PerlinNoise(i*.37f,Time.time*9);
   float r=c.radius*(.38f+.62f*Mathf.Sqrt(t))*c.out_[i]*grow*(.96f+.08f*noise);
   // Fades in at the front and softens at the rear rim.
   float edge=Mathf.Clamp01(t/.2f)*Mathf.Lerp(1,.6f,Mathf.InverseLerp(.9f,1,t));
   float up=(Mathf.Sin(a)+1)*.5f;
   var colour=Color.Lerp(new Color(.72f,.75f,.79f),new Color(1,.98f,.95f),up)*light;
   colour.a=Mathf.Clamp01(c.alpha*level*edge*(.6f+.8f*noise));
   var p=c.puffs[i];
   p.position=new Vector3(Mathf.Cos(a)*r,c.height+Mathf.Sin(a)*r,c.front-t*c.depth);
   p.startSize=c.puff*c.size[i]*grow;
   p.startColor=colour;
   p.rotation=c.spin[i]+Time.time*20;
   p.startLifetime=p.remainingLifetime=1000;
   c.puffs[i]=p;
  }
  c.ps.SetParticles(c.puffs,c.puffs.Length);
 }
 void ClearSonic(){
  coneLevel=boomFlash=0;
  if(cones!=null)foreach(var c in cones)DrawCone(c,0);
 }
 void SonicEffects(float dt){
  float height=(float)ac.GlobalPosition().y;
  // Standard atmosphere speed of sound.
  float sound=Mathf.Sqrt(1.4f*287*(288.15f-.0065f*Mathf.Clamp(height,0,11000)));
  float speed=airVelocity.magnitude;
  lastMach=machNow;machNow=speed/sound;
  BoomSound(speed,dt);
  if(!ConeOn||gameConeFound){ClearSonic();return;}
  var view=Camera.main;
  float distance=view?(view.transform.position-transform.position).magnitude:float.MaxValue;
  if(distance>VaporRange){ClearSonic();return;}
  // Humid low air condenses; thin high air does not.
  float air=Mathf.InverseLerp(9000,2500,height);
  bool alive=!gone&&!ac.disabled;
  float wanted=alive?Mathf.InverseLerp(.92f,.965f,machNow)*Mathf.InverseLerp(1.08f,1.02f,machNow)*air:0;
  if(alive&&lastMach<1&&machNow>=1&&lastMach>.9f)boomFlash=air;
  boomFlash=Mathf.MoveTowards(boomFlash,0,dt*2);
  coneLevel=Mathf.MoveTowards(coneLevel,wanted,dt*3);
  float level=Mathf.Clamp(coneLevel*(1+boomFlash),0,2)*Mathf.Clamp(ConeStrength,0,2);
  if(cones==null){
   if(level<=.01f)return;
   cones=new[]{
    MakeCone("Vector_cone",260,.8f,5f,.3f,6.2f,2.5f,.27f,false)};
  }
  DrawCone(cones[0],level);
 }

 bool inCone,boomPrimed;
 Vector3 boomFrom;
 float nextBoom;
 // The boom is heard when the Mach cone sweeps over a camera that is not travelling with the jet.
 void BoomSound(float speed,float dt){
  var view=Camera.main;
  if(!BoomOn||!view||machNow<=1||gone||ac.disabled){boomPrimed=false;return;}
  var from=view.transform.position-transform.position;
  float distance=from.magnitude,moved=(from-boomFrom).magnitude;
  bool inside=Vector3.Angle(-airVelocity,from)<Mathf.Asin(1/machNow)*Mathf.Rad2Deg;
  // A camera cut moves far in one frame; a chase camera barely moves at all.
  bool passing=boomPrimed&&moved>speed*dt*.6f&&moved<speed*dt*3+20;
  if(inside&&!inCone&&passing&&distance>150&&distance<4000&&Time.time>=nextBoom){
   nextBoom=Time.time+8;
   PlayBoom(view.transform.position,Mathf.Clamp01(BoomVolume)*Mathf.Clamp(600/distance,.2f,1));
  }
  inCone=inside;boomFrom=from;boomPrimed=true;
 }
 static void PlayBoom(Vector3 at,float volume){
  if(!boomClip)boomClip=MakeBoom();
  var g=new GameObject("Vector_boom");
  g.transform.position=at;
  var source=g.AddComponent<AudioSource>();
  source.clip=boomClip;source.spatialBlend=0;source.volume=volume;
  source.Play();
  UnityEngine.Object.Destroy(g,boomClip.length+.2f);
 }
 // Two sharp cracks (bow and tail shock) over a low rolling rumble.
 static AudioClip MakeBoom(){
  const int rate=44100;
  var data=new float[rate*2];
  var random=new System.Random(35);
  float low=0,lower=0,peak=.001f;
  for(int i=0;i<data.Length;i++){
   float t=i/(float)rate,noise=(float)random.NextDouble()*2-1,v=0;
   low+=(noise-low)*.02f;lower+=(low-lower)*.02f;
   foreach(float start in new[]{.01f,.13f}){
    float s=t-start;
    if(s<0)continue;
    v+=Mathf.Sin(2*Mathf.PI*(52*s))*Mathf.Exp(-s*16)+noise*Mathf.Exp(-s*90)*.35f+lower*Mathf.Exp(-s*3.2f)*6;
   }
   data[i]=v*Mathf.Clamp01((2-t)*3);
   peak=Mathf.Max(peak,Mathf.Abs(data[i]));
  }
  for(int i=0;i<data.Length;i++)data[i]*=.95f/peak;
  var clip=AudioClip.Create("Vector_boom",data.Length,1,rate,false);
  clip.SetData(data,0);
  return clip;
 }
}
}
