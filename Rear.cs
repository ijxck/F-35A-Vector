using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
public partial class Driver {
 bool rearGone;
 // Once the tail section has gone, nothing is left to hold the skin behind it:
 // the aft centre fuselage and both aft sides (fins, stabilators) go too.
 // Only the skin leaves. The donor's parts and colliders stay where they are.
 void DropRear(){
  rearGone=true;
  for(int i=held.Count-1;i>=0;i--){
   var h=held[i];
   if(!h.holder||(h.key!="Fighter1"&&!h.key.StartsWith("wing1b")))continue;
   var z=zones.Find(x=>x.name==h.key);
   if(z==null||z.lost)continue;
   // Fixed pieces back there (the tailhook and the like) ride with the centre block.
   if(h.key=="Fighter1")foreach(Transform piece in Loose()){
    var r=piece.GetComponent<MeshRenderer>();
    if(r&&transform.InverseTransformPoint(r.bounds.center).z<-3f)piece.SetParent(h.holder,true);
   }
   foreach(Transform piece in h.holder)attached.Remove(piece);
   held.RemoveAt(i);
   z.lost=true;
   DropLoose(h.holder,z);
   Throw(transform.TransformPoint(z.root),-transform.forward,20,.15f,9,.6f);
   relayer=true;
   Plugin.trace?.LogInfo("Vector rear dropped "+z.name);
  }
 }
 // Pieces still sitting directly on the skin, not on any section.
 List<Transform> Loose(){
  var list=new List<Transform>();
  foreach(Transform t in skin.transform)list.Add(t);
  return list;
 }
}
}
