using System.Collections.Generic;
using UnityEngine;

namespace Vector2080 {
// Green formation strips behind the intakes and on the fins, laid over the painted ones. On with the gear down,
// off with it raised, like the navigation lights.
public partial class Driver {
 // Right side, aircraft space: lower and upper edge point pairs lying just off the skin.
 static readonly float[] formationBodyFront={1.526f,-0.152f,3.788f,1.541f,-0.117f,3.790f,1.521f,-0.152f,3.823f,1.535f,-0.117f,3.826f,1.515f,-0.152f,3.859f,1.530f,-0.117f,3.861f,1.509f,-0.153f,3.894f,1.525f,-0.117f,3.897f,1.503f,-0.153f,3.930f,1.519f,-0.117f,3.932f,1.498f,-0.152f,3.965f,1.514f,-0.117f,3.968f,1.492f,-0.152f,4.001f,1.508f,-0.117f,4.004f,1.486f,-0.152f,4.036f,1.503f,-0.117f,4.039f,1.480f,-0.152f,4.072f,1.497f,-0.117f,4.075f,1.475f,-0.152f,4.108f,1.492f,-0.117f,4.110f};
 static readonly float[] formationBodyRear={1.593f,-0.156f,3.308f,1.608f,-0.116f,3.310f,1.588f,-0.156f,3.344f,1.603f,-0.116f,3.346f,1.583f,-0.156f,3.381f,1.598f,-0.116f,3.382f,1.578f,-0.156f,3.417f,1.593f,-0.116f,3.419f,1.573f,-0.156f,3.453f,1.588f,-0.116f,3.455f,1.568f,-0.156f,3.490f,1.583f,-0.116f,3.492f,1.564f,-0.156f,3.526f,1.579f,-0.116f,3.528f,1.559f,-0.156f,3.563f,1.574f,-0.116f,3.565f,1.554f,-0.156f,3.599f,1.569f,-0.116f,3.601f,1.550f,-0.152f,3.636f,1.564f,-0.116f,3.638f};
 static readonly float[] formationFin={1.979f,1.590f,-4.323f,1.987f,1.620f,-4.290f,1.957f,1.527f,-4.260f,1.965f,1.557f,-4.227f,1.934f,1.464f,-4.197f,1.942f,1.494f,-4.165f,1.912f,1.402f,-4.135f,1.920f,1.432f,-4.102f,1.890f,1.339f,-4.072f,1.897f,1.369f,-4.039f,1.867f,1.276f,-4.009f,1.875f,1.306f,-3.976f,1.845f,1.213f,-3.946f,1.852f,1.244f,-3.914f,1.822f,1.151f,-3.884f,1.830f,1.181f,-3.851f,1.800f,1.088f,-3.821f,1.807f,1.118f,-3.788f,1.777f,1.025f,-3.758f,1.785f,1.055f,-3.726f};

 readonly List<Renderer> strips=new List<Renderer>();
 static Material stripLit,stripDark;

 void AddFormationLights(){
  if(!stripLit){
   var body=skin.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
   var flat=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Sprites/Default")??body.shader;
   stripLit=new Material(flat){color=new Color(.55f,1f,.60f)};
   // Above 1, so the game's bloom can give the lit strips a glow.
   stripLit.SetColor("_BaseColor",new Color(1.8f,6f,2.2f,1f));
   stripDark=new Material(body){mainTexture=null,color=new Color(.30f,.36f,.29f)};
  }
  foreach(float side in new float[]{1,-1}){
   var suffix=side>0?"_R":"_L";
   AddStrip("BodyFront",formationBodyFront,side,"cheek"+suffix);
   AddStrip("BodyRear",formationBodyRear,side,"cheek"+suffix);
   AddStrip("Fin",formationFin,side,"wing1b"+suffix);
  }
 }
 // The name after @ puts the strip on the same part as the skin under it.
 void AddStrip(string label,float[] points,float side,string part){
  var vertices=new Vector3[points.Length/3];
  for(int i=0;i<vertices.Length;i++)vertices[i]=new Vector3(points[i*3]*side,points[i*3+1],points[i*3+2]);
  var triangles=new List<int>();
  for(int i=0;i+3<vertices.Length;i+=2){
   // Both windings, so the strip shows whichever way the shader culls.
   triangles.AddRange(new[]{i,i+1,i+2, i+2,i+1,i+3, i,i+2,i+1, i+2,i+3,i+1});
  }
  var normals=new Vector3[vertices.Length];
  for(int i=0;i<normals.Length;i++)normals[i]=new Vector3(side,0,0);
  var mesh=new Mesh{name="Vector formation "+label};
  mesh.vertices=vertices;mesh.normals=normals;mesh.uv=new Vector2[vertices.Length];mesh.triangles=triangles.ToArray();
  var g=new GameObject("Vector_Formation_"+label+"@"+part);
  g.layer=skin.layer;
  g.transform.SetParent(skin.transform,false);
  g.AddComponent<MeshFilter>().sharedMesh=mesh;
  var r=g.AddComponent<MeshRenderer>();
  r.sharedMaterial=stripDark;
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  strips.Add(r);
 }
 void FormationLights(){
  bool powered=preview||(!gone&&!ac.disabled&&ac.gearDeployed);
  foreach(var r in strips){
   if(!r)continue;
   var wanted=powered&&Ours(r.transform)?stripLit:stripDark;
   if(r.sharedMaterial==wanted)continue;
   r.sharedMaterial=wanted;
   // The cockpit view draws a second copy of some pieces.
   var twin=r.transform.Find("Vector world copy");
   var copy=twin?twin.GetComponent<Renderer>():null;
   if(copy)copy.sharedMaterial=wanted;
  }
 }
}
}
