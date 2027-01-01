using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using HarmonyLib;

namespace Vector2080 {
// The MFD pages. Everything is redrawn twenty times a second from live game
// data; text objects and tap areas are reused each time.
public partial class Driver {
 static int tsdStep=-1; // -1: the reference 40 nm range

 struct Area { public Rect r; public Action action; }
 readonly List<Area> taps=new List<Area>();
 readonly List<Text> texts=new List<Text>();
 int textsUsed;
 List<Unit> shown;
 bool cameraLive;
 readonly List<string> cautions=new List<string>();
 double lastX,lastY,lastZ;Vector3 velocity;float lastSample,gLoad=1,attack,climb;

 // A press that just misses a key still counts, as on a real touchscreen.
 const float TouchReach=14;
 int FindTap(Vector2 at){
  for(int i=taps.Count-1;i>=0;i--)if(taps[i].r.width<RW&&taps[i].r.Contains(at))return i;
  int best=-1;float nearest=TouchReach*TouchReach;
  for(int i=taps.Count-1;i>=0;i--){
   var r=taps[i].r;
   if(r.width>=RW)continue;
   float dx=Mathf.Max(0,Mathf.Max(r.x-at.x,at.x-r.xMax)),dy=Mathf.Max(0,Mathf.Max(r.y-at.y,at.y-r.yMax));
   if(dx*dx+dy*dy<nearest){nearest=dx*dx+dy*dy;best=i;}
  }
  if(best>=0)return best;
  // Whole-screen targets, such as the boot screen, come last.
  for(int i=taps.Count-1;i>=0;i--)if(taps[i].r.Contains(at))return i;
  return -1;
 }
 // The mouse wheel, or a finger drag, over the situation display changes its range.
 bool OnSituation(Vector2 at)=>alt1<0&&BootTime()>=BootPortals&&new Rect(303,82,295,432).Contains(at);
 void StepRange(int step){
  tsdStep=Mathf.Clamp((tsdStep<0?2:tsdStep)+step,0,4);
  nextPcd=0;
 }
 void WheelRange(Vector2 at){
  float wheel=Input.mouseScrollDelta.y;
  if(wheel!=0&&OnSituation(at))StepRange(wheel>0?-1:1);
 }

