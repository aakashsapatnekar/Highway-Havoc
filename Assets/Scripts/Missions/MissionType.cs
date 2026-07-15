namespace HighwayHavoc.Missions
{
    /// <summary>
    /// Every kind of objective a mission can track. Adding a new type is the
    /// ONLY code change needed for new mission categories: add the enum value,
    /// map it to a progress source in MissionManager.CurrentValueFor, and
    /// author missions with it — nothing else in the game changes.
    ///
    /// "Per run" types measure the current run and keep the best attempt.
    /// "Lifetime" types measure totals from PlayerStatistics (plus the live
    /// session, so progress moves during a run too).
    /// </summary>
    public enum MissionType
    {
        DriveDistance = 0,      // per run:  meters driven in one run
        CollectCoins = 1,       // per run:  coins collected in one run
        CollectShields = 2,     // lifetime: shields collected across all runs
        CollectMagnets = 3,     // lifetime: magnets collected across all runs
        AvoidCrashes = 4,       // per run:  meters driven without crashing
        CompleteRuns = 5,       // lifetime: total finished runs
        SurviveTime = 6,        // per run:  seconds survived in one run
        PurchaseVehicle = 7,    // lifetime: vehicles bought (owned minus free starter)
        UnlockVehicles = 8,     // lifetime: total vehicles owned
        OwnVehicles = 9,        // lifetime: total vehicles owned (alias kept for authoring clarity)
        CollectTotalCoins = 10, // lifetime: coins collected across all runs (spending doesn't reduce)
        DriveTotalDistance = 11,// lifetime: meters driven across all runs
        OwnSpecificVehicle = 12 // lifetime: own one particular car (targetVehicleId), target = 1
    }

    /// <summary>Difficulty tag — display + reward-band bookkeeping only.</summary>
    public enum MissionDifficulty
    {
        Easy = 0,       // rewards ~25-75
        Medium = 1,     // rewards ~100-300
        Hard = 2,       // rewards ~400-1200
        Legendary = 3   // rewards 1500+
    }
}
