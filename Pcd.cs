using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Vector2080 {
// F-35 panoramic cockpit display, drawn over the panel where the FS-12 screen was.
// Four portals, each with a main page and a smaller one below. Pages are in Mfd.cs.
public partial class Driver {
 internal static bool PcdEnabled=true,PcdMetric=false;
 internal static KeyCode PcdCursorKey=KeyCode.RightControl;
 internal static string PcdFontName="Consolas";

 const float PW=1280,PH=510;
 static readonly Color Back=new Color(.004f,.012f,.022f,1),Panel=new Color(.030f,.066f,.100f,1),Head=new Color(.055f,.125f,.185f,1),
  Key=new Color(.075f,.165f,.240f,1),Frame=new Color(.17f,.36f,.48f,1),Cyan=new Color(.31f,.85f,1,1),Green=new Color(.33f,.94f,.54f,1),
  Amber=new Color(1,.71f,.18f,1),Red=new Color(1,.27f,.22f,1),White=new Color(.92f,.96f,.98f,1),Dim=new Color(.54f,.66f,.74f,1),
  Sky=new Color(.05f,.30f,.58f,1),Ground=new Color(.36f,.21f,.07f,1);

 GameObject pcdRoot,cursorRoot;
 PcdShapes backShapes,liveShapes,cursorShapes;
 Font pcdFont;
 MeshRenderer feedQuad;
 Mesh feedMesh;
 Material feedMaterial;
 RenderTexture feedTexture;
 Vector3[] panelFull;
 bool pcdFailed,panelMoved,cursorHeld,cursorWasVisible;
 CursorLockMode cursorWasLocked;
 float nextPcd;
 string feedSource="";
 Rect feedArea,cameraArea;

 // With the nose gone the panoramic display dies and the game's own screen shows.
 bool NoseLost(){
  var z=zones.Find(x=>x.name=="nose");
  return z!=null&&(z.lost||!z.part||Broken(z.part));
 }

 void PcdUpdate(bool cockpit){
  if(!PcdEnabled||pcdFailed||preview||!GameManager.IsLocalAircraft(ac))return;
  try{
   // Without the donor screen there is no layer or panel to draw on.
   if(!cockpit||gone||CockpitLost()||NoseLost()||!source||!panel){PcdHide();return;}
   if(!pcdRoot)PcdBuild();
   pcdRoot.SetActive(true);
   standbyRoot.SetActive(true);
   PcdCursor();

   var camera=TargetCamera();
   bool live=camera&&camera.isActiveAndEnabled;
   if(Time.unscaledTime>=nextPcd){
    nextPcd=Time.unscaledTime+(BootTime()<BootPortals+BootPulse?.033f:.066f);
    PcdDraw(PcdTargets(),live);
    StandbyDraw();
   }
   bool show=live&&cameraArea.width>0;
   Feed(show?camera.targetTexture:null,show,cameraArea);
  }catch(Exception e){
   pcdFailed=true;
   Plugin.log.LogError("PCD failed, classic display restored: "+e);
   PcdHide();
  }
 }

 void PcdHide(){
  cursorLatched=false;
  CursorRelease();
  if(pcdRoot)pcdRoot.SetActive(false);
  if(standbyRoot)standbyRoot.SetActive(false);
  if(feedQuad)feedQuad.enabled=false;
  if(panelMoved&&panelMesh){panelMesh.vertices=panelFull;panelMesh.RecalculateBounds();panelMoved=false;}
 }

 bool cursorLatched,wasLatched;
 float cursorPressed,flashUntil;
 Rect flashRect;
 // Hold the cursor key to point at the display, or tap it to leave the pointer
 // on until the next tap.
 void PcdCursor(){
  if(Input.GetKeyDown(PcdCursorKey)){wasLatched=cursorLatched;cursorLatched=false;cursorPressed=Time.unscaledTime;}
  if(Input.GetKeyUp(PcdCursorKey))cursorLatched=!wasLatched&&Time.unscaledTime-cursorPressed<.3f;
  if(!cursorLatched&&!Input.GetKey(PcdCursorKey)){CursorRelease();return;}
  if(!cursorHeld){cursorHeld=true;cursorWasLocked=Cursor.lockState;cursorWasVisible=Cursor.visible;}
  Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
  cursorShapes.Clear();
  var view=Camera.main;
  Vector2 at;
  if(view&&PanelPoint(view.ScreenPointToRay(Input.mousePosition),out at)){
   var point=new Vector2((at.x-PageOrigin.x)/Sx,(at.y-PageOrigin.y)/Sy);
   Touch(point);
   cursorShapes.Line(at+new Vector2(-12,0),at+new Vector2(12,0),3,Color.white);
   cursorShapes.Line(at+new Vector2(0,-12),at+new Vector2(0,12),3,Color.white);
  }else touching=false;
  cursorShapes.Apply();
 }
 bool touching,touchDrags,dragged;
 Vector2 touchFrom;Rect touchRect;
 internal static bool TouchSounds=true;
 static AudioClip clickClip;AudioSource clicker;
 void Fill(Rect r,float alpha)=>cursorShapes.Box(PageOrigin.x+r.x*Sx,PageOrigin.y+r.y*Sy,r.width*Sx,r.height*Sy,new Color(1,1,1,alpha));
 // Keys act on release, so sliding off a key cancels the press. Right click goes back.
 void Touch(Vector2 point){
  int over=FindTap(point);
  if(over>=0&&taps[over].r.width<RW){
   // Outline what a click would press.
   var r=taps[over].r;
   var box=new Rect(PageOrigin.x+r.x*Sx,PageOrigin.y+r.y*Sy,r.width*Sx,r.height*Sy);
   cursorShapes.Box(box.x,box.y,box.width,2,Color.white);cursorShapes.Box(box.x,box.yMax-2,box.width,2,Color.white);
   cursorShapes.Box(box.x,box.y,2,box.height,Color.white);cursorShapes.Box(box.xMax-2,box.y,2,box.height,Color.white);
  }
  if(Time.unscaledTime<flashUntil)Fill(flashRect,.3f);
  WheelRange(point);
  if(Input.GetMouseButtonDown(1)){
   if(point.x<300)alt0=-1;else if(point.x<600)alt1=-1;else if(point.x<900)alt2=-1;else alt3=-1;
   nextPcd=0;Click();
  }
  if(Input.GetMouseButtonDown(0)){
   touching=true;dragged=false;touchFrom=point;touchDrags=OnSituation(point);
   touchRect=over<0?new Rect():taps[over].r;
  }
  if(!touching)return;
  float slide=point.y-touchFrom.y;
  if(touchDrags&&Mathf.Abs(slide)>=40){StepRange(slide<0?-1:1);touchFrom=point;dragged=true;}
  // Contacts drift a little between redraws, so allow for that.
  bool same=!dragged&&over>=0&&(taps[over].r.center-touchRect.center).sqrMagnitude<400;
  if(Input.GetMouseButtonUp(0)){
   touching=false;
   if(!same)return;
   flashRect=taps[over].r;flashUntil=Time.unscaledTime+.15f;
   taps[over].action();nextPcd=0;Click();
  }else if(!Input.GetMouseButton(0))touching=false;
  else if(same&&touchRect.width<RW)Fill(touchRect,.2f);
 }
 void Click(){
  if(!TouchSounds)return;
  if(!clickClip){
   // A fingertip on glass: a brief soft knock with a little contact noise, no tone.
   var data=new float[960];var noise=new System.Random(7);float soft=0;
   for(int i=0;i<data.Length;i++){
    float t=i/24000f;
    soft+=((float)noise.NextDouble()*2-1-soft)*.35f;
    float attack=Mathf.Min(1,i/12f);
    data[i]=attack*(soft*.9f*Mathf.Exp(-t/.0018f)+Mathf.Sin(6.2832f*190*t)*.7f*Mathf.Exp(-t/.0055f));
   }
   clickClip=AudioClip.Create("Vector_touch",data.Length,1,24000,false);
   clickClip.SetData(data,0);
  }
  if(!clicker){clicker=gameObject.AddComponent<AudioSource>();clicker.playOnAwake=false;clicker.spatialBlend=0;}
  clicker.PlayOneShot(clickClip,.55f);
 }
 void CursorRelease(){
  touching=false;
  if(!cursorHeld)return;
  cursorHeld=false;
  Cursor.lockState=cursorWasLocked;Cursor.visible=cursorWasVisible;
  if(cursorShapes){cursorShapes.Clear();cursorShapes.Apply();}
 }
 // Where a ray from the eye meets the display, in display pixels.
 bool PanelPoint(Ray ray,out Vector2 at){
  at=Vector2.zero;
  var from=skin.transform.InverseTransformPoint(ray.origin);
  var way=skin.transform.InverseTransformDirection(ray.direction);
  var corner=OnPanel(0,0,.002f);
  var across=OnPanel(PW,0,.002f)-corner;
  var down=OnPanel(0,PH,.002f)-corner;
  var normal=Vector3.Cross(across,down);
  float facing=Vector3.Dot(way,normal);
  if(Mathf.Abs(facing)<.000001f)return false;
  float t=Vector3.Dot(corner-from,normal)/facing;
  if(t<0)return false;
  var p=from+way*t-corner;
  at=new Vector2(Vector3.Dot(p,across)/across.sqrMagnitude*PW,Vector3.Dot(p,down)/down.sqrMagnitude*PH);
  return at.x>=0&&at.x<=PW&&at.y>=0&&at.y<=PH;
 }

 // Where the camera image goes. Normally the camera's own texture on our quad.
 // If that cannot be found, the whole FS-12 screen is shrunk into the portal,
 // so the targeting picture is never lost.
 void Feed(Texture texture,bool show,Rect area){
  var direct=texture as RenderTexture;
  string now=!show?"none":direct?"camera "+direct.width+"x"+direct.height:"classic screen fallback";
  if(area!=feedArea){feedArea=area;feedTexture=null;panelMoved=false;}
  if(now!=feedSource){
   feedSource=now;
   if(Plugin.Verbose)Plugin.trace?.LogInfo("PCD feed: "+now+" donor texture="+(source.sharedMaterial&&source.sharedMaterial.mainTexture?source.sharedMaterial.mainTexture.name:"none"));
  }
  if(!show){feedQuad.enabled=false;panel.enabled=false;return;}
  if(direct){
   panel.enabled=false;
   if(!feedMaterial||feedTexture!=direct){
    if(feedMaterial)Destroy(feedMaterial);
    // Copy the donor screen material so brightness and colour match the game.
    feedMaterial=new Material(source.sharedMaterial);
    float shape=direct.width/(float)direct.height,wide=area.width/area.height;
    bool crop=wide>2.2f&&wide>shape;
    float keep=crop?shape/wide:1;
    foreach(var name in feedMaterial.GetTexturePropertyNames())
     if(feedMaterial.GetTexture(name)){
      feedMaterial.SetTexture(name,direct);
      feedMaterial.SetTextureScale(name,new Vector2(1,keep));
      feedMaterial.SetTextureOffset(name,new Vector2(0,(1-keep)*.5f));
     }
    feedMaterial.mainTexture=direct;
    feedTexture=direct;
    PcdQuad(feedMesh,crop?area:Fit(area,shape),.004f);
   }
   feedQuad.sharedMaterial=feedMaterial;
   feedQuad.gameObject.layer=source.gameObject.layer;
   feedQuad.enabled=true;
  }else{
   feedQuad.enabled=false;
   if(!panelMoved){PcdQuad(panelMesh,Fit(area,2.5f),.004f);panelMoved=true;}
  }
 }
 static Rect Fit(Rect area,float aspect){
  float w=area.width,h=w/aspect;
  if(h>area.height){h=area.height;w=h*aspect;}
  return new Rect(area.x+(area.width-w)*.5f,area.y+(area.height-h)*.5f,w,h);
 }
 // Display pixels (from the top left) to the panel plane.
 static Vector3 OnPanel(float x,float y,float lift){
  float v=1-y/PH;
  return new Vector3(-.2537f+x/PW*.5095f,.5148f+v*.1996f,6.1963f+v*.0367f)+new Vector3(0,.181f,-.983f)*lift;
 }
 static void PcdQuad(Mesh mesh,Rect r,float lift){
  mesh.vertices=new[]{OnPanel(r.x,r.y+r.height,lift),OnPanel(r.x,r.y,lift),OnPanel(r.x+r.width,r.y,lift),OnPanel(r.x+r.width,r.y+r.height,lift)};
  mesh.RecalculateBounds();mesh.RecalculateNormals();
 }

 GameObject PcdCanvas(string name,float lift){
  var root=new GameObject(name,typeof(RectTransform));
  root.transform.SetParent(skin.transform,false);
  root.layer=source.gameObject.layer;
  var canvas=root.AddComponent<Canvas>();
  canvas.renderMode=RenderMode.WorldSpace;
  var rect=(RectTransform)root.transform;
  rect.sizeDelta=new Vector2(PW,PH);
  rect.localScale=Vector3.one*(.5095f/PW);
  rect.localPosition=OnPanel(PW*.5f,PH*.5f,lift);
  rect.localRotation=Quaternion.LookRotation(new Vector3(0,-.036f,.196f),new Vector3(0,.196f,.036f));
  return root;
 }
 void PcdBuild(){
  panelFull=panelMesh.vertices;
  pcdFont=PcdFont();
  pcdRoot=PcdCanvas("Vector PCD",.002f);
  backShapes=Shapes(pcdRoot.transform);
  backShapes.Box(0,0,PW,PH,Back);
  PageBuild();
  // Above the camera picture, so the pointer never goes behind it.
  cursorRoot=PcdCanvas("Vector PCD cursor",.006f);
  cursorShapes=Shapes(cursorRoot.transform);

  StandbyBuild();
  bootStart=PcdBootEnabled?Time.unscaledTime:-100;

  var quad=new GameObject("Vector PCD feed");
  quad.transform.SetParent(skin.transform,false);
  feedMesh=new Mesh{name="Vector PCD feed"};
  PcdQuad(feedMesh,new Rect(0,0,10,10),.004f);
  feedMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
  feedMesh.triangles=new[]{0,1,2,0,2,3};
  quad.AddComponent<MeshFilter>().sharedMesh=feedMesh;
  feedQuad=quad.AddComponent<MeshRenderer>();
  feedQuad.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  feedQuad.enabled=false;
  Plugin.trace?.LogInfo("PCD built, font="+(pcdFont?pcdFont.name:"missing"));
  var manager=ac.weaponManager;
  // Names needed to add the selected-weapon box later.
  if(manager)Plugin.trace?.LogInfo("PCD weapon manager fields: "+string.Join(", ",manager.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Select(f=>f.FieldType.Name+" "+f.Name).ToArray()));
 }
 PcdShapes Shapes(Transform parent){
  var g=new GameObject("shapes",typeof(RectTransform));
  g.layer=pcdRoot.layer;
  var r=(RectTransform)g.transform;
  r.SetParent(parent,false);
  r.sizeDelta=new Vector2(PW,PH);
  var s=g.AddComponent<PcdShapes>();
  s.raycastTarget=false;
  return s;
 }
 Text Label(Transform parent,float x,float y,float w,float h,int size,Color colour,TextAnchor anchor){
  var g=new GameObject("text",typeof(RectTransform));
  g.layer=pcdRoot.layer;
  var r=(RectTransform)g.transform;
  r.SetParent(parent,false);
  r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
  r.anchoredPosition=new Vector2(x,-y);
  r.sizeDelta=new Vector2(w,h);
  var t=g.AddComponent<Text>();
  t.font=pcdFont;t.fontSize=size;t.color=colour;t.alignment=anchor;t.raycastTarget=false;
  t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Truncate;
  return t;
 }
 static Font PcdFont(){
  try{
   var installed=Font.GetOSInstalledFontNames();
   foreach(var wanted in new[]{PcdFontName,"Consolas","Lucida Console","Courier New"})
    if(installed.Contains(wanted)){var mono=Font.CreateDynamicFontFromOSFont(wanted,40);if(mono)return mono;}
  }catch(Exception){}
  foreach(var name in new[]{"LegacyRuntime.ttf","Arial.ttf"}){
   try{var f=Resources.GetBuiltinResource<Font>(name);if(f)return f;}catch(Exception){}
  }
  return Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault();
 }

 // Game members are read by name, so a game update blanks a value
 // instead of stopping the build.
 static readonly Dictionary<Type,Dictionary<string,MemberInfo>> members=new Dictionary<Type,Dictionary<string,MemberInfo>>();
 internal static object Member(object owner,string name){
  if(owner==null)return null;
  Dictionary<string,MemberInfo> known;
  if(!members.TryGetValue(owner.GetType(),out known))members[owner.GetType()]=known=new Dictionary<string,MemberInfo>();
  MemberInfo member;
  if(!known.TryGetValue(name,out member)){
   for(var t=owner.GetType();t!=null&&member==null;t=t.BaseType){
    const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
    member=(MemberInfo)t.GetField(name,f)??t.GetProperty(name,f);
   }
   known[name]=member;
  }
  var field=member as FieldInfo;
  if(field!=null)return field.GetValue(owner);
  var property=member as PropertyInfo;
  return property!=null?property.GetValue(owner,null):null;
 }
 Camera TargetCamera(){
  var pod=Member(ac,"targetCam") as UnityEngine.Object;
  return pod?Member(pod,"cam") as Camera:null;
 }
 readonly List<Unit> targetBuffer=new List<Unit>();
 List<Unit> PcdTargets(){
  targetBuffer.Clear();
  var list=Member(ac.weaponManager,"targetList") as IEnumerable;
  if(list!=null)foreach(var item in list){
   var u=item as Unit;
   if(u&&!u.disabled)targetBuffer.Add(u);
  }
  return targetBuffer;
 }

 void Clipped(Vector2 a,Vector2 b,float width,Color colour,Rect r){
  float t0=0,t1=1;
  var d=b-a;
  var p=new[]{-d.x,d.x,-d.y,d.y};
  var q=new[]{a.x-r.xMin,r.xMax-a.x,a.y-r.yMin,r.yMax-a.y};
  for(int i=0;i<4;i++){
   if(Mathf.Abs(p[i])<.0001f){if(q[i]<0)return;continue;}
   float t=q[i]/p[i];
   if(p[i]<0)t0=Mathf.Max(t0,t);else t1=Mathf.Min(t1,t);
  }
  if(t0<t1)liveShapes.Line(a+d*t0,a+d*t1,width,colour);
 }

 Vector3 Flat(Vector3 position){var d=position-transform.position;d.y=0;return d;}
 static Vector2 Around(float degrees){float a=degrees*Mathf.Deg2Rad;return new Vector2(Mathf.Sin(a),-Mathf.Cos(a));}
 void Diamond(Vector2 c,float r,Color colour){
  Vector2 up=c+new Vector2(0,-r),right=c+new Vector2(r,0),low=c+new Vector2(0,r),left=c+new Vector2(-r,0);
  liveShapes.Line(up,right,3,colour);liveShapes.Line(right,low,3,colour);
  liveShapes.Line(low,left,3,colour);liveShapes.Line(left,up,3,colour);
 }

 static string Name(Unit u){
  var name=u.definition?u.definition.unitName:u.name;
  return name.Length>24?name.Substring(0,24):name;
 }
 // Everything being jammed, then radars heard but not jammed.
 struct JamRow { public string name,state; public float bearing,km,amount; public Color colour; }
 List<JamRow> JamRows(){
  var rows=new List<JamRow>();
  if(ewChannels>0)foreach(var u in ewQueue)if(u&&ewAmount.ContainsKey(u))rows.Add(Row(u,ewAmount[u]));
  foreach(var x in emitters)if(x.unit&&(ewChannels==0||!ewAmount.ContainsKey(x.unit)))rows.Add(Row(x.unit,0));
  return rows;
 }
 JamRow Row(Unit u,float amount){
  var d=u.transform.position-transform.position;
  var missile=u as Missile;
  var heard=emitters.Find(x=>x.unit==u);
  var row=new JamRow{name=Name(u),amount=amount,km=d.magnitude/1000,
   bearing=Mathf.Repeat(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,360)};
  if(missile){row.name=missile.GetSeekerType()+" "+row.name;row.state=missile.targetID==ac.persistentID?"INBOUND":"ESCORT";row.colour=Red;}
  else if(heard==null){row.state="SEARCH";row.colour=Green;}
  else if(heard.locking){row.state="LOCK";row.colour=Red;}
  else{row.state="PAINT";row.colour=Amber;}
  if(row.name.Length>18)row.name=row.name.Substring(0,18);
  return row;
 }
 void PcdEnd(){
  CursorRelease();
  if(feedMaterial)Destroy(feedMaterial);
  if(feedMesh)Destroy(feedMesh);
 }
}

// Flat-colour boxes and lines, in display pixels from the top left.
[RequireComponent(typeof(CanvasRenderer))]
public class PcdShapes:MaskableGraphic {
 readonly List<UIVertex> corners=new List<UIVertex>();
 public float ox=640,oy=255; // half the canvas size
 public void Clear(){corners.Clear();}
 public void Apply(){SetVerticesDirty();}
 void Add(Vector2 p,Color colour){
  var v=UIVertex.simpleVert;
  v.position=new Vector3(p.x-ox,oy-p.y,0);
  v.color=colour;
  corners.Add(v);
 }
 public void Box(float x,float y,float w,float h,Color colour){
  if(w<=0||h<=0)return;
  Add(new Vector2(x,y+h),colour);Add(new Vector2(x,y),colour);Add(new Vector2(x+w,y),colour);Add(new Vector2(x+w,y+h),colour);
  SetVerticesDirty();
 }
 public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color colour){
  Add(a,colour);Add(b,colour);Add(c,colour);Add(d,colour);
  SetVerticesDirty();
 }
 public void Line(Vector2 a,Vector2 b,float width,Color colour){
  var d=(b-a).normalized;
  var n=new Vector2(-d.y,d.x)*(width*.5f);
  Add(a-n,colour);Add(a+n,colour);Add(b+n,colour);Add(b-n,colour);
  SetVerticesDirty();
 }
 protected override void OnPopulateMesh(VertexHelper vh){
  vh.Clear();
  for(int i=0;i+3<corners.Count;i+=4){
   int k=vh.currentVertCount;
   for(int j=0;j<4;j++)vh.AddVert(corners[i+j]);
   vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
  }
 }
}
}
