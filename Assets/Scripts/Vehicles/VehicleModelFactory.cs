using UnityEngine;

namespace HighwayHavoc.Vehicles
{
    /// <summary>
    /// The single seam between gameplay and vehicle ART. As of Feature 007 it
    /// is fully data-driven: gameplay hands in a VehicleData asset and gets a
    /// model back — no car names anywhere in gameplay code.
    ///
    /// The art pass later replaces the silhouette call with a prefab reference
    /// on VehicleData; this method body is the only code that changes.
    /// </summary>
    public static class VehicleModelFactory
    {
        /// <summary>Instantiates the visual for the given vehicle under parent.</summary>
        public static GameObject CreateModel(VehicleData data, Transform parent)
        {
            if (data == null)
            {
                Debug.LogError("[VehicleModelFactory] Null VehicleData — no model spawned.");
                return null;
            }
            return VehicleSilhouettes.Build(data.silhouette, parent);
        }
    }
}
