using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Vehicles
{
    /// <summary>
    /// Procedural low-poly silhouettes for all 16 vehicles (replaces the old
    /// single-car BeetlePlaceholderModel). Per the Vehicle Asset Guidelines:
    /// recognizable proportions/roofline/silhouette of the real car — NO logos,
    /// badges, or branding. Iconic default colors help instant recognition.
    ///
    /// Construction vocabulary (shared helpers):
    /// - Box with an X-rotation = sloped panel (hoods, windshields, fastbacks).
    /// - Squashed spheres = rounded bodies (Beetle, TT, 911, Veyron).
    /// - Wing() = spoilers, sized per car (Senna huge, Impreza rally, Supra lip).
    /// All parts collider-free (the player's hitbox is separate) and batched
    /// via SimpleMaterialLibrary. Cars face +Z. Wheelbase ~real proportions.
    ///
    /// Each Build_X is a few lines of "signature cues": the Mustang is mostly
    /// hood, the S-Class is mostly length, the 911 is mostly its rear slope.
    /// </summary>
    public static class VehicleSilhouettes
    {
        /// <summary>Stable visual IDs referenced by VehicleData assets.</summary>
        public enum Silhouette
        {
            VwNewBeetle, SuzukiZenEstilo, FordMustangGt, ToyotaSupraMk5,
            ChevroletCorvetteC7, Porsche911, BugattiVeyron, McLarenSenna,
            AudiTt, BmwM8, MercedesSClass, LamborghiniHuracan,
            FerrariF8, NissanGtr, TeslaModelY, SubaruImpreza
        }

        private static readonly Color Wheel = new Color(0.10f, 0.10f, 0.10f);
        private static readonly Color Glass = new Color(0.55f, 0.72f, 0.82f);
        private static readonly Color Light = new Color(1.00f, 0.95f, 0.75f);

        /// <summary>Builds the silhouette as a child of parent; returns the model root.</summary>
        public static GameObject Build(Silhouette s, Transform parent)
        {
            var root = new GameObject("Model_" + s);
            root.transform.SetParent(parent, false);
            Transform t = root.transform;

            switch (s)
            {
                case Silhouette.VwNewBeetle:        Beetle(t); break;
                case Silhouette.SuzukiZenEstilo:    ZenEstilo(t); break;
                case Silhouette.FordMustangGt:      Mustang(t); break;
                case Silhouette.ToyotaSupraMk5:     Supra(t); break;
                case Silhouette.ChevroletCorvetteC7: Corvette(t); break;
                case Silhouette.Porsche911:         Porsche911(t); break;
                case Silhouette.BugattiVeyron:      Veyron(t); break;
                case Silhouette.McLarenSenna:       Senna(t); break;
                case Silhouette.AudiTt:             AudiTt(t); break;
                case Silhouette.BmwM8:              BmwM8(t); break;
                case Silhouette.MercedesSClass:     SClass(t); break;
                case Silhouette.LamborghiniHuracan: Huracan(t); break;
                case Silhouette.FerrariF8:          FerrariF8(t); break;
                case Silhouette.NissanGtr:          Gtr(t); break;
                case Silhouette.TeslaModelY:        ModelY(t); break;
                default:                            Impreza(t); break;
            }
            return root;
        }

        // ================= The 16 cars (signature cues in comments) =================

        /// <summary>Rounded single-arch body, dome roof, round headlights, fender bulges.</summary>
        private static void Beetle(Transform t)
        {
            var body = new Color(0.20f, 0.45f, 0.85f); // classic blue
            Sph(t, new Vector3(0, 0.55f, 0), new Vector3(1.70f, 0.90f, 4.10f), body);
            Sph(t, new Vector3(0, 0.95f, -0.15f), new Vector3(1.55f, 1.10f, 2.60f), body);   // bubble cabin
            Sph(t, new Vector3(0, 1.05f, -0.15f), new Vector3(1.40f, 0.95f, 2.30f), Glass);
            foreach (var p in new[] { new Vector3(-0.8f, 0.42f, 1.3f), new Vector3(0.8f, 0.42f, 1.3f),
                                      new Vector3(-0.8f, 0.42f, -1.3f), new Vector3(0.8f, 0.42f, -1.3f) })
                Sph(t, p, new Vector3(0.45f, 0.55f, 0.95f), body);                            // fenders
            Sph(t, new Vector3(-0.52f, 0.78f, 1.92f), new Vector3(0.28f, 0.28f, 0.18f), Light); // round eyes
            Sph(t, new Vector3(0.52f, 0.78f, 1.92f), new Vector3(0.28f, 0.28f, 0.18f), Light);
            Wheels(t, 0.82f, 1.30f, -1.30f, 0.31f);
        }

        /// <summary>Tall-boy compact hatchback, short sloping hood, upright boxy cabin, stubby rear.</summary>
        private static void ZenEstilo(Transform t)
        {
            var body = new Color(0.78f, 0.79f, 0.82f); // silver
            Box(t, new Vector3(0, 0.50f, 0), new Vector3(1.55f, 0.65f, 3.50f), body);
            Box(t, new Vector3(0, 0.72f, 1.35f), new Vector3(1.50f, 0.30f, 0.85f), body, 14f);  // short SLOPING hood
            Box(t, new Vector3(0, 1.25f, -0.35f), new Vector3(1.45f, 0.85f, 2.05f), body);      // TALL upright cabin
            Box(t, new Vector3(0, 1.32f, -0.35f), new Vector3(1.36f, 0.62f, 1.95f), Glass);
            Wheels(t, 0.74f, 1.15f, -1.15f, 0.28f);
        }

        /// <summary>LONG hood, cabin pushed way back, fastback tail — pure muscle proportions.</summary>
        private static void Mustang(Transform t)
        {
            var body = new Color(0.80f, 0.10f, 0.10f); // race red
            Box(t, new Vector3(0, 0.48f, 0), new Vector3(1.85f, 0.62f, 4.80f), body);
            Box(t, new Vector3(0, 0.82f, 1.30f), new Vector3(1.80f, 0.18f, 2.10f), body);        // the LONG hood
            Box(t, new Vector3(0, 1.02f, -0.75f), new Vector3(1.70f, 0.52f, 1.55f), Glass);      // set-back cabin
            Box(t, new Vector3(0, 1.02f, 0.30f), new Vector3(1.72f, 0.46f, 0.90f), Glass, 34f);  // raked windshield
            Box(t, new Vector3(0, 0.86f, -1.85f), new Vector3(1.78f, 0.42f, 1.05f), body, -18f); // fastback tail
            Wheels(t, 0.88f, 1.55f, -1.50f, 0.36f);
        }

        /// <summary>Modern sports coupe: short deck, curvy cabin, ducktail lip spoiler.</summary>
        private static void Supra(Transform t)
        {
            var body = new Color(0.93f, 0.93f, 0.93f); // white
            Box(t, new Vector3(0, 0.46f, 0), new Vector3(1.85f, 0.58f, 4.40f), body);
            Box(t, new Vector3(0, 0.76f, 1.35f), new Vector3(1.75f, 0.22f, 1.30f), body, 8f);
            Sph(t, new Vector3(0, 1.02f, -0.30f), new Vector3(1.65f, 0.85f, 2.20f), Glass);      // double-bubble cabin
            Box(t, new Vector3(0, 0.90f, -2.10f), new Vector3(1.70f, 0.12f, 0.35f), body, 12f);  // ducktail
            Wheels(t, 0.88f, 1.45f, -1.40f, 0.35f);
        }

        /// <summary>Long-hood low wedge, cockpit far back, squared tail.</summary>
        private static void Corvette(Transform t)
        {
            var body = new Color(0.98f, 0.80f, 0.10f); // corvette yellow
            Box(t, new Vector3(0, 0.42f, 0), new Vector3(1.90f, 0.50f, 4.65f), body);
            Box(t, new Vector3(0, 0.66f, 1.35f), new Vector3(1.80f, 0.20f, 1.90f), body, 5f);    // long flat nose
            Box(t, new Vector3(0, 0.92f, -0.85f), new Vector3(1.62f, 0.46f, 1.35f), Glass, 0f);  // far-back cockpit
            Box(t, new Vector3(0, 0.92f, 0.05f), new Vector3(1.64f, 0.40f, 0.80f), Glass, 35f);
            Wheels(t, 0.90f, 1.50f, -1.45f, 0.35f);
        }

        /// <summary>Rear-engine silhouette: round nose, roofline sloping continuously to the tail.</summary>
        private static void Porsche911(Transform t)
        {
            var body = new Color(0.80f, 0.81f, 0.84f); // GT silver
            Sph(t, new Vector3(0, 0.50f, 0), new Vector3(1.80f, 0.80f, 4.40f), body);
            Sph(t, new Vector3(0, 0.95f, 0.25f), new Vector3(1.60f, 0.80f, 2.30f), body);        // cabin forward
            Sph(t, new Vector3(0, 1.02f, 0.25f), new Vector3(1.46f, 0.68f, 2.10f), Glass);
            Box(t, new Vector3(0, 0.72f, -1.55f), new Vector3(1.66f, 0.34f, 1.30f), body, -14f); // REAR slope (engine)
            Sph(t, new Vector3(-0.55f, 0.72f, 2.05f), new Vector3(0.26f, 0.26f, 0.16f), Light);  // round 911 eyes
            Sph(t, new Vector3(0.55f, 0.72f, 2.05f), new Vector3(0.26f, 0.26f, 0.16f), Light);
            Wheels(t, 0.86f, 1.40f, -1.35f, 0.34f);
        }

        /// <summary>Rounded two-tone hypercar: dark front horseshoe area, blue body, wide stance.</summary>
        private static void Veyron(Transform t)
        {
            var blue = new Color(0.15f, 0.30f, 0.65f);
            var dark = new Color(0.10f, 0.10f, 0.12f); // two-tone
            Sph(t, new Vector3(0, 0.46f, -0.30f), new Vector3(2.00f, 0.80f, 3.40f), blue);
            Sph(t, new Vector3(0, 0.46f, 1.45f), new Vector3(1.90f, 0.72f, 1.60f), dark);        // dark nose section
            Sph(t, new Vector3(0, 0.92f, 0.05f), new Vector3(1.60f, 0.75f, 1.90f), Glass);       // centered bubble
            Box(t, new Vector3(0, 0.70f, -1.75f), new Vector3(1.85f, 0.30f, 0.60f), blue);
            Wheels(t, 0.94f, 1.40f, -1.35f, 0.36f);
        }

        /// <summary>Extreme aero wedge + ENORMOUS rear wing — unmistakable.</summary>
        private static void Senna(Transform t)
        {
            var body = new Color(0.95f, 0.45f, 0.05f); // papaya orange
            Box(t, new Vector3(0, 0.40f, 0.20f), new Vector3(1.95f, 0.42f, 4.10f), body);
            Box(t, new Vector3(0, 0.58f, 1.55f), new Vector3(1.80f, 0.22f, 1.20f), body, 10f);   // diving nose
            Sph(t, new Vector3(0, 0.90f, -0.10f), new Vector3(1.45f, 0.75f, 1.80f), Glass);      // teardrop canopy
            Wing(t, 1.45f, -1.95f, 1.95f, 0.65f);                                                // the HUGE wing
            Wheels(t, 0.92f, 1.35f, -1.30f, 0.35f);
        }

        /// <summary>Compact, friendly, ROUND: dome roof on a rounded bar of a body.</summary>
        private static void AudiTt(Transform t)
        {
            var body = new Color(0.72f, 0.74f, 0.78f); // silver
            Sph(t, new Vector3(0, 0.50f, 0), new Vector3(1.75f, 0.85f, 3.85f), body);
            Sph(t, new Vector3(0, 0.98f, -0.05f), new Vector3(1.60f, 0.90f, 2.30f), body);       // signature dome
            Sph(t, new Vector3(0, 1.06f, -0.05f), new Vector3(1.46f, 0.76f, 2.10f), Glass);
            Wheels(t, 0.84f, 1.25f, -1.25f, 0.33f);
        }

        /// <summary>Long sleek grand-tourer coupe: low roofline flowing into the tail.</summary>
        private static void BmwM8(Transform t)
        {
            var body = new Color(0.10f, 0.16f, 0.38f); // marina blue
            Box(t, new Vector3(0, 0.48f, 0), new Vector3(1.90f, 0.60f, 4.85f), body);
            Box(t, new Vector3(0, 0.80f, 1.55f), new Vector3(1.80f, 0.20f, 1.40f), body, 6f);
            Box(t, new Vector3(0, 1.05f, -0.30f), new Vector3(1.70f, 0.48f, 2.00f), Glass, 0f);  // long low cabin
            Box(t, new Vector3(0, 0.92f, -1.85f), new Vector3(1.78f, 0.30f, 0.95f), body, -10f); // flowing tail
            Wheels(t, 0.90f, 1.55f, -1.50f, 0.35f);
        }

        /// <summary>Sheer LENGTH: limousine sedan, upright notchback cabin, formal proportions.</summary>
        private static void SClass(Transform t)
        {
            var body = new Color(0.08f, 0.08f, 0.09f); // executive black
            Box(t, new Vector3(0, 0.52f, 0), new Vector3(1.90f, 0.70f, 5.30f), body);            // LONG
            Box(t, new Vector3(0, 0.90f, 1.80f), new Vector3(1.82f, 0.18f, 1.30f), body, 4f);
            Box(t, new Vector3(0, 1.28f, -0.15f), new Vector3(1.74f, 0.62f, 2.30f), Glass);      // roomy upright cabin
            Box(t, new Vector3(0, 0.90f, -2.20f), new Vector3(1.84f, 0.30f, 0.85f), body);       // formal trunk
            Wheels(t, 0.90f, 1.70f, -1.65f, 0.34f);
        }

        /// <summary>Sharp WEDGE: one unbroken line from nose to roof, angular everything.</summary>
        private static void Huracan(Transform t)
        {
            var body = new Color(0.35f, 0.80f, 0.15f); // verde green
            Box(t, new Vector3(0, 0.38f, 0), new Vector3(1.95f, 0.40f, 4.30f), body);
            Box(t, new Vector3(0, 0.62f, 1.15f), new Vector3(1.85f, 0.22f, 2.10f), body, 9f);    // wedge nose line
            Box(t, new Vector3(0, 0.90f, -0.45f), new Vector3(1.55f, 0.45f, 1.55f), Glass, 22f); // continuation to roof
            Box(t, new Vector3(0, 0.78f, -1.75f), new Vector3(1.88f, 0.30f, 0.75f), body);       // chopped tail
            Wheels(t, 0.92f, 1.40f, -1.35f, 0.34f);
        }

        /// <summary>Mid-engine curves, air intakes at the hips, small tail lip.</summary>
        private static void FerrariF8(Transform t)
        {
            var body = new Color(0.85f, 0.08f, 0.08f); // rosso
            Sph(t, new Vector3(0, 0.44f, 0.20f), new Vector3(1.90f, 0.68f, 4.30f), body);
            Sph(t, new Vector3(0, 0.92f, -0.15f), new Vector3(1.50f, 0.72f, 1.85f), Glass);      // cockpit forward-ish
            Box(t, new Vector3(-0.92f, 0.55f, -0.75f), new Vector3(0.18f, 0.35f, 0.80f), new Color(0.06f, 0.06f, 0.06f)); // side intakes
            Box(t, new Vector3(0.92f, 0.55f, -0.75f), new Vector3(0.18f, 0.35f, 0.80f), new Color(0.06f, 0.06f, 0.06f));
            Box(t, new Vector3(0, 0.86f, -1.95f), new Vector3(1.75f, 0.10f, 0.30f), body, 10f);  // tail lip
            Wheels(t, 0.92f, 1.40f, -1.35f, 0.34f);
        }

        /// <summary>Boxier, muscular coupe: upright squared tail with a straight wing.</summary>
        private static void Gtr(Transform t)
        {
            var body = new Color(0.42f, 0.44f, 0.48f); // gunmetal
            Box(t, new Vector3(0, 0.50f, 0), new Vector3(1.92f, 0.68f, 4.60f), body);            // chunky
            Box(t, new Vector3(0, 0.86f, 1.45f), new Vector3(1.84f, 0.22f, 1.30f), body, 5f);
            Box(t, new Vector3(0, 1.16f, -0.35f), new Vector3(1.70f, 0.55f, 1.85f), Glass, 0f);
            Box(t, new Vector3(0, 0.98f, -2.05f), new Vector3(1.88f, 0.42f, 0.60f), body);       // UPRIGHT tail
            Wing(t, 1.18f, -2.10f, 1.55f, 0.22f);
            Wheels(t, 0.92f, 1.50f, -1.45f, 0.36f);
        }

        /// <summary>Tall crossover: high floor, one smooth arched roofline, minimal details.</summary>
        private static void ModelY(Transform t)
        {
            var body = new Color(0.94f, 0.94f, 0.94f); // pearl white
            Box(t, new Vector3(0, 0.62f, 0), new Vector3(1.90f, 0.85f, 4.60f), body);            // TALL floorpan
            Sph(t, new Vector3(0, 1.30f, -0.10f), new Vector3(1.80f, 1.05f, 3.30f), body);       // one arched roof
            Sph(t, new Vector3(0, 1.38f, -0.10f), new Vector3(1.66f, 0.88f, 3.05f), Glass);      // glassy canopy
            Wheels(t, 0.90f, 1.45f, -1.45f, 0.37f);
        }

        /// <summary>Compact sedan + rally wing: notchback trunk, purposeful stance.</summary>
        private static void Impreza(Transform t)
        {
            var body = new Color(0.05f, 0.25f, 0.65f); // rally blue
            Box(t, new Vector3(0, 0.48f, 0), new Vector3(1.78f, 0.62f, 4.45f), body);
            Box(t, new Vector3(0, 0.80f, 1.45f), new Vector3(1.70f, 0.20f, 1.20f), body, 6f);    // scooped hood feel
            Box(t, new Vector3(0, 1.12f, -0.10f), new Vector3(1.62f, 0.55f, 1.95f), Glass);
            Box(t, new Vector3(0, 0.82f, -1.90f), new Vector3(1.72f, 0.28f, 0.70f), body);       // sedan trunk
            Wing(t, 1.15f, -2.00f, 1.45f, 0.28f);                                                // rally wing
            Wheels(t, 0.86f, 1.40f, -1.35f, 0.33f);
        }

        // ================= Shared construction helpers =================

        /// <summary>Cube part; rotX tilts it (positive = nose-down slope for front panels).</summary>
        private static void Box(Transform p, Vector3 pos, Vector3 scale, Color c, float rotX = 0f)
            => Part(p, PrimitiveType.Cube, pos, scale, Quaternion.Euler(rotX, 0, 0), c);

        private static void Sph(Transform p, Vector3 pos, Vector3 scale, Color c)
            => Part(p, PrimitiveType.Sphere, pos, scale, Quaternion.identity, c);

        /// <summary>Rear wing: two stands + a horizontal blade at the given height/Z.</summary>
        private static void Wing(Transform p, float y, float z, float width, float standH)
        {
            var dark = new Color(0.08f, 0.08f, 0.08f);
            Box(p, new Vector3(-width * 0.35f, y - standH * 0.5f, z), new Vector3(0.08f, standH, 0.15f), dark);
            Box(p, new Vector3(width * 0.35f, y - standH * 0.5f, z), new Vector3(0.08f, standH, 0.15f), dark);
            Box(p, new Vector3(0, y, z), new Vector3(width, 0.06f, 0.42f), dark);
        }

        /// <summary>Four cylinder wheels at ±halfWidth and the two axle Z positions.</summary>
        private static void Wheels(Transform p, float halfWidth, float zFront, float zRear, float r)
        {
            var scale = new Vector3(r * 2f, 0.14f, r * 2f);
            var rot = Quaternion.Euler(0, 0, 90);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float z in new[] { zFront, zRear })
                {
                    var w = Part(p, PrimitiveType.Cylinder,
                                 new Vector3(sx * halfWidth, r * 0.92f, z), scale, rot, Wheel);
                }
        }

        private static GameObject Part(Transform p, PrimitiveType type, Vector3 pos,
                                       Vector3 scale, Quaternion rot, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            Object.Destroy(go.GetComponent<Collider>()); // art is never physical
            go.GetComponent<MeshRenderer>().sharedMaterial = SimpleMaterialLibrary.Get(color);
            return go;
        }
    }
}
