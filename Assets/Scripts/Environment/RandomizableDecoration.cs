using UnityEngine;

namespace HighwayHavoc.Environment
{
    /// <summary>
    /// A single movable roadside prop. Holds its placement rules so it can
    /// re-roll its own local position when the parent segment recycles.
    /// </summary>
    public class RandomizableDecoration : MonoBehaviour
    {
        [Tooltip("Minimum |X| from road center (outside rails/shoulder).")]
        public float minSideOffset = 8f;

        [Tooltip("Maximum |X| from road center.")]
        public float maxSideOffset = 20f;

        [Tooltip("If true the prop may flip to either side of the road on recycle.")]
        public bool canSwapSides = true;

        [Tooltip("Random uniform scale range applied on recycle (x = min, y = max).")]
        public Vector2 scaleRange = new Vector2(0.85f, 1.25f);

        private float _side = 1f; // +1 right, -1 left

        /// <summary>Sets the initial side (builder alternates them for balance).</summary>
        public void SetSide(float side) => _side = Mathf.Sign(side);

        /// <summary>Re-rolls local Z, side offset, and scale within the segment.</summary>
        public void Rerandomize(float segmentLength)
        {
            if (canSwapSides && Random.value < 0.5f)
                _side = -_side;

            float x = _side * Random.Range(minSideOffset, maxSideOffset);
            float z = Random.Range(0f, segmentLength);
            transform.localPosition = new Vector3(x, transform.localPosition.y, z);
            transform.localScale = Vector3.one * Random.Range(scaleRange.x, scaleRange.y);
        }
    }
}
