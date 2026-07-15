using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Vehicles
{
    /// <summary>
    /// The roster: an asset holding every VehicleData. One serialized list,
    /// simple lookups. Systems reference THIS asset, so adding car #17 means
    /// creating one VehicleData and adding it to the list — no code.
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleDatabase", menuName = "Highway Havoc/Vehicle Database")]
    public class VehicleDatabase : ScriptableObject
    {
        [Tooltip("All vehicles, ideally sorted by unlockOrder.")]
        public List<VehicleData> vehicles = new List<VehicleData>();

        /// <summary>Lookup by save-file ID. Null if unknown.</summary>
        public VehicleData GetById(string id)
        {
            foreach (var v in vehicles)
                if (v != null && v.id == id) return v;
            return null;
        }

        /// <summary>The starter vehicle (unlockOrder 0), fallback for bad save data.</summary>
        public VehicleData Starter
        {
            get
            {
                foreach (var v in vehicles)
                    if (v != null && v.unlockOrder == 0) return v;
                return vehicles.Count > 0 ? vehicles[0] : null;
            }
        }
    }
}
