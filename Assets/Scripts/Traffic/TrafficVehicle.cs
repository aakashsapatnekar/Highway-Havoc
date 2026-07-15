using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// One traffic vehicle. Behavior per the spec, and nothing more:
    /// drives straight (+Z, same direction as the player), never changes
    /// lanes, never overtakes, never rotates, stays lane-centered (X is set
    /// once at spawn and never touched).
    ///
    /// The player's ramping speed relative to this constant speed is what
    /// makes traffic feel faster over time. Despawning is TrafficManager's
    /// job (it owns the pool); this component only moves.
    /// </summary>
    public class TrafficVehicle : LaneHazard
    {
        /// <summary>Forward speed in m/s, assigned by TrafficManager at spawn.</summary>
        public float Speed { get; private set; }

        /// <summary>Which category pool this vehicle belongs to (for correct release).</summary>
        public int CategoryIndex { get; private set; }

        public void Launch(int lane, float halfLength, float speed, int categoryIndex)
        {
            SetPlacement(lane, halfLength);
            Speed = speed;
            CategoryIndex = categoryIndex;
        }

        private void Update()
        {
            // Straight line only. No steering, no rotation, ever.
            transform.position += Vector3.forward * (Speed * Time.deltaTime);
        }
    }
}
