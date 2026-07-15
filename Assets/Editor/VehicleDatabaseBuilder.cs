using System.Collections.Generic;
using HighwayHavoc.Vehicles;
using UnityEditor;
using UnityEngine;

namespace HighwayHavoc.EditorTools
{
    /// <summary>
    /// Generates (or updates) the vehicle roster as real assets:
    /// Assets/Settings/Vehicles/*.asset + Assets/Settings/VehicleDatabase.asset.
    ///
    /// Run via Tools > Highway Havoc > Create Vehicle Database, and it's also
    /// invoked automatically by Create Project Scenes. Safe to re-run: it
    /// overwrites fields with these authored defaults (tune balance either
    /// here or directly on the assets afterwards — re-running resets to here).
    /// </summary>
    public static class VehicleDatabaseBuilder
    {
        private const string Folder = "Assets/Settings/Vehicles";
        private const string DatabasePath = "Assets/Settings/VehicleDatabase.asset";

        // id, name, cost, order, silhouette, top, accel, handling, category, rarity, description
        private struct Row
        {
            public string id, name, desc; public int cost, order;
            public VehicleSilhouettes.Silhouette sil;
            public float top, accel, hand;
            public VehicleCategory cat; public VehicleRarity rar;
        }

        private static Row R(string id, string name, int cost, int order,
                             VehicleSilhouettes.Silhouette sil, float top, float accel, float hand,
                             VehicleCategory cat, VehicleRarity rar, string desc) =>
            new Row { id = id, name = name, cost = cost, order = order, sil = sil,
                      top = top, accel = accel, hand = hand, cat = cat, rar = rar, desc = desc };

