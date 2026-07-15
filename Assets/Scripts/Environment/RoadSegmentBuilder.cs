using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Environment
{
    /// <summary>
    /// All the Inspector-tunable numbers describing how a road segment looks.
    /// Lives on RoadManager (one place to tweak) and is passed into the builder.
    /// </summary>
    [System.Serializable]
    public class RoadSegmentSettings
    {
        [Header("Road Body")]
        [Tooltip("Extra paved width on EACH side beyond the three lanes.")]
        public float shoulderWidth = 1.5f;

        [Header("Lane Markings")]
        [Tooltip("Length of each white dash, in meters.")]
        public float dashLength = 2f;
        [Tooltip("Gap between dashes, in meters.")]
        public float dashGap = 3f;

        [Header("Guard Rails")]
        [Tooltip("Distance of each rail from the road center, in meters.")]
        public float guardRailOffset = 6.2f;
        [Tooltip("Meters between rail posts.")]
        public float railPostSpacing = 10f;

        [Header("Grass")]
        [Tooltip("Total width of the grass ground plane, in meters.")]
        public float grassWidth = 90f;

        [Header("Trees")]
        [Tooltip("Trees per SIDE per segment.")]
        public int treesPerSide = 4;
        [Tooltip("Tree distance from road center: min (x) and max (y).")]
        public Vector2 treeSideOffset = new Vector2(9f, 22f);

        [Header("Road Signs")]
        [Tooltip("Chance (0..1) that a segment gets one roadside sign.")]
        [Range(0f, 1f)] public float signChance = 0.6f;
    }

    /// <summary>
    /// Builds the geometry of ONE road segment out of primitives, per the MDD
    /// art style (clean low-poly, no textures) and Feature 003's appearance
    /// list: dark asphalt, white markings, shoulders, guard rails, plus grass,
    /// trees, and signs as roadside decoration.
    ///
    /// Pure construction: called once per pooled segment at startup, never
    /// during play (no runtime allocation). All colliders stripped — the world
    /// is cosmetic until the collision feature. Structural pieces line up
    /// exactly across segments because everything is positioned from the same
    /// LaneConfig-derived measurements; only RandomizableDecoration props vary.
    ///
    /// Coordinate convention matches RoadSegment: local Z in [0, length].
    /// </summary>
    public static class RoadSegmentBuilder
    {
        // ---- Palette (bright, clean, low-poly per MDD) ----
        private static readonly Color Asphalt  = new Color(0.20f, 0.20f, 0.23f);
        private static readonly Color Shoulder = new Color(0.33f, 0.33f, 0.36f);
        private static readonly Color LineWhite = new Color(0.92f, 0.92f, 0.92f);
        private static readonly Color RailGray = new Color(0.62f, 0.65f, 0.68f);
        private static readonly Color Grass    = new Color(0.38f, 0.66f, 0.30f);
        private static readonly Color Trunk    = new Color(0.42f, 0.30f, 0.20f);
        private static readonly Color Foliage  = new Color(0.22f, 0.52f, 0.25f);
        private static readonly Color SignBlue = new Color(0.15f, 0.35f, 0.75f);
        private static readonly Color PoleGray = new Color(0.55f, 0.55f, 0.58f);

        /// <summary>Creates one complete segment GameObject with a RoadSegment component.</summary>
        public static RoadSegment Build(float length, LaneConfig lanes, RoadSegmentSettings s, Transform parent)
        {
            float laneWidth = lanes != null ? lanes.laneWidth : LaneConfig.FallbackLaneWidth;
            float lanesWidth = LaneConfig.LaneCount * laneWidth;      // paved lane span
            float roadWidth = lanesWidth + 2f * s.shoulderWidth;      // + shoulders
            float halfZ = length * 0.5f;

            var go = new GameObject("RoadSegment");
            go.transform.SetParent(parent, false);
            var segment = go.AddComponent<RoadSegment>();
            segment.Initialize(length);

            // ---- Grass ground plane (slightly below road, full width) ----
            Cube(go, "Grass", new Vector3(0f, -0.16f, halfZ),
                 new Vector3(s.grassWidth, 0.1f, length), Grass);

            // ---- Asphalt ----
            Cube(go, "Asphalt", new Vector3(0f, -0.10f, halfZ),
                 new Vector3(lanesWidth, 0.2f, length), Asphalt);

            // ---- Shoulders (lighter strip each side) ----
            float shoulderX = (lanesWidth + s.shoulderWidth) * 0.5f;
            Cube(go, "ShoulderL", new Vector3(-shoulderX, -0.11f, halfZ),
                 new Vector3(s.shoulderWidth, 0.18f, length), Shoulder);
            Cube(go, "ShoulderR", new Vector3(shoulderX, -0.11f, halfZ),
                 new Vector3(s.shoulderWidth, 0.18f, length), Shoulder);

            // ---- Solid edge lines at the outer lane boundaries ----
            float edgeX = lanesWidth * 0.5f - 0.10f;
            Cube(go, "EdgeLineL", new Vector3(-edgeX, 0.005f, halfZ),
                 new Vector3(0.12f, 0.02f, length), LineWhite);
            Cube(go, "EdgeLineR", new Vector3(edgeX, 0.005f, halfZ),
                 new Vector3(0.12f, 0.02f, length), LineWhite);

            // ---- Dashed divider lines at the two inner lane boundaries ----
            // Boundaries between lane centers (-W, 0, +W) sit at ±W/2.
            float stride = s.dashLength + s.dashGap;
            foreach (float x in new[] { -laneWidth * 0.5f, laneWidth * 0.5f })
            {
                // Start half a stride in so dashes never straddle the seam:
                // pattern phase is identical for every segment because
                // placement is in LOCAL space and length is a fixed multiple.
                for (float z = s.dashGap * 0.5f; z + s.dashLength <= length; z += stride)
                {
                    Cube(go, "Dash", new Vector3(x, 0.005f, z + s.dashLength * 0.5f),
                         new Vector3(0.12f, 0.02f, s.dashLength), LineWhite);
                }
            }

            // ---- Guard rails: continuous beam + posts ----
            foreach (float side in new[] { -1f, 1f })
            {
                float railX = side * s.guardRailOffset;
                Cube(go, "RailBeam", new Vector3(railX, 0.55f, halfZ),
                     new Vector3(0.12f, 0.30f, length), RailGray);

                for (float z = s.railPostSpacing * 0.5f; z < length; z += s.railPostSpacing)
                {
                    Cube(go, "RailPost", new Vector3(railX, 0.28f, z),
                         new Vector3(0.10f, 0.56f, 0.10f), PoleGray);
                }
            }

            // ---- Trees (randomizable decoration) ----
            for (int i = 0; i < s.treesPerSide * 2; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f; // alternate sides for balance
                var tree = BuildTree(go.transform);
                var deco = tree.AddComponent<RandomizableDecoration>();
                deco.minSideOffset = s.treeSideOffset.x;
                deco.maxSideOffset = s.treeSideOffset.y;
                deco.SetSide(side);
                deco.Rerandomize(length); // initial placement uses the same path as recycling
                segment.RegisterDecoration(deco);
            }

            // ---- Road sign (randomizable; disabled some recycles via chance) ----
            if (Random.value < s.signChance)
            {
                var sign = BuildSign(go.transform);
                var deco = sign.AddComponent<RandomizableDecoration>();
                deco.minSideOffset = s.guardRailOffset + 1.2f;
                deco.maxSideOffset = s.guardRailOffset + 1.6f; // signs hug the road
                deco.scaleRange = Vector2.one;                  // signs don't vary in size
                deco.SetSide(Random.value < 0.5f ? -1f : 1f);
                deco.Rerandomize(length);
                segment.RegisterDecoration(deco);
            }

            return segment;
        }

        // ------------------------------------------------------------------ //
        //  Props
        // ------------------------------------------------------------------ //

        /// <summary>Low-poly tree: cylinder trunk + sphere foliage.</summary>
        private static GameObject BuildTree(Transform parent)
        {
            var root = new GameObject("Tree");
            root.transform.SetParent(parent, false);

            Primitive(root, PrimitiveType.Cylinder, "Trunk",
                      new Vector3(0f, 0.9f, 0f), new Vector3(0.35f, 0.9f, 0.35f), Trunk);
            Primitive(root, PrimitiveType.Sphere, "Foliage",
                      new Vector3(0f, 2.4f, 0f), new Vector3(2.2f, 2.2f, 2.2f), Foliage);
            return root;
        }

        /// <summary>Simple roadside sign: pole + blue board.</summary>
        private static GameObject BuildSign(Transform parent)
        {
            var root = new GameObject("RoadSign");
            root.transform.SetParent(parent, false);

            Primitive(root, PrimitiveType.Cylinder, "Pole",
                      new Vector3(0f, 1.3f, 0f), new Vector3(0.12f, 1.3f, 0.12f), PoleGray);
            Primitive(root, PrimitiveType.Cube, "Board",
                      new Vector3(0f, 2.7f, 0f), new Vector3(1.8f, 1.0f, 0.08f), SignBlue);
            return root;
        }

        // ------------------------------------------------------------------ //
        //  Primitive helpers (collider-stripped, batched materials)
        // ------------------------------------------------------------------ //

        private static void Cube(GameObject parent, string name, Vector3 localPos,
                                 Vector3 localScale, Color color)
            => Primitive(parent, PrimitiveType.Cube, name, localPos, localScale, color);

        private static GameObject Primitive(GameObject parent, PrimitiveType type, string name,
                                            Vector3 localPos, Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            Object.Destroy(go.GetComponent<Collider>()); // world is cosmetic this feature
            go.GetComponent<MeshRenderer>().sharedMaterial = SimpleMaterialLibrary.Get(color);
            return go;
        }
    }
}
