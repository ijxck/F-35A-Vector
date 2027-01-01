using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Vector2080 {
public partial class Driver {
 // Retain references during Unity cloning, before the simulation separates parts.
 public Transform pilotEye;
 public LandingGear[] boundGear;
 // The game separates the parts from the aircraft, so they are kept here.
 public UnitPart[] boundParts;
 public JetNozzle[] boundNozzles;
 public BayDoor[] boundDoors;
 public Canopy boundCanopy;
 public TailHook boundHook;
 public Cockpit boundCockpit;
 const string Marker="Vector mount ";
 static Mesh pylon;
 static Material finish;
 class Binding {
  public Hardpoint point;
  public GameObject[] fittings;
 }
 readonly List<Binding> stations=new List<Binding>();
 internal void BindTemplate(Aircraft aircraft){
  try{LocateLights();}catch(Exception e){Plugin.log.LogWarning(e);} boundGear=GetComponentsInChildren<LandingGear>(true);
  boundParts=GetComponentsInChildren<UnitPart>(true);
  boundNozzles=GetComponentsInChildren<JetNozzle>(true);
  boundDoors=GetComponentsInChildren<BayDoor>(true);
  boundCanopy=GetComponentInChildren<Canopy>(true);
  boundHook=GetComponentInChildren<TailHook>(true);
  boundCockpit=GetComponentInChildren<Cockpit>(true);
  pilotEye=new GameObject("Vector pilot eye").transform;
  pilotEye.SetParent(transform,false);
  pilotEye.localPosition=new Vector3(0,.94f,5.53f);
  if(aircraft.cockpitViewPoint){donorEye=transform.InverseTransformPoint(aircraft.cockpitViewPoint.position);hasDonorEye=true;}
  aircraft.cockpitViewPoint=pilotEye;
  Plugin.trace?.LogInfo("Template gears="+boundGear.Length+" nozzles="+boundNozzles.Length);
  var sets=aircraft.weaponManager?.hardpointSets;
  if(sets==null)return;
  for(int i=0;i<sets.Length;i++){
   var set=sets[i];
   if(set?.hardpoints==null)continue;
   string name=(set.name??"").ToLowerInvariant();
   bool tip=name.Contains("tip")||(sets.Length==4&&i==3);
   bool wing=name.Contains("wing")||name.Contains("pylon")||(sets.Length==4&&i==2);
   if(!tip&&!wing)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!hp.transform.IsChildOf(transform))continue;
    var donor=hp.transform;
    var before=transform.InverseTransformPoint(donor.position);
    if(Mathf.Abs(before.x)<1)continue;
    float side=Mathf.Sign(before.x);
    var target=tip?new Vector3(side*5.055f,-.455f,-1.30f):new Vector3(side*4.44f,-.49f,-1.20f);
    // Keep the donor's local orientation and part association for release and damage.
    var mount=new GameObject(Marker+(tip?"tip ":"wing ")+(side<0?"L":"R")).transform;
    mount.SetParent(donor,false);
    mount.position=transform.TransformPoint(target);
    // Stores under the wing hang level and straight, whatever small tilt the donor had.
    if(!tip){
     var tilt=Quaternion.Inverse(transform.rotation)*donor.rotation;
     Plugin.trace?.LogInfo("Wing donor mount angles "+tilt.eulerAngles);
     if(Quaternion.Angle(tilt,Quaternion.identity)<30f)mount.rotation=transform.rotation;
    }
    // The donor's tip mount carries its store out to the side. Rolling it 45 degrees downward
    // puts the store below and outboard of the canted rail.
    // The rail is also pitched nose-down about 6 degrees (rear end higher) and toed
    // out very slightly, measured from the rail mesh. Any pitch or yaw of the donor
    // mount is removed first, and its roll is kept.
    if(tip){
     var level=Quaternion.Inverse(transform.rotation)*donor.rotation;
     var nose=level*Vector3.forward;
     if(nose.z>.5f)level=Quaternion.FromToRotation(nose,Vector3.forward)*level;
     var rail=new Vector3(side*.008f,-.105f,.994f).normalized;
     mount.rotation=transform.rotation*Quaternion.FromToRotation(Vector3.forward,rail)*Quaternion.AngleAxis(-side*45f,Vector3.forward)*level;
     Plugin.trace?.LogInfo("Wingtip donor mount angles "+(Quaternion.Inverse(transform.rotation)*donor.rotation).eulerAngles);
    }
    hp.transform=mount;
    Plugin.trace?.LogInfo(set.name+" "+before+" -> "+target);
   }
  }
 }
 // A second station under each wing, inboard of the first, as its own loadout slot.
 // The open main gear door reaches 2.78 m from centre, so the pylon sits outside it.
 internal const float InnerX=3.32f;
 internal static void AddInnerWing(Aircraft aircraft){
  var manager=aircraft.weaponManager;
  var sets=manager?manager.hardpointSets:null;
  if(sets==null)return;
  var root=aircraft.transform;
  foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   var added=new List<Hardpoint>();
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!hp.transform.name.StartsWith(Marker+"wing "))continue;
    var outer=hp.transform;
    var at=root.InverseTransformPoint(outer.position);
    var mount=new GameObject(Marker+"inner "+(at.x<0?"L":"R")).transform;
    mount.SetParent(outer.parent,false);
    at.x=Mathf.Sign(at.x)*InnerX;at.z=-.85f;
    mount.position=root.TransformPoint(at);
    mount.rotation=outer.rotation;
    var copy=(Hardpoint)Copy(hp);
    copy.transform=mount;
    // The copy must not switch the outer station's donor pylon on and off.
    foreach(var f in typeof(Hardpoint).GetFields(Fields)){
     if(typeof(Renderer).IsAssignableFrom(f.FieldType))f.SetValue(copy,null);
     else if(f.Name=="pylonOptions"&&f.FieldType.IsArray)f.SetValue(copy,Array.CreateInstance(f.FieldType.GetElementType(),0));
    }
    added.Add(copy);
   }
   if(added.Count==0)continue;
   var inner=(HardpointSet)Copy(set);
   inner.name="Inner Wing Pylons";
   inner.hardpoints=added;
   var blocks=typeof(HardpointSet).GetField("precludingHardpointSets",Fields);
   if(blocks!=null){
    var old=blocks.GetValue(set) as List<byte>;
    blocks.SetValue(inner,old==null?new List<byte>():new List<byte>(old));
   }
   var linked=typeof(HardpointSet).GetField("SymmetryWithPrev",Fields);
   if(linked!=null)linked.SetValue(inner,false);
   // Added at the end, so loadouts saved earlier keep their slot numbers.
   manager.hardpointSets=sets.Concat(new[]{inner}).ToArray();
   // Its own weapon list, filtered by size from the mid-wing list.
   var options=typeof(HardpointSet).GetField("weaponOptions",Fields);
   wingList=options==null?null:options.GetValue(set) as IList;
   if(wingList!=null){
    innerList=(IList)Activator.CreateInstance(options.FieldType);
    options.SetValue(inner,innerList);
    FitInnerWing();
   }else Plugin.log.LogWarning("Inner wing: weapon list not found, not filtered");
   Plugin.trace?.LogInfo("Inner wing: added "+added.Count+" stations at x="+InnerX);
   return;
  }
  Plugin.log.LogWarning("Inner wing: mid-wing stations not found, none added");
 }
 static IList wingList,innerList;
 // Each rejected store is written to the log once, not on every refit.
 static readonly HashSet<string> rejected=new HashSet<string>();
 static string fitted;
 internal static long MixWingLists(long hash,Func<long,IList,long> mix){
  return mix(mix(hash,wingList),innerList);
 }
 // Room around an inner pylon, metres from the mount point. The open gear door is
 // 0.30 m inboard. The same limit applies outboard, away from the mid-wing stores.
 const float HalfWidth=.54f,Above=.15f,Below=.90f,MaxLength=4.5f;
 internal static void FitInnerWing(){
  if(wingList==null||innerList==null)return;
  innerList.Clear();
  var missile=HarmonyLib.AccessTools.TypeByName("MountedMissile");
  foreach(var mount in wingList){
   // The empty choice stays.
   if(mount==null){innerList.Add(mount);continue;}
   var prefab=Member(mount,"prefab") as GameObject;
   if(!prefab){
    if(Member(mount,"info")==null)innerList.Add(mount);
    continue;
   }
   Bounds all,stores;
   // Width and length include the rack. Height above counts only the stores,
   // because a rack's own frame reaches up into the pylon by design.
   if(!Bay.StoreBox(new Component[]{prefab.transform},prefab.transform,out all))continue;
   var rounds=missile==null?new Component[0]:prefab.GetComponentsInChildren(missile,true);
   if(rounds.Length==0||!Bay.StoreBox(rounds,prefab.transform,out stores))stores=all;
   if(all.min.x>=-HalfWidth&&all.max.x<=HalfWidth&&stores.max.y<=Above&&all.min.y>=-Below&&all.size.z<=MaxLength)innerList.Add(mount);
   else if(rejected.Add(Member(mount,"jsonKey") as string??""))Plugin.trace?.LogInfo("Inner wing: does not fit "+Member(mount,"jsonKey")+" min "+all.min.ToString("F2")+" max "+all.max.ToString("F2"));
  }
  var summary="Inner wing: "+innerList.Count+" of "+wingList.Count+" options offered";
  if(summary!=fitted){fitted=summary;Plugin.trace?.LogInfo(fitted);}
 }
 const System.Reflection.BindingFlags Fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
 static object Copy(object o){
  return typeof(object).GetMethod("MemberwiseClone",Fields).Invoke(o,null);
 }
 // The thin support between the wing and the mid-wing rail, with flat faces.
 // Station by station: distance forward, half width, bottom.
 static Mesh MakePylon(){
  var shape=new[]{new Vector3(.50f,.008f,-.02f),new Vector3(.34f,.026f,-.30f),new Vector3(.28f,.030f,-.47f),
   new Vector3(-.50f,.030f,-.47f),new Vector3(-.62f,.024f,-.30f),new Vector3(-.72f,.008f,-.03f)};
  const float top=.07f;
  var vertices=new List<Vector3>();var indices=new List<int>();
  // Each face has its own corners, so the edges stay crisp, and faces outwards.
  Action<Vector3,Vector3,Vector3,Vector3,Vector3> face=(a,b,c,d,inside)=>{
   int n=vertices.Count;
   vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
   bool outward=Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c+d)*.25f-inside)>0;
   indices.AddRange(outward?new[]{n,n+1,n+2,n,n+2,n+3}:new[]{n,n+2,n+1,n,n+3,n+2});
  };
  Func<Vector3,int,int,Vector3> at=(s,side,low)=>new Vector3(side*s.y,low==1?s.z:top,s.x);
  for(int i=0;i+1<shape.Length;i++){
   var s=shape[i];var t=shape[i+1];
   var inside=new Vector3(0,(top*2+s.z+t.z)*.25f,(s.x+t.x)*.5f);
   foreach(int side in new[]{-1,1})face(at(s,side,0),at(t,side,0),at(t,side,1),at(s,side,1),inside);
   face(at(s,-1,1),at(t,-1,1),at(t,1,1),at(s,1,1),inside);
  }
  foreach(var end in new[]{shape[0],shape[shape.Length-1]})
   face(at(end,-1,0),at(end,1,0),at(end,1,1),at(end,-1,1),new Vector3(0,(top+end.z)*.5f,-.15f));
  var mesh=new Mesh{name="Vector wing adapter"};
  mesh.vertices=vertices.ToArray();mesh.triangles=indices.ToArray();mesh.RecalculateNormals();
  // One plain spot on the underside of the wing, so the pylon has its paint.
  var uv=new Vector2[vertices.Count];
  for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(.2308f,1.4621f);
  mesh.uv=uv;
  return mesh;
 }
 void FitStations(){
  var rails=exterior.Where(r=>r.name.StartsWith("F35_Wingtip_")).ToArray();
  foreach(var r in rails)r.gameObject.SetActive(false);
  var sets=ac.weaponManager?.hardpointSets;
  if(sets==null)return;
  foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!hp.transform.name.StartsWith(Marker))continue;
    string id=hp.transform.name;
    bool left=id.EndsWith("L");
    GameObject[] fittings;
    if(id.Contains("tip")){
     fittings=rails.Where(r=>!r.name.Contains("Hardware")&&r.name.EndsWith(left?"_L":"_R")).Select(r=>r.gameObject).ToArray();
    }else{
     if(!pylon)pylon=MakePylon();
     if(!finish){
      var wing=exterior.FirstOrDefault(r=>r.name.StartsWith("WingSkin_13_R"));
      finish=(wing?wing:exterior.First(r=>r is MeshRenderer)).sharedMaterial;
     }
     var at=transform.InverseTransformPoint(hp.transform.position);
     float x=at.x;
     var g=new GameObject("Vector adapter "+id);
     g.transform.SetParent(skin.transform,false);
     g.transform.localPosition=new Vector3(x,0,at.z);
     g.AddComponent<MeshFilter>().sharedMesh=pylon;
     g.AddComponent<MeshRenderer>().sharedMaterial=finish;
     var list=new List<GameObject>{g};
     // The wingtip's own rail, hung level under the mid-wing: its 45 degree
     // roll and its pitch are taken out, and it is shortened to fit the chord.
     float side=left?-1:1;
     var source=rails.FirstOrDefault(r=>r.name.StartsWith("F35_Wingtip_Rail")&&r.name.EndsWith(left?"_L":"_R"));
     var filter=source?source.GetComponent<MeshFilter>():null;
     if(filter){
      var holder=new GameObject("Vector adapter rail "+id);
      holder.layer=skin.layer;
      holder.transform.SetParent(skin.transform,false);
      holder.transform.localPosition=new Vector3(x,-.49f,at.z);
      holder.transform.localScale=new Vector3(1,1,.65f);
      var rail=new GameObject("Vector rail");
      rail.layer=skin.layer;
      rail.transform.SetParent(holder.transform,false);
      var axis=new Vector3(side*.008f,-.105f,.994f).normalized;
      var turn=Quaternion.AngleAxis(-side*45f,Vector3.forward)*Quaternion.FromToRotation(axis,Vector3.forward);
      rail.transform.localRotation=turn;
      // The point on the wingtip rail where its store hangs.
      rail.transform.localPosition=-(turn*new Vector3(side*5.055f,-.455f,-1.30f));
      rail.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
      rail.AddComponent<MeshRenderer>().sharedMaterial=source.sharedMaterial;
      list.Add(holder);
     }else Plugin.log.LogWarning("Wing rail: wingtip rail mesh not found");
     // Named for the wing section under them, so they leave with it.
     foreach(var fitting in list)fitting.name+=(Mathf.Abs(x)>OuterWing?"@wingtip":"@wing2")+(left?"_L":"_R");
     fittings=list.ToArray();
    }
    stations.Add(new Binding{point=hp,fittings=fittings});
    if(!preview)PinMount(hp.transform);
   }
  }
  Plugin.trace?.LogInfo("Vector external stations="+stations.Count+" rail meshes="+rails.Length);
  ShowStations();
 }
 // The mounts hang from the donor's physics parts, which bend on their joints
 // under g, so stores sagged away from the wing. Like the skin, each mount is held
 // in its normal place on the aircraft until the wing there is really damaged.
 class Pin { public Transform mount; public UnitPart carrier,section; public Vector3 position,local; public Quaternion rotation,localRotation; }
 readonly List<Pin> pins=new List<Pin>();
 void PinMount(Transform mount){
  var at=transform.InverseTransformPoint(mount.position);
  string key=(mount.name.Contains("tip")||Mathf.Abs(at.x)>OuterWing?"wingtip":"wing2")+(mount.name.EndsWith("L")?"_L":"_R");
  int i=shellKeys==null?-1:Array.IndexOf(shellKeys,key);
  pins.Add(new Pin{mount=mount,carrier=mount.GetComponentInParent<UnitPart>(),section=i<0?null:shellParts[i],
   position=at,local=mount.localPosition,rotation=Quaternion.Inverse(transform.rotation)*mount.rotation,localRotation=mount.localRotation});
 }
 void HoldMounts(){
  bool wreck=!ac||ac.disabled;
  for(int i=pins.Count-1;i>=0;i--){
   var p=pins[i];
   if(!p.mount){pins.RemoveAt(i);continue;}
   // Damaged: give the mount back to its part, so it behaves as before.
   if(wreck||(p.carrier&&Broken(p.carrier))||(p.section&&Broken(p.section))){
    p.mount.localPosition=p.local;p.mount.localRotation=p.localRotation;
    pins.RemoveAt(i);continue;
   }
   p.mount.SetPositionAndRotation(transform.TransformPoint(p.position),transform.rotation*p.rotation);
  }
 }
 void ShowStations(){
  foreach(var s in stations){
   var mount=s.point.GetSpawnedPrefab();
   bool present=mount&&mount.activeInHierarchy;
   foreach(var g in s.fittings)if(g&&g.activeSelf!=present)g.SetActive(present);
  }
 }
}
}

