using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Defines the effect category a card can apply.
    /// </summary>
    public enum CardEffectType
    {
        DealDamage,
        HealHP,
        AddShields,
        DrawCards,
        DiscardCards,
        ModifyDamage,
        ModifyDefense,
        ModifySpeed
    }

    /// <summary>
    /// Defines valid targeting scopes for a card effect.
    /// </summary>
    public enum TargetType
    {
        Self,
        SingleEnemy,
        AllEnemies,
        SingleAlly,
        AllAllies,
        Fleet
    }

    /// <summary>
    /// Represents a single effect entry on a card definition.
    /// </summary>
    [System.Serializable]
    public class CardEffect
    {
        public CardEffectType effectType;
        public int value;
        public TargetType target;

        /// <summary>
        /// Number of turns this effect lasts. 0 = instant.
        /// </summary>
        public int duration;
    }
}
