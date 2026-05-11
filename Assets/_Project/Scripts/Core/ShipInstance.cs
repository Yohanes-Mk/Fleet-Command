using System;
using UnityEngine;

namespace FleetCommand.Core
{
    public enum DamageState
    {
        Operational,
        ShieldFailure,
        HullBreach,
        WeaponsFailure,
        EngineFailure
    }

    /// <summary>
    /// Represents a runtime/save-data instance of a ship derived from a ShipDefinition.
    /// </summary>
    [System.Serializable]
    public class ShipInstance
    {
        public string instanceID;
        public ShipDefinition definition;
        public string customName;
        public int currentHP;
        public int maxHP;
        public int currentShields;
        public int maxShields;
        public int level = 1;
        public Vector2Int gridPosition;
        /// <summary>
        /// Team this ship belongs to.
        /// </summary>
        public ShipTeam team = ShipTeam.Player;
        /// <summary>
        /// Tracks the ship's current damage condition.
        /// </summary>
        public DamageState damageState = DamageState.Operational;

        /// <summary>
        /// Creates a ship instance from a definition and starting grid position.
        /// </summary>
        /// <param name="def">The ship definition used to initialize stats.</param>
        /// <param name="startPosition">The starting grid coordinates for the ship.</param>
        public ShipInstance(ShipDefinition def, Vector2Int startPosition)
        {
            instanceID = Guid.NewGuid().ToString();
            definition = def;
            maxHP = def.baseHP;
            currentHP = maxHP;
            maxShields = def.baseShields;
            currentShields = maxShields;
            gridPosition = startPosition;
            customName = def.shipName;
        }
    }
}
