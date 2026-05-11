using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// MonoBehaviour attached to each tech row; renders one TechnologyDefinition and exposes a Research button.
    /// </summary>
    public class TechRowUI : MonoBehaviour
    {
        [Header("Labels")]
        public TextMeshProUGUI nameLabel;
        public TextMeshProUGUI statusLabel;

        [Header("Button")]
        public Button researchButton;
        public TextMeshProUGUI researchButtonLabel;

        /// <summary>The technology this row represents, set by Initialize.</summary>
        public TechnologyDefinition Tech { get; private set; }

        private System.Action<TechnologyDefinition> _onResearch;

        /// <summary>
        /// Binds this row to a tech and wires the Research button callback.
        /// Called once by TechTreeUIController.BuildRows.
        /// </summary>
        public void Initialize(TechnologyDefinition tech, System.Action<TechnologyDefinition> onResearch)
        {
            if (tech == null)
            {
                Debug.LogError("TechRowUI.Initialize: tech is null.", this);
                return;
            }
            if (nameLabel == null)
            {
                Debug.LogError("TechRowUI.Initialize: nameLabel is not assigned.", this);
                return;
            }
            if (statusLabel == null)
            {
                Debug.LogError("TechRowUI.Initialize: statusLabel is not assigned.", this);
                return;
            }
            if (researchButton == null)
            {
                Debug.LogError("TechRowUI.Initialize: researchButton is not assigned.", this);
                return;
            }

            Tech = tech;
            _onResearch = onResearch;

            nameLabel.text = $"Tier {tech.tier} \u2014 {tech.techName}";
            researchButton.onClick.AddListener(OnResearchClicked);
        }

        /// <summary>
        /// Reads TechManager state and updates labels and button interactability.
        /// Called by TechTreeUIController.RefreshRows whenever the panel is open.
        /// </summary>
        public void Refresh(TechManager manager)
        {
            if (Tech == null || manager == null)
            {
                return;
            }

            if (manager.unlockedTechs.Contains(Tech))
            {
                statusLabel.text = "Unlocked";
                researchButton.interactable = false;
                return;
            }

            ResearchProject project = manager.activeResearch.Find(p => p.tech == Tech);
            if (project != null)
            {
                statusLabel.text = $"Researching... ({project.turnsRemaining} turns)";
                researchButton.interactable = false;
                return;
            }

            statusLabel.text = string.Empty;
            researchButton.interactable = manager.CanResearch(Tech);
        }

        private void OnResearchClicked()
        {
            _onResearch?.Invoke(Tech);
        }

        private void OnDestroy()
        {
            if (researchButton != null)
            {
                researchButton.onClick.RemoveAllListeners();
            }
        }
    }
}
