using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;

namespace Vector2080 {
// What each station offers, from the F35A_Vector2080 weapon station files.
// Listed mounts are offered whatever their size; others are removed. Mounts
// from ErogeWeaponPack and the mod's own bay racks are left as they are.
static class StationLists {
 static readonly string[] bay={
  "AAM2_double_internal",
  "bomb_500_internal",
  "nuclearBomb1_internal",
  "nuclearBomb1_strategic_internal",
  "bomb_250_internalx2",
  "bomb_125_internalx4",
  "AAM3_triple_internal_flat",
  "AAM4_double_internal_compact",
  "bomb_glide1_quad_inernal",
  "bomb_250_glide_internalx2",
  "ARM2_single_internal",
  "AAM1_internalx3",
  "AAM1_single_internal",
  "AAM2_single_internal",
  "AAM2_triple_internal",
  "AAM3_double_internal",
  "AAM3_quad_internal",
  "AAM3_single_internal",
  "AAM4_single_internal",
  "AAM4_triple_internal",
  "AGM1_double_internal_inline",
  "AGM1_single_internal",
  "AGM2_internalx4",
  "ARM1_internalx2",
  "AShM1_internal",
  "AShM2_internal_single",
  "AShM2_internalx2_stack",
  "ATGM1_quad",
  "bomb_125_internalx2_line",
  "bomb_125_internalx6",
  "bomb_250_glide_internal",
  "bomb_250_glide_internalx3",
  "bomb_250_internal",
  "bomb_250_internalx3",
  "bomb_500_glide_internalx1",
  "bomb_500_internalx2",
  "bomb_glide1_double_inernal",
  "bomb_glide1_six_inernal",
  "CruiseMissile1_internal",
  "Aryx_ClusterBomb1_Single_Internal",
  "Aryx_ClusterBomb1_Double_Internal",
  "Aryx_SmallJammingPod_Internal",
  "Aryx_FastAGM1_Internal_x2",
  "Aryx_FastAGM1_Internal_x4",
  "Aryx_FastAGM1_Internal_x6",
  "aryx_glidebomb400_double_internal",
  "aryx_glidebomb400_single_internal",
  "Aryx_LRIRM1_Triple_Internal",
  "Aryx_Missile_AAM45_Double_Internal",
  "Aryx_Missile_AAM45Nuke_Double_Internal",
  "Aryx_SmallCruiseMissile1_Double_Line_Compact_Internal",
  "Aryx_SRIRM1_Single_Internal",
  "Aryx_Submunitions_Internal_x8",
  "Aryx_Wep_ARM2_single_internal",
  "Aryx_Wep_TuskoN_Tactical_Internal",
  "bomb_350_glide_internal",
  "bomb_350_glide_internalx2",
  "F35C_BH_ARAD45",
  "F35C_W3_ARAD45_x2",
  "F35C_W3_Eyeball_x3",
  "KEM1_double",
  "KEM1_single",
  "NXA_F_Aryx_Wep_TuskoN_Tactical_Internal_x2",
  "P_MiniDrone1_AGM2_internalx3",
  "P_MiniDrone1_AGM2_internalx9"};
 static readonly string[] wing={
  "Aryx_KingRaptor_StealthPod_AAM1_x2",
  "Aryx_KingRaptor_StealthPod_AAM2_2x",
  "Aryx_KingRaptor_StealthPod_AAM3_x3",
  "Aryx_KingRaptor_StealthPod_AAM4_x2",
  "Aryx_KingRaptor_StealthPod_Bomb_Glide1_4x",
  "Aryx_KingRaptor_StealthPod_Bomb250_x2",
  "AAM1_single",
  "AAM1_double",
  "AAM2_single",
  "bomb_glide1_triple",
  "bomb_250_triple",
  "bomb_500_single",
  "bomb_500_double",
  "bomb_penetrator1_mount",
  "AGM_heavy_single",
  "AGM_heavyx2",
  "ARM1_single",
  "AShM2_single",
  "AShM2_double",
  "AAM1_triple",
  "AAM2_double",
  "AIR-2_Genie_single",
  "AAM4_single",
  "AShM3_single",
  "AAM4_double",
  "Rocket2_4Pod",
  "SpecialSmokePod",
  "bomb_250_glide_double",
  "bomb_500_glide_single",
  "bomb_cluster1_single",
  "ARM2_single",
  "Aryx_AAM3_double_compact",
  "Aryx_ClusterBomb1_Double",
  "Aryx_ClusterBomb1_Single",
  "Aryx_FastAGM1_x1",
  "Aryx_FastAGM1_x2",
  "Aryx_FastAGM1_x3",
  "aryx_glidebomb400_double",
  "aryx_glidebomb400_single",
  "Aryx_HeavyRocket1_x1",
  "Aryx_HeavyRocket1_x2",
  "Aryx_HeavyRocket1_x3",
  "Aryx_Interceptor1_AAM2_Triple_Compact",
  "Aryx_LRIRM1_Double",
  "Aryx_LRIRM1_Single",
  "Aryx_LRIRM1_Triple",
  "Aryx_Missile_AAM45_Single",
  "Aryx_Missile_AAM45Nuke_Single",
  "Aryx_SmallCruiseMissile1_Double",
  "Aryx_SmallCruiseMissile1_Quad",
  "Aryx_SmallCruiseMissile1_Single",
  "Aryx_SmallCruiseMissile1_Triple",
  "Aryx_SRIRM1_Double",
  "Aryx_SRIRM1_Single",
  "Aryx_Wep_ARM2_double",
  "Aryx_Wep_ARM2_single",
  "aryx_wep_bombletdispenser_single",
  "Aryx_Wep_TuskoN_Tactical",
  "Aryx_KingRaptor_CruiseMissile1_External1x",
  "bomb_350_glide_double"};
 static readonly string[] tip={
  "AAM2_single",
  "AAM1_single",
  "AAM4_single",
  "SpecialFlarePod",
  "SpecialSmokePod",
  "ARM1_single",
  "Aryx_ExternalFlareLauncher16",
  "Aryx_ExternalFlareLauncher32",
  "Aryx_LRIRM1_Single",
  "Aryx_SRIRM1_Single",
  "Aryx_Wep_ARM2_single"};
 static readonly string[] inner={
  "AAM1_single",
  "AAM1_double",
  "AAM2_single",
  "bomb_glide1_triple",
  "bomb_250_triple",
  "bomb_500_single",
  "bomb_500_double",
  "AGM_heavy_single",
  "AGM_heavyx2",
  "AGM_heavy_triple",
  "ARM1_single",
  "AShM2_single",
  "AShM2_double",
  "AAM1_triple",
  "AAM2_double",
  "AIR-2_Genie_single",
  "AAM4_single",
  "AShM3_single",
  "AAM4_double",
  "Rocket2_4Pod",
  "SpecialSmokePod",
  "bomb_250_glide_double",
  "bomb_500_glide_single",
  "bomb_cluster1_single",
  "ARM2_single",
  "Aryx_AAM3_double_compact",
  "Aryx_ClusterBomb1_Double",
  "Aryx_ClusterBomb1_Single",
  "Aryx_FastAGM1_x1",
  "Aryx_FastAGM1_x2",
  "Aryx_FastAGM1_x3",
  "aryx_glidebomb400_double",
  "aryx_glidebomb400_single",
  "Aryx_HeavyRocket1_x1",
  "Aryx_HeavyRocket1_x2",
  "Aryx_HeavyRocket1_x3",
  "Aryx_Interceptor1_AAM2_Triple_Compact",
  "Aryx_LRIRM1_Double",
  "Aryx_LRIRM1_Single",
  "Aryx_LRIRM1_Triple",
  "Aryx_Missile_AAM45_Single",
  "Aryx_Missile_AAM45Nuke_Single",
  "Aryx_SmallCruiseMissile1_Double",
  "Aryx_SmallCruiseMissile1_Quad",
  "Aryx_SmallCruiseMissile1_Single",
  "Aryx_SmallCruiseMissile1_Triple",
  "Aryx_SRIRM1_Double",
  "Aryx_SRIRM1_Single",
  "Aryx_Wep_ARM2_double",
  "Aryx_Wep_ARM2_single",
  "aryx_wep_bombletdispenser_single",
  "Aryx_Wep_TuskoN_Tactical",
  "Aryx_KingRaptor_StealthPod_AAM1_x2",
  "Aryx_KingRaptor_StealthPod_AAM2_2x",
  "Aryx_KingRaptor_StealthPod_AAM3_x3",
  "Aryx_KingRaptor_StealthPod_AAM4_x2",
  "Aryx_KingRaptor_StealthPod_Bomb_Glide1_4x",
  "Aryx_KingRaptor_StealthPod_Bomb250_x2",
  "bomb_350_glide_triple",
  "bomb_glide1_quad",
  "ARM1_double",
  "bomb_350_glide_double",
  "Aryx_KingRaptor_CruiseMissile1_External1x"};