 // align: 0 left, 1 centre, 2 right. y is the middle of the line.
 // Text is laid out at twice the size and shown at half, so it stays sharp.
 void Write(float x,float y,string value,int size,Color colour,int align=0){
  if(textsUsed==texts.Count)texts.Add(Label(page,0,0,800,60,40,White,TextAnchor.MiddleLeft));
  var t=texts[textsUsed++];
  t.enabled=true;t.text=value;t.fontSize=size*2;t.color=colour;
  t.verticalOverflow=VerticalWrapMode.Overflow;
  t.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
  t.rectTransform.localScale=new Vector3(.5f,.5f,1);
  t.rectTransform.sizeDelta=new Vector2(800,(size+8)*2);
  t.rectTransform.anchoredPosition=new Vector2(x-200*align,-(y-(size+8)*.5f));
 }
 static Color Tint(Color colour,float amount){return Color.Lerp(Panel,colour,amount);}
 void Outline(Rect r,Color colour,float width=2){
  liveShapes.Box(r.x,r.y,r.width,width,colour);
  liveShapes.Box(r.x,r.yMax-width,r.width,width,colour);
  liveShapes.Box(r.x,r.y,width,r.height,colour);
  liveShapes.Box(r.xMax-width,r.y,width,r.height,colour);
 }
 // A filled plate with the top right and bottom left corners cut.
 void Plate(Rect r,Color fill,float cut=8){
  liveShapes.Quad(new Vector2(r.x,r.y),new Vector2(r.xMax-cut,r.y),new Vector2(r.xMax,r.y+cut),new Vector2(r.x,r.y+cut),fill);
  liveShapes.Box(r.x,r.y+cut,r.width,r.height-cut*2,fill);
  liveShapes.Quad(new Vector2(r.x,r.yMax-cut),new Vector2(r.xMax,r.yMax-cut),new Vector2(r.xMax,r.yMax),new Vector2(r.x+cut,r.yMax),fill);
 }
 // A soft key: tinted plate with a bright bar along the bottom.
 void Button(Rect r,string label,Color colour,Action action,int size=16){
  Plate(r,Key,6);
  liveShapes.Box(r.x+8,r.yMax-3,r.width-14,3,colour);
  Write(r.center.x,r.center.y-1,label,size,colour,1);
  taps.Add(new Area{r=r,action=action});
 }
 void Circle(Vector2 c,float radius,Color colour,float width=2){
  for(int i=0;i<60;i++)liveShapes.Line(c+Around(i*6)*radius,c+Around((i+1)*6)*radius,width,colour);
 }
 // A filled circle, cut off at the edges of the page it belongs to.
 void Disc(Vector2 c,float radius,Color colour,Rect clip){
  for(float y=Mathf.Max(clip.yMin,c.y-radius);y<Mathf.Min(clip.yMax,c.y+radius);y+=2){
   float dy=y+1-c.y,half=Mathf.Sqrt(Mathf.Max(0,radius*radius-dy*dy));
   float left=Mathf.Max(clip.xMin,c.x-half),right=Mathf.Min(clip.xMax,c.x+half);
   liveShapes.Box(left,y,right-left,2,colour);
  }
 }
 // A value on its own dark chip, so it reads over lines and the horizon.
 void Chip(float x,float y,float w,string value,int size,Color colour){
  var r=new Rect(x-w*.5f,y-size*.5f-4,w,size+8);
  Plate(r,Back,5);Outline(new Rect(r.x,r.yMax-2,r.width-5,2),Frame);
  Write(x,y,value,size,colour,1);
 }
 void Bar(float x,float y,float w,float h,float amount,Color colour){
  liveShapes.Box(x,y,w,h,Key);
  liveShapes.Box(x,y,w*Mathf.Clamp01(amount),h,colour);
 }
 // A large centred notice for a page with nothing to show.
 void Notice(Vector2 c,string value,int size,Color colour){
  float w=value.Length*size*.62f+28,h=size+18;
  var r=new Rect(c.x-w*.5f,c.y-h*.5f,w,h);
  Plate(r,Tint(colour,.10f));
  liveShapes.Box(r.x,r.y,4,r.height,colour);
  Write(c.x+2,c.y,value,size,colour,1);
 }
 static string Grey(string label){return "<color=#8AA8BC>"+label+"</color>";}

 void PcdTextsDone(){
  for(int i=textsUsed;i<texts.Count;i++)texts[i].enabled=false;
  liveShapes.Apply();
 }

 // ---------- Startup ----------
 // Laid out like the game's own boot screens: a title, checks typing out on the
 // left, the jet's wireframe drawing in and turning head-on, then the pages pulse on.
 internal static bool PcdBootEnabled=true;
 const float BootPortals=6f,BootPulse=.6f,TypeRate=70; // seconds, seconds, characters a second
 const int JetFrames=60,JetColumns=6,JetRows=10;
 static Texture2D jetSheet;
 static bool jetFailed;
 RawImage jetImage;
 CanvasGroup pageFade;
 float bootStart;
 float BootTime(){return Time.unscaledTime-bootStart;}
 static readonly Color BootGreen=new Color(.10f,.95f,.20f,1),BootDim=new Color(.08f,.66f,.17f,1);

 static Texture2D JetSheet(){
  if(jetSheet||jetFailed)return jetSheet;
  try{
   using(var from=typeof(Plugin).Assembly.GetManifestResourceStream("BootJet"))
   using(var bytes=new System.IO.MemoryStream()){
    from.CopyTo(bytes);
    var sheet=new Texture2D(2,2,TextureFormat.RGB24,false);
    if(!ImageConversion.LoadImage(sheet,bytes.ToArray(),true))throw new Exception("decode");
    sheet.wrapMode=TextureWrapMode.Clamp;
    jetSheet=sheet;
   }
  }catch(Exception e){jetFailed=true;Plugin.log.LogWarning("Boot wireframe: "+e.Message);}
  return jetSheet;
 }
 // The wireframe is pre-rendered from the F-35 model, one camera angle per frame.
 void BootJet(float t){
  var sheet=JetSheet();
  float drawn=Mathf.Clamp01((t-.3f)/1.3f);
  if(!sheet||drawn<=0)return;
  if(!jetImage){
   var g=new GameObject("boot jet",typeof(RectTransform));
   g.layer=pcdRoot.layer;
   var r=(RectTransform)g.transform;
   r.SetParent(page,false);
   r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
   r.anchoredPosition=new Vector2(522,-52);
   jetImage=g.AddComponent<RawImage>();
   jetImage.texture=sheet;jetImage.color=BootGreen;jetImage.raycastTarget=false;
  }
  const float w=660,h=495;
  int frame=Mathf.RoundToInt(Mathf.Clamp01((t-2)/2.8f)*(JetFrames-1));
  jetImage.enabled=true;
  // Draws in from the nose by widening the visible slice of the first frame.
  jetImage.rectTransform.sizeDelta=new Vector2(w*drawn,h);
  jetImage.uvRect=new Rect((frame%JetColumns)/(float)JetColumns,1-(frame/JetColumns+1)/(float)JetRows,drawn/JetColumns,1f/JetRows);
  if(drawn<1)liveShapes.Box(522+w*drawn,70,2,460,BootGreen);
 }

