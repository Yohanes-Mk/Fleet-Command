using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FleetCommand.Core
{
    /// <summary>
    /// The four research trees available for technology progression.
    /// </summary>
    public enum TechTree
    {
        Industry,
        Exploration,
        Military,
        Humanity
    }

    /// <summary>
    /// ScriptableObject that defines a single researchable technology node.
    /// </summary>
    [CreateAssetMenu(menuName = "Fleet Command/Technology")]
    public class TechnologyDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string techName;
        public TechTree tree;
        [Range(1, 8)] public int tier = 1;
        public Sprite icon;
        [TextArea(2, 4)] public string description;

        [Header("Research")]
        /// <summary>Default research duration in turns. Equals tier * 5.</summary>
        public int baseTurns;

        [Header("Unlocks")]
        /// <summary>Cards added to the player's collection when this technology completes.</summary>
        public List<CardDefinition> cardsToUnlock = new List<CardDefinition>();
        /// <summary>Ship types made available to build when this technology completes.</summary>
        public List<ShipDefinition> shipsToUnlock = new List<ShipDefinition>();

        [Header("Events")]
        /// <summary>Fired immediately when this technology finishes research.</summary>
        public UnityEvent OnUnlocked = new UnityEvent();

        private void OnValidate()
        {
            baseTurns = tier * 5;
        }
    }
}
