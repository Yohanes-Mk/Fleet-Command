using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FleetCommand.Core
{
    /// <summary>
    /// Singleton MonoBehaviour that owns the ship construction queue.
    /// Validates build requests, spends resources, ticks projects each Resolution phase,
    /// and spawns finished ships via UnitManager.
    /// </summary>
    public class ShipBuildManager : MonoBehaviour
    {
        /// <summary>
        /// Represents a single in-progress ship construction project.
        /// </summary>
        [System.Serializable]
        public class ConstructionProject
        {
            public ShipDefinition shipDef;
            public Vector2Int planetPosition;
            public int turnsRemaining;
            public ShipTeam team;
        }

        /// <summary>
        /// Gets the singleton instance of the ship build manager.
        /// </summary>
        public static ShipBuildManager Instance { get; private set; }

        [SerializeField] private List<ConstructionProject> constructionQueue = new List<ConstructionProject>();

        /// <summary>
        /// Fired when a ship finishes construction and is spawned into the world.
        /// </summary>
        public UnityEvent<ShipInstance> OnShipBuilt = new UnityEvent<ShipInstance>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Returns true if the given ship can be queued for construction at the specified planet position.
        /// Checks for a Shipyard_L1 improvement, planet ownership, queue capacity, and resource availability.
        /// </summary>
        public bool CanBuild(ShipDefinition ship, Vector2Int planetPos, ShipTeam team)
        {
            if (ship == null)
                return false;

            if (PlanetManager.Instance == null)
            {
                Debug.LogError("ShipBuildManager.CanBuild: PlanetManager.Instance is null.", this);
                return false;
            }

            Planet planet = PlanetManager.Instance.GetPlanet(planetPos);
            if (planet == null)
                return false;

            if (!planet.improvements.Contains("Shipyard_L1"))
                return false;

            if (team == ShipTeam.Player && planet.owner != PlanetOwner.Player)
                return false;

            if (team == ShipTeam.Enemy && planet.owner != PlanetOwner.AI)
                return false;

            if (GetQueueForPlanet(planetPos).Count >= 1)
                return false;

            if (ResourceManager.Instance == null)
            {
                Debug.LogError("ShipBuildManager.CanBuild: ResourceManager.Instance is null.", this);
                return false;
            }

            Dictionary<ResourceType, int> cost = BuildCostDictionary(ship);
            if (!ResourceManager.Instance.CanAfford(cost))
                return false;

            return true;
        }

        /// <summary>
        /// Attempts to start construction of a ship at the given planet position.
        /// Spends resources and enqueues a ConstructionProject if all checks pass.
        /// Returns true on success.
        /// </summary>
        public bool StartConstruction(ShipDefinition ship, Vector2Int planetPos, ShipTeam team)
        {
            if (!CanBuild(ship, planetPos, team))
                return false;

            Dictionary<ResourceType, int> cost = BuildCostDictionary(ship);
            ResourceManager.Instance.SpendResources(cost);

            ConstructionProject project = new ConstructionProject
            {
                shipDef = ship,
                planetPosition = planetPos,
                turnsRemaining = ship.buildTurns,
                team = team
            };

            constructionQueue.Add(project);
            Debug.Log($"ShipBuildManager: Construction started — {ship.shipName} at {planetPos} ({ship.buildTurns} turns remaining).", this);
            return true;
        }

        /// <summary>
        /// Ticks all in-progress construction projects by one turn.
        /// Spawns ships that have completed construction and fires OnShipBuilt for each.
        /// Called by GalacticTurnManager during the Resolution phase.
        /// </summary>
        public void ProcessConstruction()
        {
            if (UnitManager.Instance == null)
            {
                Debug.LogError("ShipBuildManager.ProcessConstruction: UnitManager.Instance is null — cannot spawn ships.", this);
                return;
            }

            for (int i = constructionQueue.Count - 1; i >= 0; i--)
            {
                ConstructionProject project = constructionQueue[i];
                project.turnsRemaining--;

                if (project.turnsRemaining <= 0)
                {
                    ShipInstance built = UnitManager.Instance.SpawnShip(project.shipDef, project.planetPosition, project.team);
                    constructionQueue.RemoveAt(i);
                    OnShipBuilt?.Invoke(built);
                    Debug.Log($"Ship built: {project.shipDef.shipName} at {project.planetPosition}.", this);
                }
            }
        }

        /// <summary>
        /// Returns all active construction projects at the given planet position.
        /// </summary>
        public List<ConstructionProject> GetQueueForPlanet(Vector2Int pos)
        {
            return constructionQueue.FindAll(p => p.planetPosition == pos);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        private Dictionary<ResourceType, int> BuildCostDictionary(ShipDefinition ship)
        {
            Dictionary<ResourceType, int> cost = new Dictionary<ResourceType, int>();

            if (ship.metalCost > 0)
                cost[ResourceType.Metal] = ship.metalCost;

            if (ship.energyCost > 0)
                cost[ResourceType.Energy] = ship.energyCost;

            if (ship.exoticsCost > 0)
                cost[ResourceType.Exotics] = ship.exoticsCost;

            return cost;
        }
    }
}
