// Loyal wingman for the F-35A Vector 2080: a separate plugin, so a problem here
// cannot stop the aircraft mod from building or loading.
// Spawn and AI-state calls follow GrabowMar's WingCommand (MIT licence).
using System;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using BepInEx;
using NuclearOption.SavedMission;

namespace Vector2080Wingman {
[BepInPlugin("vector2080.wingman","Vector 2080 Loyal Wingman","0.5.0")]
public class Plugin:BaseUnityPlugin {
 const string Jet="F35A_Vector2080";
 KeyCode launchKey,attackKey;
 string droneName;
 int stock,shots,remaining;
 float minHeight,joinDistance,jamRange,radarJamRange,jamSeconds,jamStrength,revengeRange;
 bool autoEngage,holdFire;
 float autoRange,leash,interceptRadius,nextAuto;
 FactionHQ hq; // kept, so drones still know their side once the jet is gone
 float downSince;
 readonly List<Drone> free=new List<Drone>(); // no longer bound to the jet
 readonly List<string> kits=new List<string>(); // weapon sets not yet used this sortie
 int launched;
 float nextRadarScan;
 readonly Dictionary<Missile,float> jammed=new Dictionary<Missile,float>();
 readonly List<Unit> radars=new List<Unit>();
 const int Channels=4; // targets one EW drone can jam at once
 Aircraft jet;
 readonly List<Drone> drones=new List<Drone>();
 readonly Dictionary<Missile,float> heat=new Dictionary<Missile,float>();
 float nextLook;
 Material beamMaterial;

 class DroneState:PilotBaseState {
  public DroneState(){stateDisplayName="loyal wingman";}
  public override void EnterState(Pilot p){pilot=p;aircraft=p.aircraft;controlInputs=aircraft.GetInputs();aircraft.SetFlightAssist(true);}
  public override void UpdateState(Pilot p){}
  public override void FixedUpdateState(Pilot p){}
  public override void LeaveState(){}
 }
 class Drone {
  public Aircraft aircraft;
  public DroneState state=new DroneState();
  public Unit target;
  public float born,attackStarted,nextCollision;
  public int shots,collisionPasses;
  public bool joined;
  public Missile block,lasing,evade;
  public float openingSince,altitude;
  public LineRenderer beam;
  // Weapons to be fired from formation, one target after another.
  public readonly List<Unit> orders=new List<Unit>();
  public readonly HashSet<Unit> tried=new HashSet<Unit>();
  public float nextShot,lastShot,recoverUntil,doomAt;
  public int fired,misfires,ammoBefore;
  public bool pending,recovering,avenging;
  public string waiting,kit="";
  public Vector3 lastRelative;
  public bool hasRelative,ew;
  public int number,channels;
 }

