using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// The reference layout: a top data strip and four portals, drawn in the
// reference picture's own 1200x559 pixels and scaled onto the panel.
public partial class Driver {
 internal static bool PcdStretch=false; // true fills the panel, distorting the layout
 const float RW=1200,RH=559;
 static float Sx{get{return PcdStretch?PW/RW:Mathf.Min(PW/RW,PH/RH);}}
 static float Sy{get{return Mathf.Min(PW/RW,PH/RH);}}
 static Vector2 PageOrigin{get{return new Vector2((PW-RW*Sx)*.5f,(PH-RH*Sy)*.5f);}}
 RectTransform page;

 static readonly Color Black=new Color(0,0,0,1),Teal=new Color(.10f,.78f,.80f,1),TealDim=new Color(.05f,.42f,.46f,1),
  Lime=new Color(.10f,.95f,.20f,1),Pure=new Color(1,1,1,1),Grid=new Color(.62f,.64f,.66f,1),Magenta=new Color(.90f,.20f,.90f,1),
  Yellow=new Color(1,.90f,.15f,1),Alert=new Color(.93f,.05f,.03f,1),Ghost=new Color(.22f,.24f,.25f,1),BlueR=new Color(.25f,.40f,1,1);

 // What a portal shows instead of its own page: -1 is its own page.
 static int alt0=-1,alt1=-1,alt2=-1,alt3=-1;
 float testUntil;
 bool acknowledged;
 int acknowledgedCount;

 void PageBuild(){
  var g=new GameObject("page",typeof(RectTransform));
  g.layer=pcdRoot.layer;
  page=(RectTransform)g.transform;
  page.SetParent(pcdRoot.transform,false);
  page.sizeDelta=new Vector2(RW,RH);
  page.localScale=new Vector3(Sx,Sy,1);
  pageFade=g.AddComponent<CanvasGroup>();
  liveShapes=Shapes(page);
  liveShapes.ox=RW*.5f;liveShapes.oy=RH*.5f;
 }

 // ---------- Small drawing helpers ----------
 void Ln(float x1,float y1,float x2,float y2,Color c,float w=1.6f){liveShapes.Line(new Vector2(x1,y1),new Vector2(x2,y2),w,c);}
 void Path(Color c,float w,bool closed,params float[] p){
  for(int i=0;i+3<p.Length;i+=2)Ln(p[i],p[i+1],p[i+2],p[i+3],c,w);
  if(closed)Ln(p[p.Length-2],p[p.Length-1],p[0],p[1],c,w);
 }
 void Ring(float x,float y,float rx,float ry,Color c,Rect clip,float w=1.4f){
  for(int i=0;i<72;i++){
   var a=Around(i*5);var b=Around((i+1)*5);
   Clipped(new Vector2(x+a.x*rx,y+a.y*ry),new Vector2(x+b.x*rx,y+b.y*ry),w,c,clip);
  }
 }
 void T(float x,float y,string s,int size=14,Color? c=null,int align=1){Write(x,y,s,size,c??Teal,align);}
 void Hit(float x,float y,float w,float h,Action action){taps.Add(new Area{r=new Rect(x,y,w,h),action=action});}
 void Key_(float x,float y,string s,Color c,Action action,int align=1,int size=14){
  T(x,y,s,size,c,align);
  float w=s.Length*size*.65f+12;
  Hit(x-w*.5f*align,y-12,w,24,action);
 }
 void Box_(float x,float y,float w,float h,Color c,float line=1.6f){Outline(new Rect(x,y,w,h),c,line);}
 void Down(float x,float y){Path(Teal,1.6f,true,x-20,y-10,x+20,y-10,x,y+12);}
 void Up(float x,float y){Path(Teal,1.6f,true,x-20,y+12,x+20,y+12,x,y-10);}
 void Tab(float x,string s,Action action){
  Path(Teal,1.6f,false,x,553,x+13,519,x+55,519,x+68,553);
  T(x+34,536,s,14);Hit(x,519,68,34,action);
 }
 void Head_(float x,string name,string name2){T(x,101,name,14,Lime);T(x,117,name2,14,Lime);}

