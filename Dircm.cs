using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Laser defence firing from the sensor window under the nose. It burns down
// missiles that are homing on this aircraft, using the aircraft's capacitor.
public partial class Driver {
 internal static KeyCode DircmKey=KeyCode.Backslash;
 internal static float DircmRange=5000,DircmSeconds=2,DircmDrain=.01f;
 const float MaxElevation=12,MaxAzimuth=120; // degrees the window can see
 static readonly Vector3 aperture=new Vector3(0,-.74f,7.3f);
 static bool dircmOn=true; // the pilot's switch, kept across respawns

 // Borrowed from one of the game's own lasers.
 static bool laserRead;
 static float laserPower=100,beamWidth=1;
 static Color beamColour=Color.red;
 static Mesh beamMesh;
 static Material beamMaterial;
 static GameObject hitPrefab;

 internal static float BeamScale=.6f;
 LineRenderer core;
 PowerSupply supply;
 Unit mark;
 readonly Dictionary<Unit,float> heat=new Dictionary<Unit,float>();
 GameObject beam,spot;
 Material glow;
 float nextLook,lastFired=-1,retargetAt;
 const float RetargetDelay=.3f; // pause before moving to the next missile
 bool dircmReady;

 static object LaserValue(Laser laser,string name)=>AccessTools.Field(typeof(Laser),name)?.GetValue(laser);

