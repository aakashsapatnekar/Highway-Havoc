namespace HighwayHavoc.Core
{
    /// <summary>
    /// Project-wide constants. Single source of truth for magic strings/numbers
    /// referenced by multiple systems.
    ///
    /// Per the Master Design Document:
    /// - The starter car is the Volkswagen New Beetle (car #1 of 16).
    /// - The full car roster will be defined as data (likely ScriptableObjects)
    ///   when the Garage system is built; only the starter needs a hard constant,
    ///   because the save system must know it before any car data exists.
    /// </summary>
    public static class GameConstants
    {
        /// <summary>Car ID of the starter vehicle, unlocked and selected on a fresh save.</summary>
        public const string StarterCarId = "car_vw_new_beetle";

        /// <summary>Release version (Feature 010). Shown on the Main Menu and set as
        /// PlayerSettings.bundleVersion by the scene builder.</summary>
        public const string GameVersion = "1.0.0";
    }
}
