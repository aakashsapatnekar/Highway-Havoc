using HighwayHavoc.SaveSystem;

namespace HighwayHavoc.Vehicles
{
    /// <summary>
    /// Garage business rules — a thin static service over SaveManager, which
    /// already owns unlocking, selection, and coin spending (Feature 001).
    /// The spec's separate "VehicleSelection" would duplicate
    /// SaveManager.SelectCar, so selection lives here as a one-line wrapper.
    /// UI code calls these and never touches save internals.
    /// </summary>
    public static class GarageManager
    {
        public static bool IsOwned(VehicleData v) =>
            v != null && SaveManager.Instance.IsCarUnlocked(v.id);

        public static bool IsSelected(VehicleData v) =>
            v != null && SaveManager.Instance.Data.selectedCarId == v.id;

        public static bool CanAfford(VehicleData v) =>
            v != null && SaveManager.Instance.Data.coins >= v.cost;

        public static int CoinBalance => SaveManager.Instance.Data.coins;

        /// <summary>
        /// Buys the vehicle: spends coins, unlocks, and auto-selects it (buying
        /// a car and not sitting in it would feel wrong). False if already
        /// owned or unaffordable — SaveManager.TrySpendCoins is the gate.
        /// </summary>
        public static bool TryPurchase(VehicleData v)
        {
            if (v == null || IsOwned(v)) return false;
            if (!SaveManager.Instance.TrySpendCoins(v.cost)) return false;

            SaveManager.Instance.UnlockCar(v.id);
            SaveManager.Instance.SelectCar(v.id);

            // Feature 008: purchases are gameplay events for the mission system
            // ("buy your first car", "own N cars", "own the Mustang", ...).
            Missions.MissionManager.ReportVehiclePurchased(v.id);
            return true;
        }

        /// <summary>Selects an OWNED vehicle (SaveManager refuses unowned ones).</summary>
        public static void Select(VehicleData v)
        {
            if (v != null) SaveManager.Instance.SelectCar(v.id);
        }
    }
}
