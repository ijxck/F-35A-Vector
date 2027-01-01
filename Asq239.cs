using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// AN/ASQ-239 electronic warfare: listens for radars that paint the aircraft,
// jams them and incoming radar-guided missiles through the game's own jamming
// call, and raises self-protection noise while doing it.
public partial class Driver {
 internal static KeyCode EwKey=KeyCode.Slash;
 internal static float EwRange=120000,EwStrength=1.5f,EwNoise=12,EwPower=.75f;
 const float EwEscortRange=30000; // friendlies covered against radar missiles
 static int ewMode=1; // 0 off, 1 auto, 2 max. Kept across respawns.

 class Emitter {
  public Unit unit;
  public float heard;
  public bool locking,jammed;
 }
 readonly List<Emitter> emitters=new List<Emitter>();
 readonly List<Unit> ewQueue=new List<Unit>();
 PowerSupply ewSupply;
 bool ewListening,ewFailed,ewCanJam;
 float ewApplied,nextEwScan;
 int ewChannels;
 readonly Dictionary<Unit,float> ewAmount=new Dictionary<Unit,float>(); // strength sent to each target
 float ewShowUntil,ewDraw;
 string ewState="";

 static string EwName(){return ewMode==0?"OFF":ewMode==1?"AUTO":"MAX";}

 void EwStart(){
  if(preview||ewListening)return;
  try{
   ac.onRadarWarning+=EwHear;
   ewListening=true;
   ewSupply=ac.GetPowerSupply();
   if(ewSupply)ewSupply.AddUser();
   var server=Member(ac,"IsServer");
   ewCanJam=!(server is bool)||(bool)server;
   Plugin.trace?.LogInfo("ASQ-239 ready: jamming="+ewCanJam+" range="+EwRange+" key="+EwKey);
  }catch(Exception e){ewFailed=true;Plugin.log.LogWarning("ASQ-239 off: "+e);}
 }
 void EwEnd(){
  EwNoiseLevel(0);
  if(ewListening){
   if(ac)ac.onRadarWarning-=EwHear;
   if(ewSupply)ewSupply.RemoveUser();
  }
  ewListening=false;
 }
 bool Hostile(Unit u){return u&&u!=ac&&!u.disabled&&u.NetworkHQ!=null&&u.NetworkHQ!=ac.NetworkHQ;}

 void EwHear(Aircraft.OnRadarWarning warning){
  var unit=warning.emitter;
  if(!Hostile(unit))return;
  var entry=emitters.Find(x=>x.unit==unit);
  if(entry==null){entry=new Emitter{unit=unit};emitters.Add(entry);}
  entry.heard=Time.time;
  entry.locking=warning.isTarget;
 }

