using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Vector2080 {
// The FS-12 donor has no arresting hook, so the game's own TailHook is copied from a
// carrier aircraft. Deployment, wire catching and braking stay the game's code.
public partial class Driver {
 // Where the F-35 hook arm hinges, in aircraft space (from the model).
 internal static Vector3 HookPivot=new Vector3(0,-1f,-2.45f);
 const BindingFlags Declared=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;

 class HookCopy {
  public TailHook source,copy;
  public Transform sourceRoot,part;
  public bool cloned;
  public Aircraft aircraft;
  public readonly Dictionary<Transform,Transform> made=new Dictionary<Transform,Transform>();
 }

 internal void HookTemplate(Aircraft aircraft,IEnumerable<GameObject> donors){
  if(GetComponentInChildren<TailHook>(true)){Plugin.trace?.LogInfo("Hook: donor already has one, left as it is");return;}
  TailHook source=null;
  foreach(var prefab in donors){
   source=prefab?prefab.GetComponentInChildren<TailHook>(true):null;
   if(source)break;
  }
  if(!source)source=Resources.FindObjectsOfTypeAll<TailHook>().FirstOrDefault(x=>x&&!x.transform.IsChildOf(transform));
  if(!source){Plugin.log.LogWarning("Hook: no TailHook found in the game, the F-35 has none");return;}

  var tail=GetComponentsInChildren<UnitPart>(true).FirstOrDefault(x=>x.name=="tail");
  var job=new HookCopy{source=source,sourceRoot=source.transform.root,aircraft=aircraft,part=tail?tail.transform:transform};
  // A hook on its own object can be cloned whole. One sitting on a structural part cannot.
  job.cloned=source.transform!=job.sourceRoot&&!source.GetComponentInChildren<UnitPart>(true)&&!source.GetComponent<Rigidbody>();
  GameObject holder;
  if(job.cloned){
   holder=Instantiate(source.gameObject,job.part,false);
   job.copy=holder.GetComponent<TailHook>();
  }else{
   holder=new GameObject();
   holder.layer=source.gameObject.layer;
   holder.transform.SetParent(job.part,false);
   job.copy=holder.AddComponent<TailHook>();
  }
  holder.name="Vector tail hook";
  holder.transform.position=transform.TransformPoint(HookPivot);
  holder.transform.rotation=transform.rotation*(Quaternion.Inverse(job.sourceRoot.rotation)*source.transform.rotation);

  for(var type=source.GetType();type!=null&&type!=typeof(MonoBehaviour)&&type.Name!="NetworkBehaviour";type=type.BaseType)
   foreach(var f in type.GetFields(Declared)){
    bool saved=(f.IsPublic&&!f.IsNotSerialized)||f.IsDefined(typeof(SerializeField),true);
    if(!saved)continue;
    try{f.SetValue(job.copy,Remap(job,f.GetValue(source)));}
    catch(Exception e){Plugin.log.LogWarning("Hook: field "+f.Name+" not copied: "+e.Message);}
   }
  LinkOwners(job);

  // The F-35 model draws the hook, and an extra solid collider can tear the aircraft apart.
  var added=job.made.Values.Concat(new[]{holder.transform}).ToArray();
  var hidden=added.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
  foreach(var r in hidden)r.enabled=false;
  original=original.Concat(hidden).Distinct().ToArray();
  foreach(var c in added.SelectMany(t=>t.GetComponentsInChildren<Collider>(true)))if(!c.isTrigger)c.enabled=false;

  Plugin.trace?.LogInfo("Hook: copied from "+job.sourceRoot.name+(job.cloned?" (cloned)":" (rebuilt)"));
  try{DescribeHook(job);}catch(Exception e){Plugin.log.LogWarning("Hook: "+e.Message);}
 }

 // The value is also written into the game's TailHook,
 // so wire catching sees the same position as the model.
 static readonly Dictionary<TailHook,Driver> lowered=new Dictionary<TailHook,Driver>();
 static bool hookPatched;
 bool holdingHook,hookWanted;
 float flaps;

 static void PatchHook(){
  if(hookPatched)return;
  hookPatched=true;
  var harmony=new HarmonyLib.Harmony("vector2080.fs12.hook");
  var hold=new HarmonyLib.HarmonyMethod(typeof(Driver).GetMethod("HoldHook",BindingFlags.Static|BindingFlags.NonPublic));
  foreach(var name in new[]{"Update","FixedUpdate","LateUpdate"}){
   var method=typeof(TailHook).GetMethod(name,Declared,null,Type.EmptyTypes,null);
   if(method==null)continue;
   try{harmony.Patch(method,prefix:hold,postfix:hold);Plugin.trace?.LogInfo("Hook: holding through TailHook."+name);}
   catch(Exception e){Plugin.log.LogWarning("Hook: "+name+" not patched: "+e.Message);}
  }
 }
 static void HoldHook(TailHook __instance){
  Driver driver;
  if(lowered.TryGetValue(__instance,out driver)&&driver&&driver.enabled&&driver.holdingHook)
   tail.SetValue(__instance,driver.hookDown);
 }
 // The hook moves only when the local pilot presses the hook key.
 internal static KeyCode HookKey=KeyCode.L;
 void MoveHook(float dt){
  if(!preview&&GameManager.IsLocalAircraft(ac)&&Input.GetKeyDown(HookKey)){
   hookWanted=!hookWanted;
   Say(hookWanted?"Tail hook down":"Tail hook up");
  }
  hookDown=Mathf.MoveTowards(hookDown,hookWanted?1:0,dt/1.5f);
  // Held even when stowed, so the game cannot lower it on its own.
  holdingHook=!preview;
  if(!hook||preview)return;
  lowered[hook]=this;
  if(hookDown>0)hook.enabled=true;
  tail.SetValue(hook,hookDown);
 }

 // Points a value taken from the donor hook at the matching thing on the F-35.
 object Remap(HookCopy job,object value){
  var array=value as Array;
  if(array!=null){
   var result=(Array)array.Clone();
   if(result.Rank==1&&!result.GetType().GetElementType().IsValueType)
    for(int i=0;i<result.Length;i++)result.SetValue(Remap(job,result.GetValue(i)),i);
   return result;
  }
  var list=value as IList;
  if(list!=null){
   var result=(IList)Activator.CreateInstance(value.GetType());
   foreach(var item in list)result.Add(Remap(job,item));
   return result;
  }
  var obj=value as UnityEngine.Object;
  if(!obj)return value;
  if(obj==job.source)return job.copy;
  var go=obj as GameObject;
  var component=obj as Component;
  var t=go?go.transform:component?component.transform:null;
  if(!t||!t.IsChildOf(job.sourceRoot))return value; // sounds, effects and other assets
  if(obj is Aircraft)return job.aircraft;
  if(obj is UnitPart){
   var same=GetComponentsInChildren<UnitPart>(true).FirstOrDefault(x=>x.name==obj.name);
   return same?same:job.part.GetComponent<UnitPart>();
  }
  if(obj is Rigidbody)return GetComponent<Rigidbody>();
  Transform target;
  if(t==job.sourceRoot)target=transform;
  else if(job.cloned&&t.IsChildOf(job.source.transform))target=Follow(job.copy.transform,job.source.transform,t);
  else if(t==job.source.transform)target=job.copy.transform;
  else if(t.GetComponentInChildren<UnitPart>(true))target=job.part;
  else target=CopyChild(job,t);
  if(go)return target.gameObject;
  return target.GetComponent(obj.GetType());
 }

 static Transform Follow(Transform to,Transform from,Transform child){
  if(child==from)return to;
  return Follow(to,from,child.parent).GetChild(child.GetSiblingIndex());
 }

 // Copies a donor object the hook uses, keeping its offset from the hook.
 Transform CopyChild(HookCopy job,Transform t){
  foreach(var pair in job.made)if(t.IsChildOf(pair.Key))return Follow(pair.Value,pair.Key,t);
  var copy=Instantiate(t.gameObject,job.copy.transform,false).transform;
  copy.name=t.name;
  var turn=job.copy.transform.rotation*Quaternion.Inverse(job.source.transform.rotation);
  copy.position=job.copy.transform.position+turn*(t.position-job.source.transform.position);
  copy.rotation=turn*t.rotation;
  job.made[t]=copy;
  return copy;
 }

 // Anything on the donor that points at its hook (HUD, controls) gets the same link here.
 void LinkOwners(HookCopy job){
  foreach(var b in job.sourceRoot.GetComponentsInChildren<MonoBehaviour>(true)){
   if(!b||b==job.source)continue;
   foreach(var f in b.GetType().GetFields(Declared)){
    if(f.FieldType!=typeof(TailHook)||(TailHook)f.GetValue(b)!=job.source)continue;
    var mine=b.transform==job.sourceRoot?GetComponent(b.GetType()):GetComponentInChildren(b.GetType(),true);
    if(mine){f.SetValue(mine,job.copy);Plugin.trace?.LogInfo("Hook: linked "+b.GetType().Name+"."+f.Name);}
    else Plugin.log.LogWarning("Hook: "+b.GetType().Name+" uses the hook but the F-35 has no such component");
   }
  }
 }

 // Written to the log so the fit and behaviour can be checked against the game.
 void DescribeHook(HookCopy job){
  var type=job.source.GetType();
  foreach(var f in type.GetFields(Declared|BindingFlags.Static)){
   var value=f.GetValue(job.copy);
   var t=value as Transform;
   Plugin.trace?.LogInfo("Hook field "+f.FieldType.Name+" "+f.Name+" = "+value+(t?" at "+transform.InverseTransformPoint(t.position).ToString("F2"):""));
  }
  foreach(var m in type.GetMethods(Declared|BindingFlags.Static))
   Plugin.trace?.LogInfo("Hook method "+m.Name+"("+string.Join(",",m.GetParameters().Select(p=>p.ParameterType.Name).ToArray())+")");
 }
}
}
