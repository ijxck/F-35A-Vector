using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HarmonyLib;
using Object=UnityEngine.Object;

namespace Vector2080 {
// Puts a 25mm item in the Internal Cannon slot of the loadout screen, in place
// of the FS-12's 20mm. Only the Vector's own lists and loadouts change.
public partial class Driver {
 const string Cannon25Key="F35A_cannon25";
 static Transform park25;

 internal void SwapCannon(Aircraft aircraft,Encyclopedia book,AircraftParameters parameters){
  GunBook=book;
  var sets=aircraft.weaponManager?.hardpointSets;
  var field=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  if(sets==null||field==null||!Find25())return;
  var swapped=new Dictionary<object,ScriptableObject>();
  foreach(var set in sets){
   var old=set==null?null:field.GetValue(set) as IList;
   if(old==null)continue;
   bool cannonSlot=(set.name??"").ToLowerInvariant().Contains("cannon");
   var copy=(IList)Activator.CreateInstance(old.GetType());
   bool changed=false;
   foreach(var entry in old){
    var mount=entry as ScriptableObject;
    string label=mount?(Member(mount,"mountName") as string??"")+" "+(Member(mount,"jsonKey") as string??""):"";
    label=label.ToLowerInvariant();
    if(!mount||!label.Contains("20mm")||!(cannonSlot||label.Contains("rotary cannon"))){copy.Add(entry);continue;}
    ScriptableObject made;
    if(!swapped.TryGetValue(mount,out made))swapped[mount]=made=Cannon(mount,book);
    copy.Add(made);changed=true;
   }
   if(changed){field.SetValue(set,copy);}
  }
  if(swapped.Count==0){
   Plugin.log.LogWarning("25mm: 20mm item not found. Slots: "+string.Join("; ",sets.Where(s=>s!=null).Select(s=>s.name+": "+string.Join(", ",
    (field.GetValue(s) as IList??new object[0]).Cast<object>().Select(m=>Member(m,"mountName") as string).ToArray())).ToArray()));
   return;
  }
  // Standard loadouts still name the old item.
  if(parameters)foreach(var f in parameters.GetType().GetFields()){
   var value=f.GetValue(parameters);
   var many=value as IList;
   if(many==null){Rearm25(value,swapped);continue;}
   foreach(var item in many)Rearm25(item,swapped);
  }
 }
 static void Rearm25(object item,Dictionary<object,ScriptableObject> swapped){
  if(item==null)return;
  if(item.GetType().Name!="Loadout")item=Member(item,"loadout");
  var weapons=Member(item,"weapons") as IList;
  if(weapons==null)return;
  for(int i=0;i<weapons.Count;i++){
   ScriptableObject made;
   if(weapons[i]!=null&&swapped.TryGetValue(weapons[i],out made))weapons[i]=made;
  }
 }
 static ScriptableObject Cannon(ScriptableObject donor,Encyclopedia book){
  var mount=Object.Instantiate(donor);
  mount.name=Cannon25Key;mount.hideFlags=HideFlags.DontUnloadUnusedAsset;
  int rounds=0;
  var prefab=Member(donor,"prefab") as GameObject;
  if(prefab){
   if(!park25){
    var holder=new GameObject("Vector cannon template");
    holder.SetActive(false);Object.DontDestroyOnLoad(holder);park25=holder.transform;
   }
   // Copied while switched off, so the guns take the 25mm settings before they start.
   var root=Object.Instantiate(prefab,park25,false);
   root.name=Cannon25Key;
   foreach(var gun in root.GetComponentsInChildren<Gun>(true)){
    CopyGun(source25,gun);
    LimitRounds(gun);
    AccessTools.Field(typeof(Gun),"info")?.SetValue(gun,info25);
   }
   BayStores.Put(mount,"prefab",root);
  }
  var ammo=AccessTools.Field(typeof(Gun),"ammo");
  if(ammo!=null&&ammo.GetValue(source25) is int)rounds=GunRounds;
  var label="25mm Rotary Cannon";
  var before=Member(donor,"mountName") as string??"";
  if(before.Contains("round")&&rounds>0)label+=" ("+rounds+" rounds)";
  BayStores.Put(mount,"jsonKey",Cannon25Key);
  BayStores.Put(mount,"mountName",label);
  BayStores.Put(mount,"info",info25);
  if(rounds>0)BayStores.Put(mount,"ammo",rounds);
  var mounts=Member(book,"weaponMounts") as IList;
  if(mounts!=null)BayStores.Publish(book,mounts,mount);
  return mount;
 }
}
}
