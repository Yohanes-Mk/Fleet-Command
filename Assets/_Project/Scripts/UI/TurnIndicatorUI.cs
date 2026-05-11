using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Updates a TMP label and controls HandPannel interactability based on whose turn it is.
    /// </summary>
    public class TurnIndicatorUI : MonoBehaviour
    {
        private static readonly Color PlayerTurnColor = new Color(0.2f, 0.9f, 0.2f, 1f);
        private static readonly Color EnemyTurnColor  = new Color(0.9f, 0.15f, 0.15f, 1f);

        [SerializeField] private TextMeshProUGUI turnText;
        [SerializeField] private CanvasGroup handCanvasGroup;

        private void OnEnable()
        {
            if (CombatTurnManager.Instance == null)
            {
                Debug.LogWarning("TurnIndicatorUI: CombatTurnManager.Instance is null — turn display will not function.", this);
                return;
            }

            CombatTurnManager.Instance.OnPlayerTurnStart.AddListener(ShowPlayerTurn);
            CombatTurnManager.Instance.OnEnemyTurnStart.AddListener(ShowEnemyTurn);
        }

        private void OnDisable()
        {
            if (CombatTurnManager.Instance == null)
                return;

            CombatTurnManager.Instance.OnPlayerTurnStart.RemoveListener(ShowPlayerTurn);
            CombatTurnManager.Instance.OnEnemyTurnStart.RemoveListener(ShowEnemyTurn);
        }

        private void ShowPlayerTurn()
        {
            if (turnText != null)
            {
                turnText.text  = "YOUR TURN";
                turnText.color = PlayerTurnColor;
            }

            if (handCanvasGroup != null)
            {
                handCanvasGroup.interactable    = true;
                handCanvasGroup.blocksRaycasts  = true;
            }
        }

        private void ShowEnemyTurn()
        {
            if (turnText != null)
            {
                turnText.text  = "ENEMY TURN";
                turnText.color = EnemyTurnColor;
            }

            if (handCanvasGroup != null)
            {
                handCanvasGroup.interactable   = false;
                handCanvasGroup.blocksRaycasts = false;
            }
        }
    }
}