        /// <summary>
        /// The authored roster. Prices + unlock order follow the Feature 008
        /// economy (Part 5): free starter, then 300 -> 25 000 coins. Stat
        /// floats stay PRESENTATION ONLY (MDD v1.3) — the Garage renders them
        /// as 1-5 stars; gameplay never reads them.
        /// </summary>
        private static readonly Row[] Roster =
        {
            R("car_vw_new_beetle",      "Volkswagen New Beetle", 0,     0,  VehicleSilhouettes.Silhouette.VwNewBeetle,        1.00f, 1.00f, 1.00f, VehicleCategory.Compact,   VehicleRarity.Common,    "The timeless icon that started your journey."),
            R("car_suzuki_zen_estilo",  "Suzuki Zen Estilo",     300,   1,  VehicleSilhouettes.Silhouette.SuzukiZenEstilo,    1.00f, 1.06f, 1.12f, VehicleCategory.Compact,   VehicleRarity.Common,    "Tall, nimble, and honest — the city's favorite hatchback."),
            R("car_audi_tt",            "Audi TT",               700,   2,  VehicleSilhouettes.Silhouette.AudiTt,             1.06f, 1.10f, 1.15f, VehicleCategory.Coupe,     VehicleRarity.Common,    "Design-school curves with everyday manners."),
            R("car_subaru_impreza",     "Subaru Impreza Sedan",  1200,  3,  VehicleSilhouettes.Silhouette.SubaruImpreza,      1.08f, 1.12f, 1.20f, VehicleCategory.Sedan,     VehicleRarity.Common,    "Rally blood in a sensible sedan suit."),
            R("car_ford_mustang_gt",    "Ford Mustang GT",       1800,  4,  VehicleSilhouettes.Silhouette.FordMustangGt,      1.12f, 1.15f, 1.05f, VehicleCategory.SportsCar, VehicleRarity.Rare,      "American muscle with unmistakable attitude."),
            R("car_toyota_supra_mk5",   "Toyota Supra MK5",      2600,  5,  VehicleSilhouettes.Silhouette.ToyotaSupraMk5,     1.15f, 1.18f, 1.18f, VehicleCategory.SportsCar, VehicleRarity.Rare,      "The legend returns — balanced, sharp, and eager."),
            R("car_bmw_m8",             "BMW M8",                3500,  6,  VehicleSilhouettes.Silhouette.BmwM8,              1.18f, 1.20f, 1.12f, VehicleCategory.Coupe,     VehicleRarity.Rare,      "A grand tourer with a monster under the hood."),
            R("car_mercedes_s_class",   "Mercedes-Benz S-Class", 4500,  7,  VehicleSilhouettes.Silhouette.MercedesSClass,     1.12f, 1.10f, 1.00f, VehicleCategory.Sedan,     VehicleRarity.Rare,      "First class travels in the front seat too."),
            R("car_chevy_corvette_c7",  "Chevrolet Corvette C7", 6000,  8,  VehicleSilhouettes.Silhouette.ChevroletCorvetteC7,1.22f, 1.22f, 1.15f, VehicleCategory.SportsCar, VehicleRarity.Epic,      "A long hood hiding serious firepower."),
            R("car_porsche_911",        "Porsche 911",           8000,  9,  VehicleSilhouettes.Silhouette.Porsche911,         1.22f, 1.20f, 1.28f, VehicleCategory.SportsCar, VehicleRarity.Epic,      "Sixty years of the same silhouette — because it works."),
            R("car_tesla_model_y",      "Tesla Model Y",         10000, 10, VehicleSilhouettes.Silhouette.TeslaModelY,        1.06f, 1.16f, 1.05f, VehicleCategory.Crossover, VehicleRarity.Epic,      "Silent, instant, and always up to date."),
            R("car_nissan_gtr",         "Nissan GT-R",           12000, 11, VehicleSilhouettes.Silhouette.NissanGtr,          1.20f, 1.25f, 1.20f, VehicleCategory.SportsCar, VehicleRarity.Epic,      "Godzilla. Enough said."),
            R("car_ferrari_f8",         "Ferrari F8 Tributo",    14500, 12, VehicleSilhouettes.Silhouette.FerrariF8,          1.30f, 1.30f, 1.25f, VehicleCategory.Supercar,  VehicleRarity.Legendary, "Italian engineering built for speed."),
            R("car_lamborghini_huracan","Lamborghini Huracan",   17000, 13, VehicleSilhouettes.Silhouette.LamborghiniHuracan, 1.28f, 1.30f, 1.25f, VehicleCategory.Supercar,  VehicleRarity.Legendary, "A wedge of pure drama in raging green."),
            R("car_mclaren_senna",      "McLaren Senna",         20000, 14, VehicleSilhouettes.Silhouette.McLarenSenna,       1.32f, 1.38f, 1.35f, VehicleCategory.Hypercar,  VehicleRarity.Legendary, "Built for the track, barely tamed for the road."),
            R("car_bugatti_veyron",     "Bugatti Veyron",        25000, 15, VehicleSilhouettes.Silhouette.BugattiVeyron,      1.40f, 1.32f, 1.15f, VehicleCategory.Hypercar,  VehicleRarity.Legendary, "The machine that redefined fast."),
        };

        [MenuItem("Tools/Highway Havoc/Create Vehicle Database")]
        public static void CreateMenuItem() => EnsureDatabase();

        /// <summary>Creates/updates every asset. Returns the database (also called by ProjectSceneBuilder).</summary>
        public static VehicleDatabase EnsureDatabase()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Settings", "Vehicles");

            var list = new List<VehicleData>();
            foreach (var r in Roster)
            {
                string path = $"{Folder}/{r.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<VehicleData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<VehicleData>();
                    AssetDatabase.CreateAsset(data, path);
                }

                data.id = r.id;
                data.displayName = r.name;
                data.description = r.desc;
                data.cost = r.cost;
                data.unlockOrder = r.order;
                data.silhouette = r.sil;
                data.topSpeedModifier = r.top;
                data.accelerationModifier = r.accel;
                data.handlingModifier = r.hand;
                data.category = r.cat;
                data.rarity = r.rar;
                EditorUtility.SetDirty(data);
                list.Add(data);
            }

            var db = AssetDatabase.LoadAssetAtPath<VehicleDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<VehicleDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            db.vehicles = list;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            Debug.Log($"[VehicleDatabaseBuilder] {list.Count} vehicles ready at {Folder}.");
            return db;
        }
    }
}
