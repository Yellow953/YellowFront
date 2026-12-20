using System;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>A supply pile: where it lies, how much ground is kept level and clear around it, and what it holds.</summary>
    public struct SupplyDef { public string name; public Vector3 pos; public float radius, amount; public bool home; }

    /// <summary>Everything that makes one battlefield different from another.</summary>
    public sealed class MapDef
    {
        public string id, title, tagline;
        public Vector2[][] roads;
        public float roadWidth = 2.6f;      // half width of the paved / trodden strip
        public bool tyreRuts = true;
        public SupplyDef[] supplies;
        public Vector4[] fields = Array.Empty<Vector4>();   // x, z, width, depth
        public Vector2[] craters = Array.Empty<Vector2>();
        public Vector2[][] trails = Array.Empty<Vector2[]>();   // narrow tank trails pressed through the crops (painted + track decals, no road banks)
        public bool urban;                   // paved streets, pavements and garden plots instead of open country
        public float drifts;                 // snow heaped over kerbs and street edges, 0 for none
        public float clouds;                 // strength of drifting cloud shadows, 0 for none
        public float amplitude = 2.2f;
        public float patchiness = 1f;       // how much bare earth breaks up the ground

        // terrain texture names: ground, ground variation, road, field, scorched, mud
        public string[] layers = { "Grass", "DryGrass", "Dirt", "Wheat", "Scorched", "Mud" };
        public float[] tiles = { 9f, 9f, 6f, 7f, 6f, 5f };
        public bool grass = true;
        public bool lowPoly;   // autumn look: mud and puddles, clumps of blades for grass, flat overcast grade
        public Color grassHealthy = new(0.92f, 0.98f, 0.82f), grassDry = new(1f, 0.93f, 0.7f);

        // light and grade
        public Vector3 sunAngles = new(38f, 40f, 0f);
        public Color sunColor = new(1f, 0.87f, 0.68f);
        public float sunIntensity = 2.4f, shadowStrength = 0.8f;
        public Color skyAmbient = new(0.60f, 0.66f, 0.80f), equatorAmbient = new(0.55f, 0.52f, 0.43f), groundAmbient = new(0.30f, 0.25f, 0.18f);
        public Color fogColor = new(0.70f, 0.66f, 0.57f);
        public float fogStart = 85f, fogEnd = 330f;
        public float exposure = 0.3f, contrast = 8f, saturation = -12f, temperature = 8f;

        // grade (per-map look): tint pushed into shadows / highlights, grain, bloom threshold, sun cookie drift
        public Color shadowTint = new(0.92f, 0.97f, 1.04f), highlightTint = new(1.05f, 1.0f, 0.93f);
        public float grain = 0.12f, vignette = 0.2f, bloomThreshold = 1.2f, bloomIntensity = 0.25f, ssaoIntensity = 1.5f;
        public float greenShift = 0f;       // hue shift (degrees) applied to the grade, negative pulls greens toward olive

        // terrain shaping (Kursk): earth berms (x, z, half length along z, half width), balka ravines, field crops
        public Vector4[] berms = Array.Empty<Vector4>();
        public struct Fold { public Vector2[] pts; public float halfWidth, height; public Fold(float halfWidth, float height, params Vector2[] pts) { this.pts = pts; this.halfWidth = halfWidth; this.height = height; } }
        public bool wheat3D;                                // real instanced crop (WheatField) and the richer ground paint
        public Vector3 wheatArea;                           // x, z, half size of the test patch; half size 0 = the whole map
        public Vector3[] clearings = new Vector3[0];        // x, z, radius where no crop stands (wrecks)
        public Fold[] folds = Array.Empty<Fold>();         // curved earth folds: a polyline, half width, and a height factor on bermHeight
        public float[][] burns = Array.Empty<float[]>();   // wind-driven burnt streaks: x, z, half length, half width, yaw (the way the wind blew the fire)
        public float bermHeight = 2.2f;
        public Vector2[][] ravines = Array.Empty<Vector2[]>();
        public Vector2[] canal;                             // city canal: a polyline with steep stone-like banks; level where streets and the plaza cross it
        public float canalDepth = 3.4f, canalHalf = 4f, canalBank = 2.6f;
        public Rect[] canalCrossings = Array.Empty<Rect>();
        public float ravineWidth = 9f, ravineDepth = 2.3f;
        // crop plan (Kursk): the land between roads, villages, balkas and bases is one big field per seed (nearest seed wins), with narrow weed strips between
        public Vector4[] cropSeeds;         // x, z, kind (0 wheat, 2 fallow, 3 sunflower, 4 rye), drill-row yaw in degrees
        public Vector3[] noCrop;            // x, z, radius: villages, gardens, groves, landmarks
        public Vector4[] hills = Array.Empty<Vector4>();   // x, z, radius, height: smooth domes added to the heightmap (Hill 252, the windmill rise)
        public float[] fieldYaw;            // per field: rotation in degrees (drill rows and edges follow it)
        public float fieldRoll;             // metres of gentle undulation inside and around the fields
        public int[] fieldKinds;            // per field: 0 ripe wheat, 1 ploughed, 2 stubble/fallow, 3 sunflowers, 4 rye (needs the 9-layer palette)

        public float snow;                  // snow cover on every upward-facing prop and building (shader global), 0 for none
        public string weather;              // particle prefab drifting round the camera (Resources/Fx), or null
        public Action<MapBuilder> populate;
    }
}