 internal static Plugin self;
 BepInEx.Logging.ManualLogSource Trace;
 float nextError;
 // A fault that repeats every frame is written once every 10 seconds.
 void Report(Exception e){if(Time.unscaledTime<nextError)return;nextError=Time.unscaledTime+10;Logger.LogError(e);}
 void Awake(){
  if(Config.Bind("Diagnostics","VerboseLog",false,"Writes drone messages and details to LogOutput.log.").Value)Trace=Logger;
  self=this;
  launchKey=Config.Bind("Wingman","LaunchKey",KeyCode.Period,"Launches a drone.").Value;
  attackKey=Config.Bind("Wingman","AttackKey",KeyCode.Comma,"Sends drones at your selected target, or calls them back.").Value;
  droneName=Config.Bind("Wingman","Drone","Q-4D","Aircraft used as the drone. Q-4D is the game's own. P_MiniDrone1 is the Hydra mod's.").Value;
  // A new key, so a saved "2" from the last version does not limit the flight.
  stock=Mathf.Clamp(Config.Bind("Wingman","FlightSize",4,"Drones carried each time you spawn. They launch as strike, EW, strike, EW.").Value,0,4);
  jamRange=Mathf.Clamp(Config.Bind("EW drone","MissileJamRange",8000f,"Range for jamming radar missiles, metres.").Value,500f,30000f);
  radarJamRange=Mathf.Clamp(Config.Bind("EW drone","RadarJamRange",40000f,"Range for jamming enemy radars, metres.").Value,1000f,100000f);
  jamSeconds=Mathf.Clamp(Config.Bind("EW drone","SecondsToDefeat",2f,"Jamming time that brings down a radar missile.").Value,.2f,20f);
  jamStrength=Mathf.Clamp(Config.Bind("EW drone","JamStrength",1f,"Strength of the jamming, 0 to 1.").Value,0f,1f);
  shots=Mathf.Clamp(Config.Bind("Wingman","LaserShots",3,"Missiles each drone can burn down before it can only shield you.").Value,0,20);
  joinDistance=Mathf.Clamp(Config.Bind("Wingman","JoinDistance",700f,"How far behind you a new drone appears before forming up, metres.").Value,200f,3000f);
  minHeight=Mathf.Clamp(Config.Bind("Wingman","MinHeight",150f,"Least height over the ground, metres, unless the drone is dodging a missile it cannot stop.").Value,80f,1000f);
  revengeRange=Mathf.Clamp(Config.Bind("Wingman","RevengeRange",15000f,"If you are shot down or eject, drones attack enemies within this distance of them, metres.").Value,1000f,60000f);
  autoEngage=Config.Bind("Wingman","AutoEngage",true,"Strike drones break off on their own to fight enemy aircraft near you. Recalling them stops this until your next attack order.").Value;
  autoRange=Mathf.Clamp(Config.Bind("Wingman","AutoEngageRange",15000f,"How near you an enemy aircraft must be for that, metres.").Value,1000f,60000f);
  leash=Mathf.Clamp(Config.Bind("Wingman","LeashRange",40000f,"An attacking drone farther from you than this gives up and returns, metres.").Value,5000f,150000f);
  interceptRadius=Mathf.Clamp(Config.Bind("Wingman","InterceptRadius",35f,"How close a shielding drone must get to a missile to take it out, metres.").Value,10f,80f);
  Logger.LogInfo("Loyal wingman ready: "+launchKey+" launch, "+attackKey+" attack or return");
 }
 // ---------- What the cockpit display reads and presses ----------
 internal int Ready()=>jet?remaining:0;
 internal void Press(bool attack){
  try{
   if(!jet)return;
   if(attack)Command();else Launch();
  }catch(Exception e){Report(e);}
 }
 internal object[][] Rows(){
  var rows=new List<object[]>();
  if(jet)foreach(var d in drones){
   if(!d.aircraft)continue;
   var offset=d.aircraft.transform.position-jet.transform.position;
   var forward=Vector3.ProjectOnPlane(jet.transform.forward,Vector3.up).normalized;
   float ahead=Vector3.Dot(offset,forward),right=Vector3.Dot(offset,Vector3.Cross(Vector3.up,forward));
   string state;int level=0;
   if(d.evade){state="EVADING";level=2;}
   else if(d.recovering){state="PULLING UP";level=2;}
   else if(d.block){state="SHIELDING";level=2;}
   else if(d.lasing){state="LASER";level=2;}
   else if(d.target){state="ATTACK "+d.target.unitName;level=1;}
   else if(d.orders.Count>0){state=d.waiting??(d.orders[0]?"ATTACK "+d.orders[0].unitName:"ATTACK");level=1;}
   else if(d.ew&&d.channels>0){state="JAMMING "+d.channels+"/"+Channels;level=1;}
   else state=d.joined?"FORMATION":"JOINING";
   if(state.Length>24)state=state.Substring(0,24);
   string distance=offset.magnitude<1000?offset.magnitude.ToString("F0")+" m":(offset.magnitude/1000).ToString("F1")+" km";
   string detail=(d.ew?"":d.kit+" "+Ammo(d)+"   LASER "+d.shots+"   ")+distance;
   rows.Add(new object[]{(d.number+1)+(d.ew?" EW":" STRIKE"),state,detail,right,ahead,level});
  }
  rows.Sort((a,b)=>string.CompareOrdinal((string)a[0],(string)b[0]));
  return rows.ToArray();
 }
 void Say(string text){
  var report=SceneSingleton<AircraftActionsReport>.i;
  if(report)report.ReportText(text,3f);
  Trace?.LogInfo(text);
 }
 void FindJet(){
  if(jet&&!jet.disabled&&GameManager.IsLocalAircraft(jet))return;
  if(Time.time<nextLook)return;
  nextLook=Time.time+1;
  foreach(var unit in UnitRegistry.allUnits){
   var a=unit as Aircraft;
   if(!a||a.disabled||a.HasEjected()||!a.definition||a.definition.jsonKey!=Jet||!GameManager.IsLocalAircraft(a))continue;
   if(a==jet)return;
   ReleaseAll();jet=a;holdFire=false;hq=a.NetworkHQ;remaining=stock;launched=0;downSince=0;kits.Clear();return;
  }
  if(jet)ReleaseAll();
  jet=null;
 }
 static bool Gone(Aircraft a)=>!a||a.disabled||a.HasEjected()||
  (a.pilots!=null&&a.pilots.Length>0&&a.pilots[0]&&(a.pilots[0].dead||a.pilots[0].ejected));
 void CheckJet(){
  if(ReferenceEquals(jet,null))return;
  if(Gone(jet)){
   if(drones.Count>0)Say("F-35 lost: drones avenging");
   foreach(var d in drones.ToArray())Release(d,true);
   drones.Clear();heat.Clear();jammed.Clear();radars.Clear();
   jet=null;nextLook=Time.time+1;
   return;
  }
  hq=jet.NetworkHQ;
  // Wheels on the ground for a moment: the drones leave for good.
  bool down=jet.gearState!=LandingGear.GearState.LockedRetracted&&jet.radarAlt<5;
  if(!down)downSince=0;
  else if(downSince==0)downSince=Time.time;
  if(down&&Time.time-downSince>1.5f&&drones.Count>0){
   Say("Landed: drones breaking off");
   ReleaseAll();
  }
 }
 void Release(Drone d,bool avenge){
  if(d.beam)Destroy(d.beam.gameObject);
  d.beam=null;d.lasing=null;d.block=null;d.evade=null;d.target=null;d.recovering=false;d.pending=false;
  d.orders.Clear();d.avenging=avenge;
  var p=PilotOf(d);
  if(p==null||Native(p)==null)return;
  p.SetPrimaryTarget(null);
  p.SwitchState(Native(p));
  free.Add(d);
 }
 // Hand surviving drones back to the game's AI.
 void ReleaseAll(){
  foreach(var d in drones.ToArray())Release(d,false);
  drones.Clear();heat.Clear();jammed.Clear();radars.Clear();
 }
 static Pilot PilotOf(Drone d){
  var a=d.aircraft;
  return a&&!a.disabled&&a.pilots!=null&&a.pilots.Length>0&&a.pilots[0]&&!a.pilots[0].dead?a.pilots[0]:null;
 }
 static PilotBaseState Native(Pilot p){
  if(p.pilotType==Pilot.PilotType.Plane)return p.AICombatState;
  if(p.pilotType==Pilot.PilotType.Helo||p.pilotType==Pilot.PilotType.Tiltwing)return p.AIHeloCombatState;
  return null;
 }
 AircraftDefinition FindDrone(){
  var all=Resources.FindObjectsOfTypeAll<AircraftDefinition>();
  foreach(var d in all)if(d&&d.unitPrefab&&(Same(d.jsonKey)||Same(d.code)||Same(d.unitName)))return d;
  foreach(var d in all)if(d&&d.unitPrefab&&d.unitName!=null&&d.unitName.IndexOf(droneName,StringComparison.OrdinalIgnoreCase)>=0)return d;
  foreach(var d in all)if(d)Logger.LogInfo("Aircraft: key="+d.jsonKey+" code="+d.code+" name="+d.unitName);
  return null;
 }
 bool Same(string s)=>string.Equals(s,droneName,StringComparison.OrdinalIgnoreCase);

