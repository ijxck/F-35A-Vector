using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Each side of the bay opens on its own. A door that belongs to one side's stations
// moves only that side. A door shared by both sides moves the side of the next round,
// plus any side that loses a round while it is open.
public partial class Driver {
 Dictionary<BayDoor,int> doorSides; // 1 left, 2 right, 3 both
 float openLeft,openRight;
 int liveSides;
 readonly int[] loadedBefore=new int[2];
 void FindDoorSides(){
  if(!ac.weaponManager||ac.weaponManager.hardpointSets==null)return;
  doorSides=new Dictionary<BayDoor,int>();
  foreach(var set in ac.weaponManager.hardpointSets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||hp.bayDoors==null)continue;
    int s=Side(hp.transform),bit=s<0?1:s>0?2:3;
    foreach(var door in hp.bayDoors)if(door){int old;doorSides.TryGetValue(door,out old);doorSides[door]=old|bit;}
   }
  }
  foreach(var pair in doorSides)Plugin.trace?.LogInfo("Bay door "+pair.Key.name+" sides="+pair.Value);
 }
 void BayOpenings(){
  if(doorSides==null)FindDoorSides();
  int left=0,right=0;
  var station=ac.weaponManager?Member(ac.weaponManager,"currentWeaponStation") as WeaponStation:null;
  int next=0;
  if(station!=null&&station.Weapons!=null)foreach(var w in station.Weapons){
   if(!w)continue;
   var ammo=Member(w,"ammo");
   if(ammo is int&&(int)ammo<=0)continue;
   int s=Side(w.transform);
   if(s<0)left++;else if(s>0)right++;
   if(next==0)next=s<0?1:s>0?2:3;
  }
  float any=0;foreach(var d in doors)any=Mathf.Max(any,Amount(d,bay));
  if(any<.01f)liveSides=0;
  else{
   if(liveSides==0)liveSides=next==0?3:next;
   if(left<loadedBefore[0])liveSides|=1;
   if(right<loadedBefore[1])liveSides|=2;
  }
  loadedBefore[0]=left;loadedBefore[1]=right;
  openLeft=openRight=0;
  foreach(var d in doors){
   int sides=3;
   if(doorSides!=null&&d)doorSides.TryGetValue(d,out sides);
   if(sides==0)sides=3;
   if(sides==3)sides=liveSides;
   float amount=Amount(d,bay);
   if((sides&1)!=0)openLeft=Mathf.Max(openLeft,amount);
   if((sides&2)!=0)openRight=Mathf.Max(openRight,amount);
  }
 }
 float OpeningFor(Pose p){
  var r=p.GetComponentInChildren<Renderer>(true);
  float x=r?transform.InverseTransformPoint(r.bounds.center).x:0;
  return x<-.1f?openLeft:x>.1f?openRight:Mathf.Max(openLeft,openRight);
 }
}
}
