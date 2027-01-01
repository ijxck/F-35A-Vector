using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Vector2080 {
// Symbols over the look-through window: frame, aiming cross, mode line and, in
// both night and thermal, a NATO symbol over each unit. Selected targets are
// boxed, and pointed to when they are outside the window.
public partial class Driver {
 GUIStyle dasText;
 // Own text style: the threat overlay's may not exist yet.
 void DasText(Vector2 top,string text,float scale){
  var box=new Rect(top.x-160*scale,top.y,320*scale,60*scale);
  var colour=GUI.color;
  GUI.color=new Color(0,0,0,colour.a*.85f);
  GUI.Label(new Rect(box.x+1.5f,box.y+1.5f,box.width,box.height),text,dasText);
  GUI.color=colour;
  GUI.Label(box,text,dasText);
 }
 void DasSymbols(){
  if(dasMode==0||!dasShown||!dasMain||!dasScreen||!dasScreen.activeSelf)return;
  float scale=Screen.height/1080f,half=Screen.height*DasShare*.5f,width=Mathf.Max(1,2*scale);
  var centre=new Vector2(Screen.width*.5f,Screen.height*.5f);
  if(dasText==null)dasText=new GUIStyle(GUI.skin.label){alignment=TextAnchor.UpperCenter,fontStyle=FontStyle.Bold};
  dasText.fontSize=Mathf.RoundToInt(16*scale);
  var old=GUI.color;
  var symbol=new Color(.55f,1,.65f,.85f);
  GUI.color=symbol;
  Brackets(centre,half*.96f,width);
  float gap=10*scale,arm=14*scale;
  Line(centre.x-gap-arm,centre.y,arm,width);Line(centre.x+gap,centre.y,arm,width);
  Line(centre.x,centre.y-gap-arm,width,arm);Line(centre.x,centre.y+gap,width,arm);
  string mode=dasMode==1?"NIGHT":"IR "+PaletteNames[dasPalette];
  DasText(centre+new Vector2(0,-half*.93f),"DAS  "+mode+"  x"+ZoomFactor,scale);
  if(dasMarks)DasMarks(centre,half,scale,width);
  GUI.color=old;
 }

 // ---------- Which units get a symbol (twice a second) ----------
 class Mark {
  public Unit unit;public NatoIcons.Side side;public NatoIcons.Kind kind;
  public bool selected,incoming;public float range;public string distance;
  public Vector2 offset;public int rank;
 }
 readonly List<Mark> dasSeen=new List<Mark>(),dasDrawn=new List<Mark>();
 readonly List<Vector2> dasPlaced=new List<Vector2>();
 readonly List<bool> dasRoom=new List<bool>();
 readonly HashSet<Unit> dasAdded=new HashSet<Unit>();
 void DasMarkScan(){
  dasSeen.Clear();
  if(!dasMarks)return;
  var added=dasAdded;added.Clear();
  var list=ac.weaponManager?ac.weaponManager.GetTargetList():null;
  // Selected targets are marked even behind a hill or past the sensor range.
  if(list!=null)foreach(var u in list)DasMark(u,true,added);
  if(dasMode==2){foreach(var t in dasTargets)DasMark(t.unit,false,added);return;}
  var main=Camera.main;
  if(!main)return;
  var eye=main.transform.position;
  foreach(var unit in UnitRegistry.allUnits){
   if(!unit||unit==ac||unit.disabled)continue;
   var kind=unit.GetType().Name;
   if(kind.Contains("Building")||kind.Contains("Scenery"))continue;
   var at=unit.transform.position+Vector3.up*2;
   if((at-eye).sqrMagnitude>HotRange*HotRange||DasBlocked(eye,at))continue;
   DasMark(unit,false,added);
  }
 }
 void DasMark(Unit u,bool selected,HashSet<Unit> added){
  if(!u||u==ac||u.disabled||!added.Add(u))return;
  var side=u.NetworkHQ==null?NatoIcons.Side.Unknown:u.NetworkHQ==ac.NetworkHQ?NatoIcons.Side.Friend:NatoIcons.Side.Hostile;
  var missile=u as Missile;
  dasSeen.Add(new Mark{unit=u,side=side,kind=DasKind(u),selected=selected,
   incoming=missile&&missile.targetID==ac.persistentID,
   distance=DasRange(Vector3.Distance(u.transform.position,ac.transform.position))});
 }
 // Told apart by the game's type, then by words in the unit's name.
 static readonly Dictionary<object,NatoIcons.Kind> dasKinds=new Dictionary<object,NatoIcons.Kind>();
 static NatoIcons.Kind DasKind(Unit u){
  if(u is Missile)return NatoIcons.Kind.Missile;
  var d=u.definition;
  // One answer per unit type, so the name is only put together once.
  object key=d?(object)d:u.GetType();
  NatoIcons.Kind kind;
  if(dasKinds.TryGetValue(key,out kind))return kind;
  var aircraft=d as AircraftDefinition;
  string name=d?d.unitName+" "+(aircraft?aircraft.code:"")+" "+d.jsonKey:u.name;
  if(u is Aircraft)
   kind=Named(name,@"SAH-|UH-|VL-|Chicane|Ibis|Tarantula|Heli")?NatoIcons.Kind.Rotary:
    Named(name,@"\bQ-\d|Drone|UAV|UCAV")?NatoIcons.Kind.Uav:NatoIcons.Kind.FixedWing;
  else if(u.GetType().Name.Contains("Ship"))kind=NatoIcons.Kind.Ship;
  else kind=
    Named(name,@"SAM\b|AAA|SPAAG|\bAA\b|Anti.?Air|CIWS|MANPAD|Air Defen")?NatoIcons.Kind.AirDefence:
    Named(name,@"Radar")?NatoIcons.Kind.Radar:
    Named(name,@"Artillery|Howitzer|MLRS|Mortar|SPG\b|Rocket")?NatoIcons.Kind.Artillery:
    Named(name,@"IFV|APC|AFV")?NatoIcons.Kind.Mechanised:
    Named(name,@"MBT|Tank\b(?!er)")?NatoIcons.Kind.Armour:
    Named(name,@"Truck|HLT|Supply|Fuel|Ammo|Munition|Tanker|Logistic")?NatoIcons.Kind.Supply:NatoIcons.Kind.Ground;
  // Listed once, so a unit with the wrong symbol can be reported and fixed.
  Plugin.trace?.LogInfo("DAS symbol: "+kind+" for "+u.GetType().Name+"|"+name);
  return dasKinds[key]=kind;
 }
 static bool Named(string name,string words)=>Regex.IsMatch(name,words,RegexOptions.IgnoreCase);

 // ---------- Drawing ----------
 static readonly Dictionary<int,Texture2D> dasIcons=new Dictionary<int,Texture2D>();
 static Texture2D DasIcon(NatoIcons.Side side,NatoIcons.Kind kind){
  int key=(int)side*100+(int)kind;
  Texture2D icon;
  if(dasIcons.TryGetValue(key,out icon)&&icon)return icon;
  const int size=64;
  icon=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
  icon.LoadRawTextureData(NatoIcons.Draw(side,kind,size));
  icon.Apply(false,true);
  return dasIcons[key]=icon;
 }
 // The standard's colours.
 static Color DasColour(NatoIcons.Side side)=>
  side==NatoIcons.Side.Friend?new Color(.5f,.88f,1):side==NatoIcons.Side.Hostile?new Color(1,.36f,.33f):
  side==NatoIcons.Side.Neutral?new Color(.67f,1,.67f):new Color(1,1,.5f);
 static string DasRange(float metres)=>(metres/1000).ToString(metres<9950?"F1":"F0");

 void DasMarks(Vector2 centre,float half,float scale,float width){
  float focal=DasFocal()*ZoomFactor,edge=half*.9f,nearest=half*.3f;
  dasDrawn.Clear();dasPlaced.Clear();
  foreach(var m in dasSeen){
   var unit=m.unit;
   if(!unit||unit.disabled)continue;
   var local=dasMain.transform.InverseTransformPoint(unit.transform.position);
   m.range=Vector3.Distance(unit.transform.position,ac.transform.position);
   bool inside=local.z>1;
   if(inside){
    m.offset=new Vector2(local.x,-local.y)/local.z*focal;
    inside=Mathf.Abs(m.offset.x)<edge&&Mathf.Abs(m.offset.y)<edge;
   }
   if(!inside){
    if(!m.selected&&!m.incoming)continue;
    // Pointer on the window's edge, towards the unit.
    var way=new Vector2(local.x,-local.y);
    way=way.sqrMagnitude<1e-4f?Vector2.up:way.normalized;
    var at=centre+way*(edge/Mathf.Max(Mathf.Abs(way.x),Mathf.Abs(way.y)));
    GUI.color=DasColour(m.side);
    Arrow(at,Mathf.Atan2(way.x,-way.y)*Mathf.Rad2Deg,scale);
    DasSymbol(at-way*30*scale,m,28*scale);
    DasText(at-way*30*scale+new Vector2(0,13*scale),m.distance,scale);
    continue;
   }
   // Drawn last is drawn on top: threats, then selections, air, ground.
   m.rank=m.incoming?0:m.selected?1:NatoIcons.Air(m.kind)?2:3;
   dasDrawn.Add(m);
  }
  dasDrawn.Sort((a,b)=>a.rank!=b.rank?a.rank.CompareTo(b.rank):a.range.CompareTo(b.range));
  Mark focus=null,first=null;
  foreach(var m in dasDrawn){
   if(m.offset.magnitude<nearest){nearest=m.offset.magnitude;focus=m;}
   if(m.selected&&first==null)first=m;
  }
  // Choose from the most important down which symbols have room.
  var room=dasRoom;room.Clear();
  for(int i=0;i<dasDrawn.Count;i++){
   var m=dasDrawn[i];
   bool crowded=false;
   foreach(var p in dasPlaced)if((p-m.offset).sqrMagnitude<576*scale*scale){crowded=true;break;}
   room.Add(m.rank<2||m==focus||!crowded&&dasPlaced.Count<40);
   if(room[i])dasPlaced.Add(m.offset);
  }
  for(int i=dasDrawn.Count-1;i>=0;i--){
   var m=dasDrawn[i];
   var at=centre+m.offset;
   var colour=DasColour(m.side);
   // Friends are dimmer, so hostiles stand out.
   if(m.side==NatoIcons.Side.Friend&&!m.selected)colour.a=.7f;
   if(m.incoming&&Time.time*5%1>.6f)colour.a=.25f;
   GUI.color=colour;
   // The mark on the unit itself stays clear of its heat picture.
   Line(at.x-2*scale,at.y-2*scale,4*scale,4*scale);
   if(!room[i])continue;
   bool big=m.selected||m.incoming||m==focus;
   float size=(big?38:28)*scale,lift=(big?22:11)*scale;
   if(big)Brackets(at,14*scale,width);
   Line(at.x-width*.5f,at.y-lift,width,lift-(big?14:4)*scale);
   var icon=at-new Vector2(0,lift+size*.5f);
   DasSymbol(icon,m,size);
   if(m==focus||m==first){
    var away=m.unit.transform.position-ac.transform.position;
    string name=m.unit.definition?m.unit.definition.unitName:m.unit.name;
    DasText(at+new Vector2(0,19*scale),
     name+"\n"+m.side.ToString().ToUpper()+"  "+DasRange(m.range)+" km  "+(away.y>=0?"+":"")+away.y.ToString("F0")+" m",scale);
   }else if(m.side!=NatoIcons.Side.Friend)
    DasText(icon+new Vector2(size*.5f+18*scale,-10*scale),m.distance,scale);
  }
 }
 static void DasSymbol(Vector2 at,Mark m,float size){
  GUI.DrawTexture(new Rect(at.x-size*.5f,at.y-size*.5f,size,size),DasIcon(m.side,m.kind));
 }
}
}
