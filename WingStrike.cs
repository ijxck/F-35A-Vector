using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vector2080 {
// The outer wing is torn off when it hits something solid from the side, such as
// a vehicle or a building while taxiing.
public partial class Driver {
 internal const float StrikeSpeed=6; // closing speed, metres per second
 void WatchStrikes(UnitPart part,Collider hull,string zone,HashSet<Collider> own){
  foreach(var g in new[]{gameObject,part.gameObject}){
   var watch=g.GetComponent<WingStrike>();
   if(!watch){watch=g.AddComponent<WingStrike>();watch.driver=this;watch.ready=Time.time+3;}
   watch.hulls[hull]=zone;
   watch.own=own;
  }
 }
 internal void Strike(string name,Collider hull){
  if(preview)return;
  var z=zones.Find(x=>x.name==name);
  if(z==null||z.lost||!z.part||Broken(z.part))return;
  // With no joint there is nothing to release, so the hull stays to meet the ground.
  bool jointed=z.part.GetComponent<Joint>();
  CutLoose(z);
  if(!jointed)hull.enabled=false;
  Plugin.trace?.LogInfo("Vector wing strike: "+name+" torn off");
 }
}
public class WingStrike:MonoBehaviour {
 public Driver driver;
 public float ready;
 public HashSet<Collider> own;
 public readonly Dictionary<Collider,string> hulls=new Dictionary<Collider,string>();
 void OnCollisionEnter(Collision c){
  if(!driver||Time.time<ready||c.relativeVelocity.magnitude<Driver.StrikeSpeed)return;
  var other=c.collider;
  if(!other||(own!=null&&own.Contains(other)))return;
  // Weapons leaving the rails, and our own falling pieces, do not count.
  if(other.GetComponentsInParent<Component>().Any(x=>x&&x.GetType().Name.Contains("Missile")))return;
  if(other.GetComponentInParent<Driver>()==driver)return;
  for(int i=0;i<c.contactCount;i++){
   var contact=c.GetContact(i);
   string zone;
   // Sideways contact only: scraping the ground is left to the game.
   if(contact.thisCollider&&Mathf.Abs(contact.normal.y)<.7f&&hulls.TryGetValue(contact.thisCollider,out zone)){
    driver.Strike(zone,contact.thisCollider);
    return;
   }
  }
 }
}
}
