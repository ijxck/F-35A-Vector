using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Vector2080 {
// The laser designator can hold five targets at once. The game's field is found
// by name; what was found, or every field when nothing matched, goes to the log.
public partial class Driver {
 const int DesignatorTargets=5;
 internal void Designators(){
  const BindingFlags all=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
  int found=0,set=0;
  var seen=new List<string>();
  foreach(var c in GetComponentsInChildren<MonoBehaviour>(true)){
   if(!c||c.GetType().Name.IndexOf("Designator",StringComparison.OrdinalIgnoreCase)<0)continue;
   found++;
   for(var type=c.GetType();type!=null&&type!=typeof(MonoBehaviour);type=type.BaseType)
    foreach(var f in type.GetFields(all)){
     var n=f.Name.ToLowerInvariant();
     seen.Add(type.Name+"."+f.Name+":"+f.FieldType.Name+"="+f.GetValue(c));
     bool limit=(n.Contains("max")||n.Contains("limit")||n.Contains("capacity"))&&(n.Contains("target")||n.Contains("designat")||n.Contains("laser"));
     if(!limit||(f.FieldType!=typeof(int)&&f.FieldType!=typeof(byte)))continue;
     var old=f.GetValue(c);
     f.SetValue(c,Convert.ChangeType(DesignatorTargets,f.FieldType));
     set++;
     Plugin.log.LogInfo("Designator: "+type.Name+"."+f.Name+" "+old+" -> "+DesignatorTargets);
    }
  }
  if(set==0)Plugin.log.LogWarning("Designator: target limit not changed, components="+found+" fields: "+string.Join(", ",seen.ToArray()));
 }
}
}