 // ---------- Weapons, straight from the game's stations ----------
 readonly HashSet<string> logged=new HashSet<string>();
 void Stores(out int mrm,out int srm,out int gun,out int bomb){
  mrm=srm=gun=bomb=0;
  if(ac.weaponStations==null)return;
  foreach(var s in ac.weaponStations){
   if(s==null||s.Cargo||s.WeaponInfo==null)continue;
   var info=s.WeaponInfo;
   string n=(info.weaponName??"").ToLowerInvariant().Replace("-","").Replace(" ","");
   if(info.gun){gun+=s.Ammo;continue;}
   // Air-to-air by name, or by the game's own rating for missiles named otherwise.
   object rating=Member(info,"effectiveness"),air=Member(rating,"antiAir"),ground=Member(rating,"antiSurface");
   bool missile=Member(info,"missile") as bool? ??false;
   bool toAir=n.Contains("aam")||n.Contains("irm")||n.Contains("aim")||
    (missile&&air is float&&ground is float&&(float)air>(float)ground);
   object heat=Member(Member(info,"targetRequirements"),"minIR");
   bool infrared=n.Contains("irm")||n.Contains("aim9")||(heat is float&&(float)heat>0);
   if(!toAir)bomb+=s.Ammo;
   else if(infrared)srm+=s.Ammo;
   else mrm+=s.Ammo;
   if(logged.Add(n))Plugin.trace?.LogInfo("STORES: "+info.weaponName+" -> "+(!toAir?"BOMB":infrared?"SRM":"MRM")+" (antiAir "+air+", antiSurface "+ground+")");
  }
 }
 float SystemHealth(string name){
  float low=1;
  foreach(var h in hosts)if(h.name==name)low=Mathf.Min(low,HealthOf(h));
  return low;
 }

 void PcdDraw(List<Unit> targets,bool live){
  shown=targets;cameraLive=live;cameraArea=new Rect(0,0,0,0);
  liveShapes.Clear();taps.Clear();textsUsed=0;
  Sample();Cautions();
  float boot=BootTime();
  if(boot<BootPortals){if(pageFade)pageFade.alpha=1;BootScreen(boot);PcdTextsDone();return;}
  BootFade(boot);
  liveShapes.Box(0,0,RW,RH,Black);
  Strip();
  // Frames.
  foreach(var x in new float[]{1,300,600,900,1197})liveShapes.Box(x,78,1.6f,x==900?335:478,Teal);
  liveShapes.Box(1,78,1196,1.6f,Teal);liveShapes.Box(1,554,1196,1.6f,Teal);
  liveShapes.Box(600,413,600,1.6f,Teal);
  liveShapes.Box(750,413,1.6f,141,Teal);liveShapes.Box(1050,413,1.6f,141,Teal);
  PortalOne();PortalTwo();PortalThree();PortalFour();
  // The camera quad lives on the panel, so hand it panel pixels.
  if(cameraArea.width>0)
   cameraArea=new Rect(PageOrigin.x+cameraArea.x*Sx,PageOrigin.y+cameraArea.y*Sy,cameraArea.width*Sx,cameraArea.height*Sy);
  PcdTextsDone();
 }

