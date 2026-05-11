using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Identifies the type of resource a planet can produce.
    /// </summary>
    public enum ResourceType
    {
        Metal,
        Exotics,
        Food,
        Energy,
        Commerce,
        Special
    }

    /// <summary>
    /// Identifies which faction owns a planet.
    /// </summary>
    public enum PlanetOwner
    {
        Neutral,
        Player,
        AI
    }

    /// <summary>
    /// Pure data class holding all per-planet runtime state.
    /// </summary>
    [System.Serializable]
    public class Planet
    {
        public string planetName;
        public Vector2Int position;
        public PlanetOwner owner = PlanetOwner.Neutral;
        public Dictionary<ResourceType, int> baseProduction = new Dictionary<ResourceType, int>();
        public bool hasSpecialResource = false;
        public string specialResourceType;
        public List<string> improvements = new List<string>();
        public bool hasOutpost = false;
        public PlanetOwner outpostOwner;
    }
}
