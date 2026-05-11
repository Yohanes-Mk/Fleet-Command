using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// ScriptableObject that defines the starting configuration for a new game.
    /// </summary>
    [CreateAssetMenu(menuName = "Fleet Command/Starting Condition")]
    public class StartingCondition : ScriptableObject
    {
        [Header("Identity")]
        public string conditionName;

        [Header("Starting Fleet")]
        public List<ShipDefinition> startingShips = new List<ShipDefinition>();

        [Header("Starting Resources")]
        public int startingMetal;
        public int startingEnergy;
        public int startingFood;
        public int startingExotics;
        public int startingCommerce;

        [Header("World Setup")]
        public List<string> homeworldImprovements = new List<string>();

        [Header("Research")]
        public TechTree bonusTree;
    }
}
