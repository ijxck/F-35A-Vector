using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HarmonyLib;

namespace Vector2080 {
// Replaces the FS-12 wireframe in the game's damage display with an F-35A one,
// coloured from this aircraft's own damage sections.
public partial class Driver {
 internal static bool StatusArt=true;
 class Section {
  public readonly string key;public readonly bool belly;
  public readonly float[][] edge,inner;public readonly float[] fill;
  public Section(string key,bool belly,float[][] edge,float[][] inner,float[] fill){this.key=key;this.belly=belly;this.edge=edge;this.inner=inner;this.fill=fill;}
 }
 // Plan view in metres: x to the right, z forward. Traced from the airframe mesh, split by the
 // same rules as Airframe.cs: edge is the part's true outline, inner lies just inside it,
 // fill is its area as quads. Weapon bays are seen from below, everything else from above.
 static readonly Section[] sections={
  new Section("Fighter1",false,
   new[]{new float[]{-.78f,-3.62f,-.79f,-4.97f,-.74f,-4.97f,-.71f,-4.60f,-.66f,-4.61f,-.51f,-5.12f,-.44f,-5.18f,.45f,-5.18f,.53f,-5.09f,.66f,-4.60f,.72f,-4.61f,.74f,-4.97f,.80f,-4.97f,.78f,-3.62f}},
   new[]{new float[]{-.72f,-3.68f,-.72f,-4.52f,-.64f,-4.52f,-.58f,-4.57f,-.43f,-5.09f,.42f,-5.11f,.58f,-4.57f,.64f,-4.52f,.72f,-4.52f,.72f,-3.68f}},
   new float[]{-.44f,-5.18f,.45f,-5.18f,.50f,-5.12f,-.51f,-5.12f,-.51f,-5.12f,.50f,-5.12f,.53f,-5.09f,-.52f,-5.09f,-.52f,-5.09f,.53f,-5.09f,.56f,-4.97f,-.55f,-4.97f,-.79f,-4.97f,-.79f,-4.97f,-.74f,-4.97f,-.79f,-4.97f,-.55f,-4.97f,.56f,-4.97f,.56f,-4.97f,-.56f,-4.97f,-.79f,-4.97f,-.74f,-4.97f,-.71f,-4.61f,-.79f,-4.61f,-.56f,-4.97f,.56f,-4.97f,.66f,-4.61f,-.66f,-4.61f,.74f,-4.97f,.80f,-4.97f,.79f,-4.61f,.72f,-4.61f,-.79f,-4.61f,-.71f,-4.61f,-.71f,-4.60f,-.79f,-4.60f,-.66f,-4.61f,.66f,-4.61f,.66f,-4.60f,-.71f,-4.60f,.72f,-4.61f,.79f,-4.61f,.79f,-4.60f,.66f,-4.60f,-.79f,-4.60f,.79f,-4.60f,.78f,-3.62f,-.78f,-3.62f,-.78f,-3.62f,.78f,-3.62f,.78f,-3.62f,.78f,-3.62f}),
  new Section("aileron_L",false,
   new[]{new float[]{-3.50f,-2.58f,-3.50f,-3.01f,-3.44f,-3.07f,-1.87f,-3.46f,-1.77f,-3.42f,-1.82f,-2.99f,-1.88f,-2.93f,-3.45f,-2.53f}},
   new[]{new float[]{-3.42f,-2.63f,-3.41f,-2.99f,-1.87f,-3.37f,-1.91f,-3.01f}},
   new float[]{-1.87f,-3.46f,-1.87f,-3.46f,-1.77f,-3.42f,-2.00f,-3.42f,-2.00f,-3.42f,-1.77f,-3.42f,-1.81f,-3.07f,-3.44f,-3.07f,-3.44f,-3.07f,-1.81f,-3.07f,-1.81f,-3.01f,-3.50f,-3.01f,-3.50f,-3.01f,-1.81f,-3.01f,-1.82f,-2.99f,-3.50f,-2.99f,-3.50f,-2.99f,-1.82f,-2.99f,-1.88f,-2.93f,-3.50f,-2.93f,-3.50f,-2.93f,-1.88f,-2.93f,-3.27f,-2.58f,-3.50f,-2.58f,-3.50f,-2.58f,-3.27f,-2.58f,-3.45f,-2.53f,-3.45f,-2.53f}),
  new Section("aileron_R",false,
   new[]{new float[]{3.50f,-2.58f,3.45f,-2.53f,1.88f,-2.93f,1.82f,-2.99f,1.77f,-3.42f,1.87f,-3.46f,3.44f,-3.07f,3.50f,-3.01f}},
   new[]{new float[]{3.42f,-2.63f,1.91f,-3.01f,1.87f,-3.37f,3.41f,-2.99f}},
   new float[]{1.87f,-3.46f,1.87f,-3.46f,2.00f,-3.42f,1.77f,-3.42f,1.77f,-3.42f,2.00f,-3.42f,3.44f,-3.07f,1.81f,-3.07f,1.81f,-3.07f,3.44f,-3.07f,3.50f,-3.01f,1.81f,-3.01f,1.81f,-3.01f,3.50f,-3.01f,3.50f,-2.99f,1.82f,-2.99f,1.82f,-2.99f,3.50f,-2.99f,3.50f,-2.93f,1.88f,-2.93f,1.88f,-2.93f,3.50f,-2.93f,3.50f,-2.58f,3.27f,-2.58f,3.27f,-2.58f,3.50f,-2.58f,3.45f,-2.53f,3.45f,-2.53f}),
  new Section("cheek_L",false,
   new[]{new float[]{-.66f,5.84f,-.71f,5.84f,-.86f,4.78f,-1.00f,4.25f,-1.05f,4.24f,-1.42f,4.63f,-1.50f,4.59f,-1.66f,4.29f,-1.72f,3.16f,-1.68f,3.20f,-.71f,3.20f,-.66f,3.16f}},
   new[]{new float[]{-.74f,5.02f,-.82f,4.56f,-.96f,4.18f,-1.10f,4.18f,-1.43f,4.53f,-1.58f,4.26f,-1.63f,3.28f,-.74f,3.28f}},
   new float[]{-1.72f,3.16f,-1.72f,3.16f,-1.72f,3.16f,-1.72f,3.16f,-1.72f,3.16f,-1.72f,3.16f,-1.68f,3.20f,-1.72f,3.20f,-.66f,3.16f,-.66f,3.16f,-.66f,3.20f,-.71f,3.20f,-1.72f,3.20f,-.66f,3.20f,-.66f,4.24f,-1.66f,4.24f,-1.66f,4.24f,-1.05f,4.24f,-1.06f,4.25f,-1.66f,4.25f,-1.05f,4.24f,-.66f,4.24f,-.66f,4.25f,-1.00f,4.25f,-1.66f,4.25f,-1.06f,4.25f,-1.10f,4.29f,-1.66f,4.29f,-1.00f,4.25f,-.66f,4.25f,-.66f,4.29f,-.99f,4.29f,-1.66f,4.29f,-1.10f,4.29f,-1.39f,4.59f,-1.50f,4.59f,-.99f,4.29f,-.66f,4.29f,-.66f,4.59f,-.90f,4.59f,-1.50f,4.59f,-1.39f,4.59f,-1.42f,4.63f,-1.42f,4.63f,-.90f,4.59f,-.66f,4.59f,-.66f,4.63f,-.90f,4.63f,-.90f,4.63f,-.66f,4.63f,-.66f,4.78f,-.86f,4.78f,-.86f,4.78f,-.66f,4.78f,-.66f,5.84f,-.71f,5.84f,-.71f,5.84f,-.66f,5.84f,-.66f,5.84f,-.66f,5.84f}),
  new Section("cheek_R",false,
   new[]{new float[]{.66f,5.84f,.66f,3.23f,.71f,3.20f,1.68f,3.20f,1.73f,3.28f,1.67f,4.27f,1.50f,4.59f,1.42f,4.63f,1.05f,4.24f,1.00f,4.25f,.86f,4.78f,.71f,5.84f}},
   new[]{new float[]{.72f,5.10f,.73f,3.28f,1.63f,3.28f,1.59f,4.23f,1.43f,4.53f,1.10f,4.18f,.96f,4.18f,.82f,4.56f}},
   new float[]{.71f,3.20f,1.68f,3.20f,1.70f,3.23f,.66f,3.23f,.66f,3.23f,1.70f,3.23f,1.73f,3.28f,.66f,3.28f,.66f,3.28f,1.73f,3.28f,1.67f,4.24f,.66f,4.24f,.66f,4.24f,1.05f,4.24f,1.00f,4.25f,.66f,4.25f,1.05f,4.24f,1.67f,4.24f,1.67f,4.25f,1.06f,4.25f,.66f,4.25f,1.00f,4.25f,.99f,4.27f,.66f,4.27f,1.06f,4.25f,1.67f,4.25f,1.67f,4.27f,1.08f,4.27f,.66f,4.27f,.99f,4.27f,.90f,4.59f,.66f,4.59f,1.08f,4.27f,1.67f,4.27f,1.50f,4.59f,1.39f,4.59f,.66f,4.59f,.90f,4.59f,.90f,4.63f,.66f,4.63f,1.39f,4.59f,1.50f,4.59f,1.42f,4.63f,1.42f,4.63f,.66f,4.63f,.90f,4.63f,.86f,4.78f,.66f,4.78f,.66f,4.78f,.86f,4.78f,.71f,5.84f,.66f,5.84f,.66f,5.84f,.71f,5.84f,.66f,5.84f,.66f,5.84f}),
  new Section("cockpit",false,
   new[]{new float[]{-.19f,7.16f,-.26f,7.11f,-.39f,6.81f,-.54f,6.80f,-.58f,6.84f,-.70f,5.85f,-.66f,5.84f,-.66f,3.25f,-.61f,3.20f,.61f,3.20f,.66f,3.25f,.64f,5.72f,.66f,5.84f,.70f,5.85f,.60f,6.79f,.58f,6.84f,.54f,6.80f,.39f,6.81f,.26f,7.11f,.19f,7.16f,.15f,7.13f,.04f,7.17f,-.04f,7.17f,-.09f,7.13f}},
   new[]{new float[]{.00f,7.09f,-.07f,7.05f,-.18f,7.06f,-.31f,6.79f,-.39f,6.72f,-.52f,6.72f,-.62f,5.93f,-.58f,5.85f,-.58f,3.28f,.56f,3.28f,.56f,5.74f,.62f,5.93f,.52f,6.72f,.39f,6.72f,.31f,6.79f,.18f,7.06f,.07f,7.05f}},
   new float[]{-.61f,3.20f,.61f,3.20f,.66f,3.25f,-.66f,3.25f,-.66f,3.25f,.66f,3.25f,.64f,5.72f,-.66f,5.72f,-.66f,5.72f,.64f,5.72f,.66f,5.84f,-.66f,5.84f,-.66f,5.84f,.66f,5.84f,.70f,5.85f,-.70f,5.85f,-.70f,5.85f,.70f,5.85f,.60f,6.79f,-.59f,6.79f,-.59f,6.79f,.60f,6.79f,.60f,6.80f,-.59f,6.80f,-.59f,6.80f,-.54f,6.80f,-.55f,6.81f,-.59f,6.81f,-.54f,6.80f,.54f,6.80f,.39f,6.81f,-.39f,6.81f,.54f,6.80f,.60f,6.80f,.59f,6.81f,.55f,6.81f,-.59f,6.81f,-.55f,6.81f,-.58f,6.84f,-.58f,6.84f,-.39f,6.81f,.39f,6.81f,.38f,6.84f,-.38f,6.84f,.55f,6.81f,.59f,6.81f,.58f,6.84f,.58f,6.84f,-.38f,6.84f,.38f,6.84f,.38f,6.84f,-.38f,6.84f,.58f,6.84f,.58f,6.84f,.58f,6.84f,.58f,6.84f,-.38f,6.84f,.38f,6.84f,.26f,7.11f,-.26f,7.11f,-.26f,7.11f,.26f,7.11f,.23f,7.13f,-.23f,7.13f,-.23f,7.13f,-.09f,7.13f,-.19f,7.16f,-.19f,7.16f,-.09f,7.13f,.15f,7.13f,.08f,7.16f,-.06f,7.16f,.15f,7.13f,.23f,7.13f,.19f,7.16f,.19f,7.16f,-.06f,7.16f,.08f,7.16f,.04f,7.17f,-.04f,7.17f}),
  new Section("flap_L",false,
   new[]{new float[]{-2.39f,.88f,-2.44f,.88f,-3.50f,.15f,-3.48f,-.24f,-3.36f,-.20f,-2.36f,.45f}},
   new[]{new float[]{-2.45f,.77f,-3.42f,.12f,-3.42f,-.13f,-2.44f,.48f}},
   new float[]{-3.48f,-.24f,-3.48f,-.24f,-3.36f,-.20f,-3.48f,-.20f,-3.48f,-.20f,-3.36f,-.20f,-2.82f,.15f,-3.50f,.15f,-3.50f,.15f,-2.82f,.15f,-2.36f,.45f,-3.07f,.45f,-3.07f,.45f,-2.36f,.45f,-2.39f,.88f,-2.44f,.88f}),
  new Section("flap_R",false,
   new[]{new float[]{2.39f,.88f,2.37f,.43f,3.36f,-.20f,3.48f,-.24f,3.50f,.15f,2.44f,.88f}},
   new[]{new float[]{2.45f,.77f,2.45f,.47f,3.42f,-.13f,3.42f,.12f}},
   new float[]{3.48f,-.24f,3.48f,-.24f,3.48f,-.20f,3.36f,-.20f,3.36f,-.20f,3.48f,-.20f,3.50f,.15f,2.81f,.15f,2.81f,.15f,3.50f,.15f,3.09f,.43f,2.37f,.43f,2.37f,.43f,3.09f,.43f,2.44f,.88f,2.39f,.88f}),
  new Section("fuselage",false,
   new[]{new float[]{-.65f,3.24f,-.64f,1.05f,-.69f,1.00f,-1.24f,.99f,-1.20f,.95f,-1.20f,-1.45f,-1.15f,-1.50f,1.15f,-1.50f,1.20f,-1.45f,1.20f,.95f,1.24f,.99f,.69f,1.00f,.64f,1.05f,.66f,3.24f,.61f,3.20f,-.61f,3.20f}},
   new[]{new float[]{-.58f,3.12f,-.56f,1.03f,-.67f,.92f,-1.12f,.92f,-1.12f,-1.42f,1.12f,-1.42f,1.12f,.92f,.67f,.92f,.56f,1.03f,.56f,3.12f}},
   new float[]{-1.15f,-1.50f,1.15f,-1.50f,1.20f,-1.45f,-1.20f,-1.45f,-1.20f,-1.45f,1.20f,-1.45f,1.20f,.95f,-1.20f,.95f,-1.20f,.95f,1.20f,.95f,1.24f,.99f,-1.24f,.99f,-1.24f,.99f,1.24f,.99f,.69f,1.00f,-.69f,1.00f,-.69f,1.00f,.69f,1.00f,.64f,1.05f,-.64f,1.05f,-.64f,1.05f,.64f,1.05f,.66f,3.20f,-.65f,3.20f,-.65f,3.20f,-.61f,3.20f,-.65f,3.24f,-.65f,3.24f,.61f,3.20f,.66f,3.20f,.66f,3.24f,.66f,3.24f,-.65f,3.24f,-.65f,3.24f,-.65f,3.24f,-.65f,3.24f}),
  new Section("intake_L",false,
   new[]{new float[]{-1.68f,3.20f,-1.73f,3.15f,-1.76f,2.55f,-1.74f,1.05f,-1.69f,1.00f,-.69f,1.00f,-.64f,1.05f,-.66f,3.15f,-.71f,3.20f}},
   new[]{new float[]{-1.65f,3.12f,-1.68f,2.52f,-1.66f,1.08f,-.72f,1.08f,-.74f,3.12f}},
   new float[]{-1.69f,1.00f,-.69f,1.00f,-.64f,1.05f,-1.74f,1.05f,-1.74f,1.05f,-.64f,1.05f,-.65f,2.55f,-1.76f,2.55f,-1.76f,2.55f,-.65f,2.55f,-.66f,3.15f,-1.73f,3.15f,-1.73f,3.15f,-.66f,3.15f,-.71f,3.20f,-1.68f,3.20f}),
  new Section("intake_R",false,
   new[]{new float[]{1.72f,3.24f,1.68f,3.20f,.71f,3.20f,.66f,3.22f,.64f,1.05f,.69f,1.00f,1.71f,1.00f,1.76f,1.05f}},
   new[]{new float[]{.72f,3.12f,.72f,1.08f,1.68f,1.08f,1.65f,3.12f}},
   new float[]{.69f,1.00f,1.71f,1.00f,1.76f,1.05f,.64f,1.05f,.64f,1.05f,1.76f,1.05f,1.72f,3.20f,.66f,3.20f,.66f,3.20f,.71f,3.20f,.66f,3.22f,.66f,3.22f,1.68f,3.20f,1.72f,3.20f,1.72f,3.22f,1.71f,3.22f,1.71f,3.22f,1.72f,3.22f,1.72f,3.24f,1.72f,3.24f}),
  new Section("nose",false,
   new[]{new float[]{-.02f,8.84f,-.43f,7.99f,-.58f,6.85f,-.54f,6.80f,-.39f,6.82f,-.22f,7.14f,-.09f,7.13f,-.04f,7.17f,.04f,7.17f,.09f,7.13f,.22f,7.14f,.37f,6.83f,.54f,6.80f,.58f,6.85f,.43f,7.99f,.04f,8.82f}},
   new[]{new float[]{-.00f,8.71f,-.35f,7.96f,-.50f,6.88f,-.44f,6.88f,-.33f,7.14f,-.27f,7.21f,-.19f,7.24f,-.12f,7.21f,-.04f,7.25f,.27f,7.21f,.33f,7.14f,.44f,6.88f,.50f,6.88f,.35f,7.96f}},
   new float[]{-.54f,6.80f,-.54f,6.80f,-.39f,6.82f,-.55f,6.82f,.54f,6.80f,.54f,6.80f,.55f,6.82f,.46f,6.82f,-.55f,6.82f,-.39f,6.82f,-.38f,6.83f,-.57f,6.83f,.46f,6.82f,.55f,6.82f,.57f,6.83f,.37f,6.83f,-.57f,6.83f,-.38f,6.83f,-.37f,6.85f,-.58f,6.85f,.37f,6.83f,.57f,6.83f,.58f,6.85f,.37f,6.85f,-.58f,6.85f,-.37f,6.85f,-.23f,7.13f,-.55f,7.13f,.37f,6.85f,.58f,6.85f,.55f,7.13f,.23f,7.13f,-.55f,7.13f,-.23f,7.13f,-.22f,7.14f,-.54f,7.14f,-.09f,7.13f,-.09f,7.13f,-.07f,7.14f,-.22f,7.14f,.09f,7.13f,.09f,7.13f,.22f,7.14f,.07f,7.14f,.23f,7.13f,.55f,7.13f,.54f,7.14f,.22f,7.14f,-.54f,7.14f,-.07f,7.14f,-.04f,7.17f,-.54f,7.17f,.07f,7.14f,.54f,7.14f,.54f,7.17f,.04f,7.17f,-.54f,7.17f,.54f,7.17f,.43f,7.99f,-.43f,7.99f,-.43f,7.99f,.43f,7.99f,.04f,8.82f,-.03f,8.82f,-.03f,8.82f,.04f,8.82f,-.02f,8.84f,-.02f,8.84f}),
  new Section("tail",false,
   new[]{new float[]{-1.74f,-1.52f,-1.76f,-2.95f,-1.71f,-3.00f,-1.62f,-3.00f,-1.57f,-2.97f,-1.53f,-2.83f,-1.48f,-2.83f,-1.44f,-2.97f,-1.39f,-3.00f,-1.06f,-2.98f,-1.00f,-3.05f,-1.00f,-5.31f,-.84f,-5.41f,-.76f,-4.98f,-.80f,-4.97f,-.78f,-3.61f,.75f,-3.60f,.80f,-3.65f,.80f,-4.97f,.76f,-4.98f,.84f,-5.41f,1.00f,-5.31f,1.00f,-3.05f,1.06f,-2.98f,1.39f,-3.00f,1.44f,-2.97f,1.48f,-2.83f,1.53f,-2.83f,1.57f,-2.97f,1.62f,-3.00f,1.69f,-3.00f,1.74f,-2.95f,1.73f,-1.52f}},
   new[]{new float[]{-1.68f,-1.58f,-1.68f,-2.92f,-1.64f,-2.92f,-1.57f,-2.76f,-1.45f,-2.75f,-1.40f,-2.80f,-1.36f,-2.92f,-1.04f,-2.91f,-.92f,-3.03f,-.92f,-5.27f,-.85f,-5.03f,-.88f,-4.98f,-.88f,-3.63f,-.85f,-3.57f,-.75f,-3.52f,.75f,-3.52f,.83f,-3.55f,.88f,-3.63f,.88f,-4.98f,.85f,-5.03f,.91f,-5.28f,.92f,-3.03f,1.04f,-2.91f,1.36f,-2.92f,1.40f,-2.80f,1.45f,-2.75f,1.57f,-2.76f,1.66f,-2.92f,1.66f,-1.58f}},
   new float[]{-.84f,-5.41f,-.84f,-5.41f,-.82f,-5.31f,-1.00f,-5.31f,.84f,-5.41f,.84f,-5.41f,1.00f,-5.31f,.82f,-5.31f,-1.00f,-5.31f,-.82f,-5.31f,-.76f,-4.98f,-1.00f,-4.98f,.82f,-5.31f,1.00f,-5.31f,1.00f,-4.98f,.76f,-4.98f,-1.00f,-4.98f,-.76f,-4.98f,-.80f,-4.97f,-1.00f,-4.97f,.76f,-4.98f,1.00f,-4.98f,1.00f,-4.97f,.80f,-4.97f,-1.00f,-4.97f,-.80f,-4.97f,-.78f,-3.65f,-1.00f,-3.65f,.80f,-4.97f,1.00f,-4.97f,1.00f,-3.65f,.80f,-3.65f,-1.00f,-3.65f,-.78f,-3.65f,-.78f,-3.61f,-1.00f,-3.61f,.80f,-3.65f,1.00f,-3.65f,1.00f,-3.61f,.77f,-3.61f,-1.00f,-3.61f,-.78f,-3.61f,.75f,-3.60f,-1.00f,-3.60f,.77f,-3.61f,1.00f,-3.61f,1.00f,-3.60f,.75f,-3.60f,-1.00f,-3.60f,1.00f,-3.60f,1.00f,-3.05f,-1.00f,-3.05f,-1.00f,-3.05f,1.00f,-3.05f,1.05f,-3.00f,-1.05f,-3.00f,-1.71f,-3.00f,-1.62f,-3.00f,-1.60f,-2.98f,-1.72f,-2.98f,-1.39f,-3.00f,-1.39f,-3.00f,-1.06f,-2.98f,-1.42f,-2.98f,-1.05f,-3.00f,1.05f,-3.00f,1.06f,-2.98f,-1.06f,-2.98f,1.39f,-3.00f,1.39f,-3.00f,1.42f,-2.98f,1.06f,-2.98f,1.62f,-3.00f,1.69f,-3.00f,1.71f,-2.98f,1.60f,-2.98f,-1.72f,-2.98f,-1.60f,-2.98f,-1.57f,-2.97f,-1.74f,-2.97f,-1.42f,-2.98f,1.42f,-2.98f,1.44f,-2.97f,-1.44f,-2.97f,1.60f,-2.98f,1.71f,-2.98f,1.73f,-2.97f,1.57f,-2.97f,-1.74f,-2.97f,-1.57f,-2.97f,-1.57f,-2.95f,-1.76f,-2.95f,-1.44f,-2.97f,1.44f,-2.97f,1.44f,-2.95f,-1.44f,-2.95f,1.57f,-2.97f,1.73f,-2.97f,1.74f,-2.95f,1.57f,-2.95f,-1.76f,-2.95f,-1.57f,-2.95f,-1.53f,-2.83f,-1.75f,-2.83f,-1.44f,-2.95f,1.44f,-2.95f,1.47f,-2.83f,-1.47f,-2.83f,1.57f,-2.95f,1.74f,-2.95f,1.74f,-2.83f,1.53f,-2.83f,-1.75f,-2.83f,-1.53f,-2.83f,-1.48f,-2.83f,-1.75f,-2.83f,-1.47f,-2.83f,1.47f,-2.83f,1.48f,-2.83f,-1.48f,-2.83f,1.53f,-2.83f,1.74f,-2.83f,1.74f,-2.83f,1.48f,-2.83f,-1.75f,-2.83f,1.74f,-2.83f,1.73f,-1.52f,-1.74f,-1.52f,-1.74f,-1.52f,1.73f,-1.52f,-1.74f,-1.52f,-1.74f,-1.52f}),
  new Section("weaponbay_L",true,
   new[]{new float[]{-1.41f,3.20f,-1.46f,3.15f,-1.54f,2.21f,-1.56f,1.05f,-1.60f,1.01f,-1.54f,.84f,-1.60f,-1.45f,-1.55f,-1.50f,-.12f,-1.50f,-.16f,-1.45f,-.14f,3.15f,-.19f,3.20f}},
   new[]{new float[]{-1.38f,3.12f,-1.46f,2.18f,-1.49f,1.01f,-1.46f,.85f,-1.52f,-1.42f,-.24f,-1.42f,-.22f,3.12f}},
   new float[]{-1.55f,-1.50f,-.12f,-1.50f,-.16f,-1.45f,-1.60f,-1.45f,-1.60f,-1.45f,-.16f,-1.45f,-.15f,.84f,-1.54f,.84f,-1.54f,.84f,-.15f,.84f,-.15f,1.01f,-1.60f,1.01f,-1.60f,1.01f,-.15f,1.01f,-.15f,1.05f,-1.56f,1.05f,-1.56f,1.05f,-.15f,1.05f,-.15f,2.21f,-1.54f,2.21f,-1.54f,2.21f,-.15f,2.21f,-.14f,3.15f,-1.46f,3.15f,-1.46f,3.15f,-.14f,3.15f,-.19f,3.20f,-1.41f,3.20f}),
  new Section("weaponbay_R",true,
   new[]{new float[]{.19f,3.20f,.14f,3.15f,.14f,-1.45f,.19f,-1.50f,1.55f,-1.50f,1.60f,-1.45f,1.54f,.25f,1.56f,1.55f,1.54f,2.22f,1.46f,3.15f,1.41f,3.20f}},
   new[]{new float[]{.22f,3.12f,.22f,-1.42f,1.52f,-1.42f,1.46f,.23f,1.46f,2.19f,1.38f,3.12f}},
   new float[]{.19f,-1.50f,1.55f,-1.50f,1.60f,-1.45f,.14f,-1.45f,.14f,-1.45f,1.60f,-1.45f,1.54f,.25f,.14f,.25f,.14f,.25f,1.54f,.25f,1.56f,1.55f,.14f,1.55f,.14f,1.55f,1.56f,1.55f,1.54f,2.22f,.14f,2.22f,.14f,2.22f,1.54f,2.22f,1.46f,3.15f,.14f,3.15f,.14f,3.15f,1.46f,3.15f,1.41f,3.20f,.19f,3.20f}),
  new Section("wing1a_L",false,
   new[]{new float[]{-1.75f,2.20f,-1.78f,1.89f,-2.14f,1.11f,-2.41f,.89f,-2.37f,.87f,-2.36f,.45f,-2.64f,.25f,-2.60f,.22f,-2.60f,-2.69f,-2.64f,-2.74f,-1.88f,-2.93f,-1.83f,-2.96f,-1.81f,-3.06f,-1.72f,-3.01f,-1.76f,-2.95f,-1.76f,-1.55f,-1.71f,-1.50f,-1.16f,-1.49f,-1.20f,-1.45f,-1.20f,.95f,-1.25f,1.00f,-1.69f,1.00f,-1.74f,1.05f}},
   new[]{new float[]{-1.82f,1.62f,-2.07f,1.07f,-2.29f,.88f,-2.28f,.41f,-2.52f,.23f,-2.52f,-2.68f,-1.84f,-2.86f,-1.83f,-1.51f,-1.73f,-1.42f,-1.28f,-1.42f,-1.28f,.92f,-1.69f,.92f,-1.79f,.97f,-1.82f,1.03f}},
   new float[]{-1.81f,-3.06f,-1.81f,-3.06f,-1.72f,-3.01f,-1.82f,-3.01f,-1.82f,-3.01f,-1.72f,-3.01f,-1.75f,-2.96f,-1.83f,-2.96f,-1.83f,-2.96f,-1.75f,-2.96f,-1.76f,-2.95f,-1.84f,-2.95f,-1.84f,-2.95f,-1.76f,-2.95f,-1.76f,-2.93f,-1.88f,-2.93f,-1.88f,-2.93f,-1.76f,-2.93f,-1.76f,-2.74f,-2.64f,-2.74f,-2.64f,-2.74f,-1.76f,-2.74f,-1.76f,-2.69f,-2.60f,-2.69f,-2.60f,-2.69f,-1.76f,-2.69f,-1.76f,-1.55f,-2.60f,-1.55f,-2.60f,-1.55f,-1.76f,-1.55f,-1.71f,-1.50f,-2.60f,-1.50f,-2.60f,-1.50f,-1.71f,-1.50f,-1.16f,-1.49f,-2.60f,-1.49f,-2.60f,-1.49f,-1.16f,-1.49f,-1.20f,-1.45f,-2.60f,-1.45f,-2.60f,-1.45f,-1.20f,-1.45f,-1.20f,.22f,-2.60f,.22f,-2.60f,.22f,-1.20f,.22f,-1.20f,.25f,-2.64f,.25f,-2.64f,.25f,-1.20f,.25f,-1.20f,.45f,-2.36f,.45f,-2.36f,.45f,-1.20f,.45f,-1.20f,.87f,-2.37f,.87f,-2.37f,.87f,-1.20f,.87f,-1.20f,.89f,-2.41f,.89f,-2.41f,.89f,-1.20f,.89f,-1.20f,.95f,-2.34f,.95f,-2.34f,.95f,-1.20f,.95f,-1.25f,1.00f,-2.28f,1.00f,-2.28f,1.00f,-1.69f,1.00f,-1.74f,1.05f,-2.21f,1.05f,-2.21f,1.05f,-1.74f,1.05f,-1.74f,1.11f,-2.14f,1.11f,-2.14f,1.11f,-1.74f,1.11f,-1.75f,1.89f,-1.78f,1.89f,-1.78f,1.89f,-1.75f,1.89f,-1.75f,2.20f,-1.75f,2.20f}),
  new Section("wing1a_R",false,
   new[]{new float[]{1.75f,2.20f,1.76f,1.05f,1.71f,1.00f,1.25f,1.00f,1.20f,.95f,1.20f,-1.45f,1.16f,-1.49f,1.69f,-1.50f,1.74f,-1.55f,1.76f,-2.68f,1.74f,-2.95f,1.70f,-3.01f,1.79f,-3.07f,1.83f,-2.96f,1.88f,-2.93f,2.64f,-2.74f,2.60f,-2.69f,2.60f,.22f,2.64f,.25f,2.36f,.46f,2.37f,.87f,2.41f,.89f,2.14f,1.11f,1.78f,1.89f}},
   new[]{new float[]{1.82f,1.63f,1.84f,1.03f,1.81f,.97f,1.71f,.92f,1.28f,.92f,1.28f,-1.42f,1.72f,-1.42f,1.82f,-1.51f,1.83f,-2.87f,2.52f,-2.68f,2.52f,.23f,2.30f,.40f,2.29f,.88f,2.07f,1.07f}},
   new float[]{1.79f,-3.07f,1.79f,-3.07f,1.81f,-3.01f,1.70f,-3.01f,1.70f,-3.01f,1.81f,-3.01f,1.83f,-2.96f,1.74f,-2.96f,1.74f,-2.96f,1.83f,-2.96f,1.84f,-2.95f,1.74f,-2.95f,1.74f,-2.95f,1.84f,-2.95f,1.88f,-2.93f,1.75f,-2.93f,1.75f,-2.93f,1.88f,-2.93f,2.64f,-2.74f,1.76f,-2.74f,1.76f,-2.74f,2.64f,-2.74f,2.60f,-2.69f,1.76f,-2.69f,1.76f,-2.69f,2.60f,-2.69f,2.60f,-2.68f,1.76f,-2.68f,1.76f,-2.68f,2.60f,-2.68f,2.60f,-1.55f,1.74f,-1.55f,1.74f,-1.55f,2.60f,-1.55f,2.60f,-1.50f,1.69f,-1.50f,1.69f,-1.50f,2.60f,-1.50f,2.60f,-1.49f,1.16f,-1.49f,1.16f,-1.49f,2.60f,-1.49f,2.60f,-1.45f,1.20f,-1.45f,1.20f,-1.45f,2.60f,-1.45f,2.60f,.22f,1.20f,.22f,1.20f,.22f,2.60f,.22f,2.64f,.25f,1.20f,.25f,1.20f,.25f,2.64f,.25f,2.36f,.46f,1.20f,.46f,1.20f,.46f,2.36f,.46f,2.37f,.87f,1.20f,.87f,1.20f,.87f,2.37f,.87f,2.41f,.89f,1.20f,.89f,1.20f,.89f,2.41f,.89f,2.34f,.95f,1.20f,.95f,1.20f,.95f,2.34f,.95f,2.28f,1.00f,1.25f,1.00f,1.71f,1.00f,2.28f,1.00f,2.21f,1.05f,1.76f,1.05f,1.76f,1.05f,2.21f,1.05f,2.14f,1.11f,1.76f,1.11f,1.76f,1.11f,2.14f,1.11f,1.78f,1.89f,1.75f,1.89f,1.75f,1.89f,1.78f,1.89f,1.75f,2.20f,1.75f,2.20f}),
  new Section("wing1b_L",false,
   new[]{new float[]{-1.52f,-2.83f,-1.59f,-2.99f,-1.71f,-3.00f,-1.81f,-3.06f,-1.77f,-3.55f,-1.84f,-3.74f,-3.43f,-4.81f,-3.44f,-6.19f,-3.39f,-6.24f,-1.08f,-6.80f,-1.02f,-6.71f,-.84f,-5.47f,-.86f,-5.39f,-1.00f,-5.31f,-1.00f,-3.05f,-1.06f,-2.99f,-1.39f,-3.00f,-1.44f,-2.97f,-1.47f,-2.83f}},
   new[]{new float[]{-1.51f,-3.02f,-1.72f,-3.12f,-1.69f,-3.57f,-1.77f,-3.77f,-1.86f,-3.87f,-3.36f,-4.85f,-3.36f,-6.16f,-1.11f,-6.70f,-.93f,-5.45f,-1.00f,-5.42f,-1.08f,-5.32f,-1.08f,-3.08f,-1.42f,-3.08f}},
   new float[]{-1.08f,-6.80f,-1.08f,-6.80f,-1.02f,-6.71f,-1.45f,-6.71f,-1.45f,-6.71f,-1.02f,-6.71f,-.95f,-6.24f,-3.39f,-6.24f,-3.39f,-6.24f,-.95f,-6.24f,-.95f,-6.19f,-3.44f,-6.19f,-3.44f,-6.19f,-.95f,-6.19f,-.84f,-5.47f,-3.43f,-5.47f,-3.43f,-5.47f,-.84f,-5.47f,-.86f,-5.39f,-3.43f,-5.39f,-3.43f,-5.39f,-.86f,-5.39f,-1.00f,-5.31f,-3.43f,-5.31f,-3.43f,-5.31f,-1.00f,-5.31f,-1.00f,-4.81f,-3.43f,-4.81f,-3.43f,-4.81f,-1.00f,-4.81f,-1.00f,-3.74f,-1.84f,-3.74f,-1.84f,-3.74f,-1.00f,-3.74f,-1.00f,-3.55f,-1.77f,-3.55f,-1.77f,-3.55f,-1.00f,-3.55f,-1.00f,-3.06f,-1.81f,-3.06f,-1.81f,-3.06f,-1.00f,-3.06f,-1.00f,-3.05f,-1.79f,-3.05f,-1.79f,-3.05f,-1.00f,-3.05f,-1.05f,-3.00f,-1.71f,-3.00f,-1.71f,-3.00f,-1.39f,-3.00f,-1.41f,-2.99f,-1.59f,-2.99f,-1.39f,-3.00f,-1.05f,-3.00f,-1.06f,-2.99f,-1.06f,-2.99f,-1.59f,-2.99f,-1.41f,-2.99f,-1.44f,-2.97f,-1.58f,-2.97f,-1.58f,-2.97f,-1.44f,-2.97f,-1.47f,-2.83f,-1.52f,-2.83f,-1.52f,-2.83f,-1.47f,-2.83f,-1.52f,-2.83f,-1.52f,-2.83f}),
  new Section("wing1b_R",false,
   new[]{new float[]{1.52f,-2.83f,1.47f,-2.83f,1.44f,-2.97f,1.39f,-3.00f,1.06f,-2.99f,1.00f,-3.05f,1.00f,-5.31f,.88f,-5.37f,.84f,-5.47f,1.02f,-6.71f,1.08f,-6.80f,3.39f,-6.24f,3.46f,-6.18f,3.44f,-4.82f,1.84f,-3.74f,1.77f,-3.55f,1.81f,-3.06f,1.76f,-3.07f,1.72f,-3.02f,1.59f,-2.99f}},
   new[]{new float[]{1.51f,-3.02f,1.42f,-3.08f,1.08f,-3.08f,1.08f,-5.32f,1.00f,-5.42f,.93f,-5.45f,1.11f,-6.70f,3.37f,-6.16f,3.37f,-4.86f,1.86f,-3.87f,1.77f,-3.77f,1.69f,-3.57f,1.72f,-3.14f}},
   new float[]{1.08f,-6.80f,1.08f,-6.80f,1.45f,-6.71f,1.02f,-6.71f,1.02f,-6.71f,1.45f,-6.71f,3.39f,-6.24f,.95f,-6.24f,.95f,-6.24f,3.39f,-6.24f,3.46f,-6.18f,.94f,-6.18f,.94f,-6.18f,3.46f,-6.18f,3.45f,-5.47f,.84f,-5.47f,.84f,-5.47f,3.45f,-5.47f,3.45f,-5.37f,.88f,-5.37f,.88f,-5.37f,3.45f,-5.37f,3.45f,-5.31f,1.00f,-5.31f,1.00f,-5.31f,3.45f,-5.31f,3.44f,-4.82f,1.00f,-4.82f,1.00f,-4.82f,3.44f,-4.82f,1.84f,-3.74f,1.00f,-3.74f,1.00f,-3.74f,1.84f,-3.74f,1.77f,-3.55f,1.00f,-3.55f,1.00f,-3.55f,1.77f,-3.55f,1.81f,-3.07f,1.00f,-3.07f,1.00f,-3.07f,1.76f,-3.07f,1.76f,-3.06f,1.00f,-3.06f,1.76f,-3.07f,1.81f,-3.07f,1.81f,-3.06f,1.81f,-3.06f,1.00f,-3.06f,1.76f,-3.06f,1.75f,-3.05f,1.00f,-3.05f,1.00f,-3.05f,1.75f,-3.05f,1.72f,-3.02f,1.03f,-3.02f,1.03f,-3.02f,1.72f,-3.02f,1.66f,-3.00f,1.05f,-3.00f,1.05f,-3.00f,1.39f,-3.00f,1.06f,-2.99f,1.06f,-2.99f,1.39f,-3.00f,1.66f,-3.00f,1.59f,-2.99f,1.41f,-2.99f,1.41f,-2.99f,1.59f,-2.99f,1.58f,-2.97f,1.44f,-2.97f,1.44f,-2.97f,1.58f,-2.97f,1.52f,-2.83f,1.47f,-2.83f,1.47f,-2.83f,1.52f,-2.83f,1.52f,-2.83f,1.52f,-2.83f}),
  new Section("wing2_L",false,
   new[]{new float[]{-2.65f,.26f,-3.43f,-.24f,-3.50f,-.23f,-3.50f,-2.57f,-3.45f,-2.53f,-2.65f,-2.74f,-2.60f,-2.69f,-2.60f,.22f}},
   new[]{new float[]{-2.68f,.14f,-3.42f,-.32f,-3.42f,-2.46f,-2.68f,-2.64f}},
   new float[]{-2.65f,-2.74f,-2.65f,-2.74f,-2.60f,-2.69f,-2.82f,-2.69f,-2.82f,-2.69f,-2.60f,-2.69f,-2.60f,-2.57f,-3.30f,-2.57f,-3.50f,-2.57f,-3.50f,-2.57f,-3.45f,-2.53f,-3.50f,-2.53f,-3.30f,-2.57f,-2.60f,-2.57f,-2.60f,-2.53f,-3.45f,-2.53f,-3.50f,-2.53f,-2.60f,-2.53f,-2.60f,-.24f,-3.50f,-.24f,-3.50f,-.24f,-3.43f,-.24f,-3.50f,-.23f,-3.50f,-.23f,-3.43f,-.24f,-2.60f,-.24f,-2.60f,-.23f,-3.42f,-.23f,-3.42f,-.23f,-2.60f,-.23f,-2.60f,.22f,-2.70f,.22f,-2.70f,.22f,-2.60f,.22f,-2.65f,.26f,-2.65f,.26f}),
  new Section("wing2_R",false,
   new[]{new float[]{2.65f,.26f,2.60f,.22f,2.60f,-2.69f,2.65f,-2.74f,3.45f,-2.53f,3.50f,-2.57f,3.50f,-.23f,3.43f,-.24f}},
   new[]{new float[]{2.68f,.14f,2.68f,-2.64f,3.42f,-2.46f,3.42f,-.32f}},
   new float[]{2.65f,-2.74f,2.65f,-2.74f,2.82f,-2.69f,2.60f,-2.69f,2.60f,-2.69f,2.82f,-2.69f,3.30f,-2.57f,2.60f,-2.57f,2.60f,-2.57f,3.30f,-2.57f,3.45f,-2.53f,2.60f,-2.53f,3.50f,-2.57f,3.50f,-2.57f,3.50f,-2.53f,3.45f,-2.53f,2.60f,-2.53f,3.50f,-2.53f,3.50f,-.24f,2.60f,-.24f,2.60f,-.24f,3.43f,-.24f,3.42f,-.23f,2.60f,-.23f,3.43f,-.24f,3.50f,-.24f,3.50f,-.23f,3.50f,-.23f,2.60f,-.23f,3.42f,-.23f,2.70f,.22f,2.60f,.22f,2.60f,.22f,2.70f,.22f,2.65f,.26f,2.65f,.26f}),
  new Section("wingtip_L",false,
   new[]{new float[]{-3.46f,.20f,-4.85f,-.73f,-4.92f,-.71f,-4.92f,-.16f,-4.97f,-.02f,-5.02f,.03f,-5.07f,-.01f,-5.08f,-.85f,-5.34f,-1.08f,-5.34f,-2.57f,-5.29f,-2.61f,-5.13f,-2.64f,-5.05f,-2.80f,-4.91f,-2.70f,-3.47f,-3.05f,-3.50f,-3.01f,-3.50f,.15f}},
   new[]{new float[]{-3.58f,.02f,-4.85f,-.81f,-4.94f,-.79f,-4.99f,-.72f,-5.01f,-.17f,-5.01f,-.87f,-5.10f,-.99f,-5.26f,-1.11f,-5.26f,-2.53f,-5.09f,-2.58f,-5.01f,-2.66f,-4.88f,-2.62f,-3.58f,-2.95f}},
   new float[]{-3.47f,-3.05f,-3.47f,-3.05f,-3.50f,-3.01f,-3.65f,-3.01f,-3.65f,-3.01f,-3.50f,-3.01f,-3.50f,-2.80f,-4.50f,-2.80f,-5.05f,-2.80f,-5.05f,-2.80f,-4.91f,-2.70f,-5.10f,-2.70f,-4.50f,-2.80f,-3.50f,-2.80f,-3.50f,-2.70f,-4.91f,-2.70f,-5.10f,-2.70f,-3.50f,-2.70f,-3.50f,-2.64f,-5.13f,-2.64f,-5.13f,-2.64f,-3.50f,-2.64f,-3.50f,-2.61f,-5.29f,-2.61f,-5.29f,-2.61f,-3.50f,-2.61f,-3.50f,-2.57f,-5.34f,-2.57f,-5.34f,-2.57f,-3.50f,-2.57f,-3.50f,-1.08f,-5.34f,-1.08f,-5.34f,-1.08f,-3.50f,-1.08f,-3.50f,-.85f,-5.08f,-.85f,-5.08f,-.85f,-3.50f,-.85f,-3.50f,-.73f,-5.08f,-.73f,-5.08f,-.73f,-4.85f,-.73f,-4.92f,-.71f,-5.08f,-.71f,-4.85f,-.73f,-3.50f,-.73f,-3.50f,-.71f,-4.82f,-.71f,-5.08f,-.71f,-4.92f,-.71f,-4.92f,-.16f,-5.07f,-.16f,-4.82f,-.71f,-3.50f,-.71f,-3.50f,-.16f,-4.00f,-.16f,-5.07f,-.16f,-4.92f,-.16f,-4.97f,-.02f,-5.07f,-.02f,-4.00f,-.16f,-3.50f,-.16f,-3.50f,-.02f,-3.79f,-.02f,-5.07f,-.02f,-4.97f,-.02f,-4.99f,-.01f,-5.07f,-.01f,-3.79f,-.02f,-3.50f,-.02f,-3.50f,-.01f,-3.77f,-.01f,-5.07f,-.01f,-4.99f,-.01f,-5.02f,.03f,-5.02f,.03f,-3.77f,-.01f,-3.50f,-.01f,-3.50f,.03f,-3.72f,.03f,-3.72f,.03f,-3.50f,.03f,-3.50f,.15f,-3.53f,.15f,-3.53f,.15f,-3.50f,.15f,-3.46f,.20f,-3.46f,.20f}),
  new Section("wingtip_R",false,
   new[]{new float[]{3.46f,.20f,3.50f,.15f,3.50f,-3.01f,3.47f,-3.05f,4.91f,-2.70f,4.98f,-2.73f,5.03f,-2.80f,5.07f,-2.78f,5.08f,-2.69f,5.13f,-2.64f,5.29f,-2.61f,5.34f,-2.57f,5.36f,-1.11f,5.29f,-1.02f,5.08f,-.85f,5.07f,-.01f,5.02f,.03f,4.97f,-.02f,4.92f,-.16f,4.92f,-.71f,4.85f,-.73f}},
   new[]{new float[]{3.58f,.02f,3.58f,-2.95f,4.88f,-2.62f,5.01f,-2.66f,5.11f,-2.57f,5.26f,-2.53f,5.27f,-1.10f,5.10f,-.99f,5.01f,-.87f,5.01f,-.17f,4.99f,-.72f,4.94f,-.79f,4.85f,-.81f}},
   new float[]{3.47f,-3.05f,3.47f,-3.05f,3.65f,-3.01f,3.50f,-3.01f,3.50f,-3.01f,3.65f,-3.01f,4.50f,-2.80f,3.50f,-2.80f,3.50f,-2.80f,4.50f,-2.80f,4.56f,-2.78f,3.50f,-2.78f,5.03f,-2.80f,5.03f,-2.80f,5.07f,-2.78f,5.02f,-2.78f,3.50f,-2.78f,4.56f,-2.78f,4.79f,-2.73f,3.50f,-2.73f,5.02f,-2.78f,5.07f,-2.78f,5.08f,-2.73f,4.98f,-2.73f,3.50f,-2.73f,4.79f,-2.73f,4.91f,-2.70f,3.50f,-2.70f,4.98f,-2.73f,5.08f,-2.73f,5.08f,-2.70f,4.91f,-2.70f,3.50f,-2.70f,5.08f,-2.70f,5.08f,-2.69f,3.50f,-2.69f,3.50f,-2.69f,5.08f,-2.69f,5.13f,-2.64f,3.50f,-2.64f,3.50f,-2.64f,5.13f,-2.64f,5.29f,-2.61f,3.50f,-2.61f,3.50f,-2.61f,5.29f,-2.61f,5.34f,-2.57f,3.50f,-2.57f,3.50f,-2.57f,5.34f,-2.57f,5.36f,-1.11f,3.50f,-1.11f,3.50f,-1.11f,5.36f,-1.11f,5.29f,-1.02f,3.50f,-1.02f,3.50f,-1.02f,5.29f,-1.02f,5.08f,-.85f,3.50f,-.85f,3.50f,-.85f,5.08f,-.85f,5.08f,-.73f,3.50f,-.73f,3.50f,-.73f,4.85f,-.73f,4.82f,-.71f,3.50f,-.71f,4.85f,-.73f,5.08f,-.73f,5.08f,-.71f,4.92f,-.71f,3.50f,-.71f,4.82f,-.71f,4.00f,-.16f,3.50f,-.16f,4.92f,-.71f,5.08f,-.71f,5.07f,-.16f,4.92f,-.16f,3.50f,-.16f,4.00f,-.16f,3.79f,-.02f,3.50f,-.02f,4.92f,-.16f,5.07f,-.16f,5.07f,-.02f,4.97f,-.02f,3.50f,-.02f,3.79f,-.02f,3.77f,-.01f,3.50f,-.01f,4.97f,-.02f,5.07f,-.02f,5.07f,-.01f,4.99f,-.01f,3.50f,-.01f,3.77f,-.01f,3.72f,.03f,3.50f,.03f,4.99f,-.01f,5.07f,-.01f,5.02f,.03f,5.02f,.03f,3.50f,.03f,3.72f,.03f,3.53f,.15f,3.50f,.15f,3.50f,.15f,3.53f,.15f,3.46f,.20f,3.46f,.20f})};
 static readonly float[] canopyLine={0f,6.9f,0.36f,6.3f,0.5f,5.4f,0.38f,4.5f,0f,4f,-0.38f,4.5f,-0.5f,5.4f,-0.36f,6.3f};
 static readonly float[][] finLines=new[]{new float[]{-1.55f,-2.90f,-2.18f,-4.69f,-2.18f,-6.00f,-1.54f,-5.09f,-1.46f,-4.75f,-1.39f,-4.06f},
    new float[]{1.55f,-2.90f,1.39f,-4.06f,1.54f,-5.11f,2.17f,-5.98f,2.18f,-4.69f}};
 static Type statusType;
 static bool statusBroken;
 Component board;
 PcdShapes statusShapes;
 readonly List<Graphic> statusOld=new List<Graphic>();
 float nextBoard,nextStatus,statusScale;

