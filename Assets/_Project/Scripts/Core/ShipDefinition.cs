using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    public enum ShipType
    {
        Frigate,      // 0
        Destroyer,    // 1
        Battleship,   // 2
        Carrier,      // 3
        Dreadnaught,  // 4
        Explorer,     // 5
        ColonyShip    // 6
    }

    /// <summary>
    /// Defines the data and baseline stats for a ship archetype.
    /// </summary>
    [CreateAssetMenu(menuName = "Fleet Command/Ship Definition")]
    public class ShipDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string shipName;
        public ShipType shipType;
        public Sprite icon;

        [Header("Stats")]
        public int baseHP = 100;
        public int baseShields = 50;
        public int speed = 2;
        public int fleetCapacityCost = 1;

        [Header("Sensor")]
        /// <summary>
        /// How many hexes away this ship can detect enemy units. 0 means no extended sensing.
        /// </summary>
        public int sensorRange = 0;

        [Header("Fleet Rules")]
        /// <summary>
        /// Maximum number of this ship type allowed in a single fleet. 0 means no limit.
        /// </summary>
        public int maxPerFleet = 0;

        /// <summary>
        /// When true this ship cannot engage in combat and is automatically lost if its
        /// fleet is defeated.
        /// </summary>
        public bool isNonCombat = false;

        [Header("Construction")]
        public int buildTurns = 2;
        public int metalCost = 0;
        public int energyCost = 0;
        public int exoticsCost = 0;

        [Header("Cards")]
        /// <summary>
        /// The initial card definitions this ship starts with.
        /// </summary>
        public List<CardDefinition> starterCards;
    }
}
