using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Provides utility methods for applying damage and updating ship damage-state thresholds.
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>
        /// Applies incoming damage to a ship, consuming shields first and then hull points.
        /// </summary>
        /// <param name="ship">The ship to damage.</param>
        /// <param name="damage">The amount of incoming damage.</param>
        public static void ApplyDamage(ShipInstance ship, int damage)
        {
            if (ship == null)
            {
                Debug.LogError("ApplyDamage failed: ship is null.");
                return;
            }

            int oldShields = ship.currentShields;
            int oldHP = ship.currentHP;

            int shieldDamage = Mathf.Min(damage, ship.currentShields);
            ship.currentShields -= shieldDamage;
            int remainingDamage = damage - shieldDamage;

            ship.currentHP -= remainingDamage;
            ship.currentHP = Mathf.Max(0, ship.currentHP);

            UpdateDamageState(ship);

            Debug.Log($"Applied {damage} damage to {ship.customName}: Shields {oldShields}→{ship.currentShields}, HP {oldHP}→{ship.currentHP}");
        }

        /// <summary>
        /// Adds shields to a ship up to its maximum shield capacity.
        /// </summary>
        /// <param name="target">The ship receiving shields.</param>
        /// <param name="amount">The number of shield points to add.</param>
        public static void AddShields(ShipInstance target, int amount)
        {
            if (target == null) { Debug.LogError("AddShields: target is null."); return; }
            target.currentShields = Mathf.Min(target.currentShields + amount, target.maxShields);
            Debug.Log($"AddShields: {target.customName} shields → {target.currentShields}/{target.maxShields}");
        }

        /// <summary>
        /// Restores hull points to a ship up to its maximum HP.
        /// </summary>
        /// <param name="target">The ship being healed.</param>
        /// <param name="amount">The number of HP to restore.</param>
        public static void HealHP(ShipInstance target, int amount)
        {
            if (target == null) { Debug.LogError("HealHP: target is null."); return; }
            int before = target.currentHP;
            target.currentHP = Mathf.Min(target.currentHP + amount, target.maxHP);
            UpdateDamageState(target);
            Debug.Log($"HealHP: {target.customName} HP {before} → {target.currentHP}/{target.maxHP}");
        }

        /// <summary>
        /// Dispatches a card effect to the appropriate handler based on its effect type.
        /// </summary>
        /// <param name="effect">The card effect to apply.</param>
        /// <param name="source">The ship that owns the card.</param>
        /// <param name="target">The target ship for the effect.</param>
        /// <param name="allAllies">All living allied ships (used for area effects).</param>
        /// <param name="allEnemies">All living enemy ships (used for area effects).</param>
        public static void ApplyCardEffect(CardEffect effect, ShipInstance source, ShipInstance target,
            List<ShipInstance> allAllies, List<ShipInstance> allEnemies)
        {
            if (effect == null) return;

            switch (effect.effectType)
            {
                case CardEffectType.DealDamage:
                    if (target != null) ApplyDamage(target, effect.value);
                    break;

                case CardEffectType.HealHP:
                    if (target != null) HealHP(target, effect.value);
                    break;

                case CardEffectType.AddShields:
                    if (target != null) AddShields(target, effect.value);
                    break;

                case CardEffectType.DrawCards:
                    if (DeckManager.Instance != null) DeckManager.Instance.DrawToHandSize();
                    break;

                case CardEffectType.DiscardCards:
                    if (DeckManager.Instance != null) DeckManager.Instance.DiscardRandomFromHand(effect.value);
                    break;

                case CardEffectType.ModifyDamage:
                case CardEffectType.ModifyDefense:
                case CardEffectType.ModifySpeed:
                    // Duration-based stat modifiers are tracked as ActiveEffects in CombatTurnManager.
                    // Instant application (duration == 0) is a no-op until a stat modifier system is added.
                    Debug.Log($"ApplyCardEffect: {effect.effectType} (value={effect.value}) registered — modifier system pending.");
                    break;

                default:
                    Debug.LogWarning($"ApplyCardEffect: unhandled effectType {effect.effectType}.");
                    break;
            }
        }

        /// <summary>
        /// Recalculates and updates the ship damage state from current hull percentage thresholds.
        /// </summary>
        /// <param name="ship">The ship whose damage state should be updated.</param>
        private static void UpdateDamageState(ShipInstance ship)
        {
            DamageState oldState = ship.damageState;
            float hpPercent = (float)ship.currentHP / ship.maxHP;

            if (hpPercent > 0.75f)
            {
                ship.damageState = DamageState.Operational;
            }
            else if (hpPercent > 0.50f)
            {
                ship.damageState = DamageState.ShieldFailure;
            }
            else if (hpPercent > 0.25f)
            {
                ship.damageState = DamageState.HullBreach;
            }
            else if (hpPercent > 0f)
            {
                ship.damageState = DamageState.WeaponsFailure;
            }
            else
            {
                ship.damageState = DamageState.EngineFailure;
            }

            if (oldState != ship.damageState && ship.damageState == DamageState.EngineFailure)
            {
                if (DeckManager.Instance != null)
                    DeckManager.Instance.DisableShipCards(ship);
            }

            if (oldState != ship.damageState)
            {
                Debug.Log($"{ship.customName} damage state: {oldState} → {ship.damageState}");
            }
        }
    }
}