 float typeClock,typeNow;
 int typeRow;
 // One line of the log, typed from its start time. The status appears once the label is in.
 void BootLine(float at,string label,string status=null,Color? colour=null){
  float y=82+typeRow++*23;
  typeClock=Mathf.Max(typeClock,at);
  int typed=Mathf.FloorToInt((typeNow-typeClock)*TypeRate);
  typeClock+=label.Length/TypeRate+.08f;
  if(typed<=0)return;
  Write(28,y,label.Substring(0,Mathf.Min(typed,label.Length)),18,status==null?BootGreen:BootDim);
  if(status!=null&&typeNow>=typeClock)Write(300,y,status,18,colour??BootGreen);
 }
 void BootCheck(float at,string label,float health){
  BootLine(at,"  "+label,health>=0&&health<.3f?"FAIL":health>=0&&health<.65f?"DEGD":"OK",
   health>=0&&health<.3f?Alert:health>=0&&health<.65f?Yellow:BootGreen);
 }

 void BootScreen(float t){
  taps.Add(new Area{r=new Rect(0,0,RW,RH),action=()=>bootStart=-100}); // click to skip
  liveShapes.Box(0,0,RW,RH,Black);
  if(t<.2f)return;
  const string title="F-35A MISSION COMPUTER / BOOT  VECTOR 2080";
  Write(28,30,title.Substring(0,Mathf.Min(title.Length,Mathf.FloorToInt((t-.2f)*TypeRate))),24,BootGreen);
  liveShapes.Box(28,50,1144*Mathf.Clamp01((t-.2f)/.8f),2,BootDim);
  BootJet(t);
  int mrm,srm,gun,bomb;Stores(out mrm,out srm,out gun,out bomb);
  int flares=FlareRounds();float fuel=Fuel();
  typeNow=t;typeClock=0;typeRow=0;
  BootLine(.6f,"> F-35A cold start");
  BootLine(0,"  INERTIAL PLATFORM","ALIGNED");
  BootLine(0,"  AIR DATA","OK");
  BootCheck(0,"F135 ENGINE",EngineHealth());
  BootCheck(0,"FLIGHT CONTROLS",cockpitHost==null?-1:PartHealth(cockpitHost));
  BootLine(2.1f,"> Stores inventory");
  BootLine(0,"  AIR TO AIR",(mrm+srm).ToString());
  BootLine(0,"  AIR TO GROUND",bomb.ToString());
  BootLine(0,"  GUN 25MM",gun.ToString());
  BootLine(0,"  FLARES",flares<0?"--":flares.ToString(),flares==0?Yellow:BootGreen);
  BootLine(0,"  FUEL",fuel<0?"--":Mathf.RoundToInt(fuel*100)+"%",fuel>=0&&fuel<.15f?Yellow:BootGreen);
  BootLine(3.6f,"> Joining tactical network");
  BootLine(0,"  SENSOR FUSION","OK");
  BootLine(0,"  AN/ASQ-239","OK");
  BootLine(0,"  EO DAS","OK");
  BootLine(0,"  DATALINK","OK");
  BootLine(5.2f,"> F-35A ready.");
 }
 // Two quick flickers as the pages come on after the boot text.
 void BootFade(float t){
  if(jetImage)jetImage.enabled=false;
  float since=t-BootPortals;
  if(pageFade)pageFade.alpha=since>=BootPulse?1:Mathf.Clamp01(since/BootPulse*.6f+.4f*Mathf.Abs(Mathf.Sin(since/BootPulse*Mathf.PI*2.5f)));
 }

