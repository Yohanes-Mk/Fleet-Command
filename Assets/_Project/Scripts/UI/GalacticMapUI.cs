using System.Collections;
using FleetCommand.Core;
using TMPro;
using UnityEngine;

namespace FleetCommand.UI
{
    /// <summary>
    /// Manages all galactic map HUD elements: turn counter and resource bar.
    /// Attach to the GameMapUI GameObject in the GameMap scene.
    /// </summary>
    public class GalacticMapUI : MonoBehaviour
    {
        [Header("Turn")]
        [SerializeField] private TextMeshProUGUI turnText;

        [Header("Resources")]
        [SerializeField] private TextMeshProUGUI metalText;
        [SerializeField] private TextMeshProUGUI energyText;
        [SerializeField] private TextMeshProUGUI foodText;
        [SerializeField] private TextMeshProUGUI exoticsText;

        private void Start()
        {
            StartCoroutine(InitializeAfterGameSetup());
        }

        private IEnumerator InitializeAfterGameSetup()
        {
            // Wait one frame so GameSetup has applied starting resources.
            yield return null;

            RefreshResources();
            RefreshTurn();

            if (GalacticTurnManager.Instance != null)
            {
                GalacticTurnManager.Instance.OnPlanningPhase.AddListener(OnNewPlanningPhase);
            }
            else
            {
                Debug.LogError("GalacticMapUI: GalacticTurnManager.Instance is null — turn/resource refresh will not auto-subscribe.", this);
            }
        }

        private void OnDestroy()
        {
            if (GalacticTurnManager.Instance != null)
            {
                GalacticTurnManager.Instance.OnPlanningPhase.RemoveListener(OnNewPlanningPhase);
            }
        }

        // ─── Event handler ────────────────────────────────────────────────────

        private void OnNewPlanningPhase()
        {
            RefreshResources();
            RefreshTurn();
        }

        // ─── Public refresh API ───────────────────────────────────────────────

        /// <summary>
        /// Reads current player stockpiles from ResourceManager and updates all resource labels.
        /// </summary>
        public void RefreshResources()
        {
            if (ResourceManager.Instance == null)
            {
                Debug.LogError("GalacticMapUI.RefreshResources: ResourceManager.Instance is null.", this);
                return;
            }

            SetText(metalText,   "Metal",   ResourceManager.Instance.GetPlayerResource(ResourceType.Metal));
            SetText(energyText,  "Energy",  ResourceManager.Instance.GetPlayerResource(ResourceType.Energy));
            SetText(foodText,    "Food",    ResourceManager.Instance.GetPlayerResource(ResourceType.Food));
            SetText(exoticsText, "Exotics", ResourceManager.Instance.GetPlayerResource(ResourceType.Exotics));
        }

        /// <summary>
        /// Reads currentTurn from GalacticTurnManager and updates the turn label.
        /// </summary>
        public void RefreshTurn()
        {
            if (GalacticTurnManager.Instance == null)
            {
                Debug.LogError("GalacticMapUI.RefreshTurn: GalacticTurnManager.Instance is null.", this);
                return;
            }

            if (turnText != null)
            {
                turnText.text = $"Turn {GalacticTurnManager.Instance.currentTurn}";
            }
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        private static void SetText(TextMeshProUGUI label, string resourceName, int amount)
        {
            if (label != null)
            {
                label.text = $"{resourceName}: {amount}";
            }
        }
    }
}
