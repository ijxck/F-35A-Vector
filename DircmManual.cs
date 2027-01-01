using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Vector2080 {
// Manual DIRCM: the pilot selects a target with the game's own targeting, then
// presses the engage key. The game's target list is only read, never changed.
public partial class Driver {
 internal static KeyCode DircmModeKey=KeyCode.Home,DircmEngageKey=KeyCode.End;
 internal static float DircmBurn=5;
 static bool dircmManual; // kept across respawns, like the on/off switch
 Unit laserPick;
 bool laserClear;
 bool engaged;
 float nextBurn;

 // Other aircraft carrying this mod always stay automatic.
 bool ManualMode=>dircmManual&&GameManager.IsLocalAircraft(ac);

 bool Engageable(Unit u){
  if(!u||u==ac||u.disabled)return false;
  var m=u as Missile;
  if(m&&!m.LocalSim)return false;
  if(m&&m.targetID==ac.persistentID)return true;
  return u.NetworkHQ!=null&&u.NetworkHQ!=ac.NetworkHQ;
 }

 // The first hostile in the game's target selection.
 Unit SelectedTarget(){
  var list=ac.weaponManager?ac.weaponManager.GetTargetList():null;
  if(list!=null)foreach(var u in list)if(Engageable(u))return u;
  return null;
 }
 bool StillSelected(Unit u){
  var list=ac.weaponManager?ac.weaponManager.GetTargetList():null;
  return list!=null&&list.Contains(u);
 }

 void ManualInput(){
  if(!GameManager.IsLocalAircraft(ac))return;
  if(dircmLost||gone||ac.disabled){engaged=false;return;}
  if(Input.GetKeyDown(DircmModeKey)){
   dircmManual=!dircmManual;engaged=false;
   Say(dircmManual?"DIRCM manual":"DIRCM auto");
  }
  if(!dircmManual||!dircmOn){engaged=false;return;}
  if(!Input.GetKeyDown(DircmEngageKey))return;
  if(engaged){engaged=false;Say("DIRCM: ceased");return;}
  laserPick=SelectedTarget();
  if(!laserPick){Say("DIRCM: select a target first");return;}
  engaged=true;Release();
  Say("DIRCM: engaging");
 }

 // Called from Defend in place of the automatic search.
 void ManualDefend(Vector3 from,float sensor){
  mark=null;laserClear=false;
  if(engaged){
   // Destroyed: move on to the next selected target. Deselected: stop.
   if(!laserPick||laserPick.disabled){laserPick=SelectedTarget();engaged=laserPick;Release();}
   else if(!StillSelected(laserPick)){engaged=false;laserPick=SelectedTarget();}
  }else laserPick=SelectedTarget();
  if(!laserPick)return;
  laserClear=InWindow(laserPick,from);
  if(!engaged||!laserClear||Time.time<retargetAt)return;
  mark=laserPick;
  Lase(from,sensor);
 }

 // Heats whatever part of an aircraft, vehicle or ship the beam strikes.
 void Burn(Unit target,Vector3 from,float step){
  nextBurn-=step;
  if(nextBurn>0||DircmBurn<=0)return;
  nextBurn=.25f;
  var to=target.transform.position-from;
  var hits=Physics.RaycastAll(from,to.normalized,to.magnitude+50);
  foreach(var hit in hits.OrderBy(h=>h.distance)){
   if(!hit.collider.transform.IsChildOf(target.transform)&&hit.collider.GetComponentInParent<Unit>()!=target)continue;
   if(Scorch(hit.collider.transform))return;
  }
  // Detached parts and odd colliders: fall back to any damageable piece.
  foreach(var piece in target.GetComponentsInChildren<MonoBehaviour>())
   if(piece&&Scorch(piece.transform))return;
 }

 bool Scorch(Transform from){
  for(var t=from;t;t=t.parent)
   foreach(var piece in t.GetComponents<MonoBehaviour>()){
    if(!piece)continue;
    var method=piece.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
     .FirstOrDefault(x=>{var p=x.GetParameters();return x.Name=="TakeDamage"&&p.Length==6&&p[0].ParameterType==typeof(float)&&p[5].ParameterType==ac.persistentID.GetType();});
    if(method==null)continue;
    method.Invoke(piece,new object[]{0f,0f,1f,DircmBurn,0f,ac.persistentID});
    return true;
   }
  return false;
 }

 // Status on the selected target.
 void DircmSymbols(){
  if(!dircmReady||!ManualMode||!dircmOn||dircmLost||!laserPick)return;
  var camera=Camera.main;
  if(!camera)return;
  var point=camera.WorldToScreenPoint(laserPick.transform.position);
  if(point.z<=0)return;
  float scale=Screen.height/1080f;
  var old=GUI.color;
  // Red while lasing, amber with a shot available, green without one.
  bool shot=laserClear&&(laserPick.transform.position-transform.position).sqrMagnitude<=DircmReach*DircmReach;
  GUI.color=mark?hudRed:shot?hudAmber:hudGreen;
  var at=new Vector2(point.x,Screen.height-point.y);
  float done;heat.TryGetValue(laserPick,out done);
  string state=mark?(laserPick is Missile?"LASING "+Mathf.RoundToInt(Mathf.Clamp01(done/Mathf.Max(DircmSeconds,.01f))*100)+"%":"LASING "+done.ToString("F1")+" s"):(laserPick.transform.position-transform.position).sqrMagnitude>DircmReach*DircmReach?"OUT OF RANGE":!laserClear?"MASKED":engaged?"SLEWING":"READY";
  float km=Vector3.Distance(laserPick.transform.position,transform.position)/1000;
  // A diamond around the game's target box, text above it, clear of the threat caption.
  HudDiamond(at,38*scale,Mathf.Max(1.5f,2*scale));
  HudLabel(at+new Vector2(0,-86*scale),"DIRCM "+state+"\n"+km.ToString("F1")+" km",scale);
  GUI.color=old;
 }
}
}