 // ---------- Standby flight display, on the small screen below ----------
 GameObject standbyRoot;
 PcdShapes standbyShapes;
 Text standbySpeed,standbyAltitude,standbyHeading,standbyData,standbyNote;
 const float SW=220,SH=200;
 void StandbyBuild(){
  standbyRoot=new GameObject("Vector standby",typeof(RectTransform));
  standbyRoot.transform.SetParent(skin.transform,false);
  standbyRoot.layer=source.gameObject.layer;
  standbyRoot.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
  var rect=(RectTransform)standbyRoot.transform;
  rect.sizeDelta=new Vector2(SW,SH);
  // Screen measured from the cockpit model: 0.070 wide, leaning back.
  rect.localScale=Vector3.one*(.0698f/SW);
  rect.localPosition=new Vector3(.0457f,.418f,6.1529f)+new Vector3(0,.5019f,-.8649f)*.0015f;
  rect.localRotation=Quaternion.LookRotation(new Vector3(0,-.5019f,.8649f),new Vector3(0,.8649f,.5019f));
  standbyShapes=Shapes(standbyRoot.transform);
  standbyShapes.ox=SW*.5f;standbyShapes.oy=SH*.5f;
  standbyShapes.gameObject.layer=standbyRoot.layer;
  standbySpeed=StandbyText(4,86,80,30,26,TextAnchor.MiddleLeft);
  standbyAltitude=StandbyText(116,86,100,30,26,TextAnchor.MiddleRight);
  standbyHeading=StandbyText(60,2,100,30,26,TextAnchor.MiddleCenter);
  standbyData=StandbyText(4,168,212,28,20,TextAnchor.MiddleCenter);
  standbyNote=StandbyText(10,86,200,30,26,TextAnchor.MiddleCenter);
 }
 Text StandbyText(float x,float y,float w,float h,int size,TextAnchor anchor){
  var t=Label(standbyRoot.transform,x,y,w,h,size,White,anchor);
  t.gameObject.layer=standbyRoot.layer;
  return t;
 }
 void StandbyDraw(){
  float boot=BootTime();
  bool ready=boot>=2.5f;
  standbyShapes.Clear();
  standbyShapes.Box(0,0,SW,SH,Back);
  standbySpeed.enabled=standbyAltitude.enabled=standbyHeading.enabled=standbyData.enabled=ready;
  standbyNote.enabled=!ready&&boot>=.8f;
  standbyNote.text="ALIGNING";
  if(ready){
   float pitch=Mathf.Asin(Mathf.Clamp(transform.forward.y,-1,1))*Mathf.Rad2Deg;
   float roll=Mathf.Atan2(-transform.right.y,transform.up.y)*Mathf.Rad2Deg;
   // The horizon drawing is shared with the large flight page.
   var main=liveShapes;liveShapes=standbyShapes;
   Horizon(new Rect(0,32,SW,134),pitch,roll);
   liveShapes=main;
   standbyShapes.Box(0,86,70,30,Back);
   standbyShapes.Box(SW-84,86,84,30,Back);
   float height=ac.GlobalPosition().y;
   standbySpeed.text=(Speed()*(PcdMetric?3.6f:1.944f)).ToString("F0");
   standbyAltitude.text=(height*(PcdMetric?1:3.281f)).ToString("F0");
   standbyHeading.text=Mathf.RoundToInt(Heading()).ToString("000");
   standbyData.text="G "+gLoad.ToString("F1")+"   "+(PcdMetric?"km/h  m":"kt  ft");
  }
  standbyShapes.Apply();
 }

