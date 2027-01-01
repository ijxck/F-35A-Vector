using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// 0.98.15: small fittings belong to no damage section (bay hinges, gear, gun door and so
// on), so they stayed in the air after the structure around them had gone.
// Work is only done when another section is lost.
public partial class Driver {
 class Stray { public GameObject piece; public string home; }
 List<Stray> strays;
 int straysSwept;
 bool straysFailed;

 static bool Gone(Zone z)=>z.lost||!z.part||Broken(z.part);
 static bool GearPiece(string n)=>n.StartsWith("Compression ",StringComparison.Ordinal)||n.StartsWith("F35_Wheel",StringComparison.Ordinal)
  ||n.StartsWith("F35_Strut",StringComparison.Ordinal)||n.StartsWith("F35_Hydraulics",StringComparison.Ordinal)||n.StartsWith("F35_Nose",StringComparison.Ordinal);

 void ShedStrays(){
  if(straysFailed||preview||crashed||!skin||shellParts==null)return;
  int lost=0;
  foreach(var z in zones)if(Gone(z))lost++;
  if(lost==straysSwept)return;
  straysSwept=lost;
  try{
   if(strays==null)FindStrays();
   var gone=new HashSet<string>();
   foreach(var z in zones)if(Gone(z))gone.Add(z.name);
   // A main leg leaves with the wing root above it, through the normal gear break.
   if(legs!=null)foreach(var leg in legs)
    if(leg.tire.hub.z<=0&&gone.Contains(leg.tire.hub.x>0?"wing1a_R":"wing1a_L"))leg.broke=true;
   int hidden=0;
   for(int i=strays.Count-1;i>=0;i--){
    var s=strays[i];
    // Already destroyed, or moved off with a dropped gear leg or engine.
    if(!s.piece||!s.piece.transform.IsChildOf(skin.transform)){strays.RemoveAt(i);continue;}
    if(!gone.Contains(s.home))continue;
    s.piece.SetActive(false);
    strays.RemoveAt(i);hidden++;
   }
   if(hidden>0)Plugin.trace?.LogInfo("Vector removed "+hidden+" loose fittings");
  }catch(Exception e){straysFailed=true;Plugin.log.LogWarning("Loose fittings: "+e.Message);}
 }
 // Everything drawn that is still on the airframe rather than on a section's skin.
 void FindStrays(){
  strays=new List<Stray>();
  foreach(var r in skin.GetComponentsInChildren<Renderer>(false)){
   if(!(r is MeshRenderer||r is SkinnedMeshRenderer))continue;
   var n=r.name;
   if(n=="Vector world copy")continue;
   // Gear drops as a whole leg when gear breakage is on.
   bool gear=false;
   for(var t=r.transform;t&&t!=skin.transform;t=t.parent)if(GearPiece(t.name)){gear=true;break;}
   if(gear&&GearBreakage)continue;
   var at=transform.InverseTransformPoint(r.bounds.center);
   var home=n.StartsWith("F35_Main_",StringComparison.Ordinal)||(gear&&at.z<=0)?"wing1a"+(at.x<0?"_L":"_R"):gear?"cockpit":Region(at);
   strays.Add(new Stray{piece=r.gameObject,home=home});
  }
 }
}
}
