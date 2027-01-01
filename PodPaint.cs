using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Vector2080 {
// Aryx stealth pods on the external stations: each spawned pod is given back the
// materials of its own weapon pack prefab, with no per-renderer overrides.
public partial class Driver {
 float nextPodPaint;
 void PodPaint(){
  if(Time.unscaledTime<nextPodPaint)return;
  nextPodPaint=Time.unscaledTime+1f;
  var sets=ac&&ac.weaponManager?ac.weaponManager.hardpointSets:null;
  var options=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  if(sets==null||options==null)return;
  foreach(var set in sets){
   var list=set==null?null:options.GetValue(set) as IList;
   if(list==null||set.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!IsMount(hp.transform))continue;
    var item=hp.GetSpawnedPrefab();
    if(!item||item.name.IndexOf("StealthPod",StringComparison.OrdinalIgnoreCase)<0)continue;
    foreach(var mount in list){
     var prefab=mount==null?null:Member(mount,"prefab") as GameObject;
     if(!prefab||item.name.Replace("(Clone)","").Trim()!=prefab.name)continue;
     RestorePaint(prefab.transform,item.transform);
     break;
    }
   }
  }
 }
 static readonly HashSet<string> podLog=new HashSet<string>();
 // Walks the two trees together, matching children by name and order.
 static void RestorePaint(Transform from,Transform to){
  var a=from.GetComponent<Renderer>();var b=to.GetComponent<Renderer>();
  if(a&&b&&(a is MeshRenderer||a is SkinnedMeshRenderer)){
   var want=a.sharedMaterials;var have=b.sharedMaterials;
   bool changed=want.Length!=have.Length;
   for(int i=0;!changed&&i<want.Length;i++)changed=want[i]!=have[i];
   bool overridden=b.HasPropertyBlock();
   string key=from.root.name+"/"+from.name;
   if(podLog.Add(key))foreach(var m in want)
    Plugin.log.LogInfo("Pod paint: "+key+" material="+(m?m.name:"none")+" shader="+(m&&m.shader?m.shader.name:"none")+
     " texture="+(m&&m.HasProperty("_BaseMap")&&m.GetTexture("_BaseMap")?m.GetTexture("_BaseMap").name:"none")+
     " spawned material changed="+changed+" override="+overridden);
   if(changed)b.sharedMaterials=want;
   if(overridden){
    b.SetPropertyBlock(null);
    for(int i=0;i<want.Length;i++)b.SetPropertyBlock(null,i);
   }
  }
  var used=new HashSet<Transform>();
  foreach(Transform child in from)
   foreach(Transform other in to)
    if(other.name==child.name&&used.Add(other)){RestorePaint(child,other);break;}
 }
}
}
