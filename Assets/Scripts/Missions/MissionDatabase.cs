using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Missions
{
    /// <summary>
    /// The mission roster: one asset holding every MissionData, mirroring
    /// VehicleDatabase. Systems reference THIS asset; adding mission #31 means
    /// creating one MissionData and adding it to the list — no code.
    /// </summary>
    [CreateAssetMenu(fileName = "MissionDatabase", menuName = "Highway Havoc/Mission Database")]
    public class MissionDatabase : ScriptableObject
    {
        [Tooltip("All missions, ideally sorted by sortOrder.")]
        public List<MissionData> missions = new List<MissionData>();

        /// <summary>Lookup by save-file ID. Null if unknown.</summary>
        public MissionData GetById(string id)
        {
            foreach (var m in missions)
                if (m != null && m.id == id) return m;
            return null;
        }
    }
}
