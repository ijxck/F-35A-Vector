using UnityEngine;
namespace Vector2080 {
public partial class Driver {
 bool gone;
 static Mesh barrel;
 static Material hingeMetal;
 void FitHinges(){
  if(!barrel){
   const int n=16;
   var v=new Vector3[n*2+2];
   var idx=new System.Collections.Generic.List<int>();
   for(int i=0;i<n;i++){
    float a=i*Mathf.PI*2/n;
    v[i]=new Vector3(.048f*Mathf.Cos(a),.048f*Mathf.Sin(a),-.073f);
    v[i+n]=v[i]+Vector3.forward*.146f;
    int j=(i+1)%n;
    idx.AddRange(new[]{i,j,i+n,j,j+n,i+n,2*n,j,i,2*n+1,i+n,j+n});
   }
   v[2*n]=Vector3.back*.073f;v[2*n+1]=Vector3.forward*.073f;
   barrel=new Mesh{name="Main bay hinge",vertices=v,triangles=idx.ToArray()};
   barrel.RecalculateNormals();
   hingeMetal=new Material(exterior[0].sharedMaterial);
   hingeMetal.mainTexture=null;hingeMetal.color=new Color(.32f,.34f,.36f);
  }
  foreach(float s in new[]{-1f,1f}){
   Vector3 axis=new Vector3(-.027f*s,.113f,1);
   foreach(float z in new[]{-1.20f,-.55f,.05f,.69f}){
    var pin=new GameObject("Main bay hinge");
    pin.transform.SetParent(skin.transform,false);
    pin.transform.localPosition=new Vector3(2.15f*s,-.133f,0)+z*axis;
    pin.transform.localRotation=Quaternion.LookRotation(axis);
    pin.AddComponent<MeshFilter>().sharedMesh=barrel;
    pin.AddComponent<MeshRenderer>().sharedMaterial=hingeMetal;
   }
  }
 }
 static readonly System.Collections.Generic.Dictionary<int,bool> mounts=new System.Collections.Generic.Dictionary<int,bool>();
 static bool IsMount(Transform t){
  bool mine;int id=t.GetInstanceID();
  if(!mounts.TryGetValue(id,out mine))mounts[id]=mine=t.name.StartsWith(Marker,System.StringComparison.Ordinal);
  return mine;
 }
 // RCS added by one external mount: the rack, plus each store still on it by
 // its side area (length x widest cross dimension, square metres).
 const float RackRcs=.0005f,RcsPerSquareMetre=.0010f,MaxRcs=.0500f;
 static System.Type roundType;
 static readonly System.Collections.Generic.Dictionary<int,float> storeRcs=new System.Collections.Generic.Dictionary<int,float>();
 static readonly System.Collections.Generic.Dictionary<int,float> storeRcsAt=new System.Collections.Generic.Dictionary<int,float>();
 static float MountRcs(GameObject item){
  int id=item.GetInstanceID();float value,next;
  // Measured twice a second, not every frame.
  if(storeRcsAt.TryGetValue(id,out next)&&Time.unscaledTime<next)return storeRcs[id];
  if(roundType==null)roundType=HarmonyLib.AccessTools.TypeByName("MountedMissile");
  var rounds=roundType==null?new Component[0]:item.GetComponentsInChildren(roundType,true);
  // Gun pods and other stores without rounds are measured whole.
  if(rounds.Length==0)rounds=new Component[]{item.transform};
  float area=0;
  foreach(var round in rounds){
   Bounds box;
   if(!round.gameObject.activeInHierarchy||!Bay.StoreBox(new Component[]{round},round.transform,out box))continue;
   area+=box.size.z*Mathf.Max(box.size.x,box.size.y);
  }
  value=RackRcs+RcsPerSquareMetre*area;
  float old;
  if(!storeRcs.TryGetValue(id,out old)||Mathf.Abs(old-value)>.0001f)
   Plugin.trace?.LogInfo("RCS: "+item.name+" side area "+area.ToString("F2")+" m2, adds "+value.ToString("F4"));
  storeRcs[id]=value;storeRcsAt[id]=Time.unscaledTime+.5f;
  return value;
 }
 internal static void Signature(Aircraft a){
  if(!a||!a.definition||a.definition.jsonKey!="F35A_Vector2080")return;
  float added=0;
  var sets=a.weaponManager?.hardpointSets;
  if(sets!=null)foreach(var set in sets){
   if(set?.hardpoints==null)continue;
   foreach(var hp in set.hardpoints){
    if(hp==null||!hp.transform||!IsMount(hp.transform))continue;
    var item=hp.GetSpawnedPrefab();
    // F-22E stealth pods are low observable: they add no RCS.
    if(item&&item.activeSelf&&item.name.IndexOf("StealthPod",System.StringComparison.OrdinalIgnoreCase)<0)added+=MountRcs(item);
   }
  }
  a.RCS=Mathf.Min(MaxRcs,.0010f+added+DamageSignature(a));
 }
 void EjectVisuals(){
  if(gone||preview||!skin)return;
  gone=true;
  var shell=new GameObject("Vector released canopy");
  // Use the current pose, including a partially opened canopy.
  var center=glass?glass.bounds.center:skin.transform.TransformPoint(new Vector3(0,.66f,5.71f));
  shell.transform.SetPositionAndRotation(center,skin.transform.rotation);
  foreach(var r in exterior){
   if(!r)continue;
   var n=r.name;
   if(n.StartsWith("F35_LM 62 ")||n.StartsWith("F35_LM 63 "))r.gameObject.SetActive(false);
   if(n=="F35_Canopy_Glass"||n=="F35_Canopy_Surround"||n.StartsWith("F35_LM 58 ")){
    r.transform.SetParent(shell.transform,true);
    attached.Remove(r.transform);
    r.enabled=true;r.forceRenderingOff=false;r.gameObject.layer=skin.layer;
   }
  }
  var body=shell.AddComponent<Rigidbody>();
  body.interpolation=RigidbodyInterpolation.Interpolate;
  body.linearDamping=.36f;
  var aircraftBody=GetComponentInParent<Rigidbody>();
  body.linearVelocity=(aircraftBody?aircraftBody.GetPointVelocity(shell.transform.position):Vector3.zero)+transform.up*18-transform.forward*12+transform.right*3;
  body.angularVelocity=transform.right*3+transform.forward*1.2f;
  Destroy(shell,1.5f);
  Plugin.trace?.LogInfo("Vector canopy separated and seat cleared");
 }
 // The pilot's own stick, read before the fly-by-wire rewrites the control inputs.
 float rawPitch,rawPitchAt=-1;
 internal static float AoaLimit=25f;
 float lastAoa,aoaRate,lastAoaAt=-1;
 // Eases off nose-up stick before the angle of attack reaches the limit.
 float LimitAoa(float pitch){
  var body=ac.GetComponent<Rigidbody>();
  if(AoaLimit<=0||ac.gearDeployed||!body||body.linearVelocity.magnitude<60){lastAoaAt=-1;return pitch;}
  var local=ac.transform.InverseTransformDirection(body.linearVelocity);
  float aoa=Mathf.Atan2(-local.y,local.z)*Mathf.Rad2Deg,dt=Time.time-lastAoaAt;
  if(lastAoaAt<0||dt>.25f){aoaRate=0;lastAoa=aoa;lastAoaAt=Time.time;}
  else if(dt>.001f){aoaRate=Mathf.Lerp(aoaRate,(aoa-lastAoa)/dt,1-Mathf.Exp(-dt/.08f));lastAoa=aoa;lastAoaAt=Time.time;}
  float ahead=aoa+Mathf.Max(0,aoaRate)*.3f;
  // Positive pitch input is nose down.
  if(pitch<0)pitch*=Mathf.InverseLerp(AoaLimit,AoaLimit-10,ahead);
  if(ahead>AoaLimit)pitch=Mathf.Max(pitch,Mathf.Clamp01((ahead-AoaLimit)/15)*.5f);
  return pitch;
 }
 static bool stickPatched;
 static void PatchStick(){
  if(stickPatched)return;
  var target=HarmonyLib.AccessTools.Method(HarmonyLib.AccessTools.TypeByName("PilotPlayerState"),"PlayerAxisControls");
  if(target==null){Plugin.log.LogWarning("Stick: PlayerAxisControls not found, tail follows fly-by-wire");return;}
  var read=typeof(Driver).GetMethod("ReadStick",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
  new HarmonyLib.Harmony("vector2080.fs12.stick").Patch(target,postfix:new HarmonyLib.HarmonyMethod(read));
  stickPatched=true;
  Plugin.trace?.LogInfo("Stick: reading pilot input");
 }
 static void ReadStick(object ___pilot){
  var a=___pilot==null?null:Member(___pilot,"aircraft") as Aircraft;
  var d=a?a.GetComponent<Driver>():null;
  var raw=d?a.GetInputs():null;
  if(raw!=null){
   // Damaged hydraulics weaken the stick before the fly-by-wire sees it.
   if(d.authority<1){raw.pitch*=d.authority;raw.roll*=d.authority;raw.yaw*=d.authority;}
   raw.pitch=d.LimitAoa(raw.pitch);
   if(d.controlsLost)Neutral(raw);
   d.rawPitch=raw.pitch;d.rawPitchAt=Time.time;}
 }
 // Positive = nose up. The game's pitch input is positive for nose down.
 // The player's tail follows the stick: the fly-by-wire output twitches near the stall.
 float NoseUp(float filtered){
  return -(Time.time-rawPitchAt<.25f?rawPitch:filtered);
 }
 static void Articulate(Pose p,float gear,float flaps,float pitch,float roll,float yaw){
  string n=p.Label;
  float s=n.EndsWith("_R",System.StringComparison.Ordinal)?1:-1;
  if(n.StartsWith("F35_Panel_Main_",System.StringComparison.Ordinal)){
   // Retain the Blender deployment curve. The hinge rises towards the nose.
   p.Range(0,30,gear);
   float angle=Quaternion.Angle(Quaternion.identity,p.transform.localRotation);
   Swing(p.transform,new Vector3(2.15f*s,-.133f,0),new Vector3(-.027f*s,.113f,1),s*angle*(86f/108f));
  }else if(n.Contains("Flaperon")){
   float demand=Mathf.Clamp(roll*s-.65f*flaps,-1,1);
   Swing(p.transform,new Vector3(1.77f*s,-.144f,-2.924f),new Vector3(1,.087f*s,.237f*s),17*demand);
  }else if(n.Contains("LeadingEdge")){
   Swing(p.transform,new Vector3(2.40f*s,.064f,.43f),new Vector3(1,-.01f*s,-.615f*s),14*Mathf.Clamp01(Mathf.Max(flaps,Mathf.Abs(pitch))));
  }else if(n.Contains("Rudder")){
   Swing(p.transform,new Vector3(1.48f*s,.33f,-4.49f),new Vector3(.36f*s,1,-.533f),-21*Mathf.Clamp(yaw,-1,1));
  }else if(n.Contains("Stabilator")){
   float demand=Mathf.Clamp(pitch+.4f*roll*s,-1,1);
   Swing(p.transform,new Vector3(.95f*s,-.115f,-4.87f),Vector3.right,demand*(demand>0?18:15));
  }
 }
}
}