 static string[] For(string set){
  if(set.StartsWith("Internal Weapon Bays"))return bay;
  if(set=="Wing Pylons")return wing;
  if(set=="Wingtip Pylons")return tip;
  return set=="Inner Wing Pylons"?inner:null;
 }

 internal static void Apply(HardpointSet[] sets,IList mounts){
  var options=AccessTools.Field(typeof(HardpointSet),"weaponOptions");
  if(sets==null||mounts==null||options==null)return;
  var byKey=new Dictionary<string,object>();
  foreach(var m in mounts){
   var key=m==null?null:Driver.Member(m,"jsonKey") as string;
   if(key!=null)byKey[key]=m;
  }
  foreach(var set in sets){
   if(set==null)continue;
   var wanted=For(set.name??"");
   var list=wanted==null?null:options.GetValue(set) as IList;
   if(list==null)continue;
   var keep=new HashSet<string>(wanted);
   for(int i=list.Count-1;i>=0;i--){
    var key=list[i]==null?null:Driver.Member(list[i],"jsonKey") as string;
    if(key!=null&&!keep.Contains(key)&&!key.StartsWith(BayStores.Prefix)&&!BayStores.IsPack(key))list.RemoveAt(i);
   }
   foreach(var key in wanted){
    object mount;
    if(byKey.TryGetValue(key,out mount)&&!list.Contains(mount))list.Add(mount);
   }
  }
 }
}
}
