// Air-to-air refuelling with Mercator Family (github.com/jptecr2314/Mercator-Family, MIT).
// Its KC-75 only serves aircraft on its own list, so the F-35 is added to that list
// at run time. Mercator then cuts and animates the door and moves the fuel.
// Nothing is referenced by the build; without Mercator this does nothing.
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
public static class MercatorCompat {
 // The skin piece along the spine, and the receptacle's distance ahead of the origin.
 public const string Panel="F35_LM 23 | Main body CHECK@fuselage";
 public const float Station=2f;
 static bool done;

 public static void Register(){
  if(done)return;
  done=true;
  try{
   var receiver=AccessTools.TypeByName("JP.MercatorVtol.Receiver.FleetReceiver");
   if(receiver==null){Plugin.trace?.LogInfo("Refuel: Mercator Family not installed");return;}
   var profile=receiver.GetNestedType("Profile",BindingFlags.NonPublic|BindingFlags.Public);
   var field=receiver.GetField("models",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
   var models=field==null?null:field.GetValue(null) as IDictionary;
   if(profile==null||models==null){Plugin.log.LogWarning("Refuel: this Mercator version has no receiver list, F-35 not added");return;}
   // station, mesh name, height, probe length, side-mounted probe (false = boom door)
   models["F35A_Vector2080"]=Activator.CreateInstance(profile,new object[]{Station,Panel,0f,1f,false});
   Plugin.trace?.LogInfo("Refuel: F-35 added to Mercator's boom receivers");
  }catch(Exception e){Plugin.log.LogWarning("Refuel: "+e);}
 }
}

// The cockpit view draws a copy of the skin; keep its hatch open along with the original.
public class RefuelSkinSync:MonoBehaviour {
 MeshFilter source,copy;
 float nextLook;
 void LateUpdate(){
  if((!source||!copy)&&Time.time>=nextLook){
   nextLook=Time.time+1;
   foreach(var f in GetComponentsInChildren<MeshFilter>(true))
    if(f.name==MercatorCompat.Panel){
     source=f;
     var twin=f.transform.Find("Vector world copy");
     copy=twin?twin.GetComponent<MeshFilter>():null;
     break;
    }
  }
  if(source&&copy&&copy.sharedMesh!=source.sharedMesh)copy.sharedMesh=source.sharedMesh;
 }
}
}
