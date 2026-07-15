using HighwayHavoc.Vehicles;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// The Garage screen: a carousel over the VehicleDatabase (sorted by
    /// unlockOrder). Pure view + button glue — all rules live in GarageManager,
    /// all persistence in SaveManager. Opening hides the main menu buttons so
    /// the 3D preview area is clear; Back restores them.
    /// </summary>
    public class GarageUI : MonoBehaviour
    {
        [Header("References (wired by the scene builder)")]
        public VehicleDatabase database;
        public VehiclePreview preview;
        public GameObject panel;         // the whole garage screen
        public GameObject menuRoot;      // main-menu buttons to hide while open

        [Header("Texts")]
        public Text nameText;
        public Text descriptionText;
        public Text statsText;
        public Text priceText;
        public Text statusText;          // Owned / Selected / feedback line
        public Text coinsText;

        [Header("Buttons (shown/hidden contextually)")]
        public Button buyButton;
        public Button selectButton;

        private int _index;

        // ---- Open / close ----

        public void Open()
        {
            if (database == null || database.vehicles.Count == 0)
            {
                Debug.LogError("[GarageUI] No VehicleDatabase — run Tools > Highway Havoc > Create Vehicle Database.");
                return;
            }

            database.vehicles.Sort((a, b) => a.unlockOrder.CompareTo(b.unlockOrder));

            // Start the carousel on the currently selected car.
            _index = Mathf.Max(0, database.vehicles.FindIndex(GarageManager.IsSelected));

            if (menuRoot != null) menuRoot.SetActive(false);
            if (panel != null) panel.SetActive(true);
            Refresh();
        }

        public void OnBackClicked()
        {
            preview.Clear();
            if (panel != null) panel.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        // ---- Carousel ----

        public void OnPrevClicked() { Step(-1); }
        public void OnNextClicked() { Step(1); }

        private void Step(int dir)
        {
            int n = database.vehicles.Count;
            _index = (_index + dir + n) % n; // wrap around
            Refresh();
        }

        // ---- Actions ----

        public void OnBuyClicked()
        {
            var v = Current;
            if (GarageManager.TryPurchase(v))
            {
                Core.AudioManager.Play(Core.Sfx.Purchase);
                Refresh();
                if (statusText != null) statusText.text = "PURCHASED!"; // feedback over the default label
            }
            else
            {
                Core.AudioManager.Play(Core.Sfx.Error);
                if (statusText != null) statusText.text = "Not Enough Coins";
            }
        }

        public void OnSelectClicked()
        {
            GarageManager.Select(Current);
            Core.AudioManager.Play(Core.Sfx.Select);
            Refresh();
        }

        // ---- View ----

        private VehicleData Current => database.vehicles[_index];

        /// <summary>Redraws every element from the current vehicle + save state.</summary>
        private void Refresh()
        {
            var v = Current;
            bool owned = GarageManager.IsOwned(v);
            bool selected = GarageManager.IsSelected(v);
            bool affordable = GarageManager.CanAfford(v);

            preview.Show(v);

            if (nameText != null) nameText.text = v.displayName;
            if (descriptionText != null) descriptionText.text = v.description;
            if (coinsText != null) coinsText.text = $"Bank: {GarageManager.CoinBalance:n0} coins";

            // Star ratings — VISUAL ONLY per MDD v1.3; the underlying floats
            // never touch gameplay. 1.0 (starter baseline) = 1 star, 1.4 = 5.
            if (statsText != null)
                statsText.text =
                    $"Top Speed      {Stars(v.topSpeedModifier)}\n" +
                    $"Acceleration  {Stars(v.accelerationModifier)}\n" +
                    $"Handling       {Stars(v.handlingModifier)}";

            if (priceText != null)
                priceText.text = owned ? "" : $"Price: {v.cost:n0} coins";

            if (statusText != null)
                statusText.text = selected ? "SELECTED"
                                : owned ? "Owned"
                                : affordable ? "Locked"
                                : "Not Enough Coins";

            // Contextual buttons: Buy only if locked (disabled when unaffordable);
            // Select only if owned & not selected.
            if (buyButton != null)
            {
                buyButton.gameObject.SetActive(!owned);
                buyButton.interactable = affordable;
            }
            if (selectButton != null) selectButton.gameObject.SetActive(owned && !selected);
        }

        /// <summary>Maps a display modifier (1.0–1.4) onto a 1–5 star strip.</summary>
        private static string Stars(float modifier)
        {
            int stars = Mathf.Clamp(Mathf.RoundToInt((modifier - 1f) * 10f) + 1, 1, 5);
            return new string('★', stars) + new string('☆', 5 - stars);
        }
    }
}
