using System;
using System.Collections.Generic;

namespace Vector2080 {
// NATO joint military symbols (APP-6 / MIL-STD-2525), drawn from their geometry.
// The frame shows the side and the domain, the icon inside shows what it is.
// No Unity types, so the set can be checked outside the game.
internal static class NatoIcons {
 internal enum Side { Friend, Hostile, Neutral, Unknown }
 internal enum Kind { FixedWing, Rotary, Uav, Missile, Ship, Armour, Mechanised, AirDefence, Artillery, Radar, Supply, Ground }
 internal static bool Air(Kind k)=>k<=Kind.Missile;

 class Shape {
  public readonly List<float[]> lines=new List<float[]>(),fills=new List<float[]>();
  public void Line(params float[] p)=>lines.Add(p);
  public void Fill(params float[] p)=>fills.Add(p);
 }
 // Points on an ellipse, angles in degrees, anticlockwise from the right.
 static float[] Arc(float x,float y,float rx,float ry,float from,float to){
  var p=new float[50];
  for(int i=0;i<25;i++){
   double a=(from+(to-from)*i/24f)*Math.PI/180;
   p[i*2]=x+rx*(float)Math.Cos(a);p[i*2+1]=y+ry*(float)Math.Sin(a);
  }
  return p;
 }
 // Air frames are open at the bottom.
 static void Frame(Shape s,Side side,Kind kind){
  if(Air(kind)){
   if(side==Side.Friend){s.Line(Arc(0,0,.74f,.74f,180,0));s.Line(-.74f,0,-.74f,-.6f);s.Line(.74f,0,.74f,-.6f);}
   else if(side==Side.Hostile)s.Line(-.72f,-.6f,-.72f,.2f,0,.9f,.72f,.2f,.72f,-.6f);
   else if(side==Side.Neutral)s.Line(-.7f,-.6f,-.7f,.66f,.7f,.66f,.7f,-.6f);
   else{
    s.Line(Arc(0,.36f,.43f,.43f,180,0));
    s.Line(Arc(-.43f,-.07f,.43f,.43f,90,255));
    s.Line(Arc(.43f,-.07f,.43f,.43f,90,-75));
   }
   return;
  }
  if(side==Side.Friend){
   if(kind==Kind.Ship)s.Line(Arc(0,0,.74f,.74f,0,360));
   else s.Line(-.82f,-.56f,-.82f,.56f,.82f,.56f,.82f,-.56f,-.82f,-.56f);
  }else if(side==Side.Hostile)s.Line(0,.92f,.92f,0,0,-.92f,-.92f,0,0,.92f);
  else if(side==Side.Neutral)s.Line(-.68f,-.68f,-.68f,.68f,.68f,.68f,.68f,-.68f,-.68f,-.68f);
  else{
   s.Line(Arc(0,.4f,.42f,.42f,180,0));s.Line(Arc(0,-.4f,.42f,.42f,180,360));
   s.Line(Arc(-.4f,0,.42f,.42f,90,270));s.Line(Arc(.4f,0,.42f,.42f,90,-90));
  }
 }
 static void Icon(Shape s,Side side,Kind kind){
  // A rectangle has more room than the other frames.
  float x=side==Side.Friend&&kind!=Kind.Ship?.82f:.44f,y=side==Side.Friend&&kind!=Kind.Ship?.56f:.44f;
  switch(kind){
   case Kind.FixedWing:
    s.Fill(0,0,.18f,.14f,.34f,.16f,.46f,.09f,.49f,0,.46f,-.09f,.34f,-.16f,.18f,-.14f);
    s.Fill(0,0,-.18f,.14f,-.34f,.16f,-.46f,.09f,-.49f,0,-.46f,-.09f,-.34f,-.16f,-.18f,-.14f);break;
   case Kind.Rotary:
    s.Fill(0,0,-.46f,.22f,-.46f,-.22f);s.Fill(0,0,.46f,.22f,.46f,-.22f);break;
   case Kind.Uav:
    s.Fill(-.5f,.2f,0,.02f,.5f,.2f,.5f,.06f,0,-.18f,-.5f,.06f);break;
   case Kind.Missile:
    s.Fill(-.09f,-.3f,-.09f,.2f,0,.42f,.09f,.2f,.09f,-.3f);
    s.Fill(-.09f,-.08f,-.25f,-.4f,-.09f,-.3f);s.Fill(.09f,-.08f,.25f,-.4f,.09f,-.3f);break;
   case Kind.Ship:
    s.Fill(-.48f,.04f,-.16f,.04f,-.16f,.26f,.14f,.26f,.14f,.04f,.48f,.04f,.3f,-.22f,-.3f,-.22f);break;
   case Kind.Armour:
   case Kind.Mechanised:
    s.Line(Arc(.2f,0,.2f,.2f,90,-90));s.Line(Arc(-.2f,0,.2f,.2f,90,270));
    s.Line(-.2f,.2f,.2f,.2f);s.Line(-.2f,-.2f,.2f,-.2f);
    if(kind==Kind.Mechanised){
     // Corner to corner of a rectangle, edge to edge of the other frames.
     float c=side==Side.Hostile?.45f:side==Side.Unknown?.4f:0;
     if(c>0){x=c;y=c;}else if(side==Side.Neutral){x=.68f;y=.68f;}
     s.Line(-x,-y,x,y);s.Line(-x,y,x,-y);
    }
    break;
   case Kind.AirDefence:
    s.Line(Arc(0,-.34f,.52f,.46f,180,0));break;
   case Kind.Artillery:
    s.Fill(Arc(0,0,.19f,.19f,0,360));break;
   case Kind.Radar:
    s.Line(Arc(-.04f,-.02f,.3f,.3f,120,330));
    s.Line(-.04f,-.02f,.18f,.2f,.14f,.04f,.38f,.26f);break;
   case Kind.Supply:
    s.Line(-.5f,-.24f,.5f,-.24f);break;
  }
 }
 static float Distance(float[] p,float x,float y){
  float best=float.MaxValue;
  for(int i=0;i+3<p.Length;i+=2){
   float ax=p[i],ay=p[i+1],bx=p[i+2]-ax,by=p[i+3]-ay;
   float t=Math.Max(0,Math.Min(1,((x-ax)*bx+(y-ay)*by)/Math.Max(bx*bx+by*by,1e-9f)));
   float dx=x-ax-bx*t,dy=y-ay-by*t;
   best=Math.Min(best,dx*dx+dy*dy);
  }
  return (float)Math.Sqrt(best);
 }
 static bool Inside(float[] p,float x,float y){
  bool inside=false;
  for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2)
   if((p[i+1]>y)!=(p[j+1]>y)&&x<(p[j]-p[i])*(y-p[i+1])/(p[j+1]-p[i+1])+p[i])inside=!inside;
  return inside;
 }
 // RGBA, bottom row first: white strokes with a black edge, so a tint colours
 // only the strokes and they stay readable over a white-hot picture.
 internal static byte[] Draw(Side side,Kind kind,int size){
  var shape=new Shape();
  Frame(shape,side,kind);Icon(shape,side,kind);
  var pixels=new byte[size*size*4];
  float pixel=2.1f/size,stroke=.055f,edge=.075f;
  for(int row=0;row<size;row++)for(int column=0;column<size;column++){
   float x=(column+.5f)*pixel-1.05f,y=(row+.5f)*pixel-1.05f,d=float.MaxValue;
   foreach(var line in shape.lines)d=Math.Min(d,Distance(line,x,y)-stroke);
   foreach(var fill in shape.fills){
    float to=Math.Min(Distance(fill,x,y),Distance(new[]{fill[fill.Length-2],fill[fill.Length-1],fill[0],fill[1]},x,y));
    d=Math.Min(d,Inside(fill,x,y)?-to:to);
   }
   float white=Math.Max(0,Math.Min(1,.5f-d/pixel)),black=Math.Max(0,Math.Min(1,.5f-(d-edge)/pixel))*.8f;
   float alpha=white+black*(1-white);
   byte level=(byte)(alpha>0?255*white/alpha:0);
   int at=(row*size+column)*4;
   pixels[at]=pixels[at+1]=pixels[at+2]=level;pixels[at+3]=(byte)(255*alpha);
  }
  return pixels;
 }
}
}