 float Heading(){var f=transform.forward;return Mathf.Repeat(Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg,360);}
 float Bearing(Vector3 p){var d=p-transform.position;return Mathf.Repeat(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,360);}
 float Speed(){object raw=Member(ac,"speed");return raw is float?Mathf.Abs((float)raw):0;}
 // Remaining fuel, 0 to 1. "fuelLevel" can stay at the amount loaded at spawn,
 // so the game's GetFuelLevel() is used when it exists.
 float fuelLogAt;int fuelLogs;
 System.Reflection.MethodInfo fuelMethod;bool fuelSought;
 float Fuel(){
  if(Plugin.Verbose&&fuelLogs<3&&Time.time>=fuelLogAt){fuelLogs++;fuelLogAt=Time.time+120;LogFuel();}
  try{
   if(!fuelSought){fuelSought=true;fuelMethod=AccessTools.Method(ac.GetType(),"GetFuelLevel",System.Type.EmptyTypes);}
   if(fuelMethod!=null){object now=fuelMethod.Invoke(ac,null);if(now is float)return Mathf.Clamp01((float)now);}
  }catch(System.Exception){}
  object raw=Member(ac,"fuelLevel");return raw is float?Mathf.Clamp01((float)raw):-1;
 }
 // Writes every fuel value the game holds for this aircraft to LogOutput.log.
 void LogFuel(){
  const System.Reflection.BindingFlags f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly;
  try{
   foreach(var part in ac.GetComponentsInChildren<MonoBehaviour>(true)){
    if(!part)continue;
    for(var t=part.GetType();t!=null&&t!=typeof(MonoBehaviour);t=t.BaseType){
     bool tank=t.Name.ToLowerInvariant().Contains("fuel");
     foreach(var field in t.GetFields(f))
      if(tank||field.Name.ToLowerInvariant().Contains("fuel"))
       Plugin.trace?.LogInfo("FUEL: "+t.Name+"."+field.Name+" = "+field.GetValue(part)+" ("+part.name+")");
     foreach(var method in t.GetMethods(f))
      if(method.Name.ToLowerInvariant().Contains("fuel"))Plugin.trace?.LogInfo("FUEL: method "+t.Name+"."+method.Name);
    }
   }
  }catch(System.Exception e){Plugin.log.LogWarning("FUEL: "+e.Message);}
 }

 // G and angle of attack from global position, which ignores origin shifts.
 void Sample(){
  float dt=Time.time-lastSample;
  if(dt<.04f)return;
  var p=ac.GlobalPosition();
  var now=new Vector3((float)(p.x-lastX),(float)(p.y-lastY),(float)(p.z-lastZ))/dt;
  lastX=p.x;lastY=p.y;lastZ=p.z;lastSample=Time.time;
  if(dt>.5f||now.magnitude>1500){velocity=Vector3.zero;return;}
  if(velocity.sqrMagnitude>1){
   float g=Vector3.Dot((now-velocity)/dt+Vector3.up*9.81f,transform.up)/9.81f;
   gLoad=Mathf.Lerp(gLoad,Mathf.Clamp(g,-6,12),.25f);
  }
  velocity=now;climb=now.y;
  var local=transform.InverseTransformDirection(now);
  attack=now.magnitude>30?Mathf.Atan2(-local.y,local.z)*Mathf.Rad2Deg:0;
 }

 // Rounds left in the flare ejectors, or -1 if the game's fields can't be read.
 // Read through reflection, and asked for several times per screen draw, so kept briefly.
 int flareCount;float flareReadAt;
 int FlareRounds(){
  if(Time.unscaledTime>=flareReadAt){flareReadAt=Time.unscaledTime+.25f;flareCount=ReadFlares();}
  return flareCount;
 }
 int ReadFlares(){
  try{
   var stations=(IList)Member(Member(ac,"countermeasureManager"),"countermeasureStations");
   int sum=0;bool found=false;
   foreach(var station in stations)
    foreach(var item in (IEnumerable)Member(station,"countermeasures"))
     if(item.GetType().Name=="FlareEjector"){sum+=Convert.ToInt32(Member(item,"ammo"));found=true;}
   return found?sum:-1;
  }catch(Exception){return -1;}
 }
 bool DoorsOpen(){
  if(doors!=null)foreach(var door in doors)if(door&&Amount(door,bay)>.05f)return true;
  return false;
 }
 bool Inbound(Unit u){var m=u as Missile;return m&&!m.disabled&&m.targetID==ac.persistentID;}

