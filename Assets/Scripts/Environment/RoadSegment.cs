using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Environment
{
    /// <summary>
    /// One reusable slice of highway. Deliberately dumb: it knows its own span
    /// and its movable decorations, nothing about pooling order (RoadManager's
    /// job) or how its geometry was built (RoadSegmentBuilder's job).
    ///
    /// Coordinate convention: the segment's transform sits at its START
    /// (nearest) edge; geometry occupies local Z in [0, Length]. This makes
    /// recycling math trivial: a segment placed at Z covers [Z, Z + Length].
    /// </summary>
    public class RoadSegment : MonoBehaviour
    {
        /// <summary>Segment length in meters. Set once by the builder.</summary>
        public float Length { get; private set; }

        /// <summary>World Z of the near edge.</summary>
        public float StartZ => transform.position.z;

        /// <summary>World Z of the far edge.</summary>
        public float EndZ => StartZ + Length;

        /// <summary>
        /// Decorations whose placement is re-randomized on recycle (trees,
        /// signs). Structural pieces (asphalt, rails, grass) are NOT in this
        /// list — they must stay perfectly aligned across segments.
        /// Each entry remembers which prefab-ish kind it is via its own
        /// RandomizableDecoration settings.
        /// </summary>
        private readonly List<RandomizableDecoration> _decorations = new List<RandomizableDecoration>();

        /// <summary>Builder calls this once during construction.</summary>
        public void Initialize(float length) => Length = length;

        /// <summary>Builder registers each movable decoration.</summary>
        public void RegisterDecoration(RandomizableDecoration deco) => _decorations.Add(deco);

        /// <summary>Moves the segment so its near edge sits at the given world Z.</summary>
        public void PlaceAt(float startZ)
        {
            var p = transform.position;
            p.z = startZ;
            transform.position = p;
        }

        /// <summary>
        /// Called by RoadManager after the segment jumps to the front.
        /// Re-rolls decoration placement so the recycled strip doesn't visibly
        /// repeat — variety without allocating anything.
        /// </summary>
        public void OnRecycled()
        {
            foreach (var deco in _decorations)
                deco.Rerandomize(Length);
        }
    }
}
