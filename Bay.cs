using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Offers the game's missiles and bombs in the Vector's internal bay.
// The loadout list is read by reflection, and only the Vector's copy is changed.
static class Bay {
 internal static float maxLength=8,maxWidth=2.4f,maxHeight=1.6f;
 internal static bool split=true;
 static readonly List<IList> lists=new List<IList>();
 // Bay options list -> how many racks that slot hangs on one side.
 static readonly Dictionary<IList,int> perSide=new Dictionary<IList,int>();
 static Encyclopedia book;
 static WeaponManager manager;
 // Space inside one side of the bay, measured from the model's closed doors
 // (aircraft space, metres). Stores must stay inside it.
 internal const float XMin=.33f,XMax=1.50f,YMin=-.98f,YMax=.05f,ZMin=-1.40f,ZMax=3.05f;
 const float Slack=.02f;
 internal static int Room(float space,float item,float gap=0){
  return item<=.001f?99:Mathf.FloorToInt((space+gap+Slack)/(item+gap));
 }
 // Can this many copies of a rack share one side of the bay without showing?
 static bool Fits(object mount,GameObject prefab,Type missile,int count){
  if(!Key(mount).StartsWith(BayStores.Prefix)||missile==null)return BayEnvelope.Pack(StoreSize(prefab,missile),count)!=null;
  // Our own racks hold real-world counts and are arranged store by store.
  if(count<=1)return true;
  var sizes=new List<Vector3>();
  foreach(var round in prefab.GetComponentsInChildren(missile,true)){
   Bounds box;
   if(StoreBox(new[]{round},prefab.transform,out box))for(int i=0;i<count;i++)sizes.Add(box.size);
  }
  Vector3[] places;float scale;
  return BayCavity.Solve(sizes,out places,out scale)&&scale>=1;
 }
 static int seen=-1;
 // Stores that are not dropped or launched from a bay, or that are external pods.
 static readonly string[] banned={"gun","cannon","rocket","stealthpod","fuel","turret","mc260","kar_","ugv","6x6","truck","truk","droptank","flarelauncher"};

 static object Get(object o,string name){
  if(o==null)return null;
  // Quiet lookup: the Harmony helpers log a warning for every miss.
  return Driver.Member(o,name);
 }
 static string Key(object mount){return Get(mount,"jsonKey") as string??"";}

