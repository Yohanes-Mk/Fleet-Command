using UnityEngine;
using UnityEngine.EventSystems;

namespace FleetCommand.Core
{
    /// <summary>
    /// Handles card click interactions and routes valid plays to the combat turn manager.
    /// </summary>
    public class CardUI : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>
        /// The runtime card data represented by this UI element.
        /// </summary>
        public CardInstance cardData;

        /// <summary>
        /// Validates the card play, moves it through DeckManager, resolves a target, and delegates effect logic to CombatTurnManager.
        /// </summary>
        public void OnCardClicked()
        {
            if (cardData == null || cardData.definition == null)
            {
                Debug.LogWarning("CardUI: cardData or definition is null.", this);
                return;
            }

            if (cardData.isDisabled)
            {
                Debug.Log($"CardUI: '{cardData.definition.cardName}' is disabled.", this);
                return;
            }

            if (CombatTurnManager.Instance == null)
            {
                Debug.LogError("CardUI: CombatTurnManager.Instance is null.", this);
                return;
            }

            if (!CombatTurnManager.Instance.CanPlayCard())
            {
                Debug.Log("CardUI: no card plays remaining this turn.", this);
                return;
            }

            if (DeckManager.Instance == null)
            {
                Debug.LogError("CardUI: DeckManager.Instance is null.", this);
                return;
            }

            bool played = DeckManager.Instance.PlayCard(cardData);
            if (!played) return;

            ShipInstance target = ResolveTarget();
            CombatTurnManager.Instance.ResolveCardEffects(cardData, target);
        }

        private ShipInstance ResolveTarget()
        {
            if (cardData?.definition?.effects == null || cardData.definition.effects.Length == 0)
                return null;

            // Use the first effect's target type to pick a default single target.
            // CombatTurnManager handles AllEnemies/AllAllies loops internally.
            TargetType firstTarget = cardData.definition.effects[0].target;

            switch (firstTarget)
            {
                case TargetType.Self:
                    return cardData.sourceShip;

                case TargetType.SingleEnemy:
                case TargetType.AllEnemies:
                    if (UnitManager.Instance == null) return null;
                    foreach (ShipInstance s in UnitManager.Instance.enemyShips)
                        if (s != null && s.currentHP > 0) return s;
                    return null;

                case TargetType.SingleAlly:
                case TargetType.AllAllies:
                case TargetType.Fleet:
                    if (UnitManager.Instance == null) return null;
                    foreach (ShipInstance s in UnitManager.Instance.playerShips)
                        if (s != null && s.currentHP > 0) return s;
                    return null;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Handles pointer click input by forwarding to card click logic.
        /// </summary>
        /// <param name="eventData">Pointer event data for the click.</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            OnCardClicked();
        }
    }
}
