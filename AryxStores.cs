using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// Aryx Weaponry Expansion on the F-35's wing and wingtip stations. A store is offered
// when it is no bigger than what that station already carries. The internal bay
// takes Aryx racks through the normal bay fit check. Without the pack this does nothing.
static class AryxStores {
 // Wing and wingtip slots of the Vector prefab.
 static readonly List<HardpointSet> wings=new List<HardpointSet>();
 // Largest store each slot held before anything was added: half width, drop, length.
 static readonly Dictionary<HardpointSet,Vector3> room=new Dictionary<HardpointSet,Vector3>();
 static int seen=-1;
 // Cargo aircraft fittings and ground vehicles.
 static readonly string[] skip={"internal","mc260","hlt","crvl","mortar","cargo"};

 internal static void Bind(HardpointSet[] sets){
  wings.Clear();room.Clear();seen=-1;
  foreach(var set in sets)if(set!=null&&(set.name=="Wing Pylons"||set.name=="Wingtip Pylons"))wings.Add(set);
 }
 static bool Measure(object mount,out Vector3 size){
  size=Vector3.zero;
  var prefab=Driver.Member(mount,"prefab") as GameObject;
  Bounds box;
  if(!prefab||!Bay.StoreBox(new Component[]{prefab.transform},prefab.transform,out box))return false;
  size=new Vector3(Mathf.Max(-box.min.x,box.max.x),-box.min.y,box.size.z);
  return true;
 }
 static string Key(object mount){return Driver.Member(mount,"jsonKey") as string??"";}

 internal static void Fill(Encyclopedia book){
  var all=book?Driver.Member(book,"weaponMounts") as IList:null;
  if(all==null||all.Count==seen||wings.Count==0)return;
  seen=all.Count;
  var pack=all.Cast<object>().Where(m=>m!=null&&Key(m).ToLowerInvariant().Contains("aryx")&&!Key(m).StartsWith("NXA_")&&!skip.Any(Key(m).ToLowerInvariant().Contains)).OrderBy(Key).ToList();
  if(pack.Count==0)return;
  var field=HarmonyLib.AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  foreach(var set in wings){
   var list=field==null?null:field.GetValue(set) as IList;
   if(list==null)continue;
   Vector3 limit;
   if(!room.TryGetValue(set,out limit)){
    foreach(var mount in list){
     Vector3 size;
     if(mount!=null&&!Key(mount).ToLowerInvariant().Contains("aryx")&&Measure(mount,out size))limit=Vector3.Max(limit,size);
    }
    room[set]=limit;
   }
   var added=new List<string>();
   foreach(var mount in pack){
    if(list.Contains(mount))continue;
    Vector3 size;
    if(!Measure(mount,out size))continue;
    if(size.x<=limit.x*1.05f&&size.y<=limit.y*1.05f&&size.z<=limit.z*1.05f){list.Add(mount);added.Add(Key(mount));}
    else Plugin.trace?.LogInfo("Aryx: too large for "+set.name+": "+Key(mount)+" "+size.ToString("F2")+", room "+limit.ToString("F2"));
   }
   Plugin.trace?.LogInfo("Aryx: "+set.name+" added "+added.Count+": "+string.Join(", ",added.ToArray()));
  }
 }
}
}
