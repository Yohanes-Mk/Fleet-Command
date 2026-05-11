using System;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Represents a runtime instance of a card and its transient state.
    /// </summary>
    [System.Serializable]
    public class CardInstance
    {
        public string instanceID;
        public CardDefinition definition;
        public ShipInstance sourceShip;
        public bool isDisabled;

        /// <summary>
        /// Creates a runtime card instance from a definition and optional source ship.
        /// </summary>
        /// <param name="def">The card definition used by this instance.</param>
        /// <param name="source">The source ship for this card, or null for fleet-level cards.</param>
        public CardInstance(CardDefinition def, ShipInstance source = null)
        {
            instanceID = Guid.NewGuid().ToString();
            definition = def;
            sourceShip = source;
            isDisabled = false;
        }
    }
}