 void Cautions(){
  cautions.Clear();
  foreach(var u in UnitRegistry.allUnits)if(Inbound(u)){cautions.Add("!MISSILE");break;}
  if(!ac.gearDeployed&&climb<-10&&ac.radarAlt<-climb*5)cautions.Add("!PULL UP");
  if(attack>25&&Speed()>20&&ac.radarAlt>5)cautions.Add("!STALL");
  foreach(var h in hosts){
   float left=HealthOf(h);
   if(left<.3f)cautions.Add("!"+h.name.ToUpperInvariant()+" FAIL");
   else if(left<.65f)cautions.Add(h.name.ToUpperInvariant()+" DEGD");
  }
  float fuel=Fuel();
  if(fuel>=0&&fuel<.15f)cautions.Add("FUEL LOW");
  if(leaking)cautions.Add("!FUEL LEAK");
  if(hydraulicsHit)cautions.Add("HYD DEGD");
  if(FlareRounds()==0)cautions.Add("FLARES OUT");
  if(ac.gearDeployed&&Speed()>160)cautions.Add("GEAR OVERSPEED");
  if(DoorsOpen())cautions.Add("WEAP DOOR OPN");
 }

 static string StoreName(string raw){
  var name=raw.Replace("(Clone)","").Trim();
  return name.Length>22?name.Substring(0,22):name;
 }
 Dictionary<string,int> Loadout(){
  var counts=new Dictionary<string,int>();
  var sets=ac.weaponManager?ac.weaponManager.hardpointSets:null;
  if(sets!=null)foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    var item=hp?.GetSpawnedPrefab();
    if(!item)continue;
    var name=StoreName(item.name);
    int c;counts.TryGetValue(name,out c);counts[name]=c+1;
   }
  }
  return counts;
 }
 // ---------- Loyal wingmen ----------
 // The wingman is a separate plugin, so it is reached by name and may be absent.
 static bool wingSought;
 static Func<object[][]> wingFlight;
 static Func<int> wingLeft;
 static Action wingLaunch,wingAttack;
 static void FindWing(){
  if(wingSought)return;
  wingSought=true;
  try{
   var type=AccessTools.TypeByName("Vector2080Wingman.Link");
   if(type==null)return;
   wingFlight=(Func<object[][]>)Delegate.CreateDelegate(typeof(Func<object[][]>),type.GetMethod("Flight"));
   wingLeft=(Func<int>)Delegate.CreateDelegate(typeof(Func<int>),type.GetMethod("Left"));
   wingLaunch=(Action)Delegate.CreateDelegate(typeof(Action),type.GetMethod("Launch"));
   wingAttack=(Action)Delegate.CreateDelegate(typeof(Action),type.GetMethod("Attack"));
  }catch(Exception e){wingFlight=null;Plugin.log.LogWarning("Wingman page: "+e.Message);}
 }
 // Each row: name, state, detail, metres right, metres ahead, urgency.
 void WingPage(Rect r,bool small){
  FindWing();
  if(wingFlight==null){Write(r.center.x,r.center.y,"WINGMAN NOT INSTALLED",small?13:16,Dim,1);return;}
  var flight=wingFlight();
  int left=wingLeft();
  Write(r.x+6,r.y+10,"FLIGHT "+flight.Length+"   READY "+left,small?13:16,Cyan);
  float step=small?17:38,listTop=r.y+22;
  if(!small){
   listTop=r.yMax-42-4*step;
   var plot=new Rect(r.x+6,r.y+22,r.width-12,listTop-r.y-26);
   if(plot.height>60)WingPlot(plot,flight);
  }
  float y=listTop+(small?8:10);
  foreach(var row in flight){
   if(y>r.yMax-(small?4:44))break;
   var colour=(int)row[5]==2?Amber:(int)row[5]==1?Cyan:Green;
   Write(r.x+6,y,(string)row[0]+"  "+(string)row[1],small?13:16,colour);
   if(!small)Write(r.x+18,y+17,(string)row[2],13,Dim);
   y+=step;
  }
  if(flight.Length==0)Notice(new Vector2(r.center.x,y+(small?12:16)),"NO DRONES FLYING",small?13:16,Dim);
  if(small)return;
  float half=(r.width-18)*.5f;
  Button(new Rect(r.x+6,r.yMax-34,half,30),"LAUNCH",left>0?Green:Dim,wingLaunch);
  Button(new Rect(r.x+12+half,r.yMax-34,half,30),"ATTACK / RECALL",flight.Length>0?Amber:Dim,wingAttack,14);
 }
 // Plan view around you, nose up. The outer ring is 500 m; farther drones sit on it.
 void WingPlot(Rect r,object[][] flight){
  var centre=r.center;
  float radius=Mathf.Min(r.width,r.height)*.5f-8;
  Disc(centre,radius,Tint(Cyan,.05f),r);
  Circle(centre,radius,Frame,1.5f);
  liveShapes.Line(centre+new Vector2(0,-9),centre+new Vector2(-7,7),2,White);
  liveShapes.Line(centre+new Vector2(0,-9),centre+new Vector2(7,7),2,White);
  liveShapes.Line(centre+new Vector2(-7,7),centre+new Vector2(7,7),2,White);
  foreach(var row in flight){
   var offset=new Vector2((float)row[3],-(float)row[4]);
   // Square-root scale, so close formation does not pile up on your symbol.
   float far=offset.magnitude;
   var at=centre+(far>1?offset/far*Mathf.Sqrt(Mathf.Min(far,500)/500)*radius:Vector2.zero);
   var colour=(int)row[5]==2?Amber:(int)row[5]==1?Cyan:Green;
   Diamond(at,6,colour);
   Write(at.x+10,at.y,((string)row[0]).Substring(0,1),13,colour);
  }
 }

 void FlightPage(Rect r,bool small){
  float pitch=Mathf.Asin(Mathf.Clamp(transform.forward.y,-1,1))*Mathf.Rad2Deg;
  float roll=Mathf.Atan2(-transform.right.y,transform.up.y)*Mathf.Rad2Deg;
  Horizon(r,pitch,roll);
  float speed=Speed(),height=ac.GlobalPosition().y;
  int size=small?16:22;
  Chip(r.x+34,r.center.y,58,(speed*(PcdMetric?3.6f:1.944f)).ToString("F0"),size,White);
  Chip(r.xMax-40,r.center.y,70,(height*(PcdMetric?1:3.281f)).ToString("F0"),size,White);
  Chip(r.center.x,r.y+size*.5f+4,58,Mathf.RoundToInt(Heading()).ToString("000"),size,White);
 }
 void Horizon(Rect clip,float pitch,float roll){
  var centre=clip.center;
  float a=roll*Mathf.Deg2Rad,perDegree=clip.height/56;
  // Screen y runs downwards.
  var along=new Vector2(Mathf.Cos(a),-Mathf.Sin(a));
  var down=new Vector2(Mathf.Sin(a),Mathf.Cos(a));
  var level=centre+down*(pitch*perDegree);
  // Sky and ground as thin strips across the clipped window.
  for(float y=clip.yMin;y<clip.yMax;y+=4){
   float h=Mathf.Min(4,clip.yMax-y),mid=y+h*.5f;
   float fade=Mathf.Clamp01(Mathf.Abs(mid-level.y)/clip.height);
   Color sky=Color.Lerp(Sky,Back,fade*.65f),ground=Color.Lerp(Ground,Back,fade*.65f);
   if(Mathf.Abs(down.x)<.001f){liveShapes.Box(clip.xMin,y,clip.width,h,(mid-level.y)*down.y>0?ground:sky);continue;}
   float s=Mathf.Clamp(level.x-(mid-level.y)*down.y/down.x,clip.xMin,clip.xMax);
   liveShapes.Box(clip.xMin,y,s-clip.xMin,h,down.x>0?sky:ground);
   liveShapes.Box(s,y,clip.xMax-s,h,down.x>0?ground:sky);
  }
  for(int mark=-80;mark<=80;mark+=10){
   var at=centre+down*((pitch-mark)*perDegree);
   float half=mark==0?400:mark%20==0?clip.height*.2f:clip.height*.12f;
   Clipped(at-along*half,at+along*half,mark==0?3:2,mark==0?White:mark>0?Green:Amber,clip);
  }
  liveShapes.Line(centre+new Vector2(-40,0),centre+new Vector2(-12,0),4,Amber);
  liveShapes.Line(centre+new Vector2(12,0),centre+new Vector2(40,0),4,Amber);
  liveShapes.Box(centre.x-3,centre.y-3,6,6,Amber);
 }

 void CameraPage(Rect r,bool small){
  var picture=small?r:new Rect(r.x,r.y,r.width,r.height-24);
  if(!cameraLive){
   var f=new Rect(picture.x+6,picture.y+6,picture.width-12,picture.height-12);
   foreach(var x in new[]{f.x,f.xMax-22})foreach(var y in new[]{f.y,f.yMax-2})liveShapes.Box(x,y,22,2,Dim);
   foreach(var x in new[]{f.x,f.xMax-2})foreach(var y in new[]{f.y,f.yMax-22})liveShapes.Box(x,y,2,22,Dim);
   Notice(picture.center,"NO IMAGE",small?17:23,Dim);return;
  }
  // Only one picture exists, so the first large portal asking for it wins.
  if(cameraArea.width<=0||(!small&&cameraArea.height<150))cameraArea=picture;
  if(small||shown.Count==0)return;
  var first=shown[0];
  Write(r.center.x,r.yMax-11,Name(first)+"   "+((first.transform.position-transform.position).magnitude/1000).ToString("F1")+" km   BRG "+Bearing(first.transform.position).ToString("000"),15,Green,1);
 }

 void EwPage(Rect r,bool small){
  var rows=JamRows();
  Plate(new Rect(r.x+2,r.y+1,r.width-4,small?20:23),Tint(ewState=="JAMMING"?Cyan:Green,.14f),5);
  Write(r.x+10,r.y+11,(ewState.Length>0?ewState:"STANDBY")+"   CH "+ewChannels+"/"+(ewMode==2?16:8),small?15:18,ewState=="JAMMING"?Cyan:Green);
  float y=r.y+34,step=small?18:24;
  foreach(var row in rows){
   if(y>r.yMax-(small?8:40))break;
   liveShapes.Box(r.x+2,y-step*.5f+2,r.width-4,step-3,Tint(row.colour,.09f));
   liveShapes.Box(r.x+2,y-step*.5f+2,3,step-3,row.colour);
   Write(r.x+10,y,row.name,small?13:16,row.colour);
   Write(r.xMax-6,y,row.bearing.ToString("000")+"  "+row.km.ToString("F0")+"km"+(small?"":"  "+row.state+(row.amount>0?" "+Mathf.RoundToInt(row.amount*100)+"%":"")),small?13:16,row.colour,2);
   y+=step;
  }
  if(!small)Button(new Rect(r.center.x-60,r.yMax-30,120,28),"MODE "+EwName(),Cyan,()=>ewMode=(ewMode+1)%3);
 }

 void SysPage(Rect r,bool small){
  var names=new[]{"DIRCM","DIRCM MAN","AUTO CM","THREAT","METRIC"};
  var on=new[]{dircmOn,dircmManual,autoFlareOn,threatsOn,PcdMetric};
  var toggles=new Action[]{()=>dircmOn=!dircmOn,()=>dircmManual=!dircmManual,()=>autoFlareOn=!autoFlareOn,()=>threatsOn=!threatsOn,()=>PcdMetric=!PcdMetric};
  float row=small?22:34;
  for(int i=0;i<names.Length;i++){
   var box=new Rect(r.x+6+(small?i%2*(r.width*.5f):0),r.y+(small?i/2:i)*row+2,(small?r.width*.5f:r.width)-12,row-4);
   string label=names[i]+"  "+(on[i]?"ON":"OFF");
   // Small pages only show the state; tapping them swaps the page up.
   if(small){
    liveShapes.Box(box.x,box.center.y-5,10,10,on[i]?Green:Key);
    Write(box.x+17,box.center.y,label,15,on[i]?White:Dim);
   }else{
    Button(box,label,on[i]?Green:Dim,toggles[i],19);
    liveShapes.Box(box.x+10,box.center.y-6,12,12,on[i]?Green:Back);
   }
  }
  if(small)return;
  float y=r.y+names.Length*row+14;
  foreach(var h in hosts){
   if(y>r.yMax-8)break;
   float left=HealthOf(h);
   var state=left<.3f?Red:left<.65f?Amber:Green;
   Write(r.x+8,y,h.name.ToUpperInvariant()+"  "+Mathf.RoundToInt(left*100)+"%",15,state);
   Bar(r.x+r.width*.6f,y-3,r.width*.4f-8,6,left,state);
   y+=18;
  }
 }
}
}