 void Launch(){
  if(remaining<=0){Say("No drones left");return;}
  if(!jet.IsServer){Say("Drones need single player, or you as host");return;}
  if(jet.radarAlt<60){Say("Climb above 60 m to launch");return;}
  var definition=FindDrone();
  if(!definition){Say("Drone '"+droneName+"' not found, see the log");return;}
  var spawner=NetworkSceneSingleton<Spawner>.i;
  if(!spawner){Say("Spawner unavailable");return;}
  var at=jet.GlobalPosition();
  int number=launched;
  bool ew=number%2==1;
  // Well behind, out to its formation side and a little high, already at your speed.
  var heading=Vector3.ProjectOnPlane(jet.transform.forward,Vector3.up).normalized;
  var side=Vector3.Cross(Vector3.up,heading)*(drones.Count%2==0?1:-1);
  var offset=-heading*joinDistance+side*joinDistance*.35f+Vector3.up*(40+18*number);
  var velocity=jet.CockpitRB().linearVelocity;
  string kit="";
  var a=Spawn(spawner,definition,ew,ref kit,new GlobalPosition(at.x+offset.x,at.y+offset.y,at.z+offset.z),
   Quaternion.LookRotation(velocity.sqrMagnitude>1?velocity:heading),velocity);
  if(!a){Say("Drone launch failed");return;}
  remaining--;
  launched++;
  var drone=new Drone{aircraft=a,born=Time.time,shots=ew?0:shots,ew=ew,number=number,kit=kit};
  drones.Add(drone);
  Ignore(drone);
  Say((ew?"EW":"Strike "+kit)+" drone joining ("+remaining+" left)");
 }
 // ---------- Spawn and loadout ----------
 // Game members are reached by name, so a renamed one is skipped, not a build error.
 static object Member(object owner,string name){
  if(owner==null)return null;
  const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
  for(var t=owner.GetType();t!=null;t=t.BaseType){
   var field=t.GetField(name,f);
   if(field!=null)return field.GetValue(owner);
   var property=t.GetProperty(name,f);
   if(property!=null)return property.GetValue(owner,null);
  }
  return null;
 }
 Aircraft Spawn(Spawner spawner,AircraftDefinition definition,bool ew,ref string kit,GlobalPosition position,Quaternion rotation,Vector3 velocity){
  MethodInfo spawn=null;
  foreach(var m in typeof(Spawner).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
   if(m.Name=="SpawnAircraft"&&m.GetParameters().Length>=13){spawn=m;break;}
  if(spawn==null){Logger.LogWarning("SpawnAircraft not found");return null;}
  var parameters=spawn.GetParameters();
  object loadout=null;
  try{loadout=Loadout(parameters[2].ParameterType,definition,ew,ref kit);}
  catch(Exception e){Logger.LogWarning("Drone loadout left at default: "+e);}
  var args=new object[parameters.Length];
  var given=new object[]{null,definition.unitPrefab,loadout,1f,default(LiveryKey),position,rotation,velocity,null,jet.NetworkHQ,
   "VectorDrone_"+Guid.NewGuid().ToString("N").Substring(0,8),jet.skill,jet.bravery};
  for(int i=0;i<args.Length;i++)args[i]=i<given.Length?given[i]:parameters[i].DefaultValue;
  return spawn.Invoke(spawner,args) as Aircraft;
 }
 // Each strike drone takes one of these sets, as many as it can carry.
 static readonly string[] Sets={"AAM-29","IRM-S2","AGM-48"};
 static string Plain(string s){
  var b=new System.Text.StringBuilder();
  foreach(char c in s??"")if(char.IsLetterOrDigit(c))b.Append(char.ToLowerInvariant(c));
  return b.ToString();
 }
 static string NameOf(object mount){
  var info=Member(mount,"info");
  return (Member(mount,"jsonKey") as string)+"|"+(Member(mount,"mountName") as string)+"|"+(Member(info,"weaponName") as string);
 }
 static bool Is(object mount,string set){
  if(mount==null)return false;
  var info=Member(mount,"info");
  if(Member(info,"nuclear") is bool&&(bool)Member(info,"nuclear"))return false;
  foreach(var part in NameOf(mount).Split('|')){
   var plain=Plain(part);var want=Plain(set);
   int at=plain.IndexOf(want,StringComparison.Ordinal);
   if(at>=0)return true;
  }
  return false;
 }
 static int Rounds(object mount){
  var n=Member(mount,"ammo");
  if(n is int)return (int)n;
  var m=System.Text.RegularExpressions.Regex.Match(NameOf(mount),@"[xX](\d+)");
  return m.Success?int.Parse(m.Groups[1].Value):1;
 }
 object Loadout(Type type,AircraftDefinition definition,bool ew,ref string kit){
  var prefab=definition.unitPrefab.GetComponent<Aircraft>();
  var sets=prefab&&prefab.weaponManager?prefab.weaponManager.hardpointSets:null;
  if(sets==null)return null;
  var loadout=Activator.CreateInstance(type);
  var field=type.GetField("weapons",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
  if(field==null)return null;
  var weapons=field.GetValue(loadout) as IList;
  if(weapons==null){weapons=(IList)Activator.CreateInstance(field.FieldType);field.SetValue(loadout,weapons);}
  weapons.Clear();
  if(!ew)kit=PickKit(sets.Length,i=>Member(sets[i],"weaponOptions") as IList);
  var used=new List<int>();
  for(int i=0;i<sets.Length;i++){
   object best=null;
   var blocks=Member(sets[i],"precludingHardpointSets") as IList;
   bool blocked=false;
   foreach(int j in used){
    var other=Member(sets[j],"precludingHardpointSets") as IList;
    if((blocks!=null&&blocks.Contains((byte)j))||(other!=null&&other.Contains((byte)i)))blocked=true;
   }
   var options=Member(sets[i],"weaponOptions") as IList;
   if(!ew&&!blocked&&options!=null&&kit!=""){
    foreach(var mount in options)if(Is(mount,kit)&&(best==null||Rounds(mount)>Rounds(best)))best=mount;
    if(best!=null){used.Add(i);Trace?.LogInfo("Drone station "+i+": "+Member(best,"jsonKey"));}
   }
   weapons.Add(best);
  }
  return loadout;
 }
 // Random, without repeats until every set this drone can carry has flown.
 string PickKit(int stations,Func<int,IList> options){
  var able=new List<string>();
  var seen=new HashSet<string>();
  for(int i=0;i<stations;i++){
   var list=options(i);
   if(list==null)continue;
   foreach(var mount in list){
    if(mount==null)continue;
    seen.Add(NameOf(mount));
    foreach(var set in Sets)if(!able.Contains(set)&&Is(mount,set))able.Add(set);
   }
  }
  Trace?.LogInfo("Drone weapons available: "+string.Join(", ",able.ToArray()));
  if(able.Count<Sets.Length)Trace?.LogInfo("Drone mounts offered: "+string.Join("; ",new List<string>(seen).ToArray()));
  if(able.Count==0)return "";
  kits.RemoveAll(k=>!able.Contains(k));
  if(kits.Count==0)kits.AddRange(able);
  int pick=UnityEngine.Random.Range(0,kits.Count);
  var chosen=kits[pick];kits.RemoveAt(pick);
  return chosen;
 }

 static List<Collider> Colliders(Aircraft a){
  var list=new List<Collider>(a.GetComponentsInChildren<Collider>(true));
  if(a.partLookup!=null)foreach(UnitPart p in a.partLookup)if(p)list.AddRange(p.GetComponentsInChildren<Collider>(true));
  return list;
 }
 // Drones must never knock into the jet or each other.
 void Ignore(Drone d){
  var mine=Colliders(d.aircraft);
  var others=Colliders(jet);
  foreach(var other in drones)if(other!=d&&other.aircraft)others.AddRange(Colliders(other.aircraft));
  foreach(var a in mine)foreach(var b in others)if(a&&b&&a!=b)Physics.IgnoreCollision(a,b,true);
 }

 // Strike drones fire from formation where the weapon allows. EW drones jam.
 void Command(){
  if(drones.Count==0){Say("No drone flying");return;}
  bool attacking=drones.Exists(d=>d.target||d.orders.Count>0);
  var targets=new List<Unit>();
  var list=jet.weaponManager?jet.weaponManager.GetTargetList():null;
  if(list!=null)foreach(var u in list)if(Hostile(u))targets.Add(u);
  // Pressing again with the same targets, or with none, calls them back.
  if(attacking&&(targets.Count==0||drones.Exists(d=>(d.target&&targets.Contains(d.target))||d.orders.Exists(targets.Contains)))){
   foreach(var d in drones)StandDown(d);
   holdFire=true;
   Say("Drones returning, weapons hold");return;
  }
  if(targets.Count==0){Say("Select an enemy target first");return;}
  holdFire=false;
  foreach(var d in drones)StandDown(d);
  var sent=new HashSet<Drone>();
  int unmatched=0;
  foreach(var target in targets){
   var best=Assignee(target);
   if(best==null){unmatched++;continue;}
   Order(best,target);
   sent.Add(best);
  }
  nextRadarScan=0;
  Say(sent.Count>0?sent.Count+" strike drone(s) attacking"+(unmatched>0?", "+unmatched+" target(s) left":""):"No strike drone has a weapon for that");
 }
 // The least busy strike drone that can hit it, one with a standoff weapon first.
 Drone Assignee(Unit target){
  Drone best=null;bool bestFar=false;int bestLoad=int.MaxValue;
  foreach(var d in drones){
   var p=PilotOf(d);
   if(d.ew||d.block||d.evade||p==null||p.currentState==null||Native(p)==null)continue;
   bool far;
   if(Weapon(d,target,out far)==null)continue;
   int load=d.orders.Count;
   if(best==null||load<bestLoad||(load==bestLoad&&far&&!bestFar)){best=d;bestFar=far;bestLoad=load;}
  }
  return best;
 }
 void Order(Drone d,Unit target){
  if(d.orders.Count==0){d.fired=d.misfires=0;d.pending=false;d.waiting=null;d.attackStarted=Time.time;d.lastShot=0;}
  d.orders.Add(target);
  d.joined=false; // flies the rejoin afterwards, not a snap back
 }
 static void StandDown(Drone d){d.target=null;d.orders.Clear();d.pending=false;d.waiting=null;d.recovering=false;}
 // Free strike drones go after enemy aircraft that come near, one drone to each.
 void AutoEngage(){
  if(!autoEngage||holdFire||Time.time<nextAuto)return;
  nextAuto=Time.time+1;
  foreach(var unit in UnitRegistry.allUnits){
   var enemy=unit as Aircraft;
   if(!enemy||!Hostile(enemy)||hq==null||!hq.trackingDatabase.ContainsKey(enemy.persistentID))continue;
   if((enemy.transform.position-jet.transform.position).sqrMagnitude>autoRange*autoRange||enemy.radarAlt<5)continue;
   if(drones.Exists(d=>d.target==enemy||d.orders.Contains(enemy)))continue;
   var best=Assignee(enemy);
   if(best==null||best.orders.Count>0)continue;
   Order(best,enemy);
   Say("Drone "+(best.number+1)+" engaging "+enemy.unitName);
  }
 }
 bool Hostile(Unit u)=>u&&!u.disabled&&u.NetworkHQ!=null&&u.NetworkHQ!=hq;
 // The station to use on a target, and whether it can be fired from formation.
 // Radar missiles are preferred to infrared ones against aircraft.
 static WeaponStation Weapon(Drone d,Unit target,out bool standoff){
  standoff=false;
  WeaponStation best=null;
  var stations=d.aircraft.weaponStations;
  if(stations==null)return null;
  bool air=target is Aircraft;
  foreach(var s in stations){
   if(s==null||s.Cargo||s.Ammo<=0||s.WeaponInfo==null)continue;
   var info=s.WeaponInfo;
   if(info.nuclear)continue;
   var rating=Member(Member(info,"effectiveness"),air?"antiAir":"antiSurface");
   var name=Plain(info.weaponName);
   bool listed=name.Contains("aam29")||name.Contains("irms2")||name.Contains("agm48");
   bool suits=air?name.Contains("aam29")||name.Contains("irms2"):name.Contains("agm");
   // Trust the game's rating; the names cover weapons it leaves unrated.
   if(!(suits||(!listed&&rating is float&&(float)rating>0)))continue;
   bool far=!info.gun&&!name.Contains("rocket")&&!name.Contains("agr")&&
    (air?info.missile&&info.targetRequirements.minIR<=0&&!name.Contains("irms2"):info.missile);
   if(best==null||(far&&!standoff)){best=s;standoff=far;}
  }
  return best;
 }
 // Close attack: the game's combat AI flies and fires.
 void Engage(Drone d,Unit target){
  var p=PilotOf(d);
  if(p==null||Native(p)==null)return;
  d.target=target;d.recovering=false;d.pending=false;d.waiting=null;
  p.SetPrimaryTarget(target);
  if(p.flightInfo!=null)p.flightInfo.EnemyContact=true;
  var w=d.aircraft.weaponManager;
  if(w){w.ClearTargetList();w.AddTargetList(target);}
  p.SwitchState(Native(p));
 }
 void NextOrder(Drone d){
  if(d.orders.Count>0)d.orders.RemoveAt(0);
  d.fired=d.misfires=0;d.pending=false;d.waiting=null;d.attackStarted=Time.time;d.lastShot=0;
  if(d.orders.Count==0)Say("Drone "+(d.number+1)+" returning to formation");
 }
 // Why the weapon cannot be released yet, or null.
 string Blocked(Drone d,WeaponStation station,Unit target){
  var a=d.aircraft;
  var info=station.WeaponInfo;
  var need=info.targetRequirements;
  if(hq==null||!hq.trackingDatabase.TryGetValue(target.persistentID,out var track)||track==null||!hq.IsTargetPositionAccurate(target,100f))return "NO TRACK";
  Vector3 to=track.GetPosition()-a.GlobalPosition();
  float range=to.magnitude;
  if(need.maxRange>0&&range>need.maxRange)return "OUT OF RANGE";
  if(range<need.minRange)return "TOO CLOSE";
  float floor=need.maxRange>0?need.minAltitude*range/need.maxRange:need.minAltitude;
  if(target.radarAlt<floor||target.radarAlt>need.maxAltitude)return "TARGET ALTITUDE";
  if(a.speed<need.minOwnerSpeed)return "TOO SLOW";
  if(Vector3.Angle(a.transform.forward,to)>=need.minAlignment)return "TURN TO TARGET";
  if(!info.overHorizon&&!target.LineOfSight(a.transform.position-Vector3.up*a.definition.spawnOffset.y,1000f))return "NO LINE OF SIGHT";
  return null;
 }
 // Broken off: close on the target, shoot, stay until it is destroyed.
 void AttackRun(Drone d,Pilot pilot){
  var target=d.orders[0];
  var a=d.aircraft;
  // The last trigger pull is judged once the ammunition count has caught up.
  if(d.pending&&Time.time>=d.nextShot-1.5f){
   d.pending=false;
   if(Ammo(d)<d.ammoBefore){d.fired++;d.misfires=0;d.lastShot=Time.time;}else d.misfires++;
  }
  if(!Hostile(target)){NextOrder(d);return;}
  if((a.transform.position-jet.transform.position).sqrMagnitude>leash*leash||Time.time-d.attackStarted>180){NextOrder(d);return;}
  var body=a.CockpitRB();
  var to=target.transform.position-body.position;
  float range=to.magnitude;
  // Missiles still on the way get this long before it shoots again or gives up.
  bool inFlight=d.lastShot>0&&Time.time-d.lastShot<range/500+8;
  bool far;
  var station=Weapon(d,target,out far);
  if(station==null){
   if(!inFlight&&!d.pending){NextOrder(d);return;}
  }else if(!far||d.misfires>=3){Engage(d,target);return;}
  bool hold=station==null;
  if(station!=null){
   int wanted=Mathf.Clamp(Mathf.CeilToInt(station.WeaponInfo.CalcAttacksNeeded(target)),1,target is Aircraft?2:4);
   if(d.fired>=wanted){
    if(inFlight)hold=true;else d.fired=0;
   }
  }
  d.waiting=hold?"GUIDING":Blocked(d,station,target);
  float side=d.number/2==0?1:-1;
  var flat=Vector3.ProjectOnPlane(to,Vector3.up).normalized;
  var heading=flat;
  if(hold)heading=Quaternion.Euler(0,55*side,0)*flat; // crank: keep clear but in touch
  else if(d.waiting=="TOO CLOSE")heading=-flat;
  else if(Time.time-d.attackStarted<1.5f)heading=(flat+Vector3.Cross(Vector3.up,flat)*side).normalized; // peel away
  float speed=Mathf.Clamp(jet.CockpitRB().linearVelocity.magnitude+60,260,340);
  var want=heading*speed;
  float height=Mathf.Max(jet.transform.position.y,target.transform.position.y+800)+(d.waiting=="NO LINE OF SIGHT"?600:0);
  want.y=Mathf.Clamp((height-body.position.y)*.3f,-60,80);
  if(d.waiting=="TURN TO TARGET"&&Vector3.Angle(flat,Vector3.ProjectOnPlane(a.transform.forward,Vector3.up))<30)want=to.normalized*speed;
  Drive(d,body,want,90,minHeight,8,Vector3.up,1);
  if(d.waiting==null&&!d.pending&&Time.time>=d.nextShot)Shoot(d,pilot,station,target);
 }
 void Shoot(Drone d,Pilot pilot,WeaponStation station,Unit target){
  var a=d.aircraft;
  var w=a.weaponManager;
  if(!w||!station.Ready()||station.SalvoInProgress||station.SafetyIsOn(a))return;
  if(w.currentWeaponStation!=null&&w.currentWeaponStation.SalvoInProgress)return;
  w.currentWeaponStation=station;
  w.ClearTargetList();
  w.AddTargetList(target);
  pilot.SetPrimaryTarget(target);
  d.ammoBefore=Ammo(d);d.pending=true;d.nextShot=Time.time+2.5f;
  pilot.Fire();
 }

 // ---------- Keeping drones out of the ground ----------
 static bool TerrainAhead(Rigidbody body,float seconds){
  var v=body.linearVelocity;
  float speed=v.magnitude;
  if(speed<20)return false;
  foreach(var hit in Physics.RaycastAll(body.position,v/speed,speed*seconds,~0,QueryTriggerInteraction.Ignore))
   if(!hit.collider.GetComponentInParent<Unit>()&&!hit.collider.GetComponentInParent<UnitPart>())return true;
  return false;
 }
 // A drone with a missile on it may go right down to the ground.
 static bool Hunted(Aircraft a){
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(m&&!m.disabled&&m.targetID==a.persistentID)return true;
  }
  return false;
 }
 bool Danger(Aircraft a,Unit target){
  var body=a.CockpitRB();
  var v=body.linearVelocity;
  float sink=Mathf.Max(0,-v.y);
  float floor=Hunted(a)?25:minHeight;
  if(a.radarAlt<floor+sink*5||a.GlobalPosition().y<floor*.6f+sink*5)return true;
  if(target){
   var to=target.transform.position-body.position;
   if(Vector3.Dot(to,v)>0&&to.magnitude<(target is Aircraft?150:250+v.magnitude*2))return true;
  }
  return TerrainAhead(body,5);
 }
 // True while this mod has taken the drone off the combat AI to pull it clear.
 bool Recover(Drone d,Pilot pilot){
  var a=d.aircraft;
  if(!d.recovering){
   if(pilot.currentState!=Native(pilot)||!Danger(a,d.target))return false;
   d.recovering=true;d.recoverUntil=Time.time+3;
   pilot.SwitchState(d.state);
  }else if(Time.time>=d.recoverUntil&&a.radarAlt>minHeight+100&&!Danger(a,d.target)){
   d.recovering=false;
   if(d.target&&!d.target.disabled)pilot.SetPrimaryTarget(d.target);
   pilot.SwitchState(Native(pilot));
   return false;
  }
  var body=a.CockpitRB();
  var heading=Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up);
  if(heading.sqrMagnitude<1)heading=Vector3.ProjectOnPlane(a.transform.up,Vector3.up);
  heading.Normalize();
  float speed=Mathf.Max(180,body.linearVelocity.magnitude);
  var want=(heading+Vector3.up*.6f).normalized*speed;
  Drive(d,body,want,120,minHeight,8,Vector3.up,1);
  return true;
 }
 // Every commanded movement goes through here, so none can ignore the ground.
 void Drive(Drone d,Rigidbody body,Vector3 want,float accel,float clearance,float horizon,Vector3 up,float throttle){
  var a=d.aircraft;
  float lift=Lift(a,body,want,clearance,horizon);
  want.y=Mathf.Max(want.y,lift);
  var velocity=Vector3.MoveTowards(body.linearVelocity,want,accel*Time.fixedDeltaTime);
  if(velocity.y<lift)velocity.y=Mathf.MoveTowards(velocity.y,lift,250*Time.fixedDeltaTime);
  Steer(a,body,velocity,up);
  var inputs=a.GetInputs();
  inputs.pitch=inputs.roll=inputs.yaw=0;inputs.throttle=throttle;
  d.altitude=a.radarAlt;
 }
 // ---------- The ground ----------
 // Highest terrain or water under a point; aircraft and missiles are ignored.
 static float Surface(Vector3 point,float sea){
  float top=sea;
  var from=new Vector3(point.x,Mathf.Max(point.y,sea)+4000,point.z);
  foreach(var hit in Physics.RaycastAll(from,Vector3.down,from.y-sea+100,~0,QueryTriggerInteraction.Ignore))
   if(hit.point.y>top&&!hit.collider.GetComponentInParent<Unit>()&&!hit.collider.GetComponentInParent<UnitPart>())top=hit.point.y;
  return top;
 }
 // Least vertical speed that keeps "clearance" metres over the ground along the
 // present and the wanted paths. Negative means that much descent is still safe.
 static float Lift(Aircraft a,Rigidbody body,Vector3 want,float clearance,float horizon){
  var here=body.position;
  float sea=here.y-a.GlobalPosition().y;
  float need=(Surface(here,sea)+clearance-here.y)/1.5f;
  var now=Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up);
  var next=Vector3.ProjectOnPlane(want,Vector3.up);
  foreach(float t in new[]{.5f,1f,2f,3f,5f,8f,12f}){
   if(t>horizon)break;
   float top=Mathf.Max(Surface(here+now*t,sea),Surface(here+next*t,sea));
   need=Mathf.Max(need,(top+clearance-here.y)/Mathf.Max(1.5f,t));
  }
  return Mathf.Min(need,150);
 }

