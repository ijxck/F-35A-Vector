using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
// Shared particle material (DIRCM glow) and the game's origin. Smoke and flame are
// left to the game's own effects.
public partial class Driver {
 static Material puff;
 static bool noPuff;
 // Anchors on the right side, per pair of zones: wing, fin, rudder, stabilator.
 static readonly Vector3[] middles={new Vector3(3.3f,.05f,-1.2f),new Vector3(1.8f,1.2f,-4.6f),new Vector3(1.8f,1.2f,-5.1f),new Vector3(2.2f,0,-5f)};
 static readonly Vector3[] roots={new Vector3(1.85f,0,-.9f),new Vector3(1.5f,.4f,-4.1f),new Vector3(1.5f,.4f,-4.7f),new Vector3(1.15f,-.1f,-4.9f)};

 static Vector3 Anchor(Vector3[] table,int index){
  var v=table[index/2];
  if(index%2==0)v.x=-v.x;
  return v;
 }
 static bool PuffReady(){
  if(puff)return true;
  if(noPuff)return false;
  var shader=Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/Particles/Unlit");
  if(!shader){noPuff=true;Plugin.log.LogWarning("Smoke off: no particle shader found");return false;}
  const int n=64;
  var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   float dx=(x+.5f)/n*2-1,dy=(y+.5f)/n*2-1;
   float a=Mathf.Clamp01(1-Mathf.Sqrt(dx*dx+dy*dy));
   texture.SetPixel(x,y,new Color(1,1,1,a*a*(3-2*a)));
  }
  texture.Apply();
  puff=new Material(shader){mainTexture=texture};
  return true;
 }
 // World particles would jump when the game moves its origin, so follow the origin.
 static System.Reflection.FieldInfo originField;
 static bool originSearched;
 internal static Transform Origin(){
  if(!originSearched){
   originSearched=true;
   var type=AccessTools.TypeByName("Datum");
   if(type!=null)originField=type.GetField("origin",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
  }
  var field=originField;
  if(field==null)return null;
  return field.GetValue(null) as Transform;
 }
}
}
