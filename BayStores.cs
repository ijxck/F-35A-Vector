using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HarmonyLib;
using Object=UnityEngine.Object;

namespace Vector2080 {
// Internal bay racks made from the weapons of ErogeWeaponPack. Only stores that
// fit the F-35 bay are listed. The pack's own racks are kept out of the bay.
// The pack is optional: without it nothing here does anything.
static class BayStores {
 internal const string Prefix="F35A_VB_";
 // Weapon name (letters and digits only), across, deep: per bay side. Counts
 // follow real F-35A carriage (three AMRAAM-size missiles with Sidekick, one
 // 500 lb or larger bomb, four small bombs), except GBU-39, which carries six.
 static readonly string[] table={
  "AIM120D 3 1","AIM120C5 3 1","AIM120B 3 1","PL15E 3 1","PL12A 3 1","MICAEM 3 1","DERBY 3 1",
  "AIM9X 3 1","AIM9M 3 1","AIM9B 3 1","AIM132 3 1","IRIST 3 1","PL10 3 1","PL5EII 3 1","PYTHON5 3 1","R60M 3 1","AAM3 3 1",
  "GBU39 3 2","GBU53 2 2","SPICE250 2 2","BRIMSTONE 2 2","AGM122 2 1",
  "GBU54 1 1","GBU12 1 1","GBU62 1 1","GBU64 1 1","AASM250 1 1",
  "AIM7M 1 1","AIM54C 1 1","AAM4 2 1","GB250 1 1","LS6250 1 1","KAB500L 1 1","KAB500KR 1 1","SPICE1000 1 1"};
 // Mount keys that belong to the pack.
 static readonly string[] packKeys={"EWP_","AGM84H_","AIM174B_","CM401_","PL10_","PL15_","PL16_","PL17_","Shahed136_","YJ12_","YJ17_","YJ18_","YJ19_","YJ20_","YJ20A_","YJ91_"};

 internal class Rack {public int across,deep;public Vector3 size;}
 internal static readonly Dictionary<string,Rack> racks=new Dictionary<string,Rack>();
 static readonly Dictionary<string,ScriptableObject> built=new Dictionary<string,ScriptableObject>();
 static readonly HashSet<string> failed=new HashSet<string>();
 static Transform park;

 // Game fields are reached by name, so a renamed field is skipped, not a build error.
 static System.Reflection.FieldInfo Find(object o,string name){
  for(var t=o==null?null:o.GetType();t!=null;t=t.BaseType){
   var f=t.GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly);
   if(f!=null)return f;
  }
  return null;
 }
 static object Field(object o,string name){var f=Find(o,name);return f==null?null:f.GetValue(o);}
 internal static void Put(object o,string name,object value){
  var f=Find(o,name);if(f==null)return;
  try{
   if(value is IConvertible&&!(value is string)&&f.FieldType.IsPrimitive)value=Convert.ChangeType(value,f.FieldType);
   f.SetValue(o,value);
  }catch(Exception e){Plugin.log.LogWarning("Bay stores: "+name+" not set: "+e.Message);}
 }

 internal static bool IsPack(string key){
  return packKeys.Any(p=>key.StartsWith(p,StringComparison.OrdinalIgnoreCase));
 }
 static string Plain(string s){return new string((s??"").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());}

 internal static void Build(Encyclopedia book){
  var mounts=Field(book,"weaponMounts") as IList;
  var mounted=AccessTools.TypeByName("MountedMissile");
  if(mounts==null||mounted==null)return;
  var pack=mounts.Cast<object>().OfType<ScriptableObject>().Where(m=>m&&IsPack(Field(m,"jsonKey") as string??"")).ToArray();
  if(pack.Length==0)return;
  foreach(var row in table){
   var cell=row.Split(' ');string id=cell[0];
   ScriptableObject made;
   if(built.TryGetValue(id,out made)){Publish(book,mounts,made);continue;}
   if(failed.Contains(id))continue;
   try{
    foreach(var m in pack){
     var info=Field(m,"info") as ScriptableObject;
     var prefab=Field(m,"prefab") as GameObject;
     if(!info||!prefab||!Plain(Field(info,"weaponName") as string).StartsWith(id))continue;
     var round=prefab.GetComponentsInChildren(mounted,true).FirstOrDefault();
     if(!round)continue;
     made=Make(id,int.Parse(cell[1]),int.Parse(cell[2]),m,info,round.gameObject);
     built[id]=made;Publish(book,mounts,made);
     break;
    }
   }catch(Exception e){failed.Add(id);Plugin.log.LogWarning("Bay stores: "+id+" not built: "+e);}
  }
 }

