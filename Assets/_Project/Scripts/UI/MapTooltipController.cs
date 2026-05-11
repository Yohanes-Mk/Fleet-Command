using System.Collections.Generic;
using FleetCommand.Core;
using TMPro;
using UnityEngine;

namespace FleetCommand.UI
{
    /// <summary>
    /// Controls the ship and planet tooltip panels on the galactic map.
    /// Attach to the GameMapUI GameObject.
    /// </summary>
    public class MapTooltipController : MonoBehaviour
    {
        public static MapTooltipController Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject shipTooltipPanel;
        [SerializeField] private GameObject planetTooltipPanel;

        [Header("Ship Fields")]
        [SerializeField] private TextMeshProUGUI shipNameText;
        [SerializeField] private TextMeshProUGUI shipTypeText;
        [SerializeField] private TextMeshProUGUI shipHPText;
        [SerializeField] private TextMeshProUGUI shipShieldsText;
        [SerializeField] private TextMeshProUGUI shipSpeedText;
        [SerializeField] private TextMeshProUGUI shipDamageStateText;

        [Header("Planet Fields")]
        [SerializeField] private TextMeshProUGUI planetNameText;
        [SerializeField] private TextMeshProUGUI planetOwnerText;
        [SerializeField] private TextMeshProUGUI planetMetalText;
        [SerializeField] private TextMeshProUGUI planetEnergyText;
        [SerializeField] private TextMeshProUGUI planetFoodText;
        [SerializeField] private TextMeshProUGUI planetExoticsText;
        [SerializeField] private TextMeshProUGUI planetImprovementsText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (shipTooltipPanel != null)   shipTooltipPanel.SetActive(false);
            if (planetTooltipPanel != null) planetTooltipPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Populates and shows the ship tooltip panel for the given ship instance.
        /// </summary>
        public void ShowShipInfo(ShipInstance ship)
        {
            if (ship == null) return;

            if (planetTooltipPanel != null) planetTooltipPanel.SetActive(false);

            string name = !string.IsNullOrEmpty(ship.customName) ? ship.customName : ship.definition.shipName;
            SetText(shipNameText,        name);
            SetText(shipTypeText,        $"Type: {ship.definition.shipType}");
            SetText(shipHPText,          $"HP: {ship.currentHP}/{ship.maxHP}");
            SetText(shipShieldsText,     $"Shields: {ship.currentShields}/{ship.maxShields}");
            SetText(shipSpeedText,       $"Speed: {ship.definition.speed}");
            SetText(shipDamageStateText, $"Status: {ship.damageState}");

            if (shipTooltipPanel != null) shipTooltipPanel.SetActive(true);
        }

        /// <summary>
        /// Populates and shows the planet tooltip panel for the given planet.
        /// </summary>
        public void ShowPlanetInfo(Planet planet)
        {
            if (planet == null) return;

            if (shipTooltipPanel != null) shipTooltipPanel.SetActive(false);

            int metal   = GetProduction(planet, ResourceType.Metal);
            int energy  = GetProduction(planet, ResourceType.Energy);
            int food    = GetProduction(planet, ResourceType.Food);
            int exotics = GetProduction(planet, ResourceType.Exotics);

            string improvements = planet.improvements != null && planet.improvements.Count > 0
                ? string.Join(", ", planet.improvements)
                : "None";

            SetText(planetNameText,         planet.planetName);
            SetText(planetOwnerText,        $"Owner: {planet.owner}");
            SetText(planetMetalText,        $"Metal: +{metal}/turn");
            SetText(planetEnergyText,       $"Energy: +{energy}/turn");
            SetText(planetFoodText,         $"Food: +{food}/turn");
            SetText(planetExoticsText,      $"Exotics: +{exotics}/turn");
            SetText(planetImprovementsText, $"Improvements: {improvements}");

            if (planetTooltipPanel != null) planetTooltipPanel.SetActive(true);

            bool hasShipyard = planet.improvements != null && planet.improvements.Contains("Shipyard_L1");
            if (planet.owner == PlanetOwner.Player && hasShipyard)
                BuildPanelController.Instance?.ShowForPlanet(planet.position);
            else
                BuildPanelController.Instance?.Hide();
        }

        /// <summary>
        /// Hides both tooltip panels.
        /// </summary>
        public void HideAll()
        {
            if (shipTooltipPanel != null)   shipTooltipPanel.SetActive(false);
            if (planetTooltipPanel != null) planetTooltipPanel.SetActive(false);
            BuildPanelController.Instance?.Hide();
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        private static void SetText(TextMeshProUGUI label, string value)
        {
            if (label != null) label.text = value;
        }

        private static int GetProduction(Planet planet, ResourceType type)
        {
            return planet.baseProduction.TryGetValue(type, out int value) ? value : 0;
        }
    }
}
