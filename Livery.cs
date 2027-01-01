using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Vector2080 {
// Our liveries in the hangar's list. The game stores which entry a jet has
// selected; this swaps our own skin materials on the jets that picked it.
public class AggressorLivery:MonoBehaviour {
 // Listed first after the grey, so a saved Aggressor selection still finds it.
 const string First="USAF Aggressor";
 internal static Material[] Originals;
 // Materials made for each livery, kept once loaded.
 static readonly Dictionary<string,Material[]> made=new Dictionary<string,Material[]>();
 // Every folder here is a livery; names starting with "_" are templates.
 static string Folder=>Path.Combine(BepInEx.Paths.PluginPath,"VectorLiveries");
 static readonly System.Reflection.FieldInfo Selected=AccessTools.Field(typeof(Aircraft),"LiveryKey");
 float next;
 string shown; // livery now on this jet, null for the original grey

 internal static void AddOption(AircraftParameters parameters){
  var old=parameters.liveries;
  if(old.Count==0||old[0].name=="USAF Gray")return;
  // The FS-12's liveries only paint parts this jet hides, so they all look the
  // same here: one grey entry replaces them. No faction, so both sides see both.
  // The game still loads the first livery's asset underneath.
  var asset=old[0].assetReference;
  parameters.liveries=new List<AircraftParameters.Livery>{
   new AircraftParameters.Livery{name="USAF Gray",faction=null,assetReference=asset}};
  try{
   if(Directory.Exists(Folder)){
    var folders=Directory.GetDirectories(Folder);
    Array.Sort(folders,StringComparer.OrdinalIgnoreCase);
    foreach(var folder in folders){
     var name=Path.GetFileName(folder);
     if(name.StartsWith("_")||Find(folder,"skin")==null)continue;
     parameters.liveries.Insert(name==First?1:parameters.liveries.Count,
      new AircraftParameters.Livery{name=name,faction=null,assetReference=asset});
    }
   }
  }catch(Exception error){Plugin.log.LogWarning("Livery folders: "+error.Message);}
  Plugin.trace?.LogInfo("Livery: "+parameters.liveries.Count+" entries replace "+old.Count+" FS-12 entries");
 }

 static string Find(string folder,string file){
  foreach(var ext in new[]{".png",".jpg"}){var path=Path.Combine(folder,file+ext);if(File.Exists(path))return path;}
  return null;
 }
 static Material Paint(Material original,byte[] image,string label){
  var texture=new Texture2D(2,2,TextureFormat.RGBA32,true);
  if(!ImageConversion.LoadImage(texture,image,true))throw new Exception("Texture decode: "+label);
  return new Material(original){mainTexture=texture};
 }
 static Material[] Prepare(string name){
  Material[] set;
  if(made.TryGetValue(name,out set))return set;
  set=(Material[])Originals.Clone(); // a missing rail picture keeps the grey one
  var files=new[]{"skin","rail","support"};
  for(int i=0;i<files.Length;i++){
   var path=Find(Path.Combine(Folder,name),files[i]);
   if(path!=null)set[i]=Paint(Originals[i],File.ReadAllBytes(path),path);
  }
  made[name]=set;
  return set;
 }

 static int Swap(Transform root,Material[] from,Material[] to){
  int count=0;
  foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
   int i=Array.IndexOf(from,renderer.sharedMaterial);
   if(i>=0){renderer.sharedMaterial=to[i];count++;}
  }
  return count;
 }

 float born=-1,nextSweep;
 void LateUpdate(){
  // Rechecked because the cockpit view and damage pieces appear after spawning.
  if(Time.unscaledTime<next||Originals==null)return;
  next=Time.unscaledTime+.25f;
  try{
   var aircraft=GetComponent<Aircraft>();
   if(!aircraft)return;
   var key=(LiveryKey)Selected.GetValue(aircraft);
   var liveries=aircraft.GetAircraftParameters().liveries;
   string wanted=key.Type==LiveryKey.KeyType.Builtin&&key.Index>0&&key.Index<liveries.Count?liveries[key.Index].name:null;
   if(wanted==null&&shown==null)return;
   // Searching every piece is costly: often while settling, then rarely.
   if(born<0)born=Time.unscaledTime;
   if(wanted==shown&&Time.unscaledTime-born>10&&Time.unscaledTime<nextSweep)return;
   nextSweep=Time.unscaledTime+2;
   var to=wanted==null?Originals:Prepare(wanted);
   int count=Repaint(Originals,to);
   if(shown!=null&&shown!=wanted)count+=Repaint(Prepare(shown),to);
   if(count>0)Plugin.trace?.LogInfo("Livery: "+(wanted??"USAF Gray")+" painted "+count+" pieces");
   shown=wanted;
  }catch(Exception error){Plugin.log.LogWarning("Livery: "+error);enabled=false;}
 }
 int Repaint(Material[] from,Material[] to){
  // Pieces a livery leaves unchanged need no swap.
  var old=new List<Material>();var fresh=new List<Material>();
  for(int i=0;i<from.Length;i++)if(from[i]!=to[i]){old.Add(from[i]);fresh.Add(to[i]);}
  if(old.Count==0)return 0;
  var a=old.ToArray();var b=fresh.ToArray();
  int count=Swap(transform,a,b);
  // Once spawned, the skin hangs on the damage parts (Driver.AttachSkin), and
  // the game separates those from the aircraft, so search each one too.
  var driver=GetComponent<Driver>();
  if(driver&&driver.shellParts!=null)
   foreach(var part in driver.shellParts)if(part)count+=Swap(part.transform,a,b);
  return count;
 }
}
}
