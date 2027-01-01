using UnityEngine;

namespace Vector2080 {
// Lighting the afterburner turns the inside of the nozzle red, and it cools off slowly after:
// a disc deep in the nozzle and a band along its wall that fades out towards the mouth.
public partial class Driver {
 GameObject nozzleGlow;
 Material nozzleGlowPaint;
 static Texture2D nozzleGlowShades;
 const float NozzleCoolSeconds=20f;
 float nozzleHeat,paintedHeat=-1;

 void NozzleHeat(bool lit,float dt){
  // Heats in half a second, cools over twenty.
  nozzleHeat=Mathf.MoveTowards(nozzleHeat,lit?1:0,dt/(lit?.5f:NozzleCoolSeconds));
  if(lit&&!nozzleGlow)BuildNozzleGlow();
  // Nothing to repaint while the heat holds steady.
  if(!nozzleGlow||nozzleHeat==paintedHeat)return;
  paintedHeat=nozzleHeat;
  nozzleGlow.SetActive(nozzleHeat>0);
  float shine=Mathf.Lerp(.35f,1f,nozzleHeat);
  nozzleGlowPaint.color=new Color(shine,shine,shine,Mathf.SmoothStep(0,1,nozzleHeat));
 }
 void BuildNozzleGlow(){
  if(engineGone||!skin)return;
  // Unlit, so it reads red in shade and at night, and see-through, so it can fade.
  var shader=Shader.Find("Sprites/Default");
  if(!shader)return;
  if(!nozzleGlowShades){
   // Left to right: hot centre, rim at the back of the nozzle, dark mouth.
   const int width=64;
   var tex=new Texture2D(width,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
   var hot=new Color(1f,.10f,.04f);var rim=new Color(.45f,.02f,.01f);var mouth=new Color(.07f,.01f,.01f);
   for(int x=0;x<width;x++){
    float u=x/(width-1f);
    tex.SetPixel(x,0,u<.55f?Color.Lerp(hot,rim,u/.55f):Color.Lerp(rim,mouth,(u-.55f)/.45f));
   }
   tex.Apply();
   nozzleGlowShades=tex;
  }
  // Drawn just after the heat haze, which would otherwise paint over it.
  nozzleGlowPaint=new Material(shader){mainTexture=nozzleGlowShades,renderQueue=2960};
  // Aircraft space. The nozzle is never narrower than .465 and its mouth is near z -5.19.
  const int sides=32;
  const float deep=-4.45f,lip=-4.95f;
  var v=new Vector3[1+(sides+1)*3];var uv=new Vector2[v.Length];var t=new int[sides*9];
  v[0]=new Vector3(0,-.067f,deep);uv[0]=new Vector2(0,.5f);
  for(int i=0;i<=sides;i++){
   float angle=i*Mathf.PI*2/sides;
   var round=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
   int a=1+i*3;
   v[a]=new Vector3(0,-.067f,deep)+round*.49f;uv[a]=new Vector2(.55f,.5f);
   v[a+1]=new Vector3(0,-.067f,deep)+round*.462f;uv[a+1]=new Vector2(.55f,.5f);
   v[a+2]=new Vector3(0,-.067f,lip)+round*.462f;uv[a+2]=new Vector2(1,.5f);
   if(i==sides)continue;
   int k=i*9;
   t[k]=0;t[k+1]=a+3;t[k+2]=a;
   t[k+3]=a+1;t[k+4]=a+4;t[k+5]=a+2;
   t[k+6]=a+2;t[k+7]=a+4;t[k+8]=a+5;
  }
  nozzleGlow=new GameObject("Vector nozzle glow");
  nozzleGlow.layer=skin.layer;
  nozzleGlow.transform.SetParent(transform,false);
  nozzleGlow.AddComponent<MeshFilter>().sharedMesh=new Mesh{name="Vector nozzle glow",vertices=v,uv=uv,triangles=t};
  var renderer=nozzleGlow.AddComponent<MeshRenderer>();
  renderer.sharedMaterial=nozzleGlowPaint;
  renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
}
}
