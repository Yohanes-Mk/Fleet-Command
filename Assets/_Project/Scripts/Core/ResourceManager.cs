using System;
using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Singleton MonoBehaviour that owns resource stockpiles for both factions,
    /// computes per-turn income from PlanetManager, and exposes spend/check helpers.
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the resource manager.
        /// </summary>
        public static ResourceManager Instance { get; private set; }

        /// <summary>
        /// The player's current resource stockpile.
        /// </summary>
        public Dictionary<ResourceType, int> playerResources = new Dictionary<ResourceType, int>();

        /// <summary>
        /// The AI's current resource stockpile.
        /// </summary>
        public Dictionary<ResourceType, int> aiResources = new Dictionary<ResourceType, int>();

        /// <summary>
        /// Fired whenever a player stockpile value changes: (type, newAmount).
        /// </summary>
        public event Action<ResourceType, int> OnResourceChanged;

        private static readonly Dictionary<ResourceType, int> StartingResources = new Dictionary<ResourceType, int>
        {
            { ResourceType.Metal,    200 },
            { ResourceType.Energy,   150 },
            { ResourceType.Food,     100 },
            { ResourceType.Exotics,   50 },
            { ResourceType.Commerce,  50 },
            { ResourceType.Special,    0 }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitialiseStockpiles();
        }

        private void InitialiseStockpiles()
        {
            playerResources.Clear();
            aiResources.Clear();

            foreach (KeyValuePair<ResourceType, int> entry in StartingResources)
            {
                playerResources[entry.Key] = entry.Value;
                aiResources[entry.Key] = entry.Value;
            }
        }

        /// <summary>
        /// Sums baseProduction across all planets owned by the given faction.
        /// </summary>
        /// <param name="owner">The faction whose income should be calculated.</param>
        /// <returns>A dictionary of resource totals; never null.</returns>
        public Dictionary<ResourceType, int> CalculateIncome(PlanetOwner owner)
        {
            Dictionary<ResourceType, int> income = new Dictionary<ResourceType, int>();

            if (PlanetManager.Instance == null)
            {
                Debug.LogError("ResourceManager.CalculateIncome: PlanetManager.Instance is null.", this);
                return income;
            }

            foreach (Planet planet in PlanetManager.Instance.planets)
            {
                if (planet.owner != owner)
                {
                    continue;
                }

                foreach (KeyValuePair<ResourceType, int> production in planet.baseProduction)
                {
                    if (income.TryGetValue(production.Key, out int current))
                    {
                        income[production.Key] = current + production.Value;
                    }
                    else
                    {
                        income[production.Key] = production.Value;
                    }
                }
            }

            return income;
        }

        /// <summary>
        /// Runs CalculateIncome for both factions, adds to stockpiles,
        /// and fires OnResourceChanged per player resource type changed.
        /// </summary>
        public void CollectIncome()
        {
            if (PlanetManager.Instance == null)
            {
                Debug.LogError("ResourceManager.CollectIncome: PlanetManager.Instance is null.", this);
                return;
            }

            Dictionary<ResourceType, int> playerIncome = CalculateIncome(PlanetOwner.Player);
            Dictionary<ResourceType, int> aiIncome = CalculateIncome(PlanetOwner.AI);

            foreach (KeyValuePair<ResourceType, int> entry in playerIncome)
            {
                if (!playerResources.TryGetValue(entry.Key, out int current))
                {
                    current = 0;
                }

                playerResources[entry.Key] = current + entry.Value;
                OnResourceChanged?.Invoke(entry.Key, playerResources[entry.Key]);
            }

            foreach (KeyValuePair<ResourceType, int> entry in aiIncome)
            {
                if (!aiResources.TryGetValue(entry.Key, out int current))
                {
                    current = 0;
                }

                aiResources[entry.Key] = current + entry.Value;
            }

            Debug.Log($"ResourceManager.CollectIncome complete. Player Metal={GetPlayerResource(ResourceType.Metal)}, Energy={GetPlayerResource(ResourceType.Energy)}, Food={GetPlayerResource(ResourceType.Food)}.", this);
        }

        /// <summary>
        /// Returns true if playerResources satisfies every entry in cost.
        /// </summary>
        /// <param name="cost">The resource amounts required.</param>
        public bool CanAfford(Dictionary<ResourceType, int> cost)
        {
            if (cost == null)
            {
                return true;
            }

            foreach (KeyValuePair<ResourceType, int> entry in cost)
            {
                playerResources.TryGetValue(entry.Key, out int available);
                if (available < entry.Value)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Deducts cost from playerResources and fires OnResourceChanged per type changed.
        /// Returns false and makes no changes if CanAfford(cost) is false.
        /// </summary>
        /// <param name="cost">The resource amounts to deduct.</param>
        /// <returns>True if the spend succeeded; false if the player cannot afford the cost.</returns>
        public bool SpendResources(Dictionary<ResourceType, int> cost)
        {
            if (cost == null)
            {
                return true;
            }

            if (!CanAfford(cost))
            {
                foreach (KeyValuePair<ResourceType, int> entry in cost)
                {
                    playerResources.TryGetValue(entry.Key, out int available);
                    int shortfall = entry.Value - available;
                    if (shortfall > 0)
                    {
                        Debug.LogWarning($"ResourceManager.SpendResources: insufficient {entry.Key} — need {entry.Value}, have {available} (shortfall {shortfall}).", this);
                    }
                }

                return false;
            }

            foreach (KeyValuePair<ResourceType, int> entry in cost)
            {
                playerResources.TryGetValue(entry.Key, out int current);
                playerResources[entry.Key] = current - entry.Value;
                OnResourceChanged?.Invoke(entry.Key, playerResources[entry.Key]);
            }

            return true;
        }

        /// <summary>
        /// Returns the player's current stockpile for a single resource type.
        /// </summary>
        /// <param name="type">The resource type to query.</param>
        public int GetPlayerResource(ResourceType type)
        {
            playerResources.TryGetValue(type, out int amount);
            return amount;
        }
    }
}