 void Strip(){
  // Attitude ball.
  Ring(52,37,33,34,Lime,new Rect(0,0,RW,78),2);
  T(11,13,"R",12,Alert);T(11,32,"G",12,Lime);T(11,52,"B",12,BlueR);
  float roll=Mathf.Atan2(-transform.right.y,transform.up.y);
  var along=new Vector2(Mathf.Sin(roll+2.4f),-Mathf.Cos(roll+2.4f))*28;
  liveShapes.Line(new Vector2(52,37),new Vector2(52,37)+along,3,Lime);
  // Weights in thousands of pounds. Internal fuel of an F-35A is 18.3.
  float fuel=Mathf.Max(0,Fuel()),lb=fuel*18.3f;
  int mrm,srm,gun,bomb;Stores(out mrm,out srm,out gun,out bomb);
  T(95,9,"GW"+(29.3f+lb).ToString("F1"),15,Pure,0);
  T(95,27,"TOT",14,Magenta,0);T(150,27,lb.ToString("F1"),16,Magenta,2);
  T(95,46,"INT",14,Magenta,0);T(150,46,lb.ToString("F1"),16,fuel<.15f?Yellow:Magenta,2);
  T(95,65,"EXT",14,Magenta,0);T(150,65,"0.0",16,Magenta,2);
  var names=new[]{"MRM","SRM","GUN","BOMB"};var counts=new[]{mrm,srm,gun,bomb};
  for(int i=0;i<4;i++){
   float y=9+i*19-(i>2?1:0);
   T(158,y,i==2?counts[i].ToString():Mathf.Min(counts[i],99).ToString(),16,Lime,0);
   if(i==2){T(190,y,names[i],13,Pure,0);continue;}
   T(176,y,names[i],13,Pure,0);T(232,y,counts[i].ToString("00"),15,Pure,2);
  }
  // Aircraft outline, coloured by the worst damage.
  float worst=1;foreach(var h in hosts)worst=Mathf.Min(worst,HealthOf(h));
  Jet(260,38,68,worst<.3f?Alert:worst<.65f?Yellow:Lime,null,1.6f);
  if(cautions.Count>0&&Mathf.Repeat(Time.unscaledTime,.8f)<.55f){
   bool warn=cautions.Any(c=>c[0]=='!');
   T(353,58,warn?"WARNING":"CAUTION",16,warn?Alert:Yellow);
  }
  T(465,16,"AP",20);T(465,55,"AT",20);
  Path(Teal,2,true,551,37,584,7,584,67);Path(Teal,2,true,645,37,612,7,612,67);
  T(572,37,"SW",15);T(624,37,"AP",15);
  Ring(700,39,22,22,Teal,new Rect(0,0,RW,78),2);Ring(769,39,22,22,Teal,new Rect(0,0,RW,78),2);
  T(700,8,"128.300");T(700,39,"COM");T(700,70,"128.250");
  T(769,8,"113.700");T(769,39,"NAV");T(769,70,"117.200");
  T(835,5,"RECORDER",12);
  Ring(826,22,10,10,Teal,new Rect(0,0,RW,78));Ring(849,22,10,10,Teal,new Rect(0,0,RW,78));
  Box_(816,36,34,18,Teal);Path(Teal,1.6f,true,850,45,862,37,862,54);
  int seconds=Mathf.FloorToInt(Time.timeSinceLevelLoad);
  T(839,68,(seconds/3600)+" : "+(seconds/60%60).ToString("00")+" : "+(seconds%60).ToString("00"),12);
  T(894,17,"ADF",11);T(894,31,"284.0",13);T(894,47,"XPDR",11);T(894,62,"1200",13);
  for(int i=0;i<=6;i++)liveShapes.Box(920+i*10.5f,9,1,60,TealDim);
  for(int i=0;i<=6;i++)liveShapes.Box(920,9+i*10,63,1,TealDim);
  liveShapes.Box(922,29,59,20,Black);T(951,39,"MENU",17);
  Hit(920,9,63,60,()=>alt0=alt0==3?-1:3);
  float height=ac.GlobalPosition().y*(PcdMetric?1:3.281f);
  int heading=Mathf.RoundToInt(Heading())%360;
  T(993,13,"ALT "+Mathf.Max(0,height).ToString("00000"),13,Teal,0);T(1064,13,"30.26",15,Teal,0);
  T(993,31,"CRS 340",13,Teal,0);T(1052,31,"CAB",13,Teal,0);T(1086,31,"XXXX",13,Teal,0);T(1126,31,DateTime.Now.ToString("HH:mm:ss"),13,Teal,0);
  T(993,46,"HDG "+heading.ToString("000"),13,Teal,0);T(1052,46,"GCAS AUTO",13,Teal,0);T(1134,46,"WIND",13,Teal,0);
  T(993,63,"SPD",13,Teal,0);T(1045,63,(Speed()*(PcdMetric?3.6f:1.944f)).ToString("F0"),13,Teal,2);
  T(1054,63,"ALOW",13,Teal,0);Box_(1108,57,5,11,Teal,1);T(1122,63,"178 / 1",13,Teal,0);
 }

