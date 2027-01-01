using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace Vector2080 {
public partial class Driver {
 // Zones: 0 wing L, 1 wing R, 2 fin L, 3 fin R, 4 rudder L, 5 rudder R, 6 stab L, 7 stab R.
 // Wings are bound in WingDamage.cs. Public so Unity keeps them when the aircraft is cloned.
 public UnitPart[] tailParts;
 // Tail hitboxes measured from the model, right side, root to tip.
 static readonly Vector3[] finCentres={new Vector3(1.54f,.55f,-3.991f),new Vector3(1.799f,1.206f,-4.494f),new Vector3(2.043f,1.863f,-5.023f)};
 static readonly Vector3[] finSizes={new Vector3(.42f,.656f,2.623f),new Vector3(.34f,.656f,2.302f),new Vector3(.297f,.656f,1.94f)};
 static readonly Vector3[] stabCentres={new Vector3(1.273f,-.11f,-5.241f),new Vector3(2.14f,.051f,-5.159f),new Vector3(3.009f,.111f,-5.338f)};
 static readonly Vector3[] stabSizes={new Vector3(.868f,.455f,3.114f),new Vector3(.866f,.177f,2.952f),new Vector3(.867f,.113f,2.17f)};

 internal void TailTemplate(Aircraft aircraft){
  var parts=GetComponentsInChildren<UnitPart>(true).Where(p=>p.transform!=transform&&p!=aircraft.cockpit).ToArray();
  foreach(var p in parts)Plugin.trace?.LogInfo("Damage part '"+p.name+"' at "+transform.InverseTransformPoint(p.transform.position)+" mass="+p.mass);
  var fin=new[]{"vstab","vertstab","verticalstab","fin","vertical"};
  var rudder=new[]{"rudder"};
  var stab=new[]{"elevator","hstab","stab","tailplane","horizontal"};
  tailParts=new UnitPart[6];
  for(int i=0;i<2;i++){
   int sign=i==0?-1:1;
   Func<string[],bool,UnitPart> find=(words,skipFins)=>parts.Where(p=>{
     var n=p.name.ToLowerInvariant().Replace("_","").Replace(" ","").Replace("-","");
     if(skipFins&&fin.Any(n.Contains))return false;
     return words.Any(n.Contains)&&transform.InverseTransformPoint(p.transform.position).x*sign>.3f;
    }).OrderByDescending(p=>p.mass).FirstOrDefault();
   var f=find(fin,false);var r=find(rudder,false);
   tailParts[i]=f;
   tailParts[2+i]=r?r:f;
   tailParts[4+i]=find(stab,true);
  }
  Plugin.trace?.LogInfo("Tail mapping (fin L/R, rudder L/R, stab L/R): "+string.Join(", ",tailParts.Select(p=>p?p.name:"unbound").ToArray()));
  for(int i=0;i<2;i++){
   FitBoxes(tailParts[i],aircraft,finCentres,finSizes,i==0);
   FitBoxes(tailParts[4+i],aircraft,stabCentres,stabSizes,i==0);
  }
 }
 void FitBoxes(UnitPart part,Aircraft aircraft,Vector3[] centres,Vector3[] sizes,bool left){
  if(!part||Quaternion.Angle(part.transform.rotation,transform.rotation)>1f||(part.transform.lossyScale-Vector3.one).sqrMagnitude>.001f){
   if(part)Plugin.trace?.LogInfo("Native hitbox kept on "+part.name);
   return;
  }
  var old=part.GetComponents<BoxCollider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
  if(old.Length==0){Plugin.trace?.LogInfo("Native hitbox kept on "+part.name);return;}
  for(int j=0;j<centres.Length;j++){
   var v=centres[j];if(left)v.x=-v.x;
   var box=part.gameObject.AddComponent<BoxCollider>();
   box.center=part.transform.InverseTransformPoint(transform.TransformPoint(v));box.size=sizes[j];
   box.sharedMaterial=old[0].sharedMaterial;
  }
  foreach(var c in old)c.enabled=false;
  Plugin.trace?.LogInfo("Vector hitbox fitted: "+part.name);
 }

 class Zone {
  public string name;
  public UnitPart part;
  public readonly List<Transform> pieces=new List<Transform>();
  public readonly List<Renderer> skins=new List<Renderer>();
  public Vector3 restPosition;
  public Quaternion restRotation;
  public float full,shown=1;
  public bool lost;
  public int index;
  public Vector3 middle,root;
 }
 readonly List<Zone> zones=new List<Zone>();
 System.Reflection.FieldInfo health;
 float nextCheck;

 void BindZones(){
  if(preview)return;
  health=AccessTools.Field(typeof(UnitPart),"hitPoints");
  if(health==null||health.FieldType!=typeof(float)){health=null;Plugin.trace?.LogInfo("Damage visuals off: UnitPart.hitPoints not found");}
  if(shellParts!=null){BindShell();return;}
  string[] names={"wing L","wing R","fin L","fin R","rudder L","rudder R","stab L","stab R"};
  var all=new Zone[8];
  for(int i=0;i<8;i++){
   var part=i<2?(wingParts!=null&&wingParts.Length==2?wingParts[i]:null):(tailParts!=null&&tailParts.Length==6?tailParts[i-2]:null);
   all[i]=new Zone{name=names[i],part=part,index=i,middle=Anchor(middles,i),root=Anchor(roots,i)};
  }
  foreach(Transform child in skin.transform){
   var n=child.name;int side=n.EndsWith("L")?0:1,at=-1;
   if(n.StartsWith("F35_LM 12 |"))at=0;
   else if(n.StartsWith("WingSkin_")||n.StartsWith("F35_Wingtip_")||n.StartsWith("Vector adapter")||n.StartsWith("F35_Surface_LeadingEdge")||n.StartsWith("F35_Surface_Flaperon"))at=side;
   else if(n.StartsWith("FinSkin_"))at=2+side;
   else if(n.StartsWith("F35_Surface_Rudder"))at=4+side;
   else if(n.StartsWith("F35_Surface_Stabilator"))at=6+side;
   if(at>=0)all[at].pieces.Add(child);
  }
  foreach(var z in all){
   if(!z.part||z.pieces.Count==0)continue;
   foreach(var piece in z.pieces)z.skins.AddRange(piece.GetComponentsInChildren<Renderer>(true));
   z.restPosition=transform.InverseTransformPoint(z.part.transform.position);
   z.restRotation=Quaternion.Inverse(transform.rotation)*z.part.transform.rotation;
   if(health!=null)z.full=(float)health.GetValue(z.part);
   zones.Add(z);
  }
  BindSystems();
  Plugin.trace?.LogInfo("Vector damage zones: "+string.Join(", ",zones.Select(z=>z.name).ToArray()));
 }
 void BindShell(){
  for(int i=0;i<shellParts.Length;i++){
   var z=new Zone{name=shellKeys[i],part=shellParts[i],index=i,root=shellRest[i]};
   foreach(var pair in attached)if(pair.Value==z.part&&pair.Key)z.pieces.Add(pair.Key);
   if(!z.part||z.pieces.Count==0)continue;
   foreach(var piece in z.pieces)if(!Interior(piece.name))z.skins.AddRange(piece.GetComponentsInChildren<Renderer>(true));
   var sum=Vector3.zero;
   foreach(var r in z.skins)sum+=transform.InverseTransformPoint(r.bounds.center);
   z.middle=z.skins.Count>0?sum/z.skins.Count:z.root;
   if(health!=null)z.full=(float)health.GetValue(z.part);
   Toughen(shellKeys[i],z.part);
   zones.Add(z);
  }
  BindSystems();
  Plugin.trace?.LogInfo("Vector damage zones: "+zones.Count);
 }
 // A part is gone when it, or anything it hangs from, has broken away.
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnitPart,UnitPart[]> chains=new System.Runtime.CompilerServices.ConditionalWeakTable<UnitPart,UnitPart[]>();
 static bool Broken(UnitPart part){
  UnitPart[] chain;
  if(!chains.TryGetValue(part,out chain)){chain=part.GetComponentsInParent<UnitPart>(true);chains.Add(part,chain);}
  foreach(var p in chain)if(p&&(p.IsDetached()||cutLoose.Contains(p)))return true;
  return false;
 }
 bool IsLost(float side)=>zones.Any(z=>z.lost&&(shellParts!=null?z.name==(side<0?"wingtip_L":"wingtip_R"):z.name==(side<0?"wing L":"wing R")));
 void UpdateDamage(){
  if(preview)return;
  bool check=Time.time>=nextCheck;
  if(check)nextCheck=Time.time+.25f;
  foreach(var z in zones){
   // A rudder cannot stay on the aircraft once its fin has gone.
   if(shellParts==null&&!z.lost&&(z.index==4||z.index==5)){
    var fin=zones.FirstOrDefault(x=>x.index==z.index-2);
    if(fin!=null&&fin.lost&&fin.part){
     z.part=fin.part;z.restPosition=fin.restPosition;z.restRotation=fin.restRotation;
     z.lost=true;Separate(z);
    }
   }
   if(!z.lost&&(!z.part||Broken(z.part))){
    z.lost=true;Separate(z);
   }
   if(check&&!z.lost&&z.part&&shellParts!=null)StrengthenFlap(z.name,z.part);
   if(z.lost||!check||health==null||!z.part||z.full<=0)continue;
   if(!crashed)TearStep(z);
   float left=Condition(z.part,(float)health.GetValue(z.part));
   if(Mathf.Abs(left-z.shown)<.02f)continue;
   z.shown=left;
   Holes(z,left);
  }
  foreach(var z in zones)FailSurfaces(z);
  BreakWork();
  Hanging();
  if(check)ShedStrays();
  // Pieces that have left go back to the outside camera.
  if(relayer){relayer=false;LayerExterior(lastView);}
  UpdateSystems();
 }
 bool relayer;
 // The nose leg is bolted to this section, so it cannot stay under an open front.
 void LoseCockpit(){
  if(legs==null)return;
  foreach(var leg in legs)if(leg.tire.hub.z>0)leg.broke=true;
 }
 void Separate(Zone z){
  var part=z.part;
  // Own airframe: the skin already hangs on the part, so only the tear is needed.
  if(shellParts!=null){
   if(!crashed)breakWork.Enqueue(z);
   relayer=true;
   if(z.name=="cockpit")LoseCockpit();
   ShoveLater(part);
   Plugin.trace?.LogInfo("Vector lost "+z.name);return;
  }
  if(!part||!part.gameObject.activeInHierarchy){
   foreach(var piece in z.pieces)if(piece)piece.gameObject.SetActive(false);
   return;
  }
  // Place the debris from the rest pose, so a part that has already flown on
  // for a frame still carries its skin in exactly the right place.
  var debris=new GameObject("Vector separated "+z.name).transform;
  debris.SetParent(part.transform,false);
  var back=Quaternion.Inverse(z.restRotation);
  debris.localRotation=back;
  debris.localPosition=-1f*(back*z.restPosition);
  foreach(var piece in z.pieces)if(piece)piece.SetParent(debris,false);
  Plugin.trace?.LogInfo("Vector lost "+z.name);
 }
}
}
