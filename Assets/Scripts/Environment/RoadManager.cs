using System.Collections.Generic;
using HighwayHavoc.Core;
using UnityEngine;

namespace HighwayHavoc.Environment
{
    /// <summary>
    /// Owns the infinite highway. Builds a fixed pool of RoadSegments ONCE at
    /// startup, lays them end-to-end, then recycles: whenever the rearmost
    /// segment falls far enough behind the player, it teleports to the front
    /// of the chain and re-randomizes its decoration.
    ///
    /// Guarantees (per Feature 003):
    /// - No Instantiate/Destroy during play — zero allocation, zero GC spikes.
    /// - The player can never reach the end: with N segments of length L, the
    ///   road always extends roughly (N * L - recycleBehindDistance) ahead.
    /// - Seams are invisible: segments share identical structural geometry
    ///   positioned in local space from one LaneConfig, so edges, rails, and
    ///   dash phase line up exactly at every joint.
    ///
    /// A Queue models the chain: the front of the queue is always the
    /// rearmost segment (oldest), so recycling is Dequeue -> move -> Enqueue.
    /// </summary>
    public class RoadManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The player the road builds ahead of. Assigned by the scene builder.")]
        public Transform player;

        [Tooltip("Shared lane geometry (also used by PlayerMovement and future traffic).")]
        public LaneConfig laneConfig;

        [Header("Pooling (Inspector-configurable)")]
        [Tooltip("Length of one segment, in meters.")]
        [SerializeField] private float segmentLength = 60f;

        [Tooltip("Segments alive at once. Total road = length * count.")]
        [SerializeField] private int activeSegmentCount = 8;

        [Tooltip("How far behind the player a segment's FAR edge must be before it recycles.")]
        [SerializeField] private float recycleBehindDistance = 30f;

        [Header("Segment Appearance")]
        [SerializeField] private RoadSegmentSettings segmentSettings = new RoadSegmentSettings();

        private readonly Queue<RoadSegment> _segments = new Queue<RoadSegment>();
        private float _nextStartZ; // world Z where the next recycled segment's near edge goes

        private void Start()
        {
            if (player == null)
            {
                Debug.LogError("[RoadManager] No player assigned — highway disabled.");
                enabled = false;
                return;
            }

            BuildInitialPool();
        }

        /// <summary>Builds every pooled segment once and chains them end-to-end.</summary>
        private void BuildInitialPool()
        {
            // Start the chain a bit behind the player so there's road in the
            // rear-view from frame one. One segment's worth is plenty.
            float startZ = player.position.z - segmentLength;

            _nextStartZ = startZ;
            for (int i = 0; i < activeSegmentCount; i++)
            {
                RoadSegment segment = RoadSegmentBuilder.Build(
                    segmentLength, laneConfig, segmentSettings, transform);
                segment.PlaceAt(_nextStartZ);
                _nextStartZ += segmentLength;
                _segments.Enqueue(segment);
            }
        }

        private void Update()
        {
            // Recycle every segment that has fallen behind (usually 0 or 1 per
            // frame; the while-loop covers big frame hitches safely).
            while (_segments.Count > 0)
            {
                RoadSegment rearmost = _segments.Peek();

                bool fullyBehind = player.position.z - rearmost.EndZ > recycleBehindDistance;
                if (!fullyBehind) break;

                _segments.Dequeue();
                rearmost.PlaceAt(_nextStartZ);   // jump to the front of the chain
                _nextStartZ += segmentLength;
                rearmost.OnRecycled();           // fresh decoration layout
                _segments.Enqueue(rearmost);
            }
        }
    }
}