 // ---------- Drones on their own ----------
 void FlyFree(){
  for(int i=free.Count-1;i>=0;i--){
   var d=free[i];
   var pilot=PilotOf(d);
   if(pilot==null){free.RemoveAt(i);continue;}
   if(pilot.currentState==null)continue;
   if(Recover(d,pilot))continue;
   if(d.avenging)Avenge(d,pilot);
  }
 }
 void Avenge(Drone d,Pilot pilot){
  if(d.target&&!d.target.disabled&&Ammo(d)>0&&Time.time-d.attackStarted<120){
   if(pilot.currentState!=Native(pilot))Engage(d,d.target);
   return;
  }
  if(d.target){d.tried.Add(d.target);d.target=null;}
  Unit nearest=null;
  float best=revengeRange*revengeRange;
  foreach(var u in UnitRegistry.allUnits){
   if(u is Missile||!Hostile(u)||d.tried.Contains(u)||hq==null||!hq.trackingDatabase.ContainsKey(u.persistentID))continue;
   float range=(u.transform.position-d.aircraft.transform.position).sqrMagnitude;
   bool far;
   if(range<best&&Weapon(d,u,out far)!=null){best=range;nearest=u;}
  }
  if(nearest){d.doomAt=0;Engage(d,nearest);return;}
  // Nothing it can hurt. A short wait lets weapons already in the air arrive.
  if(d.doomAt==0)d.doomAt=Time.time+8;
  else if(Time.time>=d.doomAt){
   free.Remove(d);
   d.aircraft.DisableUnit();
   Say("Drone self-destructed");
  }
 }
 static int Ammo(Drone d){
  int n=0;
  if(d.aircraft.weaponStations!=null)foreach(var s in d.aircraft.weaponStations)if(s!=null&&!s.Cargo)n+=s.Ammo;
  return n;
 }

