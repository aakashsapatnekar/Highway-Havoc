using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Single source of truth for lane geometry, shared by PlayerMovement, the
    /// road builder, and (later) the traffic system — per Feature 003: "lane
    /// width should not be duplicated."
    ///
    /// A ScriptableObject asset (Assets/Settings/LaneConfig.asset) so designers
    /// tune ONE number in the Inspector and every system agrees. Consumers keep
    /// a serialized reference; if it's missing they fall back to these defaults
    /// rather than breaking (beginner-friendly failure mode).
    ///
    /// Lane model (unchanged from Feature 002):
    /// index 0 = left, 1 = center, 2 = right; center lane sits on world X = 0.
    /// </summary>
    [CreateAssetMenu(fileName = "LaneConfig", menuName = "Highway Havoc/Lane Config")]
    public class LaneConfig : ScriptableObject
    {
        /// <summary>The MDD highway is exactly three lanes. Constant, not tunable.</summary>
        public const int LaneCount = 3;

        [Tooltip("Distance between adjacent lane centers, in meters.")]
        public float laneWidth = 3f;

        /// <summary>Total paved width covered by the three lanes (shoulders excluded).</summary>
        public float LanesTotalWidth => LaneCount * laneWidth;

        /// <summary>World X of a lane center (0 = left, 1 = center, 2 = right).</summary>
        public float LaneToX(int lane) => (Mathf.Clamp(lane, 0, LaneCount - 1) - 1) * laneWidth;

        /// <summary>Default lane width used when no asset is assigned.</summary>
        public const float FallbackLaneWidth = 3f;
    }
}
