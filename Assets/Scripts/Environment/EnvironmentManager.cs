using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Environment
{
    /// <summary>
    /// The far scenery: distant mountains, small hills, fog, and sky tint.
    /// Everything too far away to justify per-segment pooling lives here.
    ///
    /// Mountain scrolling trick: mountains sit on a repeating grid. The whole
    /// mountain group's Z snaps to multiples of the grid spacing as the player
    /// advances (never smoothly follows). Because every grid slot holds
    /// identical-pattern geometry, a snap swaps indistinguishable shapes into
    /// each other's places — the eye reads continuous scrolling parallax, but
    /// no objects are ever spawned or destroyed. Same recycling spirit as the
    /// road, one line of math instead of a pool.
    ///
    /// Fog serves double duty: depth atmosphere AND it hides the far end of
    /// the road chain, so segment recycling can never be seen popping in.
    /// </summary>
    public class EnvironmentManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Player to keep scenery around. Assigned by the scene builder.")]
        public Transform player;

        [Header("Mountains (Inspector-configurable)")]
        [Tooltip("Distance of the mountain rows from the road center, in meters.")]
        [SerializeField] private float mountainDistance = 130f;

        [Tooltip("Spacing between mountains along Z (also the snap grid), in meters.")]
        [SerializeField] private float mountainSpacing = 90f;

        [Tooltip("Mountains per side (row extends forward and back from the player).")]
        [SerializeField] private int mountainsPerSide = 6;

        [Header("Hills (nearer, smaller)")]
        [SerializeField] private float hillDistance = 55f;
        [SerializeField] private float hillSpacing = 45f;
        [SerializeField] private int hillsPerSide = 6;

        [Header("Atmosphere")]
        [Tooltip("Fog + horizon color. Warm light blue hides road pop-in and reads as a sunny day (Feature 009 polish).")]
        [SerializeField] private Color fogColor = new Color(0.78f, 0.85f, 0.94f);

        [Tooltip("Distance where fog starts, in meters.")]
        [SerializeField] private float fogStart = 120f;

        [Tooltip("Distance of full fog. Keep less than road length (segments * length).")]
        [SerializeField] private float fogEnd = 320f;

        // Feature 009 polish: slightly richer landform tints (cooler distant
        // mountains, warmer green hills) for more depth against the warm sky.
        private static readonly Color MountainColor = new Color(0.42f, 0.50f, 0.66f);
        private static readonly Color HillColor = new Color(0.33f, 0.58f, 0.30f);

        private Transform _mountainGroup;
        private Transform _hillGroup;

        private void Start()
        {
            BuildRow(out _mountainGroup, "Mountains", mountainDistance, mountainSpacing,
                     mountainsPerSide, MountainColor,
                     baseScale: new Vector3(70f, 45f, 70f), yBias: -6f);

            BuildRow(out _hillGroup, "Hills", hillDistance, hillSpacing,
                     hillsPerSide, HillColor,
                     baseScale: new Vector3(26f, 10f, 26f), yBias: -3.5f);

            // Atmosphere. Linear fog: predictable, cheap, Inspector-tuned.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            if (Camera.main != null)
            {
                // Solid horizon color blends the fog into the sky cleanly.
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = fogColor;
            }
        }

        private void LateUpdate()
        {
            if (player == null) return;

            // Grid snap (see class comment) — identical slots swap invisibly.
            SnapGroup(_mountainGroup, mountainSpacing);
            SnapGroup(_hillGroup, hillSpacing);
        }

        private void SnapGroup(Transform group, float spacing)
        {
            if (group == null) return;
            float snappedZ = Mathf.Floor(player.position.z / spacing) * spacing;
            var p = group.position;
            p.z = snappedZ;
            group.position = p;
        }

        /// <summary>
        /// Builds two symmetric rows of squashed-sphere landforms. Sizes vary in
        /// a FIXED repeating pattern (by slot index), so grid snapping stays
        /// seamless — random sizes would visibly "change" at each snap.
        /// </summary>
        private void BuildRow(out Transform group, string name, float distance, float spacing,
                              int perSide, Color color, Vector3 baseScale, float yBias)
        {
            group = new GameObject(name).transform;
            group.SetParent(transform, false);

            for (int i = -perSide / 2; i < perSide - perSide / 2; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    m.name = name + "_" + i;
                    m.transform.SetParent(group, false);

                    // Deterministic size pattern: period-3 cycle keyed on slot
                    // index — variety that survives grid snapping.
                    float sizeMul = 0.8f + 0.25f * (((i % 3) + 3) % 3);
                    // Small fixed lateral stagger (period 2) breaks the straight line.
                    float lateral = (((i % 2) + 2) % 2 == 0) ? 0f : distance * 0.15f;

                    m.transform.localPosition = new Vector3(
                        side * (distance + lateral), yBias * sizeMul, i * spacing);
                    m.transform.localScale = baseScale * sizeMul;

                    Destroy(m.GetComponent<Collider>());
                    m.GetComponent<MeshRenderer>().sharedMaterial = SimpleMaterialLibrary.Get(color);
                }
            }
        }
    }
}
