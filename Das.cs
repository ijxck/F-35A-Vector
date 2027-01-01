using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vector2080 {
// Look-through view: in cockpit view a square in the middle of the screen sees
// through our own aircraft. The key cycles off, night vision, thermal (white hot).
public partial class Driver {
 internal static KeyCode DasKey=KeyCode.RightBracket;
 internal static float DasNightGain=3f;
 int dasMode;
 float nextDasScan;
 readonly List<Renderer> dasOwn=new List<Renderer>(),dasFound=new List<Renderer>();
 readonly HashSet<Renderer> dasKnown=new HashSet<Renderer>();
  internal static KeyCode DasPaletteKey=KeyCode.Quote,DasZoomKey=KeyCode.Equals,DasSizeKey=KeyCode.Minus,DasMarkKey=KeyCode.Alpha0;
 static bool dasMarks=true;
 void DasKeys(){
  if(Input.GetKeyDown(DasPaletteKey)&&dasMode==2){dasPalette=(dasPalette+1)%3;Say("DAS "+PaletteNames[dasPalette]);}
  if(Input.GetKeyDown(DasZoomKey)){dasZoom=(dasZoom+1)%3;dasShown=false;dasGeneration++;Say("DAS zoom x"+ZoomFactor);}
  if(Input.GetKeyDown(DasSizeKey)){dasLarge=1-dasLarge;Say(dasLarge==1?"DAS large window":"DAS normal window");}
  if(Input.GetKeyDown(DasMarkKey)){dasMarks=!dasMarks;nextDasScan=0;Say(dasMarks?"DAS target symbols on":"DAS target symbols off");}
 }
 void DasUpdate(bool cockpit){
  bool local=!preview&&GameManager.IsLocalAircraft(ac);
  if(local&&Input.GetKeyDown(DasKey)){
   dasMode=(dasMode+1)%3;
   nextDasScan=0;
   dasShown=false;dasGeneration++;
   Say(dasMode==0?"DAS off":dasMode==1?"DAS night vision":"DAS thermal");
  }
  if(local&&cockpit&&dasMode>0)DasKeys();
  bool on=local&&cockpit&&dasMode>0&&!gone&&!ac.disabled&&HealthOf(cockpitHost)>=.3f;
  if(!on){DasThermalOff();return;}
  if(Time.time>=nextDasScan){
   nextDasScan=Time.time+.5f;DasScan();
   if(dasMode==2)DasHotScan();else dasTargets.Clear();
   DasMarkScan();
  }
  // The main view is left alone. Everything happens inside the window.
  DasThermalOn();
 }
 // Airframe, pilot, pylons, damage pieces, carried weapons and exhaust effects.
 // Only the cockpit displays stay.
 void DasScan(){
  dasOwn.Clear();
  var seen=dasKnown;seen.Clear();
  DasAdd(transform,seen);
  if(skin)DasAdd(skin.transform,seen);
  foreach(var r in exterior)if(r&&Ours(r.transform))DasAdd(r.transform,seen);
  foreach(var r in pilot)if(r&&seen.Add(r))dasOwn.Add(r);
 }
 void DasAdd(Transform root,HashSet<Renderer> seen){
  root.GetComponentsInChildren(true,dasFound);
  foreach(var r in dasFound){
   if(!(r is MeshRenderer||r is SkinnedMeshRenderer||r is ParticleSystemRenderer||r is TrailRenderer)||r==panel||r==feedQuad)continue;
   if(pcdRoot&&r.transform.IsChildOf(pcdRoot.transform))continue;
   if(standbyRoot&&r.transform.IsChildOf(standbyRoot.transform))continue;
   if(seen.Add(r))dasOwn.Add(r);
  }
 }

 void DasEnd(){
  DasThermalEnd();
 }
}
}
