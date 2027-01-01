using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Vector2080 {
// The window: a square in the middle of the screen, drawn by a second camera that
// does not see our own aircraft. The cockpit around the square stays as it is.
public partial class Driver {
 internal static float DasThermalSize=.6f; // side, as a share of screen height
 internal static int DasPixelSide=0; // 0 matches the screen
 internal static float DasRate=60f;
 int dasSide;
 static int dasPalette,dasZoom,dasLarge; // kept across respawns
 Quaternion dasAimed,dasShownAim;
 float dasNextFrame,dasLow=20,dasHigh=200;
 readonly int[] dasHistogram=new int[256];
 readonly byte[] dasCurve=new byte[256];
 byte[] dasNoise;
 // One picture on its way from the graphics card to the screen, with its own
 // buffers, so the worker never shares pixels with the game.
 class DasJob {
  public int n,generation,palette,grain;
  public bool night,hasMask;
  public Quaternion aim;
  public Color32[] pixels,mask;
  public byte[] light,alpha;
  public bool[] hot;
  public readonly List<Vector2Int> dots=new List<Vector2Int>();
  public int lit;
 }
 readonly Stack<DasJob> dasPool=new Stack<DasJob>();
 DasJob dasWaiting,dasWorking;
 System.Threading.Tasks.Task dasTask;
 int dasInFlight,dasGeneration,dasFrames;
 bool dasDrew,dasMaskDrew;
 float dasCounted;
 static Color32[][] dasPalettes;
 static readonly string[] PaletteNames={"WHITE HOT","BLACK HOT","IRONBOW"};
 static int ZoomFactor=>1<<dasZoom;
 float DasShare=>Mathf.Clamp(dasLarge==1?.95f:DasThermalSize,.2f,1f);
 Camera dasThermal,dasMain;
 RenderTexture dasTarget;
 Texture2D dasPicture;
 GameObject dasScreen;
 RectTransform dasSquare;
 bool dasShown,dasHooked;
 readonly List<Renderer> dasBlinked=new List<Renderer>();

 int DasWantedSide()=>Mathf.Clamp(DasPixelSide>0?DasPixelSide:Mathf.RoundToInt(Screen.height*DasShare),256,1080);
 void DasThermalOn(){
  var main=Camera.main;
  if(!main){DasThermalOff();return;}
  dasMain=main;
  if(dasThermal&&dasSide!=DasWantedSide()){DasThermalEnd();dasThermal=null;dasMask=null;}
  if(!dasThermal)DasThermalBuild();
  DasPump();
  dasScreen.SetActive(dasShown);
  float side=Screen.height*DasShare;
  dasSquare.sizeDelta=new Vector2(side,side);
  DasSteady(side);
  // Fetch what the window cameras drew last frame. Several may be on the way at
  // once, so the feed does not wait for each round trip.
  if(dasDrew)DasRequest();
  dasDrew=dasMaskDrew=false;
  // The cameras only draw when a new picture is due.
  float now=Time.unscaledTime,step=1f/Mathf.Clamp(DasRate,10f,120f);
  bool draw=now>=dasNextFrame-.002f&&dasInFlight<3;
  if(draw)dasNextFrame=Mathf.Max(dasNextFrame+step,now);
  dasThermal.enabled=draw;
  dasMask.enabled=draw&&dasMode==2;
 }
 DasJob DasTake(){
  while(dasPool.Count>0){var old=dasPool.Pop();if(old.n==dasSide)return old;}
  int n=dasSide;
  var job=new DasJob{n=n,pixels=new Color32[n*n],mask=new Color32[n*n],light=new byte[n*n],hot=new bool[n*n],alpha=new byte[n*n]};
  float edge=n*.045f;
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   // Soft border, so the window blends into the cockpit.
   float inset=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y));
   job.alpha[y*n+x]=(byte)(255*Mathf.SmoothStep(0,1,inset/edge));
  }
  return job;
 }
 void DasRequest(){
  var job=DasTake();
  job.generation=dasGeneration;job.night=dasMode==1;job.palette=dasPalette;
  job.aim=dasAimed; // where the head pointed when this picture was drawn
  job.grain=UnityEngine.Random.Range(0,8192);
  job.hasMask=false;job.lit=0;job.dots.Clear();
  if(!job.night){
   DasDots(job);
   if(dasMaskDrew)AsyncGPUReadback.Request(dasMaskTarget,0,TextureFormat.RGBA32,r=>{
    if(r.hasError||job.generation!=dasGeneration)return;
    r.GetData<Color32>().CopyTo(job.mask);job.hasMask=true;
   });
  }
  dasInFlight++;
  AsyncGPUReadback.Request(dasTarget,0,TextureFormat.RGBA32,r=>{
   dasInFlight--;
   if(r.hasError||job.generation!=dasGeneration){dasPool.Push(job);return;}
   r.GetData<Color32>().CopyTo(job.pixels);
   // Only the newest picture is worth working on.
   if(dasWaiting!=null)dasPool.Push(dasWaiting);
   dasWaiting=job;
  });
 }
 // Shows a finished picture and hands the next one to a worker thread.
 void DasPump(){
  if(dasTask!=null&&dasTask.IsCompleted){
   var done=dasWorking;
   if(dasTask.IsFaulted)Plugin.log.LogWarning("DAS picture: "+dasTask.Exception);
   else if(done.generation==dasGeneration&&done.n==dasSide){
    dasPicture.SetPixels32(done.pixels);
    dasPicture.Apply(false);
    dasShownAim=done.aim;dasShown=true;
    dasFrames++;
    if(Time.unscaledTime-dasCounted>=5){
     if(dasCounted>0)Plugin.trace?.LogInfo("DAS: "+(dasFrames/(Time.unscaledTime-dasCounted)).ToString("F0")+" pictures/s at "+dasSide+" px, hot pixels="+done.lit+" targets="+dasTargets.Count);
     dasCounted=Time.unscaledTime;dasFrames=0;
    }
   }
   dasPool.Push(done);
   dasTask=null;dasWorking=null;
  }
  if(dasTask==null&&dasWaiting!=null){
   var job=dasWaiting;dasWaiting=null;dasWorking=job;
   dasTask=System.Threading.Tasks.Task.Run(()=>DasProcess(job));
  }
 }
 // The picture arrives a few frames late. Slide and roll it by how far the head
 // has moved since, so the scenery stays put.
 void DasSteady(float side){
  var ahead=dasMain.transform.InverseTransformDirection(dasShownAim*Vector3.forward);
  var up=dasMain.transform.InverseTransformDirection(dasShownAim*Vector3.up);
  var shift=Vector2.zero;
  if(dasShown&&ahead.z>.2f)shift=new Vector2(ahead.x,ahead.y)/ahead.z*DasFocal()*ZoomFactor;
  dasSquare.anchoredPosition=Vector2.ClampMagnitude(shift,side*.5f);
  dasSquare.localRotation=Quaternion.Euler(0,0,dasShown?-Mathf.Atan2(up.x,up.y)*Mathf.Rad2Deg:0);
 }
 // Screen pixels per unit of tangent in the main view.
 float DasFocal()=>Screen.height*.5f/Mathf.Tan(dasMain.fieldOfView*.5f*Mathf.Deg2Rad);
 void DasThermalBuild(){
  dasSide=DasWantedSide();
  dasCounted=0;dasFrames=0;
  DasTables();
  dasTarget=new RenderTexture(dasSide,dasSide,24,RenderTextureFormat.ARGB32);
  dasTarget.Create();
  dasPicture=new Texture2D(dasSide,dasSide,TextureFormat.RGBA32,false);
  dasThermal=new GameObject("Vector thermal camera").AddComponent<Camera>();
  DasMaskBuild();
  dasScreen=new GameObject("Vector thermal screen");
  var canvas=dasScreen.AddComponent<Canvas>();
  canvas.renderMode=RenderMode.ScreenSpaceOverlay;
  canvas.sortingOrder=-100; // under the game's helmet symbols
  var picture=new GameObject("picture",typeof(RectTransform));
  picture.transform.SetParent(dasScreen.transform,false);
  var image=picture.AddComponent<RawImage>();
  image.texture=dasPicture;image.raycastTarget=false;
  dasSquare=(RectTransform)picture.transform;
  if(!dasHooked){
   RenderPipelineManager.beginCameraRendering+=DasBeforeCamera;
   RenderPipelineManager.endCameraRendering+=DasAfterCamera;
   dasHooked=true;
  }
  Plugin.trace?.LogInfo("DAS window ready");
 }
 // Both window cameras follow the head, narrowed so the square lines up with what is behind it.
 void DasAim(Camera camera,RenderTexture target){
  camera.CopyFrom(dasMain);
  camera.transform.SetPositionAndRotation(dasMain.transform.position,dasMain.transform.rotation);
  camera.targetTexture=target;
  camera.rect=new Rect(0,0,1,1);
  camera.depth=dasMain.depth-10;
  camera.aspect=1;
  camera.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(DasShare*Mathf.Tan(dasMain.fieldOfView*.5f*Mathf.Deg2Rad)/ZoomFactor);
 }
 // Runs just before a window camera draws.
 void DasBeforeCamera(ScriptableRenderContext context,Camera camera){
  if(!dasMain)return;
  if(camera==dasMask){dasMaskDrew=true;DasMaskBefore();return;}
  if(camera!=dasThermal)return;
  dasDrew=true;
  DasAim(dasThermal,dasTarget);
  dasAimed=dasMain.transform.rotation;
  if(source&&skin&&source.gameObject.layer!=skin.layer)dasThermal.cullingMask&=~(1<<source.gameObject.layer);
  foreach(var r in dasOwn){
   if(!r||r.forceRenderingOff)continue;
   r.forceRenderingOff=true;
   dasBlinked.Add(r);
  }
 }
 void DasAfterCamera(ScriptableRenderContext context,Camera camera){
  if(camera==dasMask){DasMaskAfter();return;}
  if(camera!=dasThermal)return;
  foreach(var r in dasBlinked)if(r)r.forceRenderingOff=false;
  dasBlinked.Clear();
 }
 void DasTables(){
  var random=new System.Random(7);
  dasNoise=new byte[8192];
  for(int i=0;i<dasNoise.Length;i++)dasNoise[i]=(byte)random.Next(0,5);
  if(dasPalettes!=null)return;
  dasPalettes=new Color32[4][];
  for(int p=0;p<4;p++)dasPalettes[p]=new Color32[256];
  var stops=new[]{new Color(0,0,.04f),new Color(.2f,0,.45f),new Color(.6f,.05f,.55f),
   new Color(.9f,.25f,.15f),new Color(1,.6f,0),new Color(1,.9f,.25f),new Color(1,1,.92f)};
  for(int v=0;v<256;v++){
   dasPalettes[0][v]=new Color32((byte)v,(byte)v,(byte)v,255);
   byte dark=(byte)(255-v);
   dasPalettes[1][v]=new Color32(dark,dark,dark,255);
   float at=v/255f*(stops.Length-1);int k=Mathf.Min((int)at,stops.Length-2);
   dasPalettes[2][v]=Color.Lerp(stops[k],stops[k+1],at-k);
   dasPalettes[3][v]=new Color32((byte)(v*40/100),(byte)v,(byte)(v*45/100),255); // night vision
  }
 }
 // Automatic gain: spread the scene's own dark-to-light range over the display.
 void DasGain(byte[] light,bool night){
  Array.Clear(dasHistogram,0,256);
  int samples=0;
  for(int i=0;i<light.Length;i+=7){dasHistogram[light[i]]++;samples++;}
  int low=0,high=255,sum=0;
  while(low<255&&(sum+=dasHistogram[low])<samples/50)low++;
  sum=0;
  while(high>0&&(sum+=dasHistogram[high])<samples/50)high--;
  // Ease towards the new range, so the picture does not pump.
  dasLow=Mathf.Lerp(dasLow,low,.15f);dasHigh=Mathf.Lerp(dasHigh,high,.15f);
  float span=Mathf.Max(night?255f/Mathf.Pow(2,DasNightGain/2.2f):56f,dasHigh-dasLow);
  for(int l=0;l<256;l++){
   float x=Mathf.Clamp01((l-dasLow)/span);
   // Thermal scenery stops well short of white, which is left for targets.
   dasCurve[l]=night?(byte)(Mathf.Pow(x,.8f)*245):(byte)(12+Mathf.Lerp(x,x*x*(3-2*x),.6f)*168);
  }
 }
 // Runs on a worker thread: plain arrays and arithmetic only.
 void DasProcess(DasJob job){
  int n=job.n;
  var pixels=job.pixels;var light=job.light;var hot=job.hot;
  System.Threading.Tasks.Parallel.For(0,n,y=>{
   for(int i=y*n,end=i+n;i<end;i++){var p=pixels[i];light[i]=(byte)((p.r*77+p.g*150+p.b*29)>>8);}
  });
  DasGain(light,job.night);
  Array.Clear(hot,0,hot.Length);
  if(!job.night)DasFindHot(job);
  var colours=dasPalettes[job.night?3:job.palette];
  int glow=Mathf.Max(2,n/290);
  System.Threading.Tasks.Parallel.For(0,n,y=>{
   for(int x=0;x<n;x++){
    int i=y*n+x,l=light[i],v;
    if(hot[i])v=208+l*47/255; // hot, but the shape keeps its shading
    else{
     v=dasCurve[l];
     if(x>=glow&&y>=glow&&x<n-glow&&y<n-glow){
      // Sharpen edges: ridgelines, roads, buildings.
      int edge=4*l-light[i-1]-light[i+1]-light[i-n]-light[i+n];
      v+=Mathf.Clamp(edge/3,-28,28);
      // A faint glow around hot shapes lifts them off the background.
      if(!job.night&&(hot[i-glow]||hot[i+glow]||hot[i-glow*n]||hot[i+glow*n]))v=(v+230)/2;
     }
    }
    v+=dasNoise[(i+job.grain)&8191]-2;
    var c=colours[v<0?0:v>255?255:v];
    c.a=job.alpha[i];
    pixels[i]=c;
   }
  });
 }
 void DasThermalOff(){
  if(dasThermal)dasThermal.enabled=false;
  if(dasMask)dasMask.enabled=false;
  dasGeneration++;dasDrew=dasMaskDrew=false;
  if(dasWaiting!=null){dasPool.Push(dasWaiting);dasWaiting=null;}
  if(dasScreen)dasScreen.SetActive(false);
  dasShown=false;
 }
 void DasThermalEnd(){
  if(dasHooked){
   RenderPipelineManager.beginCameraRendering-=DasBeforeCamera;
   RenderPipelineManager.endCameraRendering-=DasAfterCamera;
   dasHooked=false;
  }
  DasMaskAfter();
  dasGeneration++;dasDrew=dasMaskDrew=false;dasShown=false;
  dasWaiting=null;dasPool.Clear();
  if(dasThermal)Destroy(dasThermal.gameObject);
  if(dasMask)Destroy(dasMask.gameObject);
  if(dasMaskTarget){dasMaskTarget.Release();Destroy(dasMaskTarget);}
  if(dasScreen)Destroy(dasScreen);
  if(dasTarget){dasTarget.Release();Destroy(dasTarget);}
  if(dasPicture)Destroy(dasPicture);
 }
}
}