 void Update(){
  try{
   CheckJet();
   FindJet();
   if(!jet)return;
   if(Input.GetKeyDown(launchKey))Launch();
   if(Input.GetKeyDown(attackKey))Command();
  }catch(Exception e){Report(e);}
 }
 void FixedUpdate(){
  try{FlyFree();}catch(Exception e){
   Report(e);
   // Never leave a drone in the empty state: the game AI takes it back.
   foreach(var d in free){var p=PilotOf(d);if(p!=null&&p.currentState==d.state)p.SwitchState(Native(p));}
   free.Clear();
  }
  try{
   CheckJet();
   if(!jet)return;
   for(int i=drones.Count-1;i>=0;i--){
    var d=drones[i];
    if(PilotOf(d)==null){if(d.beam)Destroy(d.beam.gameObject);Trace?.LogInfo("Drone "+(d.number+1)+" lost: last height "+d.altitude.ToString("F0")+" m, evading="+(d.evade!=null)+", shielding="+(d.block!=null));drones.RemoveAt(i);Say("Drone lost");}
   }
   AutoEngage();
   Assign();
   for(int i=drones.Count-1;i>=0;i--)Fly(drones[i]);
  }catch(Exception e){Report(e);ReleaseAll();jet=null;nextLook=Time.time+10;}
 }

