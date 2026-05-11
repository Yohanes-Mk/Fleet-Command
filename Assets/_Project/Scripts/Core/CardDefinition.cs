using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Defines immutable card template data used to create runtime card instances.
    /// </summary>
    [CreateAssetMenu(menuName = "Fleet Command/Card Definition")]
    public class CardDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string cardName;
        public Sprite artwork;
        [TextArea(3, 5)] public string description;

        [Header("Effects")]
        public CardEffect[] effects;
        public bool oncePerEncounter = false;

        [Header("Upgrade")]
        /// <summary>
        /// When true this card is eligible for upgrade via the upgrade system.
        /// </summary>
        public bool canUpgrade = true;

        [Header("Fleet")]
        /// <summary>
        /// When true this card belongs to the fleet doctrine deck and is not tied to any ship type.
        /// </summary>
        public bool isFleetCard = false;
    }
}
