using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// A jet blown apart in the air is destroyed outright. Its sections, gear and bare
// structure must not fall out of the fireball looking like a parts kit.
public partial class Driver {
 internal const int VaporizeSections=3;  // lost sections that count as blown apart
 internal const float VaporizeSpeed=40;  // metres per second, so parked wrecks stay
 const float VaporizeDelay=.25f;         // lets the fireball cover the swap
 float vaporizeAt;
 bool vaporized;
 int sweeps=8;
 float nextSweep;
 // Reused, so a sweep allocates nothing new.
 static readonly List<Renderer> found=new List<Renderer>();
 // Gear legs and skin sections that have already left the aircraft.
 readonly List<GameObject> looseBits=new List<GameObject>();

 void Vaporize(){
  if(preview||!ac)return;
  if(!vaporized){
   if(vaporizeAt==0){
    if(crashed||!ac.disabled)return;
    var body=ac.GetComponent<Rigidbody>();
    if(!body||body.linearVelocity.magnitude<VaporizeSpeed)return;
    int lost=0;
    foreach(var z in zones)if(z.lost||!z.part||Broken(z.part))lost++;
    if(lost<VaporizeSections)return;
    vaporizeAt=Time.time+VaporizeDelay;
    return;
   }
   if(Time.time<vaporizeAt)return;
   vaporized=true;
   // Throws one burst of small fragments and stops further damage detail.
   Crash(transform.position);
   Plugin.trace?.LogInfo("Vector destroyed in the air: airframe removed");
  }
  // A few sweeps catch anything moved or switched on just afterwards, then this stops.
  if(sweeps<=0||Time.time<nextSweep)return;
  sweeps--;nextSweep=Time.time+.25f;
  Unsee(ac.gameObject);
  if(shellParts!=null)foreach(var p in shellParts)if(p&&!p.transform.IsChildOf(ac.transform))Unsee(p.gameObject);
  // Switched off entirely, so their physics and flutter stop too.
  foreach(var bit in looseBits)if(bit)bit.SetActive(false);
 }
 // Meshes only: the game's fire and smoke stay.
 static void Unsee(GameObject root){
  root.GetComponentsInChildren<Renderer>(true,found);
  foreach(var r in found)
   if(r is MeshRenderer||r is SkinnedMeshRenderer)r.forceRenderingOff=true;
 }
}
}
