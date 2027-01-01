using System;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// The canopy and nose gear must stay drawn on every jet seen from outside.
// Anything that hid or moved them is put right, and named once in the log.
public partial class Driver {
 Renderer[] canopyParts,noseParts;
 static int keptLogged;
 int keptSeen;

 // True if the view camera is at this jet's seat. The margin grows with speed,
 // because the camera can be a frame behind the aircraft.
 bool CameraAtSeat(){
  var cam=Camera.main;
  if(!cam||!eye)return true;
  var body=ac.GetComponent<Rigidbody>();
  float reach=10+(body?body.linearVelocity.magnitude*.1f:0);
  return (cam.transform.position-eye.position).sqrMagnitude<reach*reach;
 }
 void KeepParts(bool cockpit){
  if(preview||cockpit||!ac||ac.disabled||exterior==null)return;
  if(canopyParts==null){
   canopyParts=exterior.Where(r=>r&&(r.name.StartsWith("F35_Canopy")||r.name.StartsWith("F35_LM 58 "))).ToArray();
   noseParts=exterior.Where(r=>r&&(r.name.StartsWith("F35_Nose")||r.name=="F35_Wheel_Nose")).ToArray();
  }
  // Ejection takes the canopy, and a gear break takes the nose leg. Those stay gone.
  if(CockpitLost())return;
  if(!gone)foreach(var r in canopyParts)Keep(r);
  if(!noseGearLost)foreach(var r in noseParts)Keep(r);
 }
 void Keep(Renderer r){
  if(!r){Report(1,"a piece was destroyed");return;}
  if(!r.gameObject.activeSelf){r.gameObject.SetActive(true);Report(2,r.name+" was switched off");}
  if(!r.enabled){r.enabled=true;Report(4,r.name+" renderer was disabled");}
  if(r.forceRenderingOff){r.forceRenderingOff=false;Report(8,r.name+" was hidden");}
  if(r.gameObject.layer!=skin.layer){Report(16,r.name+" was on layer "+r.gameObject.layer);r.gameObject.layer=skin.layer;}
  if(!r.gameObject.activeInHierarchy)Report(32,r.name+" is under a switched-off object");
  else if(!Ours(r.transform))Report(64,r.name+" left the aircraft, now under "+(r.transform.parent?r.transform.parent.name:"nothing"));
 }
 // One line for each kind of fault on each jet.
 void Report(int kind,string what){
  if((keptSeen&kind)!=0||keptLogged>=40)return;
  keptSeen|=kind;keptLogged++;
  Plugin.trace?.LogInfo("KeepParts: "+ac.name+": "+what);
 }
}
}