 void StatusUpdate(){
  if(!StatusArt||statusBroken||preview)return;
  try{
   if(!GameManager.IsLocalAircraft(ac)){StatusClear();return;}
   if(!board||!statusShapes){
    if(Time.unscaledTime<nextBoard)return;
    nextBoard=Time.unscaledTime+.5f;
    StatusBind();
    if(!statusShapes)return;
   }
   // Keep the FS-12 drawing invisible; the game still switches it as usual.
   float shown=0;
   foreach(var g in statusOld){
    if(!g)continue;
    g.canvasRenderer.SetAlpha(0);
    if(g.isActiveAndEnabled)shown=Mathf.Max(shown,g.color.a);
   }
   statusShapes.canvasRenderer.SetAlpha(shown>.01f?1:0);
   if(Time.unscaledTime>=nextStatus){nextStatus=Time.unscaledTime+.2f;StatusDraw();}
  }catch(Exception e){statusBroken=true;StatusClear();Plugin.log.LogWarning("Status display left as it was: "+e);}
 }
 void StatusBind(){
  StatusClear();
  if(statusType==null)statusType=AccessTools.TypeByName("StatusDisplay");
  if(statusType==null){statusBroken=true;Plugin.log.LogWarning("Status display: no StatusDisplay type in the game");return;}
  board=UnityEngine.Object.FindAnyObjectByType(statusType) as Component;
  if(!board)return;
  var root=board.transform as RectTransform;
  if(!root){statusBroken=true;Plugin.log.LogWarning("Status display: not a UI object");return;}
  var corners=new Vector3[4];
  Vector2 low=new Vector2(float.MaxValue,float.MaxValue),high=-low;
  foreach(var image in board.GetComponentsInChildren<Image>(true)){
   var rect=image.rectTransform;
   if(Plugin.Verbose)Plugin.trace?.LogInfo("Status image: "+image.name+" sprite="+(image.sprite?image.sprite.name:"none")+" size="+rect.rect.size);
   if(!image.sprite)continue;
   statusOld.Add(image);
   rect.GetWorldCorners(corners);
   foreach(var c in corners){
    Vector2 at=root.InverseTransformPoint(c);
    low=Vector2.Min(low,at);high=Vector2.Max(high,at);
   }
  }
  var size=high-low;
  if(statusOld.Count==0||size.x<10||size.y<10){StatusClear();return;}
  var g=new GameObject("Vector status art",typeof(RectTransform));
  g.layer=board.gameObject.layer;
  var r=(RectTransform)g.transform;
  r.SetParent(root,false);
  r.sizeDelta=size;
  r.localPosition=(low+high)*.5f;
  statusShapes=g.AddComponent<PcdShapes>();
  statusShapes.raycastTarget=false;
  statusShapes.ox=size.x*.5f;statusShapes.oy=size.y*.5f;
  statusScale=Mathf.Min(size.x/10.8f,size.y/15.8f);
  nextStatus=0;
  Plugin.trace?.LogInfo("Status display replaced, "+statusOld.Count+" images, size "+size);
 }
 // 1 = untouched, 0 = about to break off, -1 = gone.
 float SectionHealth(string key){
  var z=zones.Find(x=>x.name==key);
  if(z==null&&shellParts==null){
   // Fallback zone names, used when the F-35 airframe is switched off.
   string side=key.EndsWith("_L")?" L":" R";
   if(key.StartsWith("wing1b")){
    Zone fin=zones.Find(x=>x.name=="fin"+side),stab=zones.Find(x=>x.name=="stab"+side);
    z=fin==null||(stab!=null&&(stab.lost||stab.shown<fin.shown))?stab:fin;
   }
   else if(key.StartsWith("wing")||key.StartsWith("flap")||key.StartsWith("aileron"))z=zones.Find(x=>x.name=="wing"+side);
  }
  if(z==null)return 1;
  return z.lost||!z.part||Broken(z.part)||SkinGone(z)?-1:z.shown;
 }
 // The diagram follows what is on the jet: a section whose skin has fallen away is
 // gone, even if the game has not marked its part as detached.
 readonly HashSet<Zone> reportedGone=new HashSet<Zone>();
 bool SkinGone(Zone z){
  if(shellParts==null)return false;
  foreach(var piece in z.pieces){
   var holder=piece?piece.parent:null;
   if(!holder||!holder.name.StartsWith("Vector skin "))continue;
   bool dropped=holder.parent&&holder.parent.name.StartsWith("Vector lost");
   var now=transform.InverseTransformPoint(holder.TransformPoint(z.middle));
   if(!dropped&&(now-z.middle).sqrMagnitude<=2.25f)return false;
  }
  if(reportedGone.Add(z))Plugin.trace?.LogInfo("Status display: "+z.name+" skin is off the jet but its part is not marked lost");
  return true;
 }
 Vector2 Plan(float x,float z){
  // 1.05 is the middle of the aircraft, nose to tail.
  return new Vector2(statusShapes.ox+x*statusScale,statusShapes.oy-(z-1.05f)*statusScale);
 }
 void Stroke(Vector2 a,Vector2 b,float width,Color colour){
  // Run a little past both ends, so corners close.
  var over=(b-a).normalized*(width*.35f);
  statusShapes.Line(a-over,b+over,width,colour);
 }
 void Ring(float[] p,float width,Color colour,bool dashed=false){
  float run=0;
  for(int i=0;i<p.Length;i+=2){
   int j=(i+2)%p.Length;
   Vector2 a=Plan(p[i],p[i+1]),b=Plan(p[j],p[j+1]);
   if(!dashed){Stroke(a,b,width,colour);continue;}
   float length=(b-a).magnitude,dash=.24f*statusScale,period=.4f*statusScale;
   for(float at=0;at<length;){
    float phase=(run+at)%period;
    bool on=phase<dash;
    float step=Mathf.Max(.01f,(on?dash:period)-phase),end=Mathf.Min(length,at+step);
    if(on)statusShapes.Line(Vector2.Lerp(a,b,at/length),Vector2.Lerp(a,b,end/length),width,colour);
    at=end;
   }
   run+=length;
  }
 }
 void Tint(float[] q,Color colour){
  colour.a=.28f;
  for(int i=0;i<q.Length;i+=8)statusShapes.Quad(Plan(q[i],q[i+1]),Plan(q[i+2],q[i+3]),Plan(q[i+4],q[i+5]),Plan(q[i+6],q[i+7]),colour);
 }
 // 0 untouched, 1 light (holes show), 2 heavy, 3 about to break off, -1 gone.
 static int Level(float h)=>h<0?-1:h<.3f?3:h<.65f?2:h<=.97f?1:0;
 void StatusDraw(){
  statusShapes.Clear();
  float thin=Mathf.Max(1,statusScale*.05f),thick=Mathf.Max(2,statusScale*.16f);
  var healthy=new Color(.82f,.86f,.88f,.8f);var faint=new Color(.82f,.86f,.88f,.35f);
  Color[] shade={healthy,new Color(.96f,.88f,.35f,1),new Color(1,.57f,.12f,1),new Color(1,.22f,.18f,1)};
  var levels=new int[sections.Length];
  for(int i=0;i<sections.Length;i++)levels[i]=Level(SectionHealth(sections[i].key));
  // Lost sections are left out, like on the jet. Tints go underneath, then healthy
  // edges, then damaged outlines from light to worst.
  for(int i=0;i<sections.Length;i++)if(levels[i]>0)Tint(sections[i].fill,shade[levels[i]]);
  for(int i=0;i<sections.Length;i++){
   var s=sections[i];
   if(levels[i]!=0)continue;
   foreach(var loop in s.edge)Ring(loop,thin,s.belly?faint:healthy,s.belly);
   if(s.key.StartsWith("wing1b"))Ring(finLines[s.key.EndsWith("_L")?0:1],thin,faint);
  }
  for(int level=1;level<=3;level++)for(int i=0;i<sections.Length;i++){
   if(levels[i]!=level)continue;
   foreach(var loop in sections[i].inner)Ring(loop,thick,shade[level],sections[i].belly);
  }
  if(levels[Array.FindIndex(sections,s=>s.key=="cockpit")]>=0)Ring(canopyLine,thin,faint);
  statusShapes.Apply();
 }
 void StatusClear(){
  foreach(var g in statusOld)if(g)g.canvasRenderer.SetAlpha(1);
  statusOld.Clear();
  if(statusShapes)Destroy(statusShapes.gameObject);
  statusShapes=null;board=null;
 }
}
}