 // ---------- Portal 1: ICAWS ----------
 static readonly string[] icaws={"ICAWS FAIL","BATT FAIL 28V","ENGINE DEGD","ENGINE FIRE","ENGINE RPM LOW","FCS DEGD","FCS FAIL",
  "FUEL LOW","GENER FAIL","GPWS","REFUEL SYS OPN","SEAT/CANOPY","STALL","WEAP DOOR OPN"};
 // Read straight from the parts each frame. -1 means the game gave nothing to read.
 float PartHealth(Host h){
  if(!h.part||Broken(h.part))return 0;
  return health==null?-1:Mathf.Clamp01((float)health.GetValue(h.part)/h.full);
 }
 float EngineHealth(){
  float low=2;
  foreach(var r in rated)if(r.label=="dry thrust"||r.label=="afterburner")low=Mathf.Min(low,PartHealth(r.host));
  return low>1?-1:low;
 }
 float ThrustAvailable(){
  float low=2;
  foreach(var r in rated)if(r.label=="dry thrust")low=Mathf.Min(low,r.applied);
  return low>1?-1:low;
 }
 static string PartName(string key){
  string side=key.EndsWith("_L")||key.EndsWith(" L")?"L ":key.EndsWith("_R")||key.EndsWith(" R")?"R ":"";
  var n=side.Length>0?key.Substring(0,key.Length-2):key;
  if(n=="Fighter1")n="CENTER";
  else if(n=="wing1a")n="INNER WING";
  else if(n=="wing1b")n="TAIL SURF";
  else if(n=="wing2")n="MID WING";
  else if(n=="weaponbay")n="WPN BAY";
  return side+n.ToUpperInvariant();
 }
 void Readout(float y,string label,string value,Color colour){
  T(45,y,label,11,Teal);T(45,y+17,value,16,colour);
 }
 void Percent(float y,string label,float v){
  Readout(y,label,v<0?"--":Mathf.RoundToInt(v*100)+"%",v<0?Teal:v<.3f?Alert:v<.65f?Yellow:Lime);
 }
 // Flight controls: cockpit, hydraulics and the control surfaces together.
 float FcsHealth(){
  float left=cockpitHost==null?1:PartHealth(cockpitHost);
  if(left<0)left=1;
  left=Mathf.Min(left,authority);
  // One bad surface degrades the controls; it does not fail them on its own.
  foreach(var z in zones)
   if(Named(z,"aileron","flap","wing1b")&&(z.lost||z.shown<.65f))
    left=Mathf.Min(left,Mathf.Max(z.lost?0:z.shown,.35f));
  return left;
 }
 void Readouts(float engine,float fcs){
  Percent(142,"ENG HLTH",engine);
  Percent(186,"THRUST AVL",ThrustAvailable());
  Readout(230,"THROTTLE",Mathf.RoundToInt(Mathf.Clamp01(inputs?.throttle??0)*100)+"%",Lime);
  Percent(274,"FCS HLTH",fcs);
  // Average of every section; the colour follows the worst one.
  float sum=0,worst=1;
  foreach(var z in zones){float left=z.lost?0:z.shown;sum+=left;worst=Mathf.Min(worst,left);}
  Readout(318,"AIRFRAME",zones.Count==0?"--":Mathf.FloorToInt(sum/zones.Count*100)+"%",worst<.3f?Alert:worst<.95f?Yellow:Lime);
  float fuel=Fuel();
  Readout(362,"FUEL",fuel<0?"--":Mathf.RoundToInt(fuel*100)+"%",fuel>=0&&fuel<.15f?Yellow:Lime);
  int flares=FlareRounds();
  Readout(406,"FLARES",flares<0?"--":flares.ToString(),flares==0?Yellow:Lime);
  Readout(450,"G / AOA",gLoad.ToString("F1")+" / "+attack.ToString("F0"),Lime);
 }
 // One line at a time: warnings without a lamp, then every damaged or lost section.
 void FaultLine(){
  var faults=cautions.Where(c=>c=="!MISSILE"||c=="FLARES OUT"||c=="GEAR OVERSPEED"||c=="!FUEL LEAK"||c=="HYD DEGD"||c.Contains("RADAR")).ToList();
  if(dircmLost)faults.Add("!DIRCM LOST");
  foreach(var z in zones.OrderBy(x=>x.lost?0:x.shown)){
   if(z.lost)faults.Add("!"+PartName(z.name)+" LOST");
   else if(z.shown<.95f)faults.Add((z.shown<.3f?"!":"")+PartName(z.name)+" "+Mathf.RoundToInt(z.shown*100)+"%");
  }
  if(faults.Count==0)return;
  // A missile warning never waits its turn.
  int at=faults[0]=="!MISSILE"?0:(int)(Time.unscaledTime/1.5f)%faults.Count;
  var text=faults[at];
  T(154,505,text.TrimStart('!')+(faults.Count>1?"  "+(at+1)+"/"+faults.Count:""),15,text[0]=='!'?Alert:Yellow);
 }
 void PortalOne(){
  Down(26,540);Up(274,540);
  Tab(81,"ICAWS",()=>alt0=-1);Tab(151,"ICAWS",()=>alt0=-1);
  if(alt0>=0){Alternate(alt0,new Rect(5,82,291,432),()=>alt0=-1);return;}
  Head_(40,"ICAWS","AA1");T(273,101,"ICAWS");
  Key_(273,118,"RESET",Teal,()=>{acknowledged=true;acknowledgedCount=cautions.Count;});
  T(275,302,"TEST");Key_(275,320,"ICAWS",Teal,()=>testUntil=Time.unscaledTime+2);
  if(cautions.Count>acknowledgedCount)acknowledged=false;
  acknowledgedCount=Mathf.Min(acknowledgedCount,cautions.Count);
  float engine=EngineHealth(),fcs=FcsHealth();
  bool canopyOpen=Amount(canopy,lid)>.05f||(bool)outFlag.GetValue(ac);
  var on=new[]{false,false,engine>=0&&engine<.65f,false,engine>=0&&engine<.3f,fcs<.65f,fcs<.3f,cautions.Contains("FUEL LOW"),false,
   cautions.Contains("!PULL UP"),false,canopyOpen,cautions.Contains("!STALL"),cautions.Contains("WEAP DOOR OPN")};
  bool test=Time.unscaledTime<testUntil;
  for(int i=0;i<icaws.Length;i++){
   float y=127+i*26.3f;
   bool lit=test||on[i];
   if(lit){liveShapes.Box(86,y,137,22,Alert);if(!acknowledged&&!test&&Mathf.Repeat(Time.unscaledTime,.8f)>.55f)Box_(86,y,137,22,Pure);}
   else Box_(86,y,137,22,Lime,1.4f);
   T(91,y+11,icaws[i],14,lit?Black:Lime,0);
  }
  Readouts(engine,fcs);
  FaultLine();
 }
 // The earlier pages, reached from the reference's own buttons.
 void Alternate(int which,Rect r,Action back){
  switch(which){
   case 1:EwPage(r,false);break;
   case 2:CameraPage(r,false);break;
   case 3:SysPage(r,false);break;
   case 4:FlightPage(r,false);break;
  }
  Key_(r.x+6,r.y+r.height-12,"< BACK",Yellow,back,0,13);
 }

