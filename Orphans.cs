using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// A wing section cannot stay once the structure holding it has gone, even if
// it was never damaged itself. The game breaks each section on its own.
public partial class Driver {
 // Parts cut loose here. Broken() treats them as gone.
 static readonly HashSet<UnitPart> cutLoose=new HashSet<UnitPart>();
 // Each section, then what it hangs from. Inner sections come first, so one
 // loss carries outwards in the same frame.
 static readonly string[][] hangsFrom={
  new[]{"wing2","wing1a"},new[]{"wingtip","wing2"},
  new[]{"flap","wing1a","wing2"},new[]{"aileron","wing1a","wing2"}};

 bool SectionGone(string name){
  var z=zones.Find(x=>x.name==name);
  return z!=null&&(z.lost||!z.part||Broken(z.part));
 }
 float nextOrphans;
 void Orphans(){
  if(preview||shellParts==null)return;
  if(Time.time<nextOrphans)return;
  nextOrphans=Time.time+.1f;
  foreach(var side in new[]{"_L","_R"})foreach(var rule in hangsFrom){
   var z=zones.Find(x=>x.name==rule[0]+side);
   if(z==null||z.lost||!z.part||Broken(z.part))continue;
   if(rule.Skip(1).Any(holder=>SectionGone(holder+side)))CutLoose(z);
  }
  HideLostStores();
 }
 void CutLoose(Zone z){
  cutLoose.Add(z.part);
  // Let the game's physics release the part as well, where it has a joint.
  foreach(var joint in z.part.GetComponents<Joint>()){joint.breakForce=0;joint.breakTorque=0;}
  // The visible section falls as its own piece, whatever the physics part does.
  int i=held.FindIndex(h=>h.part==z.part);
  if(i<0)return;
  var holder=held[i].holder;
  held.RemoveAt(i);
  if(!holder)return;
  DropLoose(holder,z);
  Plugin.trace?.LogInfo("Vector cut loose "+z.name);
 }
 // Stores on a cut section must not stay hanging in the air.
 void HideLostStores(){
  if(straysSwept==0&&cutLoose.Count==0)return;
  foreach(var s in stations){
   if(s.point==null||!s.point.transform)continue;
   string id=s.point.transform.name;
   var name=(id.Contains("tip")||Mathf.Abs(transform.InverseTransformPoint(s.point.transform.position).x)>OuterWing?"wingtip":"wing2")+(id.EndsWith("L")?"_L":"_R");
   var z=zones.Find(x=>x.name==name);
   if(z==null||!Gone(z))continue;
   var store=s.point.GetSpawnedPrefab();
   if(store)foreach(var r in store.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
  }
 }
}
}