 static ScriptableObject Make(string id,int across,int deep,ScriptableObject donor,ScriptableObject info,GameObject source){
  if(!park){
   var holder=new GameObject("Vector bay templates");
   holder.SetActive(false);Object.DontDestroyOnLoad(holder);park=holder.transform;
  }
  string key=Prefix+id+"_internal";
  var root=new GameObject(key);
  root.transform.SetParent(park,false);
  root.layer=source.layer;
  var size=Size(source.transform);
  if(size.z<=0)throw new Exception("no visible mesh");
  var rack=new Rack{across=across,deep=deep,size=size};
  int count=across*deep;
  for(int i=0;i<count;i++){
   var round=Object.Instantiate(source,root.transform,false);
   round.name=Prefix+id+" "+(i+1).ToString("00");
   round.SetActive(true);
   round.transform.localPosition=Vector3.zero;
   round.transform.localRotation=Quaternion.identity;
   round.transform.localPosition=new Vector3((i%across-(across-1)*.5f)*(rack.size.x+.012f),-(i/across)*(rack.size.y+.012f),0);
   // Ejected downwards out of the bay, not pushed forward along a rail.
   foreach(var c in round.GetComponents<Component>()){
    var f=c.GetType().GetField("railDirection",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
    if(f!=null&&f.FieldType.IsEnum)f.SetValue(c,Enum.ToObject(f.FieldType,1));
   }
  }
  var mount=Object.Instantiate(donor);
  mount.name=key;mount.hideFlags=HideFlags.DontUnloadUnusedAsset;
  var label=(Field(info,"weaponName") as string)+" x"+count;
  Put(mount,"jsonKey",key);
  Put(mount,"mountName",label);
  Put(mount,"prefab",root);
  Put(mount,"ammo",count);
  Put(mount,"missileBay",true);
  Put(mount,"disabled",false);
  var empty=Field(mount,"emptyMass");var each=Field(info,"massPerRound");
  if(empty!=null&&each!=null)Put(mount,"mass",Convert.ToSingle(empty)+count*Convert.ToSingle(each));
  racks[id]=rack;
  Plugin.trace?.LogInfo("Bay stores: "+label+" size "+rack.size);
  return mount;
 }

 // Combined size of the meshes on a round, in the round's own axes.
 static Vector3 Size(Transform root){
  var box=new Bounds();bool any=false;
  foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
   var r=f.GetComponent<MeshRenderer>();
   if(!f.sharedMesh||!r||!r.enabled)continue;
   var b=f.sharedMesh.bounds;
   for(int i=0;i<8;i++){
    var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
    var p=root.InverseTransformPoint(f.transform.TransformPoint(corner));
    if(!any){box=new Bounds(p,Vector3.zero);any=true;}else box.Encapsulate(p);
   }
  }
  return any?box.size:Vector3.zero;
 }

 // The pack adds its weapons after the game has indexed its own, so do the same.
 internal static void Publish(Encyclopedia book,IList mounts,ScriptableObject mount){
  if(!mounts.Contains(mount))mounts.Add(mount);
  var key=(string)Field(mount,"jsonKey");
  var field=AccessTools.Field(typeof(Encyclopedia),"WeaponLookup");
  var byKey=field==null?null:field.GetValue(field.IsStatic?null:book) as IDictionary;
  var index=Field(book,"IndexLookup") as IList;
  if(byKey==null||index==null)return; // not indexed yet: the game will do it
  byKey[key]=mount;
  if(index.Contains(mount))return;
  int at=index.Add(mount);
  var type=AccessTools.TypeByName("INetworkDefinition");
  var property=type==null?null:type.GetProperty("LookupIndex");
  if(property==null){Plugin.log.LogWarning("Bay stores: no network index for "+key);return;}
  var want=Nullable.GetUnderlyingType(property.PropertyType)??property.PropertyType;
  property.SetValue(mount,Convert.ChangeType(at,want),null);
 }
}

public partial class Driver {
 readonly HashSet<GameObject> stowed=new HashSet<GameObject>();
 static bool stowBroken;
 static Type mountedType;
 readonly HashSet<GameObject> notRacks=new HashSet<GameObject>();

 int Side(Transform t){
  float x=transform.InverseTransformPoint(t.position).x;
  return x<-.1f?-1:x>.1f?1:0;
 }
 // Full scale of each hung model, so arranging twice never shrinks it twice.
 readonly Dictionary<Transform,Vector3> fullScale=new Dictionary<Transform,Vector3>();