 static void ReadGameLaser(){
  if(laserRead)return;
  laserRead=true;
  Laser best=null;float bestScore=0;
  foreach(var laser in Resources.FindObjectsOfTypeAll<Laser>()){
   float power=(float)(LaserValue(laser,"power")??0f);
   bool vehicle=(bool)(LaserValue(laser,"vehicularPowerSupply")??false);
   Plugin.trace?.LogInfo("DIRCM: game laser "+laser.name+" power="+power+" vehicle="+vehicle);
   // Aircraft lasers first: their draw is the "normal" rate for a capacitor.
   float score=power>0?(vehicle?1:1000000)+power:0;
   if(score>bestScore){bestScore=score;best=laser;}
  }
  if(!best){Plugin.log.LogWarning("DIRCM: no game laser found, using a plain beam");return;}
  laserPower=(float)LaserValue(best,"power");
  beamColour=(Color)(LaserValue(best,"color")??Color.red);
  hitPrefab=LaserValue(best,"hitEffectPrefab") as GameObject;
  var renderer=LaserValue(best,"beamRenderer") as Renderer;
  var filter=renderer?renderer.GetComponent<MeshFilter>():null;
  if(filter){
   beamMesh=filter.sharedMesh;beamMaterial=renderer.sharedMaterial;
   beamWidth=renderer.transform.localScale.x;
  }
 }
 void DircmStart(){
  if(preview)return;
  try{
   ReadGameLaser();
   supply=ac.GetPowerSupply();
   if(supply)supply.AddUser();
   else Plugin.log.LogWarning("DIRCM: no capacitor on this aircraft, firing without drain");
   var capacity=supply?AccessTools.Field(typeof(PowerSupply),"maxCharge")?.GetValue(supply):null;
   Plugin.trace?.LogInfo("DIRCM ready: draw="+laserPower*DircmDrain+" of normal "+laserPower+" capacitor="+capacity+" key="+DircmKey);
   dircmReady=true;
  }catch(Exception e){Plugin.log.LogWarning(e);}
 }
 void DircmEnd(){
  if(dircmReady&&supply)supply.RemoveUser();
  dircmReady=false;
  if(glow)Destroy(glow);
 }
 static void Say(string text){
  var report=SceneSingleton<AircraftActionsReport>.i;
  if(report)report.ReportText(text,3f);
 }
 // Homing on us, in range, inside the window's view and not behind terrain.
 bool Sees(Missile m,Vector3 from){
  if(!m||m.disabled||!m.LocalSim||!(m.targetID==ac.persistentID))return false;
  return InWindow(m,from);
 }
 // In range, inside the window's view and not behind terrain.
 bool InWindow(Unit u,Vector3 from){
  var to=u.transform.position-from;
  if(to.sqrMagnitude>DircmReach*DircmReach)return false;
  var d=transform.InverseTransformDirection(to.normalized);
  if(d.y>Mathf.Sin(MaxElevation*Mathf.Deg2Rad))return false;
  float flat=Mathf.Sqrt(d.x*d.x+d.z*d.z);
  // Almost straight down has no meaningful bearing.
  if(flat>.25f&&d.z/flat<Mathf.Cos(MaxAzimuth*Mathf.Deg2Rad))return false;
  return u.LineOfSight(from,1000f);
 }
 void FixedUpdate(){
  EwTick();
  if(!dircmReady)return;
  try{Defend();}catch(Exception e){dircmReady=false;Plugin.log.LogWarning(e);}
 }
 // Drops the current target and holds fire while the turret slews.
 void Release(){
  mark=null;
  retargetAt=nextLook=Time.time+RetargetDelay;
 }
 void Defend(){
  if(!ac||DircmDestroyed()){mark=null;return;}
  if(!dircmOn||gone||ac.disabled){mark=null;return;}
  float sensor=HealthOf(noseHost);
  if(sensor<.3f){mark=null;return;} // turret knocked out with the nose sensors
  var from=transform.TransformPoint(aperture);
  if(ManualMode){ManualDefend(from,sensor);return;}
  var held=mark as Missile;
  if(mark&&!Sees(held,from))Release();
  if(Time.time>=retargetAt&&Time.time>=nextLook){
   nextLook=Time.time+.1f;
   Missile nearest=null;float range=float.MaxValue;
   foreach(var unit in UnitRegistry.allUnits){
    var m=unit as Missile;
    if(!m||!Sees(m,from))continue;
    float d=(m.transform.position-from).sqrMagnitude;
    if(d<range){range=d;nearest=m;}
   }
   // Stay on the current one unless another is much closer.
   if(!mark)mark=nearest;
   else if(nearest&&range*2.25f<(mark.transform.position-from).sqrMagnitude)Release();
  }
  if(mark)Lase(from,sensor);
 }
 // Draws capacitor power and heats the current mark; used by both modes.
 void Lase(Vector3 from,float sensor){
  float share=1;
  float want=laserPower*DircmDrain;
  if(supply&&want>0)share=Mathf.Clamp01(supply.DrawPower(want)/want);
  if(share<.05f)return; // capacitor flat
  lastFired=Time.time;
  float done;heat.TryGetValue(mark,out done);
  float step=Time.fixedDeltaTime*share*Mathf.Min(Output(sensor,.4f),Mathf.Lerp(.35f,1,NoseFit));
  done+=step;
  heat[mark]=done;
  var missile=mark as Missile;
  if(!missile){Burn(mark,from,step);return;}
  if(done<DircmSeconds)return;
  Release();heat.Remove(missile);
  if(laserPick==missile)laserPick=null;
  missile.TakeDamage(0,1e9f,1,1e9f,0,ac.persistentID);
  Plugin.trace?.LogInfo("DIRCM: destroyed "+missile.name+" at "+Vector3.Distance(from,missile.transform.position).ToString("F0")+" m");
  if(GameManager.IsLocalAircraft(ac))Say("DIRCM: missile destroyed");
 }
 void BuildBeam(){
  beam=new GameObject("Vector DIRCM beam");
  beam.transform.SetParent(transform,false);
  beam.layer=skin.layer;
  if(beamMesh&&beamMaterial){
   beam.AddComponent<MeshFilter>().sharedMesh=beamMesh;
   var r=beam.AddComponent<MeshRenderer>();
   glow=new Material(beamMaterial);r.sharedMaterial=glow;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }else if(PuffReady()){
   var line=beam.AddComponent<LineRenderer>();
   line.useWorldSpace=false;line.positionCount=2;
   line.SetPosition(0,Vector3.zero);line.SetPosition(1,Vector3.forward);
   line.widthMultiplier=.15f*BeamScale;line.sharedMaterial=puff;
   line.startColor=line.endColor=beamColour;
  }
  // A thin hot centre inside the coloured glow.
  if(PuffReady()){
   var inner=new GameObject("Vector DIRCM core");
   inner.transform.SetParent(beam.transform,false);inner.layer=skin.layer;
   core=inner.AddComponent<LineRenderer>();
   core.useWorldSpace=true;core.positionCount=2;
   core.material=new Material(Shader.Find("Sprites/Default")??puff.shader);
   core.startColor=core.endColor=new Color(1,.93f,.9f,.9f);
   core.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  if(hitPrefab){
   spot=Instantiate(hitPrefab,transform);
   spot.transform.localScale*=.7f;
   foreach(var p in spot.GetComponentsInChildren<ParticleSystem>(true)){var main=p.main;main.scalingMode=ParticleSystemScalingMode.Hierarchy;}
   spot.SetActive(false);
  }
 }
 // Called from LateUpdate: the switch, then the beam at this frame's positions.
 void DircmVisual(){
  if(!dircmReady)return;
  if(GameManager.IsLocalAircraft(ac)&&Input.GetKeyDown(DircmKey)){
   if(dircmLost)Say("DIRCM DESTROYED");
   else{dircmOn=!dircmOn;Say(dircmOn?"DIRCM on":"DIRCM off");}
  }
  ManualInput();
  bool firing=mark&&dircmOn&&!dircmLost&&!gone&&Time.time-lastFired<.1f;
  if(firing&&!beam)BuildBeam();
  if(beam)beam.SetActive(firing);
  if(spot){
   if(firing&&!spot.activeSelf){
    spot.SetActive(true);
    foreach(var p in spot.GetComponentsInChildren<ParticleSystem>())p.Play();
   }else if(!firing&&spot.activeSelf)spot.SetActive(false);
  }
  if(!firing)return;
  var from=transform.TransformPoint(aperture);
  var to=mark.transform.position;
  float length=Vector3.Distance(from,to);
  beam.transform.position=from;
  beam.transform.LookAt(to);
  float width=beamWidth*BeamScale*(1+.08f*Mathf.Sin(Time.time*55));
  beam.transform.localScale=beamMesh&&beamMaterial?new Vector3(width,width,length):Vector3.one;
  if(!(beamMesh&&beamMaterial)){
   var line=beam.GetComponent<LineRenderer>();
   if(line)line.SetPosition(1,Vector3.forward*length);
  }
  if(core){
   core.widthMultiplier=.035f*BeamScale*(1+.15f*Mathf.Sin(Time.time*90));
   core.SetPosition(0,from);core.SetPosition(1,to);
  }
  if(glow){
   glow.SetVector("_WorldOffset",Datum.originPosition);
   glow.SetColor("_Color",beamColour*3f);
  }
  if(spot)spot.transform.position=to;
 }
}
}