 bool Incoming(Missile m)=>m&&!m.disabled&&m.targetID==jet.persistentID;
 static float TimeToHit(Aircraft victim,Missile m){
  var to=victim.transform.position-m.transform.position;
  var relative=(m.rb?m.rb.linearVelocity:Vector3.zero)-victim.CockpitRB().linearVelocity;
  float closing=Vector3.Dot(relative,to.normalized);
  return closing>20?to.magnitude/closing:999;
 }
 float TimeToHit(Missile m)=>TimeToHit(jet,m);
 static bool At(Missile m,Aircraft a)=>m&&!m.disabled&&a&&m.targetID==a.persistentID;
 // Homing on the jet or on one of the drones.
 bool Ours(Missile m)=>Incoming(m)||drones.Exists(d=>At(m,d.aircraft));
 static bool RadarGuided(Missile m){var s=m.GetSeekerType();return s=="ARH"||s=="SARH";}
 // Adds one step of jamming from a drone with a spare channel. True when that
 // will bring the missile down in time (or already has).
 bool TryJam(Missile m,float time){
  if(!RadarGuided(m))return false;
  var jammer=drones.Find(d=>d.ew&&d.channels<Channels&&Near(d,m,jamRange));
  if(jammer==null)return false;
  jammer.channels++;
  Jam(jammer,m);
  float burn;jammed.TryGetValue(m,out burn);
  burn+=Time.fixedDeltaTime;jammed[m]=burn;
  if(burn>=jamSeconds){
   Kill(m,jet);jammed.Remove(m);
   Say("EW drone jammed a missile out of the air");
   return true;
  }
  return jamSeconds-burn<time-1;
 }
 bool LaserWillDo(Missile m,float time){
  float done;heat.TryGetValue(m,out done);
  return drones.Exists(d=>d.lasing==m)&&1.5f-done<time-1;
 }
 // A drone under fire: jam it, laser it, and only if neither will work, dodge.
 void Defend(Drone d){
  // The missile has been defeated, or has flown past: go back to the flight.
  if(!ReferenceEquals(d.evade,null)){
   if(At(d.evade,d.aircraft)&&TimeToHit(d.aircraft,d.evade)<900)d.openingSince=0;
   else if(d.openingSince==0)d.openingSince=Time.time;
   if(!At(d.evade,d.aircraft)||(d.openingSince>0&&Time.time-d.openingSince>2)){
    d.evade=null;d.joined=false;d.openingSince=0;Say("Drone "+(d.number+1)+" rejoining formation");
   }
  }
  if(d.block)return; // already giving itself up for the jet
  var threats=new List<Missile>();
  foreach(var unit in UnitRegistry.allUnits){var m=unit as Missile;if(At(m,d.aircraft))threats.Add(m);}
  threats.Sort((x,y)=>TimeToHit(d.aircraft,x).CompareTo(TimeToHit(d.aircraft,y)));
  foreach(var m in threats){
   float time=TimeToHit(d.aircraft,m);
   if(TryJam(m,time))continue;
   if(!drones.Exists(x=>x.lasing==m)){
    Predicate<Drone> able=x=>x.lasing==null&&x.block==null&&x.shots>0&&Near(x,m,2500);
    var gunner=able(d)?d:drones.Find(able);
    if(gunner!=null)gunner.lasing=m;
   }
   if(LaserWillDo(m,time))continue;
   // Its own laser is free and the missile is not yet in reach: wait for it.
   if(d.shots>0&&d.lasing==null&&time>4)continue;
   if(!d.ew&&!d.evade&&time<25){
    d.evade=m;d.openingSince=0;d.recovering=false;
    if(d.target){d.target=null;d.aircraft.weaponManager?.ClearTargetList();}
    d.pending=false;
    Say("Drone "+(d.number+1)+" evading");
   }
  }
 }
 void Evade(Drone d,Pilot pilot){
  if(pilot.currentState!=d.state){pilot.SetPrimaryTarget(null);pilot.SwitchState(d.state);}
  var body=d.aircraft.CockpitRB();
  // Turn side-on to the missile and get down among the terrain.
  var away=d.evade?body.position-d.evade.transform.position:body.linearVelocity;
  var beam=Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(away,Vector3.up)).normalized;
  if(Vector3.Dot(beam,body.linearVelocity)<0)beam=-beam;
  var want=beam*260+Vector3.down*120;
  Drive(d,body,want,150,25,8,Vector3.up,1);
 }
 // Jam first, then laser, and a body block only for what neither will stop in time.
 void Assign(){
  foreach(var d in drones){
   d.channels=0;
   if(!Incoming(d.block)){d.block=null;d.hasRelative=false;}
   if(!Ours(d.lasing)||d.shots<=0)StopBeam(d);
  }
  var threats=new List<Missile>();
  float reach=Mathf.Max(6000,jamRange);
  foreach(var unit in UnitRegistry.allUnits){
   var m=unit as Missile;
   if(Incoming(m)&&(m.transform.position-jet.transform.position).sqrMagnitude<reach*reach)threats.Add(m);
  }
  threats.Sort((x,y)=>TimeToHit(x).CompareTo(TimeToHit(y)));
  foreach(var m in threats){
   float time=TimeToHit(m);
   bool jamWillDo=TryJam(m,time);
   if(!m||m.disabled)continue;
   if(!jamWillDo&&!drones.Exists(d=>d.lasing==m)){
    var free=drones.Find(d=>d.lasing==null&&d.block==null&&d.shots>0&&Near(d,m,2500));
    if(free!=null)free.lasing=m;
   }
   bool laserWillDo=LaserWillDo(m,time);
   if(time<6&&!jamWillDo&&!laserWillDo)Sacrifice(m,time);
  }
  foreach(var d in drones)Defend(d);
  JamRadars();
 }
 // Where a drone must be to stand between the missile and the jet: the nearest
 // point on that line, never right against the jet.
 Vector3 BlockPoint(Drone d,Missile m){
  var here=jet.transform.position;
  var line=m.transform.position-here;
  float length=line.magnitude;
  if(length<1)return here;
  var dir=line/length;
  float along=Vector3.Dot(d.aircraft.transform.position-here,dir);
  return here+dir*Mathf.Clamp(along,Mathf.Min(60,length),Mathf.Min(500,length));
 }
 float ReachTime(Drone d,Missile m)=>Vector3.Distance(d.aircraft.transform.position,BlockPoint(d,m))/220+.4f;
 // Sends the best placed drone. Order of spending: strike drones with nothing left,
 // then other strike drones, and a jammer only if no strike drone can get there.
 void Sacrifice(Missile m,float time){
  var current=drones.Find(d=>d.block==m);
  if(current!=null&&ReachTime(current,m)<time+.5f)return;
  Drone best=null;float bestCost=float.MaxValue;
  foreach(var d in drones){
   var p=PilotOf(d);
   if(d.block||p==null||p.currentState==null)continue;
   float reach=ReachTime(d,m);
   if(reach>time)continue;
   float cost=reach+(d.ew?1000:Ammo(d)>0||d.shots>0?100:0);
   if(cost<bestCost){best=d;bestCost=cost;}
  }
  if(best==null)return;
  if(current!=null){current.block=null;current.hasRelative=false;}
  best.block=m;best.hasRelative=false;best.evade=null;best.target=null;best.recovering=false;best.pending=false;best.joined=false;
  StopBeam(best);
  Say("Drone "+(best.number+1)+" shielding");
 }
 void Jam(Drone d,Unit target){
  var jam=new Unit.JamEventArgs();
  jam.jamAmount=jamStrength;
  jam.jammingUnit=d.aircraft;
  target.Jam(jam);
 }
 // Spare channels go to enemy radars: first whatever you or the strike drones are
 // attacking, then the radars nearest to you.
 void JamRadars(){
  if(!drones.Exists(d=>d.ew))return;
  if(Time.time>=nextRadarScan){
   nextRadarScan=Time.time+.5f;
   radars.Clear();
   var first=new HashSet<Unit>();
   var list=jet.weaponManager?jet.weaponManager.GetTargetList():null;
   if(list!=null)foreach(var u in list)if(u)first.Add(u);
   foreach(var d in drones){if(d.target)first.Add(d.target);foreach(var u in d.orders)first.Add(u);}
   var here=jet.transform.position;
   foreach(var unit in UnitRegistry.allUnits)
    if(unit&&unit.radar&&Hostile(unit)&&(unit.transform.position-here).sqrMagnitude<radarJamRange*radarJamRange)radars.Add(unit);
   radars.Sort((x,y)=>first.Contains(x)!=first.Contains(y)?(first.Contains(x)?-1:1):
    (x.transform.position-here).sqrMagnitude.CompareTo((y.transform.position-here).sqrMagnitude));
  }
  int next=0;
  foreach(var d in drones){
   if(!d.ew)continue;
   while(d.channels<Channels&&next<radars.Count){
    var radar=radars[next++];
    if(!radar||radar.disabled)continue;
    d.channels++;
    Jam(d,radar);
   }
  }
 }
 static bool Near(Drone d,Missile m,float range)=>(m.transform.position-d.aircraft.transform.position).sqrMagnitude<range*range;
 void StopBeam(Drone d){d.lasing=null;if(d.beam)d.beam.enabled=false;}
 static void Kill(Missile m,Aircraft owner)=>m.TakeDamage(0,1e9f,1,1e9f,0,owner.persistentID);

 void Fly(Drone d){
  var a=d.aircraft;
  var pilot=PilotOf(d);
  if(pilot==null||pilot.currentState==null)return; // the game is still setting it up
  if(d.collisionPasses<3&&Time.time>=d.nextCollision){Ignore(d);d.collisionPasses++;d.nextCollision=Time.time+1;}
  Laser(d);
  if(d.evade&&!d.block){Evade(d,pilot);return;}
  if(d.target&&!d.block){
   // Take the drone back when the combat AI is done with the target.
   bool over=d.target.disabled||Ammo(d)<=0||Time.time-d.attackStarted>180||
    (a.transform.position-jet.transform.position).sqrMagnitude>leash*leash;
   if(!over&&Recover(d,pilot))return;
   if(over||pilot.currentState!=Native(pilot)){
    d.target=null;d.recovering=false;d.joined=false;NextOrder(d);
   }else return;
  }
  if(pilot.currentState!=d.state){
   pilot.SetPrimaryTarget(null);
   pilot.SwitchState(d.state);
   if(a.gearState!=LandingGear.GearState.LockedRetracted)a.SetGear(false);
  }
  if(d.orders.Count>0&&!d.block){AttackRun(d,pilot);return;}
  var lead=jet.CockpitRB();
  var body=a.CockpitRB();
  var forward=Vector3.ProjectOnPlane(jet.transform.forward,Vector3.up).normalized;
  var right=Vector3.Cross(Vector3.up,forward);
  // Strike drones sit on each side; EW drones tuck in closest, a little back and higher.
  float side=(d.number/2==0?1:-1)*(d.ew?22:38);
  var slot=jet.transform.position+right*side-forward*(d.ew?28:22)+Vector3.up*(Mathf.Max(3,70-jet.radarAlt)+(d.ew?14:0));
  // Judged level with the ground: over low terrain the drone holds above its slot.
  if(Vector3.ProjectOnPlane(slot-body.position,Vector3.up).sqrMagnitude<60*60)d.joined=true;
  // Closes at a steady rate on the way in, so the join looks flown, not snapped.
  bool distant=(slot-body.position).sqrMagnitude>2000*2000;
  float gain=1.2f,limit=d.joined?150:distant?180:90,accel=d.joined?120:60;
  if(d.ew&&d.joined){gain=2;limit=220;accel=220;} // holds on through hard turns
  if(d.block){
   slot=BlockPoint(d,d.block);
   gain=6;limit=250;accel=600;
  }
  var want=lead.linearVelocity+Vector3.ClampMagnitude((slot-body.position)*gain,limit);
  // The sacrifice keeps its freedom to go low, looking only just ahead.
  // Jammers may follow you lower than the strike drones do.
  Drive(d,body,want,accel,d.block?10:d.ew?Mathf.Min(minHeight,40):minHeight,d.block?1:d.ew?5:8,d.block?Vector3.up:jet.transform.up,.8f);
  if(d.block)Shield(d);
 }
 // Every part gets the same rigid motion, so no joint is strained.
 static void Steer(Aircraft a,Rigidbody body,Vector3 velocity,Vector3 up){
  var spin=Vector3.zero;
  if(velocity.sqrMagnitude>100){
   float angle;Vector3 axis;
   (Quaternion.LookRotation(velocity,up)*Quaternion.Inverse(body.rotation)).ToAngleAxis(out angle,out axis);
   if(angle>180)angle-=360;
   if(Mathf.Abs(angle)>.5f)spin=axis.normalized*Mathf.Clamp(angle*Mathf.Deg2Rad*4,-4,4);
  }
  var bodies=new HashSet<Rigidbody>{body};
  if(a.partLookup!=null)foreach(UnitPart p in a.partLookup)if(p&&!p.IsDetached()&&p.rb)bodies.Add(p.rb);
  var centre=body.worldCenterOfMass;
  foreach(var b in bodies){
   if(b.isKinematic)continue;
   b.linearVelocity=velocity+Vector3.Cross(spin,b.worldCenterOfMass-centre);
   b.angularVelocity=spin;
  }
 }
 // Closest approach over the last step: a missile can cross 20 m between frames.
 void Shield(Drone d){
  var relative=d.block.transform.position-d.aircraft.transform.position;
  var from=d.hasRelative?d.lastRelative:relative;
  var step=relative-from;
  float t=step.sqrMagnitude>.01f?Mathf.Clamp01(-Vector3.Dot(from,step)/step.sqrMagnitude):1;
  d.lastRelative=relative;d.hasRelative=true;
  if((from+step*t).magnitude>interceptRadius)return;
  Kill(d.block,jet);
  d.block=null;
  d.aircraft.DisableUnit();
  Say("Drone took the hit for you");
 }
 void Laser(Drone d){
  if(d.lasing==null)return;
  if(!Ours(d.lasing)||!Near(d,d.lasing,2500)){StopBeam(d);return;}
  if(!d.beam){
   if(!beamMaterial)beamMaterial=new Material(Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/Unlit"));
   d.beam=new GameObject("Vector drone laser").AddComponent<LineRenderer>();
   d.beam.useWorldSpace=true;d.beam.positionCount=2;d.beam.widthMultiplier=.25f;
   d.beam.material=beamMaterial;d.beam.startColor=d.beam.endColor=new Color(1,.25f,.15f,.9f);
  }
  d.beam.enabled=true;
  d.beam.SetPosition(0,d.aircraft.transform.position);
  d.beam.SetPosition(1,d.lasing.transform.position);
  float done;heat.TryGetValue(d.lasing,out done);
  done+=Time.fixedDeltaTime;heat[d.lasing]=done;
  if(done<1.5f)return;
  Kill(d.lasing,jet);
  heat.Remove(d.lasing);d.shots--;
  Say("Drone shot down a missile ("+d.shots+" shots left)");
  StopBeam(d);
 }
}
 // Found by name from the aircraft mod, which is built separately.
 public static class Link {
  public static object[][] Flight()=>Plugin.self?Plugin.self.Rows():new object[0][];
  public static int Left()=>Plugin.self?Plugin.self.Ready():0;
  public static void Launch(){if(Plugin.self)Plugin.self.Press(false);}
  public static void Attack(){if(Plugin.self)Plugin.self.Press(true);}
 }
}
