using TMPro;
using UnityEngine;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Subscribes to DeckManager.OnCardPlayed and updates a counter label showing cards played this turn.
    /// Uses combatTurn change detection as the primary reset mechanism so the counter resets correctly
    /// regardless of event subscription timing relative to CombatTurnManager (which is DontDestroyOnLoad).
    /// </summary>
    public class CardsPlayedUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI counterText;

        private int playsThisTurn;
        private int lastKnownTurn;

        private void Start()
        {
            lastKnownTurn = CombatTurnManager.Instance?.combatTurn ?? 1;
            playsThisTurn = 0;
            RefreshLabel();
        }

        private void OnEnable()
        {
            if (DeckManager.Instance != null)
                DeckManager.Instance.OnCardPlayed.AddListener(OnCardPlayed);

            if (CombatTurnManager.Instance != null)
                CombatTurnManager.Instance.OnPlayerTurnStart.AddListener(OnPlayerTurnStart);

            playsThisTurn = 0;
            RefreshLabel();
        }

        private void OnDisable()
        {
            if (DeckManager.Instance != null)
                DeckManager.Instance.OnCardPlayed.RemoveListener(OnCardPlayed);

            if (CombatTurnManager.Instance != null)
                CombatTurnManager.Instance.OnPlayerTurnStart.RemoveListener(OnPlayerTurnStart);
        }

        private void OnCardPlayed(CardInstance card)
        {
            bool isPlayerTurn = CombatTurnManager.Instance != null && CombatTurnManager.Instance.isPlayerTurn;

            // Auto-reset when a new combat turn begins, regardless of event subscription timing.
            if (CombatTurnManager.Instance != null && CombatTurnManager.Instance.combatTurn != lastKnownTurn)
            {
                playsThisTurn  = 0;
                lastKnownTurn  = CombatTurnManager.Instance.combatTurn;
            }

            Debug.Log($"CardsPlayedUI.OnCardPlayed: isPlayerTurn={isPlayerTurn}, playsThisTurn={playsThisTurn}");

            if (!isPlayerTurn)
                return;

            playsThisTurn++;
            RefreshLabel();
        }

        private void OnPlayerTurnStart()
        {
            playsThisTurn = 0;
            if (CombatTurnManager.Instance != null)
                lastKnownTurn = CombatTurnManager.Instance.combatTurn;
            Debug.Log("CardsPlayedUI: Player turn started, reset counter");
            RefreshLabel();
        }

        private void RefreshLabel()
        {
            if (counterText == null)
                return;

            int cap = DeckManager.Instance != null ? DeckManager.Instance.maxPlaysPerTurn : 0;
            counterText.text = $"Cards: {playsThisTurn}/{cap}";
        }
    }
}
