using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// Base component for anything that occupies a lane: traffic vehicles and
    /// static obstacles. Holds only what fairness checks need — lane index and
    /// half-length along Z. The future collision system will also find "every
    /// dangerous thing" through this one type.
    /// </summary>
    public class LaneHazard : MonoBehaviour
    {
        /// <summary>Lane index (0 left, 1 center, 2 right).</summary>
        public int Lane { get; protected set; }

        /// <summary>Half of the hazard's footprint along Z, in meters.</summary>
        public float HalfLength { get; protected set; }

        /// <summary>
        /// True for things that hurt the player (vehicles, obstacles).
        /// Collectibles override to false so the collision detector ignores
        /// them while they still participate in overlap checks.
        /// </summary>
        public virtual bool IsDangerous => true;

        /// <summary>
        /// True for things that count toward the "never block all lanes" rule.
        /// Collectibles override to false — a coin is not a wall.
        /// </summary>
        public virtual bool BlocksLanes => true;

        public float Z => transform.position.z;

        public void SetPlacement(int lane, float halfLength)
        {
            Lane = lane;
            HalfLength = halfLength;
        }
    }
}