 // Places every missile and bomb on one bay side in its own spot inside the
 // measured bay, whatever rack carries it.
 void Arrange(List<Component> rounds,List<int> sides,bool bombs){
  foreach(int side in new[]{-1,1}){
   var mine=new List<Component>();var sizes=new List<Vector3>();
   for(int i=0;i<rounds.Count;i++){
    if(sides[i]!=side)continue;
    var t=rounds[i].transform;
    Vector3 full;
    if(fullScale.TryGetValue(t,out full))t.localScale=full;else fullScale[t]=t.localScale;
    Bounds box;
    if(!Bay.StoreBox(new[]{rounds[i]},transform,out box))continue;
    mine.Add(rounds[i]);sizes.Add(box.size);
   }
   if(mine.Count==0)continue;
   Vector3[] places;float scale;
   if(!BayCavity.Solve(sizes,out places,out scale,bombs)){
    // Too much for one side: keep each store inside the walls, overlapping each other.
    scale=1;
    for(int i=0;i<mine.Count;i++){
     Vector3[] one;float fit;
     if(BayCavity.Solve(new[]{sizes[i]},out one,out fit,bombs)){places[i]=one[0];scale=Mathf.Min(scale,fit);}
     else{places[i]=new Vector3(.95f,-.5f,.6f);Plugin.log.LogWarning("Bay: "+mine[i].name+" is bigger than the bay, size "+sizes[i].ToString("F2"));}
    }
    Plugin.log.LogWarning("Bay: "+mine.Count+" x "+mine[0].name+" overlap, too many for one side, size "+sizes[0].ToString("F2"));
   }
   for(int i=0;i<mine.Count;i++){
    var t=mine[i].transform;
    t.localScale*=scale;
    Bounds box;
    if(!Bay.StoreBox(new[]{mine[i]},transform,out box))continue;
    var to=places[i];to.x*=side;
    t.position+=transform.rotation*(to-box.center);
   }
   Plugin.trace?.LogInfo("Bay: arranged "+mine.Count+" x "+mine[0].name+(side<0?" left":" right")+", size "+sizes[0].ToString("F2")+", scale "+scale.ToString("F2"));
  }
 }

 // Arranges the stores whenever a bay slot gets a new rack.
 void FitBayStores(){
  if(stowBroken||!ac||!ac.weaponManager)return;
  try{
   if(mountedType==null)mountedType=AccessTools.TypeByName("MountedMissile");
   var sets=ac.weaponManager.hardpointSets;
   if(mountedType==null||sets==null)return;
   foreach(var set in sets){
    if(set?.hardpoints==null)continue;
    var racks=new List<GameObject>();var where=new List<int>();bool changed=false;
    foreach(var hp in set.hardpoints){
     if(hp==null||!hp.transform||hp.bayDoors==null||hp.bayDoors.Length==0||hp.transform.name.StartsWith("Vector mount "))continue;
     var spawned=hp.GetSpawnedPrefab();
     if(!spawned||notRacks.Contains(spawned))continue;
     if(spawned.GetComponentsInChildren(mountedType,true).Length==0){notRacks.Add(spawned);continue;}
     if(!stowed.Contains(spawned))changed=true;
     racks.Add(spawned);where.Add(Side(hp.transform));
    }
    if(!changed)continue;
    var rounds=new List<Component>();var sides=new List<int>();
    for(int r=0;r<racks.Count;r++){
     var found=racks[r].GetComponentsInChildren(mountedType,true)
      .Where(c=>c.GetComponentsInChildren(mountedType,true).Length==1).OrderBy(c=>c.name).ToArray();
     for(int i=0;i<found.Length;i++){
      rounds.Add(found[i]);
      // A centre rack is shared between the two sides.
      sides.Add(where[r]!=0?where[r]:i%2==0?1:-1);
      if(found[i].name.StartsWith(BayStores.Prefix))found[i].transform.rotation=transform.rotation;
     }
     // The donor rack frame was shaped for another bay and would poke through.
     foreach(var drawn in racks[r].GetComponentsInChildren<MeshRenderer>(true))
      if(!found.Any(c=>drawn.transform.IsChildOf(c.transform)))drawn.enabled=false;
     stowed.Add(racks[r]);
    }
    var names=string.Join(" ",racks.Select(r=>r.name).Concat(rounds.Select(r=>r.name)).ToArray()).ToLowerInvariant();
    Arrange(rounds,sides,new[]{"bomb","gbu","spice","pab","gbm","pgm"}.Any(names.Contains));
   }
  }catch(Exception e){stowBroken=true;Plugin.log.LogWarning("Bay: fitting failed: "+e);}
 }
}
}
