using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Vector2080 {
// The clone still carries the FS-12's icons and text. Fields are found by what
// they hold, so this does not depend on the game's field names. Anything shared
// with the FS-12 is copied before it is changed.
static class Identity {
 const string Description="The F-35A is a stealth fighter that never has to fight alone. Launch up to four loyal wingman drones to strike targets and jam threats. A nose laser burns down incoming missiles, the panoramic touchscreen puts the battle at your fingertips, and night vision and thermal let you see through your own airframe. When hit, its skin tears and whole sections break away.";
 static byte[] png;
 static int texts,icons;

 public static void Apply(ScriptableObject definition){
  texts=icons=0;
  Walk(definition,"definition",true,0,new HashSet<object>());
  Plugin.trace?.LogInfo("Identity: replaced "+texts+" texts and "+icons+" icons");
 }
 static bool Walk(object o,string path,bool root,int depth,HashSet<object> seen){
  if(!seen.Add(o))return false;
  bool changed=false;
  for(var type=o.GetType();type!=null&&type!=typeof(object)&&type!=typeof(ScriptableObject)&&type!=typeof(Object);type=type.BaseType){
   foreach(var field in type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)){
    try{
     var value=field.GetValue(o);
     if(value==null)continue;
     var name=path+"."+field.Name;
     var text=value as string;
     if(text!=null){
      if(!text.Contains("Revoker")&&!text.Contains("FS-12"))continue;
      var replacement=text.Length>60||field.Name.ToLowerInvariant().Contains("desc")?Description:
       text.Replace("FS-12 Revoker","F-35A").Replace("Revoker","F-35A").Replace("FS-12","F-35A");
      field.SetValue(o,replacement);texts++;changed=true;
      Plugin.trace?.LogInfo("Identity text: "+name);
     }else if(value is Sprite){
      var sprite=(Sprite)value;
      if(!sprite)continue;
      var label=(field.Name+" "+sprite.name).ToLowerInvariant();
      if(!root&&!label.Contains("icon")&&!label.Contains("fs-12")&&!label.Contains("fs12")&&!label.Contains("fighter1")){
       Plugin.trace?.LogInfo("Identity kept sprite: "+name+" "+sprite.name);continue;
      }
      field.SetValue(o,Icon(sprite));icons++;changed=true;
      Plugin.trace?.LogInfo("Identity icon: "+name+" was "+sprite.name+" "+sprite.rect.width+"x"+sprite.rect.height);
     }else if(depth<3){
      var kind=value.GetType();
      // Other units and weapons keep their own names and icons.
      if(kind.Name.EndsWith("Definition")||kind.Name.EndsWith("Mount"))continue;
      if(value is ScriptableObject){
       var copy=Object.Instantiate((ScriptableObject)value);
       copy.name=((ScriptableObject)value).name;
       if(Walk(copy,name,false,depth+1,seen)){field.SetValue(o,copy);changed=true;}
       else Object.Destroy(copy);
      }else if(!(value is Object)&&!(value is Delegate)&&!(value is System.Collections.IEnumerable)&&!kind.IsPrimitive&&!kind.IsEnum&&
        (kind.Namespace==null||!kind.Namespace.StartsWith("System")&&!kind.Namespace.StartsWith("UnityEngine"))){
       if(Walk(value,name,false,depth+1,seen)){field.SetValue(o,value);changed=true;}
      }
     }
    }catch(Exception e){Plugin.log.LogWarning("Identity "+field.Name+": "+e.Message);}
   }
  }
  return changed;
 }
 // Same on-screen size and pivot as the sprite it replaces.
 static Sprite Icon(Sprite old){
  if(png==null)using(var stream=typeof(Plugin).Assembly.GetManifestResourceStream("Icon"))using(var memory=new MemoryStream()){
   stream.CopyTo(memory);png=memory.ToArray();
  }
  var texture=new Texture2D(2,2,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
  if(!ImageConversion.LoadImage(texture,png,true))throw new Exception("Icon decode");
  var rect=old.rect;
  var pivot=new Vector2(old.pivot.x/rect.width,old.pivot.y/rect.height);
  float perUnit=old.pixelsPerUnit*texture.width/Mathf.Max(rect.width,rect.height);
  var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),pivot,perUnit,0,SpriteMeshType.FullRect);
  sprite.name="Vector icon";
  return sprite;
 }
}
}
