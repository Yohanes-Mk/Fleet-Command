using System.Collections.Generic;
using FleetCommand.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetCommand.UI
{
    /// <summary>
    /// UI controller that shows and hides the ship build panel,
    /// refreshes button interactability based on ShipBuildManager state,
    /// and delegates build requests to ShipBuildManager on button press.
    /// Attach to the GameMapUI GameObject.
    /// </summary>
    public class BuildPanelController : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the build panel controller.
        /// </summary>
        public static BuildPanelController Instance { get; private set; }

        [SerializeField] private GameObject buildPanel;
        [SerializeField] private TextMeshProUGUI queueText;
        [SerializeField] private Button frigateButton;
        [SerializeField] private Button destroyerButton;
        [SerializeField] private Button explorerButton;
        [SerializeField] private ShipDefinition frigateDefinition;
        [SerializeField] private ShipDefinition destroyerDefinition;
        [SerializeField] private ShipDefinition explorerDefinition;

        private Vector2Int currentPlanetPos;
        private GalacticMapUI galacticMapUI;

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
            galacticMapUI = FindObjectOfType<GalacticMapUI>();

            if (galacticMapUI == null)
                Debug.LogWarning("BuildPanelController.Start: GalacticMapUI not found in scene — resource bar will not refresh after builds.", this);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Opens the build panel and populates it for the planet at the given position.
        /// </summary>
        public void ShowForPlanet(Vector2Int pos)
        {
            currentPlanetPos = pos;
            buildPanel.SetActive(true);
            RefreshUI();
        }

        /// <summary>
        /// Hides the build panel.
        /// </summary>
        public void Hide()
        {
            buildPanel?.SetActive(false);
        }

        /// <summary>
        /// Starts construction of the Frigate at the current planet.
        /// Bound to FrigateButton.onClick.
        /// </summary>
        public void BuildFrigate()
        {
            BuildShip(frigateDefinition);
        }

        /// <summary>
        /// Starts construction of the Destroyer at the current planet.
        /// Bound to DestroyerButton.onClick.
        /// </summary>
        public void BuildDestroyer()
        {
            BuildShip(destroyerDefinition);
        }

        /// <summary>
        /// Starts construction of the Explorer at the current planet.
        /// Bound to ExplorerButton.onClick.
        /// </summary>
        public void BuildExplorer()
        {
            BuildShip(explorerDefinition);
        }

        // ─── Helpers ─────────────────────────────────────────────────────────

        private void BuildShip(ShipDefinition def)
        {
            ShipBuildManager.Instance?.StartConstruction(def, currentPlanetPos, ShipTeam.Player);
            RefreshUI();
            galacticMapUI?.RefreshResources();
        }

        private void RefreshUI()
        {
            bool frigateOk   = EvaluateCanBuild(frigateDefinition,   "Frigate");
            bool destroyerOk = EvaluateCanBuild(destroyerDefinition, "Destroyer");
            bool explorerOk  = EvaluateCanBuild(explorerDefinition,  "Explorer");

            if (frigateButton != null)   frigateButton.interactable   = frigateOk;
            if (destroyerButton != null) destroyerButton.interactable = destroyerOk;
            if (explorerButton != null)  explorerButton.interactable  = explorerOk;

            List<ShipBuildManager.ConstructionProject> queue = ShipBuildManager.Instance?.GetQueueForPlanet(currentPlanetPos);

            if (queueText != null)
            {
                if (queue == null || queue.Count == 0)
                    queueText.text = "Queue empty";
                else
                    queueText.text = $"Building: {queue[0].shipDef.shipName} ({queue[0].turnsRemaining} turns left)";
            }
        }

        // Returns CanBuild result and logs the reason for false when it fails.
        private bool EvaluateCanBuild(ShipDefinition def, string shipLabel)
        {
            if (ShipBuildManager.Instance == null)
            {
                Debug.LogWarning($"BuildPanelController.RefreshUI [{shipLabel}]: ShipBuildManager.Instance is null.", this);
                return false;
            }

            bool result = ShipBuildManager.Instance.CanBuild(def, currentPlanetPos, ShipTeam.Player);

            if (!result)
            {
                string reason = DiagnoseCanBuild(def);
                Debug.Log($"BuildPanelController.RefreshUI [{shipLabel}] CanBuild=false at {currentPlanetPos}: {reason}", this);
            }
            else
            {
                Debug.Log($"BuildPanelController.RefreshUI [{shipLabel}] CanBuild=true at {currentPlanetPos}.", this);
            }

            return result;
        }

        // Walks the same guard sequence as ShipBuildManager.CanBuild and returns the first failing reason.
        private string DiagnoseCanBuild(ShipDefinition def)
        {
            if (def == null)
                return "ShipDefinition is null.";

            if (PlanetManager.Instance == null)
                return "PlanetManager.Instance is null.";

            Planet planet = PlanetManager.Instance.GetPlanet(currentPlanetPos);
            if (planet == null)
                return $"No planet found at position {currentPlanetPos}.";

            if (!planet.improvements.Contains("Shipyard_L1"))
                return $"Planet '{planet.planetName}' has no Shipyard_L1 (improvements: [{string.Join(", ", planet.improvements)}]).";

            if (planet.owner != PlanetOwner.Player)
                return $"Planet '{planet.planetName}' is owned by {planet.owner}, not Player.";

            if (ShipBuildManager.Instance.GetQueueForPlanet(currentPlanetPos).Count >= 1)
                return "Construction queue at this planet is already full (1 slot max).";

            if (ResourceManager.Instance == null)
                return "ResourceManager.Instance is null.";

            int metal   = ResourceManager.Instance.GetPlayerResource(ResourceType.Metal);
            int energy  = ResourceManager.Instance.GetPlayerResource(ResourceType.Energy);
            int exotics = ResourceManager.Instance.GetPlayerResource(ResourceType.Exotics);

            return $"Cannot afford — have M:{metal} E:{energy} X:{exotics}, need M:{def.metalCost} E:{def.energyCost} X:{def.exoticsCost}.";
        }
    }
}
