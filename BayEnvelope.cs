using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// The underside of the closed bay doors, sampled from the model. Rows run outboard
// from x=0.30 in 0.125 m steps, columns forward from z=-1.45 in 0.23 m steps.
static class BayEnvelope {
 static readonly float[,] door={
  {-0.94f,-1.01f,-1.01f,-1.03f,-0.98f,-1.04f,-1.04f,-1.04f,-0.95f,-0.90f,-0.98f,-0.98f,-0.98f,-0.96f,-0.95f,-0.91f,-0.90f,-0.89f,-0.88f,-0.86f},
  {-0.94f,-1.01f,-1.03f,-1.03f,-1.03f,-1.04f,-1.04f,-1.04f,-1.03f,-1.03f,-1.02f,-1.01f,-0.99f,-0.98f,-0.96f,-0.91f,-0.90f,-0.89f,-0.88f,-0.86f},
  {-0.94f,-1.01f,-1.03f,-1.03f,-1.04f,-1.05f,-1.04f,-1.04f,-1.04f,-1.03f,-1.02f,-1.00f,-0.99f,-0.97f,-0.95f,-0.91f,-0.90f,-0.89f,-0.88f,-0.87f},
  {-0.94f,-0.99f,-1.02f,-1.03f,-1.03f,-1.03f,-1.03f,-1.02f,-1.01f,-1.00f,-0.97f,-0.95f,-0.94f,-0.95f,-0.95f,-0.96f,-0.96f,-0.96f,-0.96f,-0.93f},
  {-0.91f,-0.93f,-0.96f,-0.96f,-0.95f,-0.95f,-0.94f,-0.95f,-0.95f,-0.96f,-0.97f,-0.98f,-0.99f,-1.00f,-1.00f,-1.01f,-1.01f,-1.00f,-0.99f,-0.95f},
  {-0.90f,-0.91f,-0.93f,-0.94f,-0.94f,-0.95f,-0.96f,-0.96f,-0.97f,-0.97f,-0.98f,-0.99f,-0.99f,-1.00f,-1.00f,-1.01f,-1.01f,-1.00f,-0.99f,-0.96f},
  {-0.90f,-0.92f,-0.93f,-0.94f,-0.95f,-0.95f,-0.96f,-0.96f,-0.97f,-0.97f,-0.98f,-0.99f,-0.99f,-1.00f,-1.00f,-1.01f,-1.01f,-1.01f,-1.00f,-0.96f},
  {-0.90f,-0.92f,-0.93f,-0.94f,-0.95f,-0.95f,-0.96f,-0.96f,-0.97f,-0.97f,-0.98f,-0.98f,-0.99f,-0.99f,-1.00f,-1.01f,-1.01f,-1.00f,-0.99f,-0.96f},
  {-0.90f,-0.92f,-0.93f,-0.94f,-0.94f,-0.94f,-0.95f,-0.95f,-0.95f,-0.95f,-0.95f,-0.96f,-0.96f,-0.96f,-0.96f,-0.96f,-0.96f,-0.95f,-0.94f,-0.96f},
  {-0.86f,-0.87f,-0.88f,-0.88f,-0.88f,-0.87f,-0.86f,-0.85f,-0.84f,-0.83f,-0.81f,-0.81f,-0.81f,-0.80f,-0.80f,-0.79f,-0.79f,-0.76f,-0.94f,-0.96f}
 };
 const float Skin=.03f,Slack=.01f;
 // The lowest a store may reach over this footprint (x is distance from the centre).
 static float Floor(float x0,float x1,float z0,float z1){
  int a=Mathf.Clamp(Mathf.FloorToInt((x0-.30f)/.125f),0,door.GetLength(0)-1);
  int b=Mathf.Clamp(Mathf.FloorToInt((x1-.001f-.30f)/.125f),0,door.GetLength(0)-1);
  int c=Mathf.Clamp(Mathf.FloorToInt((z0+1.45f)/.23f),0,door.GetLength(1)-1);
  int d=Mathf.Clamp(Mathf.FloorToInt((z1-.001f+1.45f)/.23f),0,door.GetLength(1)-1);
  float floor=Bay.YMin;
  for(int i=a;i<=b;i++)for(int j=c;j<=d;j++)floor=Mathf.Max(floor,door[i,j]+Skin);
  return floor;
 }
 internal static bool Clear(Vector3 centre,Vector3 size){
  float x=Mathf.Abs(centre.x),x0=x-size.x*.5f,x1=x+size.x*.5f,z0=centre.z-size.z*.5f,z1=centre.z+size.z*.5f;
  return x0>=Bay.XMin-Slack&&x1<=Bay.XMax+Slack&&z0>=Bay.ZMin-Slack&&z1<=Bay.ZMax+Slack
   &&centre.y+size.y*.5f<=Bay.YMax+Slack&&centre.y-size.y*.5f>=Floor(x0,x1,z0,z1)-Slack;
 }
 // Places "count" equal boxes on one side without any of them showing, or null.
 // x is returned as distance from the centre.
 internal static List<Vector3> Pack(Vector3 size,int count){
  count=Mathf.Max(1,count);
  if(size.x<=.001f||size.y<=.001f||size.z<=.001f)return null;
  for(int lines=1;lines<=count;lines++){
   float run=lines*size.z,spare=Bay.ZMax-Bay.ZMin-run;
   if(spare<-Slack)break;
   float middle=Bay.ZMin+Mathf.Max(0,spare)*.5f;
   // Fore and aft positions, the centred one first.
   for(int step=0;step*.1f<=spare*.5f+.1f;step++)foreach(int way in new[]{1,-1}){
    float start=Mathf.Clamp(middle+way*step*.1f,Bay.ZMin,Bay.ZMin+Mathf.Max(0,spare));
    var places=new List<Vector3>();
    for(int line=0;line<lines;line++)
     for(float x0=Bay.XMin;x0+size.x<=Bay.XMax+Slack;x0+=size.x){
      float z0=start+line*size.z;
      float floor=Floor(x0,x0+size.x,z0,z0+size.z);
      for(float top=Bay.YMax;top-size.y>=floor-Slack&&places.Count<count;top-=size.y)
       places.Add(new Vector3(x0+size.x*.5f,top-size.y*.5f,z0+size.z*.5f));
     }
    if(places.Count>=count)return places;
   }
  }
  return null;
 }
}
}
