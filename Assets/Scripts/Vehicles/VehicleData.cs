using UnityEngine;

namespace HighwayHavoc.Vehicles
{
    /// <summary>
    /// One vehicle's complete definition. Gameplay and UI reference ONLY these
    /// assets — the roster is data, never code (Feature 007 requirement).
    /// Balancing lives here, editable per-asset in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleData", menuName = "Highway Havoc/Vehicle Data")]
    public class VehicleData : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable unique ID stored in save files. Never change after release.")]
        public string id;
        public string displayName;
        [TextArea] public string description;

        [Header("Economy")]
        [Tooltip("Price in coins. 0 = starter (always owned).")]
        public int cost;
        [Tooltip("Position in the Garage carousel (0 = starter).")]
        public int unlockOrder;

        [Header("Garage Stats — PRESENTATION ONLY (MDD v1.3)")]
        [Tooltip("Shown in the Garage as a stat. NEVER applied to gameplay — all cars drive identically.")]
        public float topSpeedModifier = 1f;
        [Tooltip("Shown in the Garage as a stat. NEVER applied to gameplay.")]
        public float accelerationModifier = 1f;
        [Tooltip("Shown in the Garage as a stat. NEVER applied to gameplay.")]
        public float handlingModifier = 1f;

        [Header("Visuals")]
        [Tooltip("Which procedural placeholder silhouette to build (art pass replaces this with a prefab reference).")]
        public VehicleSilhouettes.Silhouette silhouette;

        [Header("Future Support")]
        public VehicleCategory category;
        public VehicleRarity rarity;
    }

    public enum VehicleCategory { Compact, Sedan, Coupe, SportsCar, Supercar, Hypercar, Crossover }
    public enum VehicleRarity { Common, Rare, Epic, Legendary }
}
