using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// 0.10.0: visible battle damage, failing control surfaces and failing systems.
// Everything is driven by the health of the game's own parts.
public partial class Driver {
 internal static bool DamageHoles=true,DamageSurfaces=true,DamageSystems=true;
 // ---------- Control surfaces ----------
 readonly Dictionary<Transform,Quaternion> jammedRotation=new Dictionary<Transform,Quaternion>();
 readonly Dictionary<Transform,Vector3> jammedPosition=new Dictionary<Transform,Vector3>();
 readonly Dictionary<Transform,bool> surfaces=new Dictionary<Transform,bool>();
 // Reading a name from Unity allocates, so each piece is checked once.
 bool IsSurface(Transform t){
  bool result;
  if(!surfaces.TryGetValue(t,out result))surfaces[t]=result=t.name.StartsWith("F35_Surface_");
  return result;
 }
 // Runs after this frame's posing. Looks only; flight forces stay the game's.
 void FailSurfaces(Zone z){
  if(!DamageSurfaces||z.lost||(z.shown>=.3f&&jammedRotation.Count==0))return;
  foreach(var piece in z.pieces){
   if(!piece||!IsSurface(piece))continue;
   if(z.shown<.3f){
    // Actuator gone: stays where it was when it failed.
    if(!jammedRotation.ContainsKey(piece)){jammedRotation[piece]=piece.localRotation;jammedPosition[piece]=piece.localPosition;}
    piece.localRotation=jammedRotation[piece];piece.localPosition=jammedPosition[piece];
   }else{
    jammedRotation.Remove(piece);jammedPosition.Remove(piece);
   }
  }
 }

 // ---------- Systems ----------
 class Host {
  public string name;
  public UnitPart part;
  public float full,left=1;
  public int warned;
 }
 class Rated {
  public string label;
  public object owner,value;
  public FieldInfo field;
  public Array array;
  public int index;
  public float full,applied,floor;
  public Host host;
 }
 readonly List<Host> hosts=new List<Host>();
 readonly List<Rated> rated=new List<Rated>();
 Host noseHost,cockpitHost;
 float nextSystems;

 Host HostOf(string name,UnitPart part){
  if(!part||health==null)return null;
  var host=hosts.FirstOrDefault(h=>h.part==part);
  if(host!=null)return host;
  host=new Host{name=name,part=part,full=(float)health.GetValue(part)};
  if(host.full<=0)return null;
  hosts.Add(host);
  return host;
 }
 void Rate(string label,object owner,FieldInfo field,float floor,Host host,Array array=null,int index=0){
  if(host==null||field==null||field.FieldType!=typeof(float))return;
  float full=(float)field.GetValue(owner);
  rated.Add(new Rated{label=label,owner=owner,field=field,full=full,applied=1,floor=floor,host=host,array=array,index=index});
 }
 void BindSystems(){
  if(preview||!DamageSystems||health==null)return;
  try{
   cockpitHost=HostOf("cockpit",ac.cockpit as UnitPart);
   foreach(Component engine in Parts("Turbojet")){
    var host=HostOf("engine",engine.GetComponentInParent<UnitPart>());
    Rate("dry thrust",engine,AccessTools.Field(engine.GetType(),"maxThrust"),.35f,host);
   }
   foreach(Component nozzle in Parts("JetNozzle")){
    var stages=AccessTools.Field(nozzle.GetType(),"afterburners")?.GetValue(nozzle) as Array;
    if(stages==null)continue;
    var host=HostOf("engine",nozzle.GetComponentInParent<UnitPart>());
    for(int i=0;i<stages.Length;i++){
     var stage=stages.GetValue(i);
     if(stage==null)continue;
     foreach(var field in stage.GetType().GetFields(All)){
      var n=field.Name.ToLowerInvariant();
      if(n.Contains("thrust")&&!n.Contains("threshold")&&!n.Contains("min"))Rate("afterburner",stage,field,0,host,stages,i);
     }
    }
   }
   foreach(Component radar in Parts("Radar")){
    noseHost=HostOf("radar",radar.GetComponentInParent<UnitPart>());
    var holder=radar.GetType().GetFields(All).Concat(radar.GetType().BaseType.GetFields(All))
     .FirstOrDefault(f=>f.FieldType!=typeof(float)&&f.FieldType.GetField("maxRange",All)?.FieldType==typeof(float));
    var values=holder?.GetValue(radar);
    if(values==null)continue;
    Rate("radar range",values,holder.FieldType.GetField("maxRange",All),.2f,noseHost);
    // A struct setting has to be written back into the radar.
    if(holder.FieldType.IsValueType&&rated.Count>0&&rated[rated.Count-1].owner==values){
     rated[rated.Count-1].value=radar;
     radarHolder=holder;
    }
   }
   Plugin.trace?.LogInfo("Vector damage systems: "+string.Join(", ",rated.Select(r=>r.label+" on "+r.host.part.name).ToArray()));
  }catch(Exception e){Plugin.log.LogWarning(e);}
 }
 FieldInfo radarHolder;
 float HealthOf(Host h){
  if(h==null)return 1;
  if(!h.part||Broken(h.part))return 0;
  return h.left;
 }
 // Full output down to 70% health, then falling to the floor at 10%.
 static float Output(float left,float floor)=>Mathf.Lerp(floor,1,Mathf.Clamp01((left-.1f)/.6f));
 void UpdateSystems(){
  if(preview||!DamageSystems||health==null||Time.time<nextSystems)return;
  nextSystems=Time.time+.25f;
  foreach(var h in hosts){
   if(!h.part)continue;
   h.left=Mathf.Clamp01((float)health.GetValue(h.part)/h.full);
   int level=h.left<.3f?2:h.left<.65f?1:0;
   if(level>h.warned&&GameManager.IsLocalAircraft(ac))
    Say(h.name.ToUpperInvariant()+(level==2?" CRITICAL":" DAMAGED"));
   h.warned=level;
  }
  foreach(var r in rated){
   float factor=Output(HealthOf(r.host),r.floor);
   if(Mathf.Abs(factor-r.applied)<.01f&&!(factor==1&&r.applied!=1))continue;
   r.applied=factor;
   r.field.SetValue(r.owner,r.full*factor);
   if(r.array!=null)r.array.SetValue(r.owner,r.index);
   if(r.value!=null)radarHolder.SetValue(r.value,r.owner);
   Plugin.trace?.LogInfo("Vector "+r.label+" at "+(factor*100).ToString("F0")+"%");
  }
 }
}
}
