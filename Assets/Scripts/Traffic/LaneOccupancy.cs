using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Traffic
{
    /// <summary>
    /// The shared fairness registry (Feature 004 spawning rules). Every active
    /// hazard — vehicle OR obstacle — registers here, and every spawner asks
    /// here before placing anything. One registry is the whole point: two
    /// systems that are each individually "fair" can still jointly block all
    /// three lanes; checked together, they can't.
    ///
    /// Checks are performed against CURRENT positions at spawn time. Because
    /// traffic moves at one uniform speed (see TrafficManager), vehicle-to-
    /// vehicle gaps never change after spawn, so "fair at spawn" stays fair.
    /// Vehicle-to-static-obstacle alignment does change as traffic advances;
    /// that is cosmetic until collisions exist and is revisited then.
    /// </summary>
    public class LaneOccupancy : MonoBehaviour
    {
        private readonly List<LaneHazard> _active = new List<LaneHazard>();

        public void Register(LaneHazard h) => _active.Add(h);
        public void Unregister(LaneHazard h) => _active.Remove(h);

        /// <summary>
        /// True if the given lane has no hazard within <paramref name="clearance"/>
        /// meters of Z (edge-to-edge: both footprints are respected).
        /// Prevents overlaps and enforces minimum gaps.
        /// </summary>
        public bool IsAreaClear(int lane, float z, float halfLength, float clearance)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                LaneHazard h = _active[i];
                if (h.Lane != lane) continue;

                float edgeGap = Mathf.Abs(h.Z - z) - h.HalfLength - halfLength;
                if (edgeGap < clearance) return false;
            }
            return true;
        }

        /// <summary>
        /// True if placing a hazard in <paramref name="lane"/> at Z would mean
        /// every lane is occupied somewhere inside ±<paramref name="window"/>
        /// meters — i.e. an unavoidable wall. The spawner must then refuse.
        /// </summary>
        public bool WouldBlockAllLanes(int lane, float z, float window)
        {
            bool l0 = lane == 0, l1 = lane == 1, l2 = lane == 2;

            for (int i = 0; i < _active.Count; i++)
            {
                LaneHazard h = _active[i];
                if (!h.BlocksLanes) continue; // coins/powerups are not walls
                if (Mathf.Abs(h.Z - z) > window + h.HalfLength) continue;

                if (h.Lane == 0) l0 = true;
                else if (h.Lane == 1) l1 = true;
                else l2 = true;
            }
            return l0 && l1 && l2;
        }

        /// <summary>Debug gizmos: draws a marker over every registered hazard.</summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < _active.Count; i++)
            {
                var h = _active[i];
                if (h == null) continue;
                Gizmos.DrawWireCube(h.transform.position + Vector3.up * 2.5f,
                                    new Vector3(1f, 0.3f, h.HalfLength * 2f));
            }
        }
    }
}