 static bool declutter;
 Unit picked;
 void Pick(Unit u,float x,float y){Hit(x-10,y-10,20,20,()=>picked=picked==u?null:u);}
 // Details of the contact last clicked. Click the card to close it.
 void ContactCard(){
  if(!picked)return;
  if(picked.disabled){picked=null;return;}
  var box=new Rect(384,418,146,82);
  liveShapes.Box(box.x,box.y,box.width,box.height,Black);
  Box_(box.x,box.y,box.width,box.height,Pure);
  float metres=(picked.transform.position-transform.position).magnitude;
  float height=picked.GlobalPosition().y;
  T(457,430,Name(picked),12,Yellow);
  T(457,448,"BRG "+Mathf.RoundToInt(Bearing(picked.transform.position)).ToString("000"),13,Pure);
  T(457,466,"RNG "+(PcdMetric?(metres/1000).ToString("F1")+" km":(metres/1852).ToString("F1")+" nm"),13,Pure);
  T(457,484,"ALT "+(PcdMetric?height.ToString("F0")+" m":(height*3.281f).ToString("F0")+" ft"),13,Pure);
  Hit(box.x,box.y,box.width,box.height,()=>picked=null);
 }

 // ---------- Portal 2: situation display ----------
 // F-35A planform traced from the model, metres: x to the right, z forward.
 static readonly float[] jetOutline={0f,8.85f,0.46f,7.88f,0.98f,4.3f,1.5f,4.59f,1.67f,4.25f,1.76f,1.94f,2.14f,1.12f,5.34f,-1.05f,5.34f,-2.6f,1.78f,-3.48f,1.87f,-3.79f,3.45f,-4.83f,3.45f,-6.21f,1.08f,-6.78f,0.72f,-4.84f,0.46f,-5.19f,0f,-5.19f,-0.46f,-5.19f,-0.72f,-4.84f,-1.08f,-6.78f,-3.45f,-6.21f,-3.45f,-4.83f,-1.87f,-3.79f,-1.78f,-3.48f,-5.34f,-2.6f,-5.34f,-1.05f,-2.14f,1.12f,-1.76f,1.94f,-1.67f,4.25f,-1.5f,4.59f,-0.98f,4.3f,-0.46f,7.88f};
 static readonly int[] jetTriangles={31,0,1,31,1,2,2,3,4,2,4,5,31,2,5,6,7,8,6,8,9,5,6,9,31,5,9,10,11,12,10,12,13,9,10,13,31,9,13,31,13,14,31,14,15,31,15,16,31,16,17,31,17,18,31,18,19,19,20,21,19,21,22,19,22,23,31,19,23,23,24,25,23,25,26,23,26,27,23,27,28,23,28,29,23,29,30,23,30,31};
 static readonly float[] jetFin={1.35f,-2.65f,1.65f,-3.4f,2.17f,-4.7f,2.17f,-5.9f,1.35f,-4.9f,1.22f,-3.6f};
 // A soft wider stroke under the sharp one smooths the stair steps.
 void JetStroke(Vector2 a,Vector2 b,float width,Color colour){
  var soft=colour;soft.a*=.3f;
  liveShapes.Line(a,b,width+1.6f,soft);
  liveShapes.Line(a,b,width,colour);
 }
 // length is nose to tail in display pixels; (x,y) is the middle of the jet.
 void Jet(float x,float y,float length,Color edge,Color? fill,float width=1.3f){
  float k=length/15.63f;
  Func<float[],int,float,Vector2> at=(p,i,side)=>new Vector2(x+p[i*2]*side*k,y-(p[i*2+1]-1.035f)*k);
  var body=fill??new Color(edge.r,edge.g,edge.b,.22f);
  for(int i=0;i<jetTriangles.Length;i+=3){
   var c=at(jetOutline,jetTriangles[i+2],1);
   liveShapes.Quad(at(jetOutline,jetTriangles[i],1),at(jetOutline,jetTriangles[i+1],1),c,c,body);
  }
  int n=jetOutline.Length/2;
  for(int i=0;i<n;i++)JetStroke(at(jetOutline,i,1),at(jetOutline,(i+1)%n,1),width,edge);
  if(length<30)return; // too small for the fins to read
  foreach(float side in new float[]{-1,1})
   for(int i=0;i<jetFin.Length/2;i++)JetStroke(at(jetFin,i,side),at(jetFin,(i+1)%(jetFin.Length/2),side),1,edge);
 }
 void Ownship(float x,float y,float s){Jet(x,y,40*s,Teal,TealDim,1.2f);}
 static string Call(Unit u){var n=Name(u);return n.Length>10?n.Substring(0,10):n;}
 void PortalTwo(){
  Down(326,540);Up(574,540);
  Tab(381,"TSD",()=>alt1=-1);Tab(451,"TWD",()=>alt1=alt1==6?-1:6);
  if(alt1>=0){
   var r=new Rect(305,82,291,432);
   if(alt1==0){WingManager(303);}
   else if(alt1==6){Scope(451,270,135,135,new Rect(305,82,291,432));}
   else{Alternate(alt1,r,()=>alt1=-1);return;}
   Key_(311,500,"< BACK",Yellow,()=>alt1=-1,0,13);return;
  }
  var clip=new Rect(303,82,295,432);
  const float cx=452,cy=365;
  float[] ranges={10,20,40,80,160};
  int step=tsdStep<0?2:tsdStep;
  float range=ranges[step];                 // nautical miles at the middle ring
  float scale=158f/(range*1852),heading=Heading();
  foreach(float radius in new float[]{78,158,238})Ring(cx,cy,radius,radius*.98f,Grid,clip);
  Path(Lime,1,false,303,329,cx,cy,598,327);
  Path(Lime,1,false,443,88,cx,cy,461,88);
  for(int y=385;y<410;y+=8)Ln(cx,y,cx,y+5,Lime);
  var turn=Quaternion.Euler(0,-heading,0);
  Func<Vector3,Vector2> place=p=>{var f=turn*Flat(p);return new Vector2(cx+f.x*scale,cy-f.z*scale);};
  // Route line to the first selected target.
  if(shown.Count>0){
   var end=place(shown[0].transform.position);var d=end-new Vector2(cx,cy);float len=d.magnitude;
   for(float s=20;s<len;s+=20)Clipped(new Vector2(cx,cy)+d/len*s,new Vector2(cx,cy)+d/len*Mathf.Min(len,s+10),2,Magenta,clip);
  }
  int labels=0;
  foreach(var u in UnitRegistry.allUnits){
   if(!u||u.disabled||u==ac)continue;
   bool inbound=Inbound(u),target=shown.Contains(u),heard=emitters.Exists(e=>e.unit==u),friend=u is Aircraft&&!Hostile(u);
   if(!(inbound||target||heard||friend))continue; // only what the aircraft knows
   var at=place(u.transform.position);
   if(!clip.Contains(at))continue;
   var colour=inbound?Alert:target?Yellow:heard?Magenta:Pure;
   Pick(u,at.x,at.y);
   if(u==picked)Box_(at.x-9,at.y-9,18,18,Pure);
   var nose=turn*u.transform.forward;
   var way=new Vector2(nose.x,-nose.z).normalized;
   Clipped(at+way*5,at+way*24,2,colour,clip);
   Path(colour,1.4f,true,at.x,at.y-5,at.x+5,at.y,at.x,at.y+5,at.x-5,at.y);
   if(!declutter&&labels++<24&&at.x<545&&at.y<480){
    T(at.x+7,at.y-9,Call(u),9,colour,0);
    int course=Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(u.transform.forward.x,u.transform.forward.z)*Mathf.Rad2Deg,360));
    T(at.x+7,at.y+3,course.ToString("000")+" "+(u.GlobalPosition().y*3.281f/1000).ToString("00"),9,colour,0);
   }
  }
  Ownship(cx,cy,1.15f);
  T(339,101,"TSD1",14,Lime);T(339,117,"AA1",14,Lime);
  T(394,99,"VIEW",14,Lime);liveShapes.Box(378,108,32,1.4f,Lime);T(393,117,"HSD");
  T(453,98,Mathf.RoundToInt(heading).ToString("000"),15,Pure);
  Key_(517,98,"DLINK>",Teal,()=>alt1=0);T(576,98,"CNTL>");
  Path(Teal,2,false,486,128,486,111);Path(Teal,2,true,482,118,486,110,490,118);
  liveShapes.Quad(new Vector2(324,162),new Vector2(331,183),new Vector2(324,183),new Vector2(317,183),Teal);
  liveShapes.Quad(new Vector2(317,215),new Vector2(331,215),new Vector2(324,236),new Vector2(324,236),Teal);
  Hit(308,158,32,30,()=>tsdStep=Mathf.Min(step+1,4));Hit(308,212,32,30,()=>tsdStep=Mathf.Max(step-1,0));
  T(328,203,range.ToString("F1"),15);
  T(513,292,(range*.5f).ToString("F0"),15,Pure);T(546,223,range.ToString("F0"),15,Pure);T(578,155,(range*1.5f).ToString("F0"),15,Pure);
  T(319,277,"EMC",14,Lime);liveShapes.Box(307,286,25,1.4f,Lime);T(319,295,"EMC4");
  T(320,343,"MAP");T(324,397,"BLOB");
  var right=new[]{"APT","VOR","NDB","ILS","ASP"};var rows=new[]{183,234,285,335,388};
  for(int i=0;i<5;i++)T(581,rows[i],right[i]);
  var left=new[]{"VOR 1","OTT","DME 0.0","ADF 1","PTB"};
  for(int i=0;i<5;i++)T(305,455+i*12.3f,left[i],13,Pure,0);
  string knots=Mathf.RoundToInt(Speed()*1.944f).ToString();
  ContactCard();
  T(538,468,"GS",13,Pure,0);T(592,468,knots,13,Pure,2);
  T(538,483,"TAS",13,Pure,0);T(592,483,knots,13,Pure,2);T(592,496,"178/  1",13,Pure,2);
 }

 // ---------- Portal 3: threat scope ----------
 void Scope(float x,float y,float rx,float ry,Rect clip){
  Ring(x,y,rx,ry,Pure,clip,2);Ring(x,y,rx*.65f,ry*.65f,Pure,clip,2);Ring(x,y,rx*.31f,ry*.31f,Pure,clip,2);
  for(int i=0;i<24;i++){
   var a=Around(i*15);float inner=i%6==0?.31f:.86f;
   Ln(x+a.x*rx*inner,y+a.y*ry*inner,x+a.x*rx,y+a.y*ry,Pure,2);
  }
  float heading=Heading();
  foreach(var e in emitters){
   if(!e.unit)continue;
   var a=Around(Bearing(e.unit.transform.position)-heading)*(e.locking?.48f:.76f);
   var colour=e.jammed?Teal:e.locking?Alert:Yellow;
   Diamond(new Vector2(x+a.x*rx,y+a.y*ry),7,colour);
   Pick(e.unit,x+a.x*rx,y+a.y*ry);
   T(x+a.x*rx+9,y+a.y*ry,Call(e.unit),10,colour,0);
  }
  foreach(var u in UnitRegistry.allUnits){
   if(!Inbound(u))continue;
   var a=Around(Bearing(u.transform.position)-heading)*.48f;
   Ln(x,y,x+a.x*rx,y+a.y*ry,Alert,2.5f);liveShapes.Box(x+a.x*rx-5,y+a.y*ry-5,10,10,Alert);
  }
 }
 void PortalThree(){
  // Small situation display.
  var mini=new Rect(602,416,147,137);
  Ring(676,496,68,66,Grid,mini);
  Path(Lime,1,false,602,488,676,500,749,488);Path(Lime,1,false,670,416,676,500,682,416);
  Ownship(676,500,1f);T(634,432,"60",14);Down(626,540);T(679,541,"TSD2");
  Hit(602,416,147,137,()=>alt1=-1);
  // Targeting camera.
  if(alt2!=2){
   if(cameraLive)cameraArea=new Rect(753,416,295,110);
   else T(900,480,"NO IMAGE",20,Pure);
  }
  T(900,541,"ASR");Down(949,540);
  Hit(752,416,297,137,()=>alt2=alt2==2?-1:2);
  if(alt2>=0){Alternate(alt2,new Rect(605,82,291,328),()=>alt2=-1);return;}
  Head_(642,"TWD","AA1");
  Key_(688,101,"JAMMER",Teal,()=>alt2=1);
  T(820,92,"CM",14,Lime);liveShapes.Box(812,101,16,1.4f,Lime);
  Key_(820,109,autoFlareOn?"SEMI":"MAN",Teal,()=>autoFlareOn=!autoFlareOn);
  T(876,97,"CNTL>");
  Scope(751,253,134,133,new Rect(602,80,296,333));
  liveShapes.Box(729,111,45,22,Black);Box_(729,111,45,22,Pure);T(751,122,Mathf.RoundToInt(Heading()).ToString("000"),15,Pure);
  T(626,151,"RW-SS",14,Lime);liveShapes.Box(607,160,39,1.4f,Lime);T(618,169,"AS1");
  T(625,247,"HS-SS",14,Lime);liveShapes.Box(607,256,37,1.4f,Lime);T(614,266,"WB");T(617,334,"SEP");
  T(877,133,"E 4",14,Grid);T(875,160,"AUDIO");Key_(875,365,"DCLTR",declutter?Yellow:Teal,()=>declutter=!declutter);
  int flares=FlareRounds();
  // Charge of the capacitor the jammer draws from.
  float charge=ewSupply?Mathf.Clamp01(ewSupply.GetCharge()):-1;
  T(606,401,"JAMMER",14,Pure,0);
  T(712,401,charge<0?"--":Mathf.RoundToInt(charge*100)+"%",16,charge>=0&&charge<.2f?Yellow:Pure,2);
  T(852,401,"FLARE",14,Pure,2);T(894,401,Mathf.Max(0,flares).ToString("00"),16,flares==0?Yellow:Pure,2);
 }

 // ---------- Portal 4: loyal wingmen ----------
 // Drawn 296 wide from x. Rows come from the wingman plugin: name, state,
 // detail, metres right, metres ahead, urgency.
 void WingManager(float x){
  float mid=x+148;
  Head_(x+41,"WING","AA1");
  FindWing();
  if(wingFlight==null){T(mid,240,"WINGMAN NOT INSTALLED",15,Yellow);return;}
  var flight=wingFlight();
  int left=wingLeft();
  T(x+285,101,"FLIGHT "+flight.Length,14,Teal,2);
  T(x+285,117,"READY "+left,14,left>0?Lime:Grid,2);
  // Plan view, nose up. The outer ring is 500 m and the scale is square-root.
  const float cy=184,radius=56;
  var clip=new Rect(x+4,125,288,118);
  Ring(mid,cy,radius,radius,Grid,clip);Ring(mid,cy,radius*.5f,radius*.5f,TealDim,clip);
  Ownship(mid,cy,.8f);
  T(mid+radius+6,cy+radius-8,"500 m",11,Grid,0);
  foreach(var row in flight){
   var offset=new Vector2((float)row[3],-(float)row[4]);
   float far=offset.magnitude;
   var at=new Vector2(mid,cy)+(far>1?offset/far*Mathf.Sqrt(Mathf.Min(far,500)/500)*radius:Vector2.zero);
   var c=WingColour(row);
   Path(c,1.8f,true,at.x,at.y-6,at.x+6,at.y,at.x,at.y+6,at.x-6,at.y);
   T(at.x+9,at.y,((string)row[0]).Split(' ')[0],13,c,0);
  }
  // One box for each of the four positions, filled or empty.
  for(int i=0;i<4;i++){
   float y=246+i*32;
   if(i>=flight.Length){Box_(x+10,y,276,29,Ghost,1.4f);T(mid,y+15,"- - -",13,Ghost);continue;}
   var row=flight[i];var c=WingColour(row);
   Box_(x+10,y,276,29,c,1.4f);
   T(x+16,y+8,(string)row[0],13,c,0);T(x+280,y+8,(string)row[1],13,c,2);
   T(x+16,y+21,(string)row[2],11,Pure,0);
  }
  WingKey(x+10,"LAUNCH",left>0,Lime,wingLaunch);
  WingKey(x+152,"ATTACK / RECALL",flight.Length>0,Yellow,wingAttack);
 }
 static Color WingColour(object[] row){int level=(int)row[5];return level==2?Yellow:level==1?Teal:Lime;}
 void WingKey(float x,string label,bool ready,Color c,Action action){
  Box_(x,378,134,29,ready?c:Ghost,1.8f);
  T(x+67,393,label,14,ready?c:Ghost);
  if(ready)Hit(x,378,134,29,action);
 }

 void PortalFour(){
  // Small flight readout, in the right-hand slot.
  T(1130,433,Mathf.RoundToInt(Heading()).ToString("000"),15,Lime);
  for(int i=0;i<5;i++)for(int j=0;j<3;j++)liveShapes.Box(1071+i*29,460+j*19,2,2,TealDim);
  T(1092,479,Mathf.RoundToInt(Speed()*(PcdMetric?3.6f:1.944f)).ToString(),15,Lime);
  float pitch=Mathf.Asin(Mathf.Clamp(transform.forward.y,-1,1))*Mathf.Rad2Deg;
  T(1157,479,"-"+Mathf.RoundToInt(pitch),15,Lime);
  T(1175,478,Mathf.RoundToInt(Mathf.Max(0,ac.radarAlt*3.281f)).ToString(),10,Lime);
  liveShapes.Box(1090,495,2,18,Lime);
  Down(1076,540);T(1126,541,"HUD");Hit(1052,416,145,137,()=>alt3=alt3==4?-1:4);
  if(alt3>=0){Alternate(alt3,new Rect(905,82,289,328),()=>alt3=-1);return;}
  WingManager(901);
 }
}
}
