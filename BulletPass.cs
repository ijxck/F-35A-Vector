using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// The Vector's own rounds pass through its own airframe. The game traces each round
// with one line cast (BulletSim.Bullet.TrajectoryTrace); that cast is redirected here.
// Other aircraft, and everything our rounds can hit besides ourselves, are unchanged.
public partial class Driver {
 internal static bool RoundsPassSelf;
 static int ownerArgument;
 static readonly RaycastHit[] pastSelf=new RaycastHit[64];

 internal static void PatchRounds(Harmony h){
  var type=AccessTools.Inner(AccessTools.TypeByName("BulletSim"),"Bullet");
  var method=type==null?null:AccessTools.Method(type,"TrajectoryTrace");
  int index=method==null?-1:Array.FindIndex(method.GetParameters(),p=>p.ParameterType==typeof(Unit));
  if(index<0){Plugin.log.LogWarning("Gun: round trace not found, muzzle offset used instead");return;}
  ownerArgument=index+(method.IsStatic?0:1);
  // Last, so another mod that already redirects this cast keeps working.
  h.Patch(method,transpiler:new HarmonyMethod(typeof(Driver),"RoundTrace"){priority=Priority.Last});
  if(!RoundsPassSelf)Plugin.log.LogWarning("Gun: round line cast not found or already changed by another mod, muzzle offset used");
 }
 static IEnumerable<CodeInstruction> RoundTrace(IEnumerable<CodeInstruction> instructions){
  var code=instructions.ToList();
  var cast=AccessTools.Method(typeof(Physics),"Linecast",new[]{typeof(Vector3),typeof(Vector3),typeof(RaycastHit).MakeByRefType(),typeof(int)});
  // Only the first cast is the round itself.
  int at=code.FindIndex(c=>c.Calls(cast));
  RoundsPassSelf=at>=0;
  if(at<0)return code;
  code[at].opcode=OpCodes.Call;code[at].operand=AccessTools.Method(typeof(Driver),"RoundLinecast");
  code.Insert(at,new CodeInstruction(OpCodes.Ldarg_S,(byte)ownerArgument));
  return code;
 }
 static bool RoundLinecast(Vector3 start,Vector3 end,out RaycastHit hit,int mask,Unit owner){
  if(!Physics.Linecast(start,end,out hit,mask))return false;
  var d=owner?owner.GetComponent<Driver>():null;
  if(!d||!d.IsSelf(hit.collider,owner))return true;
  // Our own skin: take the nearest thing beyond it that is not ours, if any.
  var line=end-start;float length=line.magnitude;
  int count=Physics.RaycastNonAlloc(start,line/length,pastSelf,length,mask);
  float nearest=float.MaxValue;hit=default(RaycastHit);
  for(int i=0;i<count;i++){
   var next=pastSelf[i];
   if(next.distance<nearest&&!d.IsSelf(next.collider,owner)){nearest=next.distance;hit=next;}
  }
  return nearest<float.MaxValue;
 }
 // Sections the game has separated from the aircraft still count as ours.
 bool IsSelf(Collider c,Unit owner)=>c&&(c.transform.IsChildOf(owner.transform)||OnOwnParts(c.transform));
}
}
