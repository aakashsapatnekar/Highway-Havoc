using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// A static road obstacle (cone, pothole). It never moves — being a
    /// LaneHazard is its entire job: registered footprint for fairness checks
    /// now, a target for the collision system later.
    /// </summary>
    public class StaticObstacle : LaneHazard
    {
        /// <summary>Which obstacle-type pool this belongs to (for correct release).</summary>
        public int TypeIndex { get; private set; }

        public void Place(int lane, float halfLength, int typeIndex)
        {
            SetPlacement(lane, halfLength);
            TypeIndex = typeIndex;
        }
    }

    /// <summary>
    /// Procedural placeholder obstacles, same pattern as the vehicle models:
    /// primitives, shared batched materials, no colliders, swappable later
    /// without touching spawn code.
    ///
    /// Designed for expansion (Feature 004): add an enum entry + a Build case
    /// + a settings row in ObstacleManager's Inspector array — nothing else.
    /// </summary>
    public static class ObstacleModels
    {
        public enum Type { Cone = 0, Pothole = 1 }

        private static readonly Color ConeOrange = new Color(0.95f, 0.45f, 0.10f);
        private static readonly Color ConeWhite = new Color(0.95f, 0.95f, 0.95f);
        private static readonly Color PotholeDark = new Color(0.07f, 0.07f, 0.08f);

        /// <summary>Builds the model; returns its half-length along Z.</summary>
        public static float Build(Type type, Transform parent)
        {
            switch (type)
            {
                case Type.Cone: return BuildCone(parent);
                default: return BuildPothole(parent);
            }
        }

        private static float BuildCone(Transform p)
        {
            // Base plate + tapering stacked cylinders read as a cone in low-poly.
            Primitive(p, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(0.55f, 0.06f, 0.55f), ConeOrange);
            Primitive(p, PrimitiveType.Cylinder, new Vector3(0, 0.28f, 0), new Vector3(0.32f, 0.22f, 0.32f), ConeOrange);
            Primitive(p, PrimitiveType.Cylinder, new Vector3(0, 0.50f, 0), new Vector3(0.22f, 0.10f, 0.22f), ConeWhite); // stripe
            Primitive(p, PrimitiveType.Cylinder, new Vector3(0, 0.66f, 0), new Vector3(0.14f, 0.10f, 0.14f), ConeOrange);
            return 0.35f;
        }

        private static float BuildPothole(Transform p)
        {
            // Flattened dark disc just above the asphalt (asphalt top ≈ y=0;
            // 0.012 avoids z-fighting without visibly floating).
            Primitive(p, PrimitiveType.Cylinder, new Vector3(0, 0.012f, 0), new Vector3(1.3f, 0.005f, 1.6f), PotholeDark);
            return 0.85f;
        }

        private static GameObject Primitive(Transform p, PrimitiveType type,
                                            Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>()); // no collisions this feature
            go.GetComponent<MeshRenderer>().sharedMaterial = SimpleMaterialLibrary.Get(color);
            return go;
        }
    }
}
