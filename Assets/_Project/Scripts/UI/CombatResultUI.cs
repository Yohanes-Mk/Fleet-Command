using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Full-screen overlay controller for Victory/Defeat. Subscribes to CombatTurnManager.OnCombatEnd
    /// and reads UnitManager state to determine the outcome.
    /// </summary>
    public class CombatResultUI : MonoBehaviour
    {
        private static readonly Color VictoryColor = new Color(1f, 0.84f, 0f, 1f);
        private static readonly Color DefeatColor  = new Color(0.9f, 0.1f, 0.1f, 1f);

        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private Button returnButton;
        [SerializeField] private VictoryConditionChecker victoryChecker;

        private void Start()
        {
            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (returnButton != null)
                returnButton.onClick.AddListener(OnReturnClicked);

            if (CombatTurnManager.Instance != null)
                CombatTurnManager.Instance.OnCombatEnd.AddListener(OnCombatResolved);
            else
                Debug.LogWarning("CombatResultUI: CombatTurnManager.Instance is null — result panel will not trigger.", this);
        }

        private void OnDestroy()
        {
            if (CombatTurnManager.Instance != null)
                CombatTurnManager.Instance.OnCombatEnd.RemoveListener(OnCombatResolved);
        }

        /// <summary>
        /// Displays the victory overlay.
        /// </summary>
        public void ShowVictory()
        {
            if (resultPanel != null) resultPanel.SetActive(true);
            if (resultText  != null)
            {
                resultText.text  = "VICTORY!";
                resultText.color = VictoryColor;
            }
        }

        /// <summary>
        /// Displays the defeat overlay.
        /// </summary>
        public void ShowDefeat()
        {
            if (resultPanel != null) resultPanel.SetActive(true);
            if (resultText  != null)
            {
                resultText.text  = "DEFEAT";
                resultText.color = DefeatColor;
            }
        }

        private void OnCombatResolved()
        {
            CheckAndShow();
        }

        private void CheckAndShow()
        {
            if (UnitManager.Instance == null)
            {
                Debug.LogWarning("CombatResultUI: UnitManager.Instance is null — cannot determine combat outcome.", this);
                return;
            }

            bool allEnemiesDefeated = AreAllDefeated(UnitManager.Instance.enemyShips);
            if (allEnemiesDefeated)
                ShowVictory();
            else
                ShowDefeat();
        }

        private static bool AreAllDefeated(System.Collections.Generic.List<ShipInstance> ships)
        {
            if (ships == null || ships.Count == 0)
                return true;

            foreach (ShipInstance ship in ships)
                if (ship != null && ship.currentHP > 0)
                    return false;

            return true;
        }

        private void OnReturnClicked()
        {
            SceneLoader.Instance?.LoadSceneAsync("GameMap");
        }
    }
}
