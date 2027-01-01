using System;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Engine thrust and AN/APG-85 radar. Game fields are reached by name and only
// the Vector's cloned aircraft is changed.
public partial class Driver {
 internal static float ThrustScale=1.045f,RadarKm=150,RadarReferenceRcs=.01f;
 internal static float FuelScale=.5f;
 const BindingFlags All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;

 void Engines(){
  var engines=Parts("Turbojet");
  int burn=0;
  foreach(var engine in engines){
   LogNumbers("Engine",engine);
   burn+=SaveFuel(engine);
   var field=AccessTools.Field(engine.GetType(),"maxThrust");
   if(field==null||field.FieldType!=typeof(float)){Plugin.log.LogWarning("Engine: maxThrust not found, dry thrust unchanged");continue;}
   Multiply(engine,field);
  }
  // Afterburner thrust is held by the nozzle stages.
  foreach(var nozzle in Parts("JetNozzle")){
   burn+=SaveFuel(nozzle);
   var stages=AccessTools.Field(nozzle.GetType(),"afterburners")?.GetValue(nozzle) as Array;
   if(stages==null)continue;
   for(int i=0;i<stages.Length;i++){
    var stage=stages.GetValue(i);
    if(stage==null)continue;
    LogNumbers("Afterburner",stage);
    burn+=SaveFuel(stage);
    foreach(var field in stage.GetType().GetFields(All)){
     var n=field.Name.ToLowerInvariant();
     if(field.FieldType==typeof(float)&&n.Contains("thrust")&&!n.Contains("threshold")&&!n.Contains("min"))Multiply(stage,field);
    }
    stages.SetValue(stage,i);
   }
  }
  if(burn==0)Plugin.log.LogWarning("F135: no fuel consumption setting found, fuel burn unchanged");
 }
 // Scales every fuel flow setting. Thrust is not touched.
 static int SaveFuel(object o){
  int changed=0;
  foreach(var field in o.GetType().GetFields(All)){
   var n=field.Name.ToLowerInvariant();
   bool flow=n.Contains("consum")||(n.Contains("fuel")&&(n.Contains("flow")||n.Contains("rate")||n.Contains("usage")||n.Contains("burn")));
   if(field.FieldType!=typeof(float)||!flow)continue;
   float old=(float)field.GetValue(o);
   field.SetValue(o,old*FuelScale);
   Plugin.trace?.LogInfo("F135: "+field.Name+" "+old+" -> "+old*FuelScale);
   changed++;
  }
  return changed;
 }
 static void Multiply(object o,FieldInfo field){
  float old=(float)field.GetValue(o);
  field.SetValue(o,old*ThrustScale);
  Plugin.trace?.LogInfo("Engine: "+field.Name+" "+old+" -> "+old*ThrustScale);
 }
 static void LogNumbers(string label,object o){
  Plugin.trace?.LogInfo(label+" values: "+string.Join(", ",o.GetType().GetFields(All).Where(f=>f.FieldType==typeof(float)).Select(f=>f.Name+"="+f.GetValue(o)).ToArray()));
 }

 void Radars(){
  int changed=0;
  foreach(var radar in Parts("Radar")){
   // The range settings sit in a nested block that has a maxRange value.
   var holder=radar.GetType().GetFields(All).Concat(radar.GetType().BaseType.GetFields(All))
    .FirstOrDefault(f=>f.FieldType!=typeof(float)&&f.FieldType.GetField("maxRange",All)?.FieldType==typeof(float));
   var values=holder?.GetValue(radar);
   if(values==null){LogNumbers("Radar",radar);continue;}
   // Never edit an object the donor might share.
   if(!holder.FieldType.IsValueType)values=typeof(object).GetMethod("MemberwiseClone",All).Invoke(values,null);
   LogNumbers("Radar",values);
   var range=holder.FieldType.GetField("maxRange",All);
   var floor=holder.FieldType.GetField("minSignal",All);
   float old=(float)range.GetValue(values);
   float minimum=floor!=null&&floor.FieldType==typeof(float)?(float)floor.GetValue(values):1;
   // Game signal is roughly maxRange / distance * RCS^0.25.
   float metres=RadarKm*1000;
   float wanted=Mathf.Max(old,Mathf.Max(metres,metres*minimum/Mathf.Pow(RadarReferenceRcs,.25f)));
   range.SetValue(values,wanted);
   holder.SetValue(radar,values);
   changed++;
   Plugin.trace?.LogInfo("APG-85: maxRange "+old+" -> "+wanted+" minSignal="+minimum);
  }
  if(changed==0)Plugin.log.LogWarning("APG-85: no radar range setting found, radar unchanged");
 }
}
}
