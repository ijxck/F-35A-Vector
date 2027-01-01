using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Gives the Vector's internal gun the game's own 25mm (the T/A-30 Compass gun
// pod): its ammunition and gun settings, with no pod model and no numbers of ours.
public partial class Driver {
 internal static Encyclopedia GunBook;
 static Gun source25;
 static ScriptableObject info25;
 readonly HashSet<Gun> converted=new HashSet<Gun>();
 const BindingFlags OwnFields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;

 internal const int GunRounds=300;
 // Every ammunition count on the gun that matches the donor's full load.
 static void LimitRounds(Gun gun){
  var main=AccessTools.Field(typeof(Gun),"ammo");
  if(main==null||!(main.GetValue(source25) is int)){Plugin.log.LogWarning("25mm: ammo field not found, round count unchanged");return;}
  int full=(int)main.GetValue(source25);
  // The magazine size too, so rearming cannot load more than the limit.
  var magazine=AccessTools.Field(typeof(Gun),"magazineCapacity");
  if(magazine!=null&&magazine.FieldType==typeof(int)){magazine.SetValue(gun,GunRounds);}
  for(var type=typeof(Gun);type!=null&&type!=typeof(MonoBehaviour);type=type.BaseType)
   foreach(var f in type.GetFields(OwnFields))
    if(f.FieldType==typeof(int)&&f.Name.ToLowerInvariant().Contains("ammo")&&(f.Name=="ammo"||(int)f.GetValue(source25)==full)){
     f.SetValue(gun,GunRounds);
    }
 }
 static bool Find25(){
  if(source25&&info25)return true;
  var mounts=GunBook?Member(GunBook,"weaponMounts") as IEnumerable:null;
  if(mounts==null){Plugin.log.LogWarning("25mm: game weapon list not found");return false;}
  int best=0;
  foreach(var mount in mounts){
   var prefab=mount==null?null:Member(mount,"prefab") as GameObject;
   if(!prefab)continue;
   foreach(var gun in prefab.GetComponentsInChildren<Gun>(true)){
    var info=(AccessTools.Field(typeof(Gun),"info")?.GetValue(gun) as ScriptableObject)??(Member(mount,"info") as ScriptableObject);
    if(!info)continue;
    string key=(Member(mount,"jsonKey") as string??"").ToLowerInvariant();
    string name=(Member(info,"weaponName") as string??"").ToLowerInvariant();
    if(!name.Contains("25mm")&&!key.Contains("25mm"))continue;
    // The fixed rotary pod first; the aimable helicopter pod only if nothing else.
    bool aimed=key.Contains("flex")||key.Contains("turret")||name.Contains("flex")||name.Contains("turret");
    bool rotary=name.Contains("rotary")||key.Contains("rotary")||(Member(mount,"ammo") is int&&(int)Member(mount,"ammo")>500);
    int score=(aimed?1:10)+(rotary?5:0);
    if(score<=best)continue;
    best=score;source25=gun;info25=info;
   }
  }
  if(best==0)Plugin.log.LogWarning("25mm: no 25mm gun in the game's weapon list, keeping the 20mm");
  return best>0;
 }

 void Convert25(Gun gun){
  if(!Find25())return;
  if(converted.Add(gun)){
   CopyGun(source25,gun);
   LimitRounds(gun);
   AccessTools.Field(typeof(Gun),"info")?.SetValue(gun,info25);
   // A gun that has already woken keeps its own copy of the muzzle velocity.
   var speed=AccessTools.Field(typeof(Gun),"muzzleVelocity");
   var value=Member(info25,"muzzleVelocity");
   if(speed!=null&&value is float)speed.SetValue(gun,value);
  }
  RefreshStation(gun,info25);
 }
 // Copies the settings saved on the game's gun. Anything that points at a part
 // of the pod itself (muzzle, flash, sound source) stays as the Vector has it.
 static void CopyGun(Gun from,Gun to){
  var copied=new List<string>();var kept=new List<string>();
  for(var type=typeof(Gun);type!=null&&type!=typeof(MonoBehaviour);type=type.BaseType){
   foreach(var f in type.GetFields(OwnFields)){
    bool saved=f.IsPublic?!f.IsNotSerialized:f.IsDefined(typeof(SerializeField),true);
    if(!saved||f.Name=="info")continue;
    var value=f.GetValue(from);
    if(!Portable(value,from.transform.root)){kept.Add(f.Name);continue;}
    var array=value as Array;
    f.SetValue(to,array!=null?array.Clone():value);
    copied.Add(f.Name+"="+value);
   }
  }
 }
 static bool Portable(object value,Transform pod){
  if(value==null)return false;
  var asset=value as UnityEngine.Object;
  if(value is UnityEngine.Object){
   if(!asset)return false;
   var part=asset as Component;var item=asset as GameObject;
   var at=part?part.transform:item?item.transform:null;
   return !at||!at.IsChildOf(pod);
  }
  var type=value.GetType();
  if(type.IsValueType)return type.IsPrimitive||type.IsEnum||type.Namespace=="UnityEngine";
  if(value is string||value is AnimationCurve)return true;
  var array=value as Array;
  return array!=null&&array.Cast<object>().All(v=>Portable(v,pod));
 }
 // The HUD and ammo counter read the weapon station, which keeps its own copy.
 void RefreshStation(Gun gun,ScriptableObject info){
  var stations=ac?Member(ac,"weaponStations") as IEnumerable:null;
  if(stations==null)return;
  foreach(var station in stations){
   var weapons=station==null?null:Member(station,"Weapons") as IEnumerable;
   if(weapons==null||!weapons.Cast<object>().Any(w=>ReferenceEquals(w,gun)))continue;
   if(ReferenceEquals(Member(station,"WeaponInfo"),info))continue;
   var field=AccessTools.Field(station.GetType(),"WeaponInfo");
   if(field!=null)field.SetValue(station,info);
   else AccessTools.Property(station.GetType(),"WeaponInfo")?.GetSetMethod(true)?.Invoke(station,new object[]{info});
   AccessTools.Method(station.GetType(),"AccountAmmo")?.Invoke(station,null);
  }
 }
}
}
