using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using BepInEx;
using HarmonyLib;
using LogSource=BepInEx.Logging.ManualLogSource;

namespace Vector2080 {
[BepInPlugin("vector2080.fs12","Vector 2080","0.98.34")]
public class Plugin:BaseUnityPlugin {
 internal static LogSource log;
 const string Key="F35A_Vector2080";
 static GameObject storage;
 static GameObject model;
 static AircraftDefinition vector,fs12;
 static int added;
 internal static bool Verbose;
 internal static LogSource trace; // detail lines; null (and not even built) unless VerboseLog is on
 void Awake(){
  log=Logger;
  if(Config.Bind("Fixes","WeaponAttachGuard",true,"Stops one failing weapon from leaving an AI aircraft half spawned, which floods the game with errors.").Value)SpawnGuard.Start();
  Verbose=Config.Bind("Diagnostics","VerboseLog",false,"Writes detailed setup and flight lines to LogOutput.log. Slower; only for reporting a fault.").Value;
  if(Verbose)trace=Logger;
  // Always on: without it a flood cannot be traced to the mod that raises it.
  ErrorWatch.Start();
  if(Config.Bind("Fixes","AiTargetingGuard",true,"Rests AI missile targeting for 5 s after it fails, to stop error floods.").Value)AiGuard.Targeting();
  if(Config.Bind("Fixes","QuietSubmarinePack",true,"Holds the Submarine Pack's director until units exist, to stop a menu error flood.").Value)AiGuard.Submarines();
  Driver.EwKey=Config.Bind("ASQ-239","ModeKey",KeyCode.Slash,"Cycles electronic warfare: off, auto, max.").Value;
  Driver.EwRange=Mathf.Max(1,Config.Bind("ASQ-239 Block 4","RangeKm",120f,"Furthest radar or missile jammed, km.").Value)*1000;
  Driver.EwStrength=Mathf.Clamp(Config.Bind("ASQ-239 Block 4","Strength",1.5f,"Jamming strength. 1 is full strength at close range.").Value,0f,3f);
  Driver.EwNoise=Mathf.Clamp(Config.Bind("ASQ-239 Block 4","SelfNoise",12f,"Protective noise on the aircraft while jamming, game ECM units.").Value,0f,30f);
  Driver.EwPower=Mathf.Clamp(Config.Bind("ASQ-239 Block 4","PowerPerChannel",.75f,"Capacitor draw for each target being jammed.").Value,0f,50f);
  Bay.maxLength=Config.Bind("Internal bay","MaxLength",8f,"Longest weapon rack allowed in the bay, metres. Restart to apply.").Value;
  Bay.maxWidth=Config.Bind("Internal bay","MaxWidth",2.4f,"Widest weapon rack allowed, metres.").Value;
  Bay.maxHeight=Config.Bind("Internal bay","MaxHeight",1.6f,"Tallest weapon rack allowed, metres.").Value;
  Bay.split=Config.Bind("Internal bay","SplitBays",true,"Add separate left and right bay slots next to the combined one.").Value;
  Driver.CanopySeconds=Mathf.Max(.5f,Config.Bind("Animation","CanopySeconds",3.5f,"Time for the canopy to open or close.").Value);
  Driver.MuzzlePoint=new Vector3(
   Config.Bind("Gun port 25mm","X",-1.42f,"Muzzle left and right, metres. Negative is left. Restart to apply.").Value,
   Config.Bind("Gun port 25mm","Y",.265f,"Muzzle height, metres.").Value,
   Config.Bind("Gun port 25mm","BulletZ",3.72f,"Where rounds start along the nose, metres. Pushed further forward if our own airframe is in the way.").Value);
  Driver.FlashPoint=new Vector3(
   Config.Bind("Gun port flash","X",-1.45f,"Muzzle flash left and right, metres. Negative is left.").Value,
   Config.Bind("Gun port flash","Y",.29f,"Muzzle flash height, metres.").Value,
   Config.Bind("Gun port flash","Z",3.75f,"Muzzle flash front to back, metres. Higher is further forward.").Value);
  Driver.VaporG=Config.Bind("Wing vapor","StartG",3.5f,"Load in g where vapor starts to form. Lower shows it more often.").Value;
  Driver.VaporAoa=Config.Bind("Wing vapor","StartAoA",10f,"Angle of attack in degrees where vapor starts to form.").Value;
  Driver.VaporHeight=Config.Bind("Wing vapor","Height",.22f,"Height above the aircraft's centre, metres.").Value;
  Driver.ConeOn=Config.Bind("Sonic boom","VaporCone",true,"Vapor cone around the jet near Mach 1.").Value;
  Driver.GameCone=Config.Bind("Sonic boom","UseGameCone",true,"Use the game's own Mach cone where the donor aircraft has one.").Value;
  Driver.ConeStrength=Config.Bind("Sonic boom","ConeStrength",1f,"How dense the cone is, 0 to 2.").Value;
  Driver.BoomOn=Config.Bind("Sonic boom","Sound",true,"Boom heard when a supersonic F-35's shock passes the camera. Turn off if it doubles the game's own.").Value;
  Driver.BoomVolume=Config.Bind("Sonic boom","Volume",.8f,"0 to 1.").Value;
  Driver.HookKey=Config.Bind("Tail hook","ToggleKey",KeyCode.L,"Lowers and raises the arresting hook.").Value;
  Driver.HookPivot=new Vector3(0,
   Config.Bind("Tail hook","Height",-1f,"Height of the arresting hook hinge, metres. Lower catches wires more easily. Restart to apply.").Value,
   Config.Bind("Tail hook","Along",-2.45f,"Hinge position along the fuselage, metres. More negative is further aft. Restart to apply.").Value);
  Driver.DasKey=Config.Bind("DAS","ToggleKey",KeyCode.RightBracket,"Cycles the look-through view in cockpit view: off, night vision, thermal.").Value;
  Driver.DasThermalSize=Config.Bind("DAS","ThermalSize",.6f,"Side of the look-through window, as a share of screen height.").Value;
  Driver.DasPixelSide=Config.Bind("DAS","PictureSize",0,"Look-through picture size in pixels, up to 1080. 0 matches the screen. Lower is faster.").Value;
  Driver.DasRate=Config.Bind("DAS","PictureRate",60f,"Look-through pictures per second, up to 120. Lower is faster.").Value;
  Driver.DasPaletteKey=Config.Bind("DAS","PaletteKey",KeyCode.Quote,"Thermal: white hot, black hot, ironbow.").Value;
  Driver.DasZoomKey=Config.Bind("DAS keys","ZoomKey",KeyCode.Equals,"Zoom x1, x2, x4.").Value;
  Driver.DasSizeKey=Config.Bind("DAS keys","SizeKey",KeyCode.Minus,"Normal or large window.").Value;
  Driver.DasMarkKey=Config.Bind("DAS keys","TargetBoxKey",KeyCode.Alpha0,"NATO target symbols on and off.").Value;
  Driver.DasNightGain=Config.Bind("DAS","NightGain",3f,"Night vision amplification, in stops.").Value;
  Driver.StatusArt=Config.Bind("HUD","F35DamageDiagram",true,"Shows an F-35A in place of the FS-12 in the damage display.").Value;
  Driver.HudFontName=Config.Bind("HUD","HelmetFont","Bahnschrift","Windows font for threat and DIRCM helmet symbols.").Value;
  Driver.DircmKey=Config.Bind("DIRCM","ToggleKey",KeyCode.Backslash,"Switches the laser defence on and off.").Value;
  Driver.DircmModeKey=Config.Bind("DIRCM","ModeKey",KeyCode.Home,"Switches between automatic and manual targeting.").Value;
  Driver.DircmEngageKey=Config.Bind("DIRCM","EngageKey",KeyCode.End,"Manual mode: starts and stops the laser on your selected target.").Value;
  Driver.DircmBurn=Mathf.Max(0,Config.Bind("DIRCM","UnitBurnDamage",5f,"Manual mode: fire damage per quarter second on aircraft, vehicles and ships.").Value);
  Driver.DircmRange=Config.Bind("DIRCM","EngageRange",5000f,"Engagement range, metres.").Value;
  Driver.DircmSeconds=Config.Bind("DIRCM","SecondsToKill",2f,"Beam time needed to destroy a missile at full power.").Value;
  Driver.DircmDrain=Mathf.Clamp(Config.Bind("DIRCM","CapacitorUse",.01f,"Capacitor draw as a fraction of a normal game laser.").Value,0f,1f);
  Driver.ThrustScale=Mathf.Clamp(Config.Bind("Engine","F135ThrustAtFullFuel",1.045f,"Thrust compared with the donor. 1.045 gives about 1.30 thrust to weight with full fuel and no weapons. Restart to apply.").Value,.5f,3f);
  Driver.FuelScale=Mathf.Clamp(Config.Bind("Engine","FuelBurnMultiplier",.5f,"Fuel burn compared with the donor: 0.5 is half. Restart to apply.").Value,.1f,2f);
  Driver.GroundKm=Mathf.Clamp(Config.Bind("Radar","GroundDetectionKm",35f,"Range at which hostile ground vehicles and buildings in line of sight are detected, km. 0 turns it off.").Value,0,100);
  Driver.RadarKm=Config.Bind("Radar","DetectionKm",150f,"APG-85 detection distance against the reference target, km. Restart to apply.").Value;
  Driver.RadarReferenceRcs=Mathf.Max(.0001f,Config.Bind("Radar","ReferenceRCS",.01f,"Radar cross-section of the reference target, game units.").Value);
  Driver.ThreatKey=Config.Bind("Threat overlay","ToggleKey",KeyCode.LeftBracket,"Switches the helmet missile overlay on and off.").Value;
  Driver.ThreatRange=Config.Bind("Threat overlay","RangeKm",40f,"Furthest incoming missile shown, km.").Value*1000;
  Driver.UseLod=Config.Bind("Performance","Lod",true,"Simpler models for distant F-35s.").Value;
  Driver.LodMid=Config.Bind("Performance","LodMidDistance",80f,"Metres before the medium model.").Value;
  Driver.LodFar=Config.Bind("Performance","LodFarDistance",350f,"Metres before the simplest model.").Value;
  Driver.OwnAirframe=Config.Bind("Damage","OwnAirframe",true,"F-35 skin breaks away with the game's parts. False uses the earlier model.").Value;
  Driver.GearBreakage=Config.Bind("Damage","GearBreakaway",true,"Gear legs drop off when the game breaks them.").Value;
  Driver.Disintegrate=Config.Bind("Damage","Disintegrate",true,"Broken parts explode and shatter when they hit the ground.").Value;
  Driver.AutoFlareKey=Config.Bind("Auto flares","ToggleKey",KeyCode.Semicolon,"Switches automatic flares on and off.").Value;
  Driver.AutoFlareRange=Config.Bind("Auto flares","Range",5000f,"Infrared missile distance that starts release, metres.").Value;
  Driver.AutoFlareInterval=Mathf.Max(.1f,Config.Bind("Auto flares","Interval",.5f,"Base burst spacing in seconds; bursts are spaced 3x (far), 2.4x (mid) and 2x (close) this.").Value);
  Driver.IrStealthOn=Config.Bind("Auto flares","IrStealth",true,"Drop out of afterburner and cool the heat signature while an infrared missile closes.").Value;
  Driver.BeamScale=Mathf.Clamp(Config.Bind("DIRCM","BeamWidth",.6f,"Beam thickness compared with 0.11.").Value,.1f,2f);
  Driver.HeatHazeOn=Config.Bind("Effects","HeatHaze",true,"Refracting exhaust heat haze.").Value;
  Driver.HeatHazeStrength=Config.Bind("Effects","HeatHazeStrength",1f,"How strongly the haze bends the picture, 0 to 3. Restart to apply.").Value;
  Driver.BurnerLightOn=Config.Bind("Effects","AfterburnerLight",true,"Afterburner light on the tail and ground.").Value;
  Driver.Fragments=Config.Bind("Damage","Fragments",true,"Torn metal thrown off by hits and breaks.").Value;
  Driver.DamageWounds=Config.Bind("Damage","Wounds",true,"Torn paint and impact wounds.").Value;
  Driver.CannonPierce=Config.Bind("Damage","CannonPierce",30f,"Pierce damage from which a hit counts as cannon rather than light calibre.").Value;
  try{Driver.PatchWounds(new Harmony("vector2080.fs12.wounds"));}catch(Exception e){Logger.LogWarning("Wounds not patched: "+e.Message);}
  Driver.DamageHoles=Config.Bind("Damage","Holes",true,"Show torn holes on damaged wings and tail.").Value;
  Driver.HoleSize=Config.Bind("Damage","HoleSize",1f,"Size of torn holes. 1 = normal.").Value;
  Driver.Survivability=Mathf.Clamp(Config.Bind("Damage","Survivability",1f,"How much punishment the airframe takes. 1 = normal, 2 = twice as tough, 0.25 to 4.").Value,.25f,4f);
  Driver.DamageSurfaces=Config.Bind("Damage","SurfaceJam",true,"Badly damaged control surfaces stop moving (visual only).").Value;
  Driver.DamageSystems=Config.Bind("Damage","SystemFailures",true,"Damage lowers thrust, radar range, DIRCM and helmet overlay.").Value;
  Driver.LeakRate=Mathf.Clamp(Config.Bind("Damage","FuelLeakRate",1f,"Fuel lost from damaged sections. 1 = normal, 0 = off.").Value,0,5);
  Driver.AoaLimit=Config.Bind("Flight","AoaLimit",25f,"Highest angle of attack in degrees the stick can pull to. 0 turns the limiter off.").Value;
  Driver.DamageHydraulics=Config.Bind("Damage","HydraulicDamage",true,"Damage weakens pitch, roll and yaw response.").Value;
  Driver.DamageRcsScale=Mathf.Clamp(Config.Bind("Damage","DamageRCS",1f,"Radar cross-section added by damage. 1 = normal, 0 = off.").Value,0,5);
  Driver.PcdEnabled=Config.Bind("PCD","Enabled",true,"F-35 panoramic cockpit display. False keeps the FS-12 screen.").Value;
  Driver.PcdFontName=Config.Bind("PCD","Font","Consolas","Installed Windows font for the cockpit displays.").Value;
  Driver.PcdBootEnabled=Config.Bind("PCD","StartupAnimation",true,"Play the display startup sequence on spawn. Click it to skip.").Value;
  Driver.PcdCursorKey=Config.Bind("PCD","CursorKey",KeyCode.RightControl,"Hold to point at the display, left click to press.").Value;
  Driver.TouchSounds=Config.Bind("PCD","TouchSound",true,"Tap sound when a key on the display is pressed.").Value;
  Driver.PcdStretch=Config.Bind("PCD","FillScreen",true,"Fill the whole screen. False keeps the layout's proportions.").Value;
  Driver.PcdMetric=Config.Bind("PCD","Metric",false,"Show km/h and metres instead of knots and feet.").Value;
  storage=new GameObject("Vector template storage");
  storage.SetActive(false); DontDestroyOnLoad(storage);
  var h=new Harmony("vector2080.fs12");
  try{h.Patch(AccessTools.Method(typeof(Unit),"RegisterHit"),postfix:new HarmonyMethod(typeof(Driver),"AfterRegisterHit"));}catch(Exception e){log.LogWarning("Hit position not patched: "+e.Message);}
  try{h.Patch(AccessTools.Method("DamageEffects:FragTrace"),prefix:new HarmonyMethod(typeof(Driver),"BeforeFrag"));}catch(Exception e){log.LogWarning("Fragment position not patched: "+e.Message);}
  try{h.Patch(AccessTools.Method(AccessTools.Inner(typeof(NavLights),"NavLight"),"Toggle"),prefix:new HarmonyMethod(typeof(NavFix),"Before"));}catch(Exception e){log.LogWarning("Nav light fix not patched: "+e.Message);}
  try{h.Patch(AccessTools.Method(typeof(HardpointSet),"BlockedByOtherHardpoint"),prefix:new HarmonyMethod(typeof(Bay),"BeforeBlockCheck"));}catch(Exception e){log.LogWarning("Block check not patched: "+e.Message);}
  foreach(var method in new[]{"GetAvailableAircraft","CanSpawnAircraft"})
   h.Patch(AccessTools.Method(typeof(Hangar),method),prefix:new HarmonyMethod(typeof(Plugin),"EnsureHangar"));
  h.Patch(AccessTools.Method(typeof(AircraftSelectionMenu),"Refresh"),postfix:new HarmonyMethod(typeof(Plugin),"ReportSelection"));
  h.Patch(AccessTools.Method(typeof(Encyclopedia),"AfterLoad",Type.EmptyTypes),prefix:new HarmonyMethod(typeof(Plugin),"Register"));
  h.Patch(AccessTools.Method(typeof(AircraftSelectionMenu),"UpdateReadouts"),prefix:new HarmonyMethod(typeof(Plugin),"PreviewSignature")); log.LogInfo("Waiting for FS-12");
  try{h.Patch(AccessTools.Method(typeof(AircraftSelectionMenu),"SpawnPreview"),postfix:new HarmonyMethod(typeof(Plugin),"MarkPreview"));}catch(Exception e){log.LogError(e);}
  try{h.Patch(AccessTools.Method(typeof(Gun),"FixedUpdate"),finalizer:new HarmonyMethod(typeof(Plugin),"GunFailed"));}catch(Exception e){log.LogWarning(e);}
  try{h.Patch(AccessTools.Method(typeof(Gun),"SpawnBullet"),prefix:new HarmonyMethod(typeof(Plugin),"Shot"));}catch(Exception e){log.LogWarning(e);}
  try{Driver.PatchRounds(h);}catch(Exception e){log.LogWarning("Gun rounds not patched: "+e.Message);}
  try{h.Patch(AccessTools.Method(typeof(WeaponStation),"UpdateLastFired"),postfix:new HarmonyMethod(typeof(Plugin),"StationFired"));}catch(Exception e){log.LogWarning(e);}
 }
 static void PreviewSignature(Aircraft ___previewAircraft){Driver.Signature(___previewAircraft);} static void MarkPreview(Aircraft ___previewAircraft){
  if(!___previewAircraft)return;
  var driver=___previewAircraft.GetComponent<Driver>();
  if(driver)driver.preview=true;
 }
 static bool Is(AircraftDefinition d,string name,string code)=>(d.unitName??"").Contains(name)||(d.code??"").Contains(code);
 static void EnsureHangar(ref AircraftDefinition[] ___availableAircraft){
  // Picks up weapons that other mods add after the game has loaded.
  try{Bay.Refill();}catch(Exception e){log.LogWarning(e);}
  if(!vector||!fs12||___availableAircraft==null)return;
  bool compatible=false;
  foreach(var entry in ___availableAircraft){
   if(!entry)continue;
   if(entry==vector||entry.jsonKey==Key)return;
   if(entry==fs12||entry.jsonKey=="Fighter1")compatible=true;
   // T/A-30 Compass: revetments, hangars, shelters and the Hyperion carrier.
   else if(Is(entry,"Compass","T/A-30"))compatible=true;
  }
  if(!compatible)return;
  var expanded=new AircraftDefinition[___availableAircraft.Length+1];
  ___availableAircraft.CopyTo(expanded,0);
  expanded[expanded.Length-1]=vector;
  ___availableAircraft=expanded;
  if(++added==1)trace?.LogInfo("Vector added to its first hangar");
 }
 static string selection;
 static void ReportSelection(List<AircraftDefinition> ___aircraftSelection){
  if(!vector||___aircraftSelection==null)return;
  var text="Selection: FS-12="+___aircraftSelection.Contains(fs12)+" Vector="+___aircraftSelection.Contains(vector);
  // The menu refreshes often: only a changed answer is logged.
  if(text!=selection){selection=text;trace?.LogInfo(text+" hangars updated="+added);}
 }
 // A gun whose update throws does so every physics step. The error is dropped
 // (that update had already stopped) and the gun is named once.
 static readonly System.Collections.Generic.HashSet<string> badGuns=new System.Collections.Generic.HashSet<string>();
 static System.Exception GunFailed(Gun __instance,System.Exception __exception){
  if(__exception==null)return null;
  if(!(__exception is System.NullReferenceException))return __exception;
  var owner=__instance?__instance.attachedUnit:null;
  var key=__instance?__instance.name+" on "+(owner?owner.name:__instance.transform.root.name):"destroyed gun";
  if(badGuns.Count<20&&badGuns.Add(key))log.LogWarning("Gun update failing: "+key+(owner&&owner.GetComponent<Driver>()?" (F-35)":" (not an F-35)")+"\n"+__exception);
  return null;
 }
 static void Shot(Gun __instance){
  var owner=__instance.attachedUnit;
  var d=owner?owner.GetComponent<Driver>():__instance.GetComponentInParent<Driver>();
  if(d){d.OpenPort();try{d.AlignGun(__instance);}catch(Exception e){log.LogWarning(e);}}
 }
 static void StationFired(WeaponStation __instance){
  if(!__instance.OwnerUnit||__instance.Weapons==null)return;
  var d=__instance.OwnerUnit.GetComponent<Driver>();
  if(!d)return;
  foreach(var w in __instance.Weapons)if(w is Gun){d.OpenPort();break;}
 }
 // Rank 4 and a price of 90 million (the game counts in millions). Fields are
 // reached by name, and the donor's value is logged.
 static void Balance(AircraftDefinition def,AircraftDefinition donor){
  bool rank=false,price=false;
  foreach(var pair in new[]{new object[]{def,donor},new object[]{def.aircraftParameters,donor.aircraftParameters}}){
   foreach(var n in new[]{"rankRequired","requiredRank","minRank","rank"}){
    var f=rank?null:HarmonyLib.AccessTools.Field(pair[0].GetType(),n);
    if(f==null||f.FieldType!=typeof(int))continue;
    f.SetValue(pair[0],4);rank=true;
    trace?.LogInfo("Balance: "+f.Name+" "+f.GetValue(pair[1])+" -> 4");
   }
   foreach(var n in new[]{"value","cost","price"}){
    var f=price?null:HarmonyLib.AccessTools.Field(pair[0].GetType(),n);
    if(f==null||f.FieldType!=typeof(float))continue;
    float old=(float)f.GetValue(pair[1]);
    f.SetValue(pair[0],90f);price=true;
    trace?.LogInfo("Balance: "+f.Name+" "+old+" -> 90");
   }
  }
  if(!rank)log.LogWarning("Balance: rank field not found, rank unchanged");
  if(!price)log.LogWarning("Balance: price field not found, price unchanged");
 }
 static void Register(Encyclopedia __instance){
  try{
   var list=__instance.aircraft;
   if(list==null)return;
   var donor=list.FirstOrDefault(x=>x&&x.jsonKey=="Fighter1")??list.FirstOrDefault(x=>x&&(x.name=="FS-12"||x.jsonKey=="FS-12"||x.code=="FS-12"));
   if(!donor||!donor.unitPrefab){ log.LogWarning("No FS-12 prefab in aircraft list");return;}
   fs12=donor;
   vector=list.FirstOrDefault(x=>x&&x.jsonKey==Key);
   if(vector)return;
   var def=Instantiate(donor);
   def.name=def.jsonKey=Key;def.radarSize=.0010f;def.unitName="F-35A";def.code="F-35A";
   def.aircraftParameters=Instantiate(donor.aircraftParameters);
   def.aircraftParameters.aircraftName=def.unitName;
   try{Balance(def,donor);}catch(Exception error){log.LogWarning(error);}
   try{AggressorLivery.AddOption(def.aircraftParameters);}catch(Exception error){log.LogWarning(error);}
   def.ShowInEncyclopedia=true;
   try{Identity.Apply(def);}catch(Exception error){log.LogWarning(error);}
   var go=Instantiate(donor.unitPrefab,storage.transform,false);
   def.unitPrefab=go;go.name=Key;
   var ac=go.GetComponent<Aircraft>();
   if(!ac||ac==donor.unitPrefab.GetComponent<Aircraft>())throw new Exception("Aircraft clone invalid");
   ((Unit)ac).definition=def; Driver.ConfigurePrefab(go);
   try{OwnNetworkHash(go);}catch(Exception error){log.LogWarning(error);}
   if(!model)model=ReadModel();
   var driver=go.AddComponent<Driver>();go.AddComponent<AggressorLivery>();
   driver.original=go.GetComponentsInChildren<Renderer>(true).Where(x=>x is MeshRenderer||x is SkinnedMeshRenderer).ToArray();
   try{driver.HookTemplate(ac,list.Where(x=>x&&x.unitPrefab).OrderByDescending(x=>(x.unitName??"").Contains("Ifrit")).Select(x=>x.unitPrefab));}catch(Exception error){log.LogWarning("Hook: "+error);} driver.BindTemplate(ac); try{driver.Designators();}catch(Exception error){log.LogWarning("Designator: "+error);} Driver.GunBook=__instance; try{driver.UpgradeTemplate(ac);}catch(Exception error){log.LogWarning(error);} try{Bay.Expand(ac,__instance);Driver.AddInnerWing(ac);Bay.Pad(def.aircraftParameters,ac);}catch(Exception error){log.LogWarning(error);} try{driver.SwapCannon(ac,__instance,def.aircraftParameters);}catch(Exception error){log.LogWarning("25mm: "+error);} 
   if(Driver.OwnAirframe)try{driver.BuildAirframe(ac,model);}catch(Exception error){log.LogError(error);}
   if(driver.shellParts==null){try{driver.WingTemplate(ac);}catch(Exception error){log.LogWarning(error);} try{driver.TailTemplate(ac);}catch(Exception error){log.LogWarning(error);}}
   go.SetActive(true);
   list.Add(def);
   vector=def;
   log.LogInfo("Registered "+Key+" from "+donor.jsonKey+" alongside original. Count "+list.Count);
  }catch(Exception e){log.LogError(e);}
 }
 // A cloned prefab keeps the FS-12's network hash, and the game refuses the second
 // registration, which also cuts off every prefab it would have registered after.
 static void OwnNetworkHash(GameObject go){
  var type=HarmonyLib.AccessTools.TypeByName("Mirage.NetworkIdentity");
  var identity=type==null?null:go.GetComponent(type);
  var field=type==null?null:HarmonyLib.AccessTools.Field(type,"_prefabHash")??HarmonyLib.AccessTools.Field(type,"PrefabHash");
  if(!identity||field==null){log.LogWarning("Network hash not changed: field not found");return;}
  // The same on every machine, so multiplayer peers agree on it.
  uint hash=2166136261;
  foreach(char c in Key)hash=unchecked((hash^c)*16777619);
  var old=field.GetValue(identity);
  field.SetValue(identity,unchecked((int)hash));
  trace?.LogInfo("Network hash "+old+" -> "+unchecked((int)hash));
 }
 internal static GameObject Visual(Transform t){return Instantiate(model,t,false);}
 static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 static T[] Block<T>(BinaryReader r,int n,int bytes) where T:struct{
  var a=new T[n];var data=r.ReadBytes(checked(bytes*n));
  if(data.Length!=bytes*n)throw new EndOfStreamException();
  var h=System.Runtime.InteropServices.GCHandle.Alloc(a,System.Runtime.InteropServices.GCHandleType.Pinned);
  try{System.Runtime.InteropServices.Marshal.Copy(data,0,h.AddrOfPinnedObject(),data.Length);}finally{h.Free();}
  return a;
 }
 static GameObject ReadModel(){
  var root=new GameObject("Vector exterior");root.transform.SetParent(storage.transform,false);
  var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")??Shader.Find("Universal Render Pipeline/Simple Lit");
  if(!shader)throw new Exception("Missing lit shader");
  using(var r=new BinaryReader(typeof(Plugin).Assembly.GetManifestResourceStream("Airframe"))){
   var mats=new Material[r.ReadInt32()+1];
   for(int i=0;i<mats.Length;i++){
    var m=mats[i]=new Material(shader);
    if(i>0){
     var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
     if(!ImageConversion.LoadImage(tex,r.ReadBytes(r.ReadInt32()),true))throw new Exception("Texture decode");
     m.mainTexture=tex;
    }else m.color=new Color(.32f,.35f,.39f);
    m.SetFloat("_Smoothness",.29f);m.SetFloat("_Cull",0);
   }
   // Materials the Aggressor livery replaces: skin, wingtip rail, wingtip support.
   AggressorLivery.Originals=new[]{mats[1],mats[6],mats[7]};
   var lodData=Lod.Read();
   int count=r.ReadInt32();
   for(int i=0;i<count;i++){
    var g=new GameObject(System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
    g.transform.SetParent(root.transform,false);
    var material=mats[1+r.ReadInt32()];
    int n=r.ReadInt32();
    var mesh=new Mesh{name=g.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    mesh.vertices=Block<Vector3>(r,n,12);mesh.normals=Block<Vector3>(r,n,12);mesh.uv=Block<Vector2>(r,n,8);
    mesh.triangles=Block<int>(r,r.ReadInt32(),4);
    int shape=r.ReadInt32();
    if(shape!=0){
     mesh.AddBlendShapeFrame("Nozzle",100,Block<Vector3>(r,n,12),null,null);
     var sk=g.AddComponent<SkinnedMeshRenderer>();sk.sharedMesh=mesh;sk.sharedMaterial=material;sk.localBounds=mesh.bounds;sk.updateWhenOffscreen=true;
    }else{
     g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=material;
     int[][] levels;
     if(lodData.TryGetValue(g.name,out levels))Lod.Add(g,mesh,Lod.Reduce(mesh,levels[0],g.name+" mid"),Lod.Reduce(mesh,levels[1],g.name+" far"));
    }
    int frames=r.ReadInt32();
    if(frames>0){
     var p=g.AddComponent<Pose>();p.pos=new Vector3[frames];p.rot=new Quaternion[frames];
     for(int j=0;j<frames;j++){p.pos[j]=V(r);p.rot[j]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    }
   }
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new Exception("Invalid mesh archive");
   trace?.LogInfo("Loaded "+count+" exterior meshes");
  }
  return root;
 }
}
public class Pose:MonoBehaviour {
 public Vector3[] pos;public Quaternion[] rot;
 string label;
 public string Label{get{return label??(label=name);}}
 public void Sample(int a,int b,float t){
  // Parts turn around their real hinge. Blending position in a straight line
  // while rotating pulled the canopy about 0.6 m off its arc halfway through.
  t=Mathf.Clamp01(t);
  var turn=rot[b]*Quaternion.Inverse(rot[a]);
  if(turn.w<0)turn=new Quaternion(-turn.x,-turn.y,-turn.z,-turn.w);
  var v=new Vector3(turn.x,turn.y,turn.z);
  float sine=Mathf.Sqrt(v.sqrMagnitude);
  if(sine<.02f){
   transform.localPosition=Vector3.Lerp(pos[a],pos[b],t);
   transform.localRotation=Quaternion.Slerp(rot[a],rot[b],t);
   return;
  }
  var axis=v*(1f/sine);
  var move=pos[b]-turn*pos[a];
  var along=axis*Vector3.Dot(move,axis);
  var across=move-along;
  var pivot=(across+Vector3.Cross(axis,across)*(turn.w/sine))*.5f;
  var q=Quaternion.Slerp(Quaternion.identity,turn,t);
  transform.localPosition=q*pos[a]+pivot-q*pivot+along*t;
  transform.localRotation=q*rot[a];
 }
 public void Range(int start,int end,float t){
  float f=Mathf.Lerp(start,end,t);int a=(int)f;Sample(a,Math.Min(end,a+1),f-a);
 }
}
public partial class Driver:MonoBehaviour {
 public Renderer[] original;
 internal static float CanopySeconds=3.5f;
 float gunUntil,nextFarPose;
 // Full travel one way to the other takes 0.5 s.
 const float SurfaceRate=4;
 // Time for the gear and its doors to fully extend or retract.
 const float GearSeconds=5;
 float surfaceRoll,surfacePitch,surfaceYaw;
 Transform innerDoor,outerDoor,port;
 bool reportedShot;
 internal void OpenPort(){
  gunUntil=Time.time+.48f;
  if(!reportedShot){Plugin.trace?.LogInfo("Cannon discharge received by Vector");reportedShot=true;}
 }
 static void Swing(Transform t,Vector3 pivot,Vector3 axis,float angle){
  if(!t)return;
  var q=Quaternion.AngleAxis(angle,axis.normalized);
  t.localRotation=q;
  t.localPosition=pivot-q*pivot;
 }
 void Doors(){
  float f=Mathf.SmoothStep(0,82,flare);
  Swing(innerDoor,new Vector3(.929f,-.765f,-2.061f),new Vector3(.004f,.119f,-.675f),f);
  Swing(outerDoor,new Vector3(1.388f,-.746f,-2.061f),new Vector3(-.005f,.113f,-.671f),-f);
  Swing(port,new Vector3(-1.342947f,.327487f,3.587249f),new Vector3(-.021397f,.259434f,-.965524f),Mathf.SmoothStep(0,72,gun));
 }
 [NonSerialized] public bool preview;
 bool prepared;
 Renderer[] exterior;
 Aircraft ac; ControlInputs inputs;
 GameObject skin;Renderer[] inside;Pose[] poses;SkinnedMeshRenderer[] shapes;
 BayDoor[] doors;TailHook hook;Canopy canopy;
 float gear,gun,flare,flareUntil,hatch=-1,hookDown;
 static FieldInfo Field<T>(string name)=>AccessTools.Field(typeof(T),name);
 static readonly FieldInfo bay=Field<BayDoor>("openAmount"), lid=Field<Canopy>("openAmount"),tail=Field<TailHook>("deployedAmount"),outFlag=Field<Aircraft>("ejected");
 static float Amount(Component c,FieldInfo f)=>c?(float)f.GetValue(c):0;
 static bool Moved(Pose p,int i)=>p.pos[i].sqrMagnitude>.0000001f||Math.Abs(p.rot[i].w)<.99999f;
 void PreservePylons(){
  var keep=new HashSet<Renderer>();
  var sets=ac.weaponManager?ac.weaponManager.hardpointSets:null;
  if(sets==null)return;
  var options=Field<Hardpoint>("pylonOptions");
  var hinges=new HashSet<BayDoor>(doors);
  foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null)continue;
    if(hp.Pylon)keep.Add(hp.Pylon);
    if(hp.bayDoors!=null)foreach(var door in hp.bayDoors)if(door)hinges.Add(door);
    var choices=options?.GetValue(hp) as Array;
    if(choices==null)continue;
    foreach(var choice in choices){
     if(choice==null)continue;
     var r=AccessTools.Field(choice.GetType(),"renderer")?.GetValue(choice) as Renderer;
     if(r)keep.Add(r);
    }
   }
  }
  doors=hinges.ToArray();
  original=original.Except(keep).ToArray();
  Plugin.trace?.LogInfo("Loadout-controlled pylon renderers: "+keep.Count);
 }
 void PreparePreview(){
  // The selection camera uses the layer assigned by SpawnPreview before Start.
  foreach(var child in skin.GetComponentsInChildren<Transform>(true))child.gameObject.layer=gameObject.layer;
  skin.SetActive(true);
  foreach(var r in exterior){r.enabled=true;r.forceRenderingOff=false;}
  foreach(var r in inside)if(r)r.forceRenderingOff=true;
  gear=1;
  prepared=true;
  Plugin.trace?.LogInfo("Preview exterior active="+skin.activeInHierarchy+" layer="+gameObject.layer+" renderers="+exterior.Length);
 }
 void Start(){
  try{
   ac=GetComponent<Aircraft>();
   MercatorCompat.Register();gameObject.AddComponent<RefuelSkinSync>();
   inputs=(ControlInputs)Field<Aircraft>("controlInputs").GetValue(ac);
   inside=(Renderer[])Field<Aircraft>("cockpitRenderers").GetValue(ac)??new Renderer[0];
   original=original.Except(inside).ToArray();
   doors=boundDoors;hook=boundHook;canopy=boundCanopy;
   try{PatchHook();}catch(Exception e){Plugin.log.LogWarning("Hook: "+e);}
   try{PatchStick();}catch(Exception e){Plugin.log.LogWarning("Stick: "+e);}
   gear=ac.gearDeployed?1:0;
   try{PreservePylons();}catch(Exception e){Plugin.log.LogWarning(e);}
   skin=Plugin.Visual(transform);
   innerDoor=skin.transform.Find("F35_Flare_Inner");
   outerDoor=skin.transform.Find("F35_Flare_Outer");
   port=skin.transform.Find("F35_Door_GunPort");
   Plugin.trace?.LogInfo("Door bindings: flares="+(innerDoor&&outerDoor)+" gun="+(bool)port);
   try{AddFormationLights();}catch(Exception e){Plugin.log.LogWarning("Formation lights: "+e);}
   exterior=skin.GetComponentsInChildren<Renderer>(true);
   poses=skin.GetComponentsInChildren<Pose>(true);shapes=skin.GetComponentsInChildren<SkinnedMeshRenderer>(true);
   // Each step stands alone: one that fails on an unusual spawn (the mission editor,
   // say) is named in the log and the jet still appears as an F-35.
   Step("burners",()=>Burners()); Step("instruments",()=>Instruments()); Step("wheels",()=>FitWheels()); Step("hinges",()=>FitHinges());
   Step("details",()=>SetupDetails()); Step("pilot",()=>BuildPilot()); Step("stations",()=>FitStations()); Step("detail levels",()=>SetupLod());
   Step("engine drop",()=>{if(!preview)PrepareEngine();}); Step("skin",()=>AttachSkin()); Step("tail colliders",()=>TailColliders()); Step("damage zones",()=>BindZones()); Step("debris",()=>ArmDebris());
   Step("tail controls",()=>{if(!preview)WatchTail();}); Step("eject",()=>ac.onEject+=EjectVisuals); Step("signature",()=>Signature(ac)); Step("DIRCM",()=>DircmStart()); Step("EW",()=>EwStart());
   Plugin.trace?.LogInfo("Vector spawned. Tracks "+poses.Length+" donor renderers "+original.Length+" bays "+doors.Length);
  }catch(Exception e){Fail(e);}
 }
 static int stepsFailed;
 void Step(string name,Action work){
  try{work();}catch(Exception e){if(stepsFailed++<20)Plugin.log.LogWarning("Spawn step "+name+": "+e);}
 }
 // A failing effect or system is retried twice, then the extras stop for this jet.
 // The airframe stays drawn, and the log gets three lines at most.
 int extraFailures;
 void ExtrasFailed(Exception e){
  Plugin.log.LogWarning("Vector system error "+(++extraFailures)+" of 3: "+e);
  if(extraFailures<3)return;
  PcdHide();DasEnd();HeatEnd();StatusClear();threatView=false;
 }
 void Fail(Exception e){
  Plugin.log.LogError(e);PcdHide();DasEnd();HeatEnd();StatusClear();threatView=false;enabled=false;if(skin)skin.SetActive(false);
  if(original!=null)foreach(var r in original)if(r)r.forceRenderingOff=false;
  if(eye)eye.localPosition=initialEye; if(source)source.forceRenderingOff=false; if(inside!=null)foreach(var r in inside)if(r)r.forceRenderingOff=false;
 }
 void LateUpdate(){
  try{
   foreach(var r in original)if(r)r.forceRenderingOff=true;
   if(preview&&!prepared)PreparePreview();
   bool internalView=!preview&&GameManager.IsLocalAircraft(ac)&&inside.Any(x=>x&&x.enabled&&x.gameObject.activeInHierarchy)&&CameraAtSeat();
   View(internalView);
   ShowPilot(internalView);
   ShowStations();
   try{PodPaint();}catch(Exception e){nextPodPaint=float.MaxValue;Plugin.log.LogWarning("Pod paint: "+e);}
   float dt=Time.deltaTime;
   gear=preview?1:Mathf.MoveTowards(gear,ac.gearDeployed?1:0,dt/GearSeconds);
   if(ac.countermeasureTrigger)flareUntil=Time.time+.45f;
   flare=Mathf.MoveTowards(flare,Time.time<flareUntil?1:0,dt*8);
   gun=Time.time<gunUntil?1:Mathf.MoveTowards(gun,0,dt*5);
   if(!gone&&(bool)outFlag.GetValue(ac)&&!ac.IsLanded())EjectVisuals();
   
   BayOpenings();
   // Follows the gear in flight. With the gear up the game may lower its own hook.
   MoveHook(dt);
   float h=holdingHook?hookDown:Mathf.Max(hookDown,Amount(hook,tail));
   // Own timing, so the canopy swings evenly and settles gently onto the sill.
   float lidTarget=Mathf.Clamp01(Amount(canopy,lid));
   hatch=hatch<0||preview?lidTarget:Mathf.MoveTowards(hatch,lidTarget,dt/CanopySeconds);
   float can=Mathf.SmoothStep(0,1,hatch);
   float roll=inputs?.roll??0,pitch=NoseUp(inputs?.pitch??0),yaw=inputs?.yaw??0;
   // The surfaces travel to the stick position like actuators, not in one frame.
   float ease=1-Mathf.Exp(-dt/.12f);
   surfaceRoll=roll=Mathf.MoveTowards(surfaceRoll,Mathf.Lerp(surfaceRoll,Mathf.Clamp(roll,-1,1),ease),dt*SurfaceRate);
   surfacePitch=pitch=Mathf.MoveTowards(surfacePitch,Mathf.Lerp(surfacePitch,Mathf.Clamp(pitch,-1,1),ease),dt*SurfaceRate);
   surfaceYaw=yaw=Mathf.MoveTowards(surfaceYaw,Mathf.Lerp(surfaceYaw,Mathf.Clamp(yaw,-1,1),ease),dt*SurfaceRate);
   // Flaps come down with the gear or at low speed: starting at 130 m/s, fully by 95 m/s.
   var frame=ac.GetComponent<Rigidbody>();
   float slow=frame&&!preview?Mathf.InverseLerp(130,95,frame.linearVelocity.magnitude):0;
   flaps=preview?1:Mathf.MoveTowards(flaps,Mathf.Max(ac.gearDeployed?1:0,slow),dt/1.5f);
   // A jet too far to see in detail is posed 5 times a second, not every frame.
   if(Time.time>=nextFarPose||!TooFarForDetail()){
   nextFarPose=Time.time+.2f;
   foreach(var r in shapes)r.SetBlendShapeWeight(0,100*Mathf.Clamp01(inputs?.throttle??0));
   foreach(var p in poses){
    // Gear legs sit under compression holders, so test ancestry, not the direct parent.
    if(!p||!Ours(p.transform))continue; string n=p.Label;
    if(n.StartsWith("F35_Surface_",StringComparison.Ordinal)||n.StartsWith("F35_Panel_Main_",StringComparison.Ordinal))Articulate(p,gear,flaps,pitch,roll,yaw);
    else if(Moved(p,39)){if(!gone)p.Sample(31,39,can);}
    else if(Moved(p,40))p.Sample(31,40,OpeningFor(p));
    else if(n=="F35_Door_GunPort"||n=="F35_GunPort_Interior")continue;
    else if(Moved(p,50)){if(h<.5f)p.Sample(31,49,h*2);else p.Sample(49,50,h*2-1);}
    else p.Range(0,30,gear);
   }
   }
   HoldSkin(); HoldMounts(); Doors();
   if(extraFailures<3)try{
   FitBayStores(); Signature(ac); AlignGuns(); GroundSense(); AlignVapor(); Wounds();
   Roll(dt); Steer(dt); AutoFlares(); Orphans(); UpdateDamage(); EngineOut(); Leaks(); Breakage(); AlignExhaust(); HeatEffects(dt); AnimateDetails(dt,pitch,roll); DircmVisual(); EwInput(); PcdUpdate(internalView); UpdateThreats(internalView); StatusUpdate(); FormationLights(); DasUpdate(internalView); UpdateLod(internalView); KeepParts(internalView); Vaporize();
   }catch(Exception e){ExtrasFailed(e);}
  }catch(Exception e){Fail(e);}
 }
}
}