 internal static void Expand(Aircraft aircraft,Encyclopedia encyclopedia){
  lists.Clear();perSide.Clear();seen=-1;filled=0;book=encyclopedia;manager=aircraft.weaponManager;
  var internalSets=new List<HardpointSet>();
  var sets=aircraft.weaponManager?.hardpointSets;
  if(sets==null)return;
  AryxStores.Bind(sets);
  var field=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  if(field==null){Plugin.log.LogWarning("Bay: weaponOptions not found. Stock loadouts kept.");return;}
  foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   bool doors=false,external=false;
   foreach(var hp in set.hardpoints){
    if(hp==null)continue;
    if(hp.bayDoors!=null&&hp.bayDoors.Length>0)doors=true;
    if(hp.transform){
     if(hp.transform.name.StartsWith("Vector mount "))external=true;
     Plugin.trace?.LogInfo("Bay: set '"+set.name+"' doors="+(hp.bayDoors==null?0:hp.bayDoors.Length)+" at "+aircraft.transform.InverseTransformPoint(hp.transform.position));
    }
   }
   var old=field.GetValue(set) as IList;
   if(!doors||external||old==null)continue;
   // Skip a set that only holds guns.
   if(old.Count>0&&old.Cast<object>().All(m=>m==null||Key(m).ToLowerInvariant().Contains("gun")))continue;
   // A private copy, so the FS-12 keeps its own list.
   var copy=(IList)Activator.CreateInstance(old.GetType());
   foreach(var m in old)copy.Add(m);
   field.SetValue(set,copy);
   lists.Add(copy);
   internalSets.Add(set);
  }
  if(split)try{Split(aircraft,internalSets);}catch(Exception e){Plugin.log.LogWarning(e);}
  var options=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  foreach(var set in aircraft.weaponManager.hardpointSets){
   if(set?.hardpoints==null)continue;
   var list=options.GetValue(set) as IList;
   if(list==null||!lists.Contains(list))continue;
   int left=0,right=0,middle=0;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform)continue;
    float x=aircraft.transform.InverseTransformPoint(hp.transform.position).x;
    if(x<-.1f)left++;else if(x>.1f)right++;else middle++;
   }
   perSide[list]=Mathf.Max(1,Mathf.Max(left,right)+middle);
   Plugin.trace?.LogInfo("Bay: '"+set.name+"' racks per side="+perSide[list]);
  }
  Plugin.trace?.LogInfo("Bay: internal sets found="+lists.Count);
  Refill();
 }

 // Adds a left-only and a right-only slot for each internal bay. A combined
 // slot and its two halves block each other, so a bay is never filled twice.
 static void Split(Aircraft aircraft,List<HardpointSet> bays){
  var manager=aircraft.weaponManager;
  var all=manager.hardpointSets.ToList();
  if(AccessTools.Field(typeof(HardpointSet),"precludingHardpointSets")==null){
   Plugin.log.LogWarning("Bay: blocking list not found. Left and right slots not added.");return;
  }
  foreach(var bay in bays){
   var sides=new[]{new List<Hardpoint>(),new List<Hardpoint>()};
   var middle=new List<Hardpoint>();
   foreach(var hp in bay.hardpoints){
    if(hp==null||!hp.transform)continue;
    float x=aircraft.transform.InverseTransformPoint(hp.transform.position).x;
    if(x<-.1f)sides[0].Add(hp);else if(x>.1f)sides[1].Add(hp);else middle.Add(hp);
   }
   if(sides[0].Count==0&&sides[1].Count==0&&middle.Count>0){
    // A single centreline bay: make a station on each side of it.
    for(int s=0;s<2;s++)foreach(var hp in middle){
     var copy=(Hardpoint)Clone(hp);
     var t=new GameObject("Vector bay "+(s==0?"L":"R")).transform;
     t.SetParent(hp.transform,false);
     t.position=hp.transform.position+aircraft.transform.right*(s==0?-.75f:.75f);
     copy.transform=t;sides[s].Add(copy);
    }
   }else if(sides[0].Count==0||sides[1].Count==0){
    Plugin.trace?.LogInfo("Bay: '"+bay.name+"' is already one-sided. Not split.");continue;
   }
   int combined=all.IndexOf(bay);
   int first=all.Count;
   var original=Blocks(bay);
   for(int s=0;s<2;s++){
    var half=(HardpointSet)Clone(bay);
    half.name=bay.name+(s==0?" - Left":" - Right");
    half.hardpoints=sides[s].Select(h=>(Hardpoint)Clone(h)).ToList();
    var options=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
    var list=(IList)Activator.CreateInstance(options.FieldType);
    foreach(var m in (IList)options.GetValue(bay))list.Add(m);
    options.SetValue(half,list);lists.Add(list);
    var blocked=new List<byte>(original);blocked.Add((byte)combined);
    SetBlocks(half,blocked);
    // Keep the two halves independent in the loadout screen.
    var linked=AccessTools.Field(typeof(HardpointSet),"SymmetryWithPrev");
    if(linked!=null)linked.SetValue(half,false);
    all.Add(half);
   }
   // Whatever blocked the combined bay blocks both halves too.
   for(int i=0;i<first;i++){
    var blocked=new List<byte>(Blocks(all[i]));
    if(blocked.Contains((byte)combined)&&i!=combined){blocked.Add((byte)first);blocked.Add((byte)(first+1));SetBlocks(all[i],blocked);}
   }
   var own=new List<byte>(original);own.Add((byte)first);own.Add((byte)(first+1));
   SetBlocks(bay,own);
   Plugin.trace?.LogInfo("Bay: split '"+bay.name+"' set "+combined+" into sets "+first+" and "+(first+1));
  }
  manager.hardpointSets=all.ToArray();
 }
 static object Clone(object o){
  return typeof(object).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(o,null);
 }
 static List<byte> Blocks(object set){
  return Get(set,"precludingHardpointSets") as List<byte>??new List<byte>();
 }
 static void SetBlocks(HardpointSet set,List<byte> value){
  AccessTools.Field(typeof(HardpointSet),"precludingHardpointSets").SetValue(set,value);
 }
 // The game's loadouts hold one entry per slot. Fill the new slots with "empty"
 // in the Vector's standard loadouts.
 internal static void Pad(AircraftParameters parameters,Aircraft aircraft){
  var sets=aircraft.weaponManager?.hardpointSets;
  if(sets==null||!parameters)return;
  // The inner wing station exists by now, so it gets its list too.
  ApplyLists();
  var options=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  foreach(var field in parameters.GetType().GetFields()){
   var value=field.GetValue(parameters);
   var many=value as IList;
   if(many==null){Fill(value,sets,options);continue;}
   foreach(var item in many)Fill(item,sets,options);
  }
 }
 static void Fill(object item,HardpointSet[] sets,System.Reflection.FieldInfo options){
  if(item==null)return;
  if(item.GetType().Name!="Loadout")item=Get(item,"loadout");
  var weapons=Get(item,"weapons") as IList;
  if(weapons==null)return;
  while(weapons.Count<sets.Length)weapons.Add(null);
  // A standard loadout must not keep a store the bay no longer offers.
  if(options==null)return;
  for(int i=0;i<sets.Length;i++){
   var list=options.GetValue(sets[i]) as IList;
   if(list!=null&&lists.Contains(list)&&weapons[i]!=null&&!list.Contains(weapons[i]))weapons[i]=null;
  }
 }
 // Loadouts saved before these slots existed are shorter than the slot list.
 static void BeforeBlockCheck(HardpointSet __instance,object __0){
  var weapons=Get(__0,"weapons") as IList;
  if(weapons==null)return;
  foreach(var index in Blocks(__instance))while(weapons.Count<=index)weapons.Add(null);
 }

 // The game asks every hangar for its aircraft, over and over, while the map and
 // selection screens open. The work below only runs when a weapon list has changed.
 static long filled;
 static long Mix(long hash,IList list){
  unchecked{
   if(list==null)return hash*31;
   hash=(hash*31+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(list))*31+list.Count;
   for(int i=0;i<list.Count;i++)hash=hash*31+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(list[i]);
   return hash;
  }
 }
 static long State(){
  long hash=Mix(17,book?Get(book,"weaponMounts") as IList:null);
  foreach(var list in lists)hash=Mix(hash,list);
  return Driver.MixWingLists(hash,Mix);
 }

 internal static void Refill(){
  if(State()==filled)return;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  try{Fill();ApplyLists();}
  // Remembered even after a failure, so one bad store cannot repeat it on every call.
  finally{
   filled=State();
   Plugin.trace?.LogInfo("Bay: weapon lists refreshed in "+watch.Elapsed.TotalMilliseconds.ToString("F1")+" ms");
  }
 }
 static void ApplyLists(){
  if(manager!=null&&book)StationLists.Apply(manager.hardpointSets,Get(book,"weaponMounts") as IList);
 }
 static void Fill(){
  try{AryxStores.Fill(book);}catch(Exception e){Plugin.log.LogWarning(e);}
  // Other mods may have added wing weapons since the last look.
  try{Driver.FitInnerWing();}catch(Exception e){Plugin.log.LogWarning(e);}
  if(lists.Count==0||!book)return;
  try{BayStores.Build(book);}catch(Exception e){Plugin.log.LogWarning(e);}
  // The pack also adds its own racks to every bay; most of them clip on the Vector.
  foreach(var list in lists)for(int i=list.Count-1;i>=0;i--)if(list[i]!=null&&BayStores.IsPack(Key(list[i])))list.RemoveAt(i);
  foreach(var list in lists)for(int i=list.Count-1;i>=0;i--)if(list[i]!=null&&Key(list[i]).ToLowerInvariant().Contains("droptank"))list.RemoveAt(i);
  var all=Get(book,"weaponMounts") as IList;
  if(all==null||all.Count==seen)return;
  seen=all.Count;
  var missile=AccessTools.TypeByName("MountedMissile");
  if(missile==null)Plugin.log.LogWarning("Bay: MountedMissile type missing. Filtering by name only.");
  var fits=new List<object>();
  foreach(var m in all){
   if(m==null)continue;
   string key=Key(m),low=key.ToLowerInvariant();
   if(low.Length==0||banned.Any(low.Contains)||BayStores.IsPack(key))continue;
   var prefab=Get(m,"prefab") as GameObject;
   if(!prefab)continue;
   // Only racks that carry missiles or bombs. This skips cargo, vehicles and guns.
   if(missile!=null&&prefab.GetComponentsInChildren(missile,true).Length==0)continue;
   Vector3 size=StoreSize(prefab,missile);
   if(size.z>maxLength||size.x>maxWidth||size.y>maxHeight){
    Plugin.trace?.LogInfo("Bay: too large "+key+" "+size);continue;
   }
   fits.Add(m);
  }
  // Where a weapon has purpose-built internal racks, offer those and not its wing racks.
  var internalWeapons=new HashSet<object>(fits.Where(IsInternal).Select(m=>Get(m,"info")).Where(x=>x!=null));
  var chosen=fits.Where(m=>IsInternal(m)||!internalWeapons.Contains(Get(m,"info")??m)).OrderBy(Key).ToList();
  int added=0,removed=0;
  foreach(var list in lists){
   int count;if(!perSide.TryGetValue(list,out count))count=1;
   // The stock bay options are checked too, not only the ones added here.
   for(int i=list.Count-1;i>=0;i--){
    var m=list[i];
    var prefab=m==null?null:Get(m,"prefab") as GameObject;
    if(!prefab||missile==null||prefab.GetComponentsInChildren(missile,true).Length==0)continue;
    var size=StoreSize(prefab,missile);
    if(Fits(m,prefab,missile,count))continue;
    list.RemoveAt(i);removed++;
    Plugin.trace?.LogInfo("Bay: would show outside "+Key(m)+" "+size+" x"+count);
   }
   foreach(var m in chosen)if(!list.Contains(m)&&Fits(m,(GameObject)Get(m,"prefab"),missile,count)){list.Add(m);added++;}
  }
  Plugin.trace?.LogInfo("Bay: "+chosen.Count+" racks fit, "+added+" options added, "+removed+" removed: "+string.Join(", ",chosen.Select(Key).ToArray()));
 }
 static bool IsInternal(object m){
  var k=Key(m).ToLowerInvariant();
  return k.Contains("internal")||k.Contains("inernal"); // the game misspells two keys
 }
 // Size of the missiles or bombs on a rack, in its own axes: x width, y height,
 // z length. The rack's own frame is left out: it sits above, inside the fuselage.
 static Vector3 StoreSize(GameObject prefab,Type missile){
  var rounds=missile==null?new Component[0]:prefab.GetComponentsInChildren(missile,true);
  Bounds box;
  return StoreBox(rounds.Length>0?rounds:new Component[]{prefab.transform},prefab.transform,out box)?box.size:Vector3.zero;
 }
 // Box around the meshes of the given stores, in the space of "space".
 internal static bool StoreBox(Component[] stores,Transform space,out Bounds box){
  box=new Bounds();bool any=false;
  foreach(var store in stores)foreach(var filter in store.GetComponentsInChildren<MeshFilter>(true)){
   var renderer=filter.GetComponent<MeshRenderer>();
   if(!filter.sharedMesh||!renderer||!renderer.enabled)continue;
   var b=filter.sharedMesh.bounds;
   for(int i=0;i<8;i++){
    var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
    var p=space.InverseTransformPoint(filter.transform.TransformPoint(corner));
    if(!any){box=new Bounds(p,Vector3.zero);any=true;}else box.Encapsulate(p);
   }
  }
  return any;
 }
}
}