 // Key press, from LateUpdate.
 void EwInput(){
  if(preview||!GameManager.IsLocalAircraft(ac))return;
  if(Input.GetKeyDown(EwKey)){
   ewMode=(ewMode+1)%3;
   Say("ASQ-239 "+EwName());
  }
 }
 // From FixedUpdate, the same rhythm the game uses for physics.
 void EwTick(){
  if(!ewListening||ewFailed)return;
  try{
   if(gone||!ac||ac.disabled){emitters.Clear();ewChannels=0;EwNoiseLevel(0);return;}
   if(Time.time>=nextEwScan){nextEwScan=Time.time+.25f;EwChoose();}
   float health=HealthOf(noseHost);
   ewAmount.Clear();ewDraw=0;
   ewQueue.RemoveAll(u=>!u||u.disabled);
   ewChannels=ewMode==0||!ewCanJam||health<.3f?0:ewQueue.Count;
   if(ewMode>0&&ewQueue.Count>0){
    ewShowUntil=Time.time+3; // hold the page so it does not flicker
    ewState=!ewCanJam?"RECEIVE ONLY: NOT HOST":health<.3f?"NOSE DAMAGED":"JAMMING";
   }else ewState="NO THREAT";
   if(ewChannels==0){EwNoiseLevel(0);return;}
   float share=1,want=ewChannels*EwPower;
   if(ewSupply&&want>0)share=Mathf.Clamp01(ewSupply.DrawPower(want)/want);
   if(share<.05f){ewChannels=0;ewState="CAPACITOR EMPTY";EwNoiseLevel(0);return;}
   ewDraw=want*share;
   if(share<.95f)ewState="JAMMING: LOW POWER";
   float power=share*Output(health,.4f)*EwStrength;
   foreach(var target in ewQueue){
    // Weaker with distance, never below half inside range.
    float reach=Vector3.Distance(target.transform.position,transform.position)/EwRange;
    if(reach>1){ewChannels--;continue;}
    var jam=new Unit.JamEventArgs();
    jam.jamAmount=Mathf.Clamp01(power*Mathf.Lerp(1,.5f,reach));
    jam.jammingUnit=ac;
    target.Jam(jam);
    ewAmount[target]=jam.jamAmount;
   }
   EwNoiseLevel(EwNoise*share);
  }catch(Exception e){
   ewFailed=true;ewChannels=0;
   Plugin.log.LogWarning("ASQ-239 failed and switched off: "+e);
   try{EwNoiseLevel(0);}catch(Exception){}
  }
 }
 // Missiles first, then radars locked on us, then radars painting us.
 void EwChoose(){
  emitters.RemoveAll(x=>!Hostile(x.unit)||Time.time-x.heard>6);
  ewQueue.Clear();
  int channels=ewMode==2?16:8;
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(!m||m.disabled||!(m.targetID==ac.persistentID))continue;
   var seeker=m.GetSeekerType();
   if((seeker=="ARH"||seeker=="SARH")&&Range(m)<=EwRange)ewQueue.Add(m);
  }
  emitters.Sort((a,b)=>a.locking!=b.locking?(a.locking?-1:1):Range(a.unit).CompareTo(Range(b.unit)));
  foreach(var x in emitters)if(x.locking&&Range(x.unit)<=EwRange&&!ewQueue.Contains(x.unit))ewQueue.Add(x.unit);
  EwEscort();
  foreach(var x in emitters)if(Range(x.unit)<=EwRange&&!ewQueue.Contains(x.unit))ewQueue.Add(x.unit);
  // MAX also jams hostile radars in range that have not painted us yet.
  if(ewMode==2)foreach(var unit in UnitRegistry.allUnits)
   if(unit&&unit.radar&&Hostile(unit)&&Range(unit)<EwRange&&!ewQueue.Contains(unit))ewQueue.Add(unit);
  if(ewQueue.Count>channels)ewQueue.RemoveRange(channels,ewQueue.Count-channels);
  foreach(var x in emitters)x.jammed=ewMode>0&&ewCanJam&&ewQueue.Contains(x.unit);
 }
 // Escort jamming: radar missiles chasing friendly aircraft close to us.
 // Only while the wingman plugin has at least one drone in the air.
 void EwEscort(){
  if(!GameManager.IsLocalAircraft(ac))return; // the drones belong to the player's jet
  FindWing();
  if(wingFlight==null||wingFlight().Length==0)return;
  var friends=new List<Aircraft>();
  foreach(var unit in UnitRegistry.allUnits){
   var friend=unit as Aircraft;
   if(friend&&friend!=ac&&!friend.disabled&&friend.NetworkHQ==ac.NetworkHQ&&Range(friend)<=EwEscortRange)friends.Add(friend);
  }
  if(friends.Count==0)return;
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(!m||m.disabled||ewQueue.Contains(m)||Range(m)>EwRange)continue;
   var seeker=m.GetSeekerType();
   if((seeker=="ARH"||seeker=="SARH")&&friends.Exists(f=>m.targetID==f.persistentID))ewQueue.Add(m);
  }
 }
 float Range(Unit u){return Vector3.Distance(u.transform.position,transform.position);}
 // The aircraft sums every jammer's noise, so only ever add or remove our own share.
 void EwNoiseLevel(float level){
  if(!ac||Mathf.Abs(level-ewApplied)<.01f&&!(level==0&&ewApplied!=0))return;
  ac.AddECMIntensity(level-ewApplied);
  ewApplied=level;
 }
}
}
