using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// Procedural low-poly placeholder traffic vehicles: five generic,
    /// recognizable silhouettes (compact, sedan, SUV, pickup, box truck).
    /// No branding, no badges — silhouette only, per the Vehicle Asset
    /// Guidelines. Visual placeholders: the future art pass swaps these for
    /// modeled prefabs without touching spawning code (same factory-seam idea
    /// as the player's VehicleModelFactory).
    ///
    /// Each Build call applies a random body color from a fixed palette and a
    /// small random length/width multiplier ("slight size variations"). All
    /// parts are collider-stripped and use shared batched materials.
    /// Vehicles face +Z (the direction traffic drives).
    /// </summary>
    public static class TrafficVehicleModels
    {
        /// <summary>The five spec'd categories, in one place.</summary>
        public enum Category { Compact = 0, Sedan = 1, Suv = 2, Pickup = 3, BoxTruck = 4 }

        // Muted-but-bright palette that fits the MDD's clean look.
        private static readonly Color[] BodyPalette =
        {
            new Color(0.85f, 0.30f, 0.28f), // red
            new Color(0.95f, 0.95f, 0.95f), // white
            new Color(0.25f, 0.28f, 0.32f), // charcoal
            new Color(0.30f, 0.55f, 0.85f), // blue
            new Color(0.90f, 0.75f, 0.25f), // yellow
            new Color(0.45f, 0.65f, 0.50f), // sage
        };

        private static readonly Color WheelColor = new Color(0.10f, 0.10f, 0.10f);
        private static readonly Color GlassColor = new Color(0.60f, 0.75f, 0.85f);
        private static readonly Color CargoWhite = new Color(0.88f, 0.88f, 0.86f);

        /// <summary>
        /// Builds a vehicle model under <paramref name="parent"/> and returns
        /// its approximate HALF-length (used for gap/fairness math).
        /// </summary>
        public static float Build(Category category, Transform parent)
        {
            // Slight size variation, per the spec. Kept subtle so footprints
            // reported to the fairness registry stay accurate enough.
            float mul = Random.Range(0.95f, 1.10f);
            Color body = BodyPalette[Random.Range(0, BodyPalette.Length)];

            float length;
            switch (category)
            {
                case Category.Compact:  length = BuildCompact(parent, body, mul); break;
                case Category.Sedan:    length = BuildSedan(parent, body, mul); break;
                case Category.Suv:      length = BuildSuv(parent, body, mul); break;
                case Category.Pickup:   length = BuildPickup(parent, body, mul); break;
                default:                length = BuildBoxTruck(parent, body, mul); break;
            }
            return length * 0.5f;
        }

        // ---- Silhouettes (dimensions are meters, roughly real-world) ----

        private static float BuildCompact(Transform p, Color body, float m)
        {
            float len = 3.6f * m;
            Cube(p, new Vector3(0, 0.55f, 0), new Vector3(1.65f * m, 0.75f, len), body);         // body
            Cube(p, new Vector3(0, 1.10f, -0.15f * m), new Vector3(1.50f * m, 0.55f, len * 0.55f), GlassColor); // cabin
            Wheels(p, 1.55f * m * 0.5f, len * 0.30f);
            return len;
        }

        private static float BuildSedan(Transform p, Color body, float m)
        {
            float len = 4.6f * m;
            Cube(p, new Vector3(0, 0.50f, 0), new Vector3(1.80f * m, 0.70f, len), body);
            Cube(p, new Vector3(0, 1.05f, -0.20f * m), new Vector3(1.60f * m, 0.50f, len * 0.45f), GlassColor);
            Wheels(p, 1.70f * m * 0.5f, len * 0.32f);
            return len;
        }

        private static float BuildSuv(Transform p, Color body, float m)
        {
            float len = 4.8f * m;
            Cube(p, new Vector3(0, 0.75f, 0), new Vector3(1.90f * m, 1.15f, len), body);          // tall single volume
            Cube(p, new Vector3(0, 1.50f, -0.10f * m), new Vector3(1.75f * m, 0.45f, len * 0.60f), GlassColor);
            Wheels(p, 1.80f * m * 0.5f, len * 0.32f, wheelRadius: 0.42f);
            return len;
        }

        private static float BuildPickup(Transform p, Color body, float m)
        {
            float len = 5.3f * m;
            Cube(p, new Vector3(0, 0.60f, 0), new Vector3(1.90f * m, 0.85f, len), body);           // chassis
            Cube(p, new Vector3(0, 1.30f, len * 0.18f), new Vector3(1.75f * m, 0.60f, len * 0.35f), GlassColor); // cab (front)
            // Open bed: lower, darker block at the rear reads as the tray.
            Cube(p, new Vector3(0, 0.95f, -len * 0.25f), new Vector3(1.80f * m, 0.25f, len * 0.42f), body * 0.75f);
            Wheels(p, 1.80f * m * 0.5f, len * 0.34f, wheelRadius: 0.44f);
            return len;
        }

        private static float BuildBoxTruck(Transform p, Color body, float m)
        {
            float len = 7.5f * m;
            // Cab (colored) at the front, tall white cargo box behind.
            Cube(p, new Vector3(0, 0.95f, len * 0.36f), new Vector3(2.00f * m, 1.50f, len * 0.24f), body);
            Cube(p, new Vector3(0, 1.45f, -len * 0.12f), new Vector3(2.10f * m, 2.40f, len * 0.68f), CargoWhite);
            Wheels(p, 1.90f * m * 0.5f, len * 0.36f, wheelRadius: 0.50f);
            return len;
        }

        // ---- Shared part helpers ----

        private static void Wheels(Transform p, float halfWidth, float halfWheelbase, float wheelRadius = 0.35f)
        {
            var scale = new Vector3(wheelRadius * 2f, 0.14f, wheelRadius * 2f);
            var rot = Quaternion.Euler(0, 0, 90);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var w = Primitive(p, PrimitiveType.Cylinder,
                        new Vector3(sx * halfWidth, wheelRadius * 0.9f, sz * halfWheelbase), scale, WheelColor);
                    w.transform.localRotation = rot;
                }
        }

        private static void Cube(Transform p, Vector3 pos, Vector3 scale, Color color)
            => Primitive(p, PrimitiveType.Cube, pos, scale, color);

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
