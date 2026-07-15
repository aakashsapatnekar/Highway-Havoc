using HighwayHavoc.Core;
using HighwayHavoc.Vehicles;
using UnityEngine;

namespace HighwayHavoc.Player
{
    /// <summary>
    /// Orchestrator for the player object. Owns no mechanics itself — it wires
    /// the specialist components together each frame:
    ///
    ///     SpeedProgression (how fast?) ──▶ PlayerMovement (move the transform)
    ///                                └───▶ PlayerData (accumulate distance/score)
    ///
    /// It also spawns the vehicle VISUAL through VehicleModelFactory using the
    /// car's string ID. Gameplay code never references a specific model, so art
    /// can be replaced later (per the Vehicle Asset Guidelines) by changing only
    /// the factory. For now the ID is the MDD starter car; once the Garage
    /// exists this will read SaveManager.Data.selectedCarId instead.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerData))]
    [RequireComponent(typeof(SpeedProgression))]
    [RequireComponent(typeof(PlayerHealth))]
    [RequireComponent(typeof(DamageFlash))]
    [RequireComponent(typeof(PlayerCollisionDetector))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Vehicle")]
        [Tooltip("The vehicle roster. The selected car ID from save data is resolved against this at run start.")]
        public VehicleDatabase vehicleDatabase;

        private PlayerMovement _movement;
        private PlayerData _data;
        private SpeedProgression _speed;
        private PlayerHealth _health;

        // ---- Read-only surface for HUD / future systems ----
        public float CurrentSpeed => _speed.CurrentSpeed * _health.SpeedMultiplier;
        public PlayerData Data => _data;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _data = GetComponent<PlayerData>();
            _speed = GetComponent<SpeedProgression>();
            _health = GetComponent<PlayerHealth>();
        }

        private void Start()
        {
            // Selected ID (save) -> VehicleData (database) -> model (factory).
            // This class never knows car names. Per MDD v1.3, VehicleData's
            // stat fields are GARAGE PRESENTATION ONLY — no modifiers are
            // applied; every car drives identically.
            string selectedId = SaveSystem.SaveManager.Instance.Data.selectedCarId;

            VehicleData vehicle = vehicleDatabase != null
                ? (vehicleDatabase.GetById(selectedId) ?? vehicleDatabase.Starter)
                : null;

            if (vehicle == null)
            {
                Debug.LogError("[PlayerController] No VehicleDatabase assigned / empty — no car spawned.");
                return;
            }

            VehicleModelFactory.CreateModel(vehicle, transform);
        }

        private void Update()
        {
            // Ramped speed × crash multiplier (1 normally, dips after a hit).
            float speed = _speed.CurrentSpeed * _health.SpeedMultiplier;
            _movement.SetForwardSpeed(speed);
            _data.AddDistance(speed * Time.deltaTime); // distance IS the score (MDD)
        }
    }
}
