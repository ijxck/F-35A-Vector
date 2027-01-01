using System;
using UnityEngine;

namespace Vector2080 {
// Style for the mod's own helmet symbols: threat markers and manual DIRCM.
// DAS symbology has its own style and does not use any of this.
public partial class Driver {
 internal static string HudFontName="Bahnschrift";
 static readonly Color hudGreen=new Color(.1f,1f,.2f),hudAmber=new Color(1,.65f,0),hudRed=Color.red;
 static Font hudFont;
 static bool hudFontRead;
 GUIStyle hudText;

 // A Windows font: the chosen one if installed, otherwise the next that is.
 static void ReadHudFont(){
  if(hudFontRead)return;
  hudFontRead=true;
  var installed=Font.GetOSInstalledFontNames();
  foreach(var name in new[]{HudFontName,"Bahnschrift","Consolas","Arial"}){
   if(Array.IndexOf(installed,name)<0)continue;
   hudFont=Font.CreateDynamicFontFromOSFont(name,32);
   if(hudFont){Plugin.trace?.LogInfo("Helmet font: "+name);return;}
  }
  Plugin.log.LogWarning("Helmet font: none found, using the default");
 }
 // Centred text in the current GUI colour, with a dark shadow so it reads against sky.
 void HudLabel(Vector2 top,string text,float scale){
  ReadHudFont();
  if(hudText==null)hudText=new GUIStyle(GUI.skin.label){alignment=TextAnchor.UpperCenter,fontStyle=FontStyle.Normal};
  if(hudFont)hudText.font=hudFont;
  hudText.fontSize=Mathf.RoundToInt(18*scale);
  hudText.normal.textColor=Color.white;
  var area=new Rect(top.x-150*scale,top.y,300*scale,60*scale);
  var colour=GUI.color;
  GUI.color=new Color(0,0,0,colour.a*.7f);
  GUI.Label(new Rect(area.x+1,area.y+1,area.width,area.height),text,hudText);
  GUI.color=colour;
  GUI.Label(area,text,hudText);
 }
 // A thin diamond, "reach" from centre to point, with the same shadow.
 static void HudDiamond(Vector2 c,float reach,float width){
  var colour=GUI.color;
  GUI.color=new Color(0,0,0,colour.a*.7f);
  HudOutline(c+Vector2.one,reach,width);
  GUI.color=colour;
  HudOutline(c,reach,width);
 }
 static void HudOutline(Vector2 c,float reach,float width){
  var old=GUI.matrix;
  GUIUtility.RotateAroundPivot(45,c);
  float half=reach*.7071f;
  Line(c.x-half,c.y-half,half*2,width);Line(c.x-half,c.y+half-width,half*2,width);
  Line(c.x-half,c.y-half,width,half*2);Line(c.x+half-width,c.y-half,width,half*2);
  GUI.matrix=old;
 }
}
}
