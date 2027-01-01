using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Helmet threat overlay: a box and time to impact on every missile homing on us,
// and an arrow at the screen edge for those out of view.
public partial class Driver {
 internal static KeyCode ThreatKey=KeyCode.LeftBracket;
 internal static float ThreatRange=40000;
 static bool threatsOn=true; // the pilot's switch, kept across respawns

 class Track {
  public Missile missile;
  public float range,time,closing;
 }
 readonly List<Track> tracks=new List<Track>();
 bool threatView;
 float nextThreatScan;

 void UpdateThreats(bool cockpit){
  threatView=false;
  if(preview||!GameManager.IsLocalAircraft(ac))return;
  if(Input.GetKeyDown(ThreatKey)){
   threatsOn=!threatsOn;
   Say(threatsOn?"Threat overlay on":"Threat overlay off");
  }
  // A badly hit cockpit takes the helmet display with it.
  if(!threatsOn||!cockpit||gone||ac.disabled||HealthOf(cockpitHost)<.3f){tracks.Clear();return;}
  threatView=true;
  if(Time.time<nextThreatScan)return;
  nextThreatScan=Time.time+.1f;
  tracks.RemoveAll(t=>!Incoming(t.missile));
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(!Incoming(m)||tracks.Exists(t=>t.missile==m))continue;
   tracks.Add(new Track{missile=m,range=Vector3.Distance(m.transform.position,transform.position),time=Time.time});
  }
  // Closing speed from the separation, which the game's origin shifts do not affect.
  foreach(var t in tracks){
   float passed=Time.time-t.time;
   if(passed<.05f)continue;
   float range=Vector3.Distance(t.missile.transform.position,transform.position);
   float closing=(t.range-range)/passed;
   t.closing=t.closing==0?closing:Mathf.Lerp(t.closing,closing,.35f);
   t.range=range;t.time=Time.time;
  }
 }
 bool Incoming(Missile m)=>m&&!m.disabled&&m.targetID==ac.persistentID&&
  (m.transform.position-transform.position).sqrMagnitude<ThreatRange*ThreatRange;

 void OnGUI(){
  if(Event.current.type!=EventType.Repaint)return;
  DasSymbols();
  DircmSymbols();
  if(!threatView||tracks.Count==0)return;
  var camera=Camera.main;
  if(!camera)return;
  float scale=Screen.height/1080f;
  var oldColour=GUI.color;
  var centre=new Vector2(Screen.width*.5f,Screen.height*.5f);
  int count=0;float soonest=float.MaxValue;
  foreach(var t in tracks){
   var m=t.missile;
   if(!m||m.disabled)continue;
   count++;
   float range=Vector3.Distance(m.transform.position,transform.position);
   float impact=t.closing>20?range/t.closing:float.MaxValue;
   soonest=Mathf.Min(soonest,impact);
   var colour=impact<5?hudRed:impact<10?hudAmber:hudGreen;
   // The most urgent ones flash.
   if(impact<5&&Mathf.Repeat(Time.unscaledTime,.3f)>.2f)colour.a=.35f;
   GUI.color=colour;
   string text=(range/1000).ToString("F1")+" km"+(impact<100?"  "+impact.ToString("F0")+" s":"");
   if(m==mark){
    float done;heat.TryGetValue(m,out done);
    text+="\nDIRCM "+Mathf.RoundToInt(Mathf.Clamp01(done/Mathf.Max(DircmSeconds,.01f))*100)+"%";
   }
   var point=camera.WorldToScreenPoint(m.transform.position);
   var at=new Vector2(point.x,Screen.height-point.y);
   float margin=40*scale;
   if(point.z>0&&at.x>margin&&at.x<Screen.width-margin&&at.y>margin&&at.y<Screen.height-margin){
    HudDiamond(at,22*scale,Mathf.Max(1.5f,2*scale));
    HudLabel(at+new Vector2(0,26*scale),text,scale);
   }else{
    var local=camera.transform.InverseTransformPoint(m.transform.position);
    var way=new Vector2(local.x,-local.y);
    way=way.sqrMagnitude<.01f?Vector2.up:way.normalized; // dead astern points down
    var edge=centre+way*(Screen.height*.36f);
    Arrow(edge,Mathf.Atan2(way.x,-way.y)*Mathf.Rad2Deg,scale);
    HudLabel(edge-way*(48*scale)-new Vector2(0,12*scale),text,scale);
   }
  }
  if(count>0){
   GUI.color=soonest<5?hudRed:hudAmber;
   HudLabel(new Vector2(centre.x,Screen.height*.14f),"MISSILE"+(count>1?" x"+count:"")+(soonest<100?"  "+soonest.ToString("F0")+" s":""),scale);
  }
  GUI.color=oldColour;
 }
 static void Line(float x,float y,float w,float h){GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);}
 static void Brackets(Vector2 c,float half,float width){
  float arm=half*.5f;
  for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
   float x=c.x+sx*half,y=c.y+sy*half;
   Line(sx<0?x:x-arm,y-width*.5f,arm,width);
   Line(x-width*.5f,sy<0?y:y-arm,width,arm);
  }
 }
 // A chevron pointing up, turned clockwise by the given angle.
 static void Arrow(Vector2 c,float angle,float scale){
  var old=GUI.matrix;
  GUIUtility.RotateAroundPivot(angle,c);
  for(int side=-1;side<=1;side+=2){
   var before=GUI.matrix;
   var tip=c+new Vector2(0,-14*scale);
   GUIUtility.RotateAroundPivot(-38*side,tip);
   Line(tip.x-2*scale,tip.y,4*scale,26*scale);
   GUI.matrix=before;
  }
  GUI.matrix=old;
 }
}
}
