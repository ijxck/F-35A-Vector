using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace Vector2080 {
public partial class Driver {

 static readonly FieldInfo speedField=Field<LandingGear>("wheelSpeed");
 Renderer panel,source,glass;
 Transform eye;
 Vector3 initialEye;
 Material tint;
 MaterialPropertyBlock displayProperties;
 Mesh panelMesh;
 readonly List<Tire> tires=new List<Tire>();
 readonly RaycastHit[] hits=new RaycastHit[24];
 static void FixedEngine(GameObject go){
  var engines=go.GetComponentsInChildren<Turbojet>(true);
  foreach(var jet in engines){
   Field<Turbojet>("thrustVectoring").SetValue(jet,Vector3.zero);
   Field<Turbojet>("thrustVectoringGain").SetValue(jet,Vector3.zero);
   Field<Turbojet>("nozzleAngles").SetValue(jet,Vector3.zero);
  }
  foreach(var nozzle in go.GetComponentsInChildren<JetNozzle>(true)){
   Field<JetNozzle>("pitchThrust").SetValue(nozzle,0f);
   Field<JetNozzle>("rollThrust").SetValue(nozzle,0f);
  }
  Plugin.trace?.LogInfo("Fixed-axis turbojets: "+engines.Length);
 }
 internal static void ConfigurePrefab(GameObject go){FixedEngine(go);}
 void Burners(){
  var keep=new HashSet<Renderer>();
  foreach(var nozzle in boundNozzles){
   if(!nozzle)continue;
   var stages=Field<JetNozzle>("afterburners").GetValue(nozzle) as Array;
   if(stages==null)continue;
   foreach(var stage in stages){
    if(stage==null)continue;
    foreach(string field in new[]{"flameRenderer","nozzleGlowRenderer"}){
     var r=HarmonyLib.AccessTools.Field(stage.GetType(),field)?.GetValue(stage) as Renderer;
     if(!r||!original.Contains(r)||!keep.Add(r))continue;
     RegisterExhaust(r,field=="flameRenderer");
     Plugin.trace?.LogInfo(field+" retained: "+r.name);
    }
   }
  }
  original=original.Except(keep).ToArray();
 }
 void Instruments(){
  glass=exterior.FirstOrDefault(r=>r.name=="F35_Canopy_Glass");
  if(glass){
   tint=new Material(glass.sharedMaterial);
   tint.mainTexture=null;
   tint.SetOverrideTag("RenderType","Transparent");
   tint.SetFloat("_Surface",1);tint.SetFloat("_Mode",2);tint.SetFloat("_Blend",0);
   tint.SetFloat("_SrcBlend",5);tint.SetFloat("_DstBlend",10);
   tint.SetFloat("_SrcBlendAlpha",1);tint.SetFloat("_DstBlendAlpha",10);
   tint.SetFloat("_ZWrite",0);tint.SetFloat("_Cull",0);tint.SetFloat("_Smoothness",.79f);
   tint.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");tint.EnableKeyword("_ALPHABLEND_ON");
   tint.DisableKeyword("_ALPHATEST_ON");tint.DisableKeyword("_ALPHAPREMULTIPLY_ON");
   tint.SetShaderPassEnabled("ShadowCaster",false);tint.SetShaderPassEnabled("DepthOnly",false);
   tint.renderQueue=3000;tint.color=new Color(.34f,.48f,.56f,.22f);
   glass.sharedMaterial=tint;glass.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  eye=pilotEye;
  if(eye&&eye!=transform&&eye.IsChildOf(transform)){
   initialEye=eye.localPosition;
   ac.cockpitViewPoint=eye;
  }else eye=null;
  var cockpit=boundCockpit;
  if(cockpit)source=Field<Cockpit>("tacScreenRender").GetValue(cockpit) as Renderer;
  if(!source)source=inside.FirstOrDefault(x=>x&&x.name=="targetScreen");
  Plugin.trace?.LogInfo("Vector cockpit: eye="+(bool)eye+" glass="+(bool)glass+" display="+(source?source.name:"missing"));
  if(!source)return;
  var g=new GameObject("Vector live tactical display");
  g.transform.SetParent(skin.transform,false);
  // Corners of the screen face in the cockpit tub, just clear of its surface.
  panelMesh=new Mesh{name="Vector display"};
  panelMesh.vertices=new[]{new Vector3(-.2537f,.5148f,6.1963f),new Vector3(-.2537f,.7144f,6.233f),new Vector3(.2558f,.7144f,6.233f),new Vector3(.2558f,.5148f,6.1963f)};
  panelMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
  panelMesh.triangles=new[]{0,1,2,0,2,3};panelMesh.RecalculateNormals();
  g.AddComponent<MeshFilter>().sharedMesh=panelMesh;
  panel=g.AddComponent<MeshRenderer>();panel.sharedMaterial=source.sharedMaterial;
  displayProperties=new MaterialPropertyBlock();
  panel.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
 bool lastView;
 void View(bool cockpit){
  if(glass&&!gone)glass.forceRenderingOff=cockpit;
  foreach(var r in inside)if(r)r.forceRenderingOff=true;
  if(source&&panel){
   source.forceRenderingOff=true;
   if(panel.sharedMaterial!=source.sharedMaterial)panel.sharedMaterial=source.sharedMaterial;
   if(source.HasPropertyBlock()){
    source.GetPropertyBlock(displayProperties);
    panel.SetPropertyBlock(displayProperties);
   }
   panel.gameObject.layer=cockpit?source.gameObject.layer:skin.layer;
   panel.enabled=panel.sharedMaterial!=null&&!CockpitLost();
  }
  if(cockpit)SyncTwins();
  if(lastView!=cockpit){
   lastView=cockpit;
   if(cockpit)UpdateLod(true);
   LayerExterior(cockpit);
   Plugin.trace?.LogInfo("F35 interior="+cockpit+" live panel="+(panel&&panel.enabled));
  }
 }
 void OnDestroy(){ HeatEnd(); StatusClear(); if(ac)ac.onEject-=EjectVisuals;
  PcdEnd();
  EwEnd();
  DircmEnd();
  DasEnd();
  if(tint)Destroy(tint,gone?1.6f:0f);
  if(panelMesh)Destroy(panelMesh);
 }
 class Tire {
  public Transform wheel;
  public Transform[] legs;
  public Vector3 hub;
  public LandingGear contact;
  public float radius,angle;
 }
 void FitWheels(){
  var gearParts=boundGear.Where(x=>x).ToArray();
  foreach(var pose in poses.Where(p=>p.name.StartsWith("F35_Wheel_"))){
   bool nose=pose.name.EndsWith("Nose"),right=pose.name.EndsWith("_R");
   string suffix=right?"_R":"_L";
   var w=new Tire{wheel=pose.transform,radius=nose ? .2984f:.4245f,
    hub=nose?new Vector3(.0057f,-2.2195f,4.9458f):new Vector3(right?2.1512f:-2.1525f,-2.0934f,-1.3008f)};
   w.legs=poses.Where(p=>nose?(p.name=="F35_NoseFork"||p.name=="F35_NosePiston"||p.name=="F35_NoseCentralLinkage"):(p.name=="F35_Strut_Main"+suffix||p.name=="F35_Hydraulics_Main"+suffix)).Select(p=>{
    var holder=new GameObject("Compression "+p.name).transform;
    holder.SetParent(skin.transform,false);
    p.transform.SetParent(holder,false);
    return holder;
   }).ToArray();
   w.contact=gearParts.OrderBy(x=>(transform.InverseTransformPoint(x.transform.position)-w.hub).sqrMagnitude).FirstOrDefault();
   tires.Add(w);
   Plugin.trace?.LogInfo(pose.name+" linked to "+(w.contact?w.contact.name:"no gear"));
  }
 }
 void Roll(float dt){
  foreach(var w in tires){
   foreach(var leg in w.legs){leg.localScale=Vector3.one;leg.localPosition=Vector3.zero;}
   if(gear<.999f)continue;
   float shift=0,nearest=10;
   var origin=transform.TransformPoint(w.hub+Vector3.up*.65f);
   int count=Physics.RaycastNonAlloc(origin,-transform.up,hits,w.radius+1.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
   for(int i=0;i<count;i++){
    var hit=hits[i];
    if(!hit.collider||hit.collider.transform.IsChildOf(transform)||Vector3.Dot(hit.normal,transform.up)<.65f)continue;
    nearest=Mathf.Min(nearest,hit.distance);
   }
   if(nearest<9&&(preview||!w.contact||w.contact.WeightOnWheel(0f)||.65f+w.radius-nearest>-.08f))
    shift=Mathf.Clamp(.65f+w.radius-nearest-.006f,-.55f,.35f);
   if(!preview&&w.contact)w.angle=(w.angle+(float)speedField.GetValue(w.contact)*dt*Mathf.Rad2Deg/w.radius)%360;
   var spin=Quaternion.AngleAxis(w.angle,Vector3.right);
   var t=w.wheel;
   t.localPosition=w.hub+Vector3.up*shift+spin*(t.localPosition-w.hub);
   t.localRotation=spin*t.localRotation;
   foreach(var leg in w.legs){
    const float top=-.85f;
    float factor=1+shift/(w.hub.y-top);
    Vector3 v=leg.localPosition;
    v.y=top+(v.y-top)*factor;
    leg.localPosition=v;
    leg.localScale=new Vector3(1,factor,1);
   }
  }
 }
}
}



