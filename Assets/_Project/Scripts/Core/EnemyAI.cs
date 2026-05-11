using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Singleton MonoBehaviour that drives the AI faction during the Execution phase.
    /// GalacticTurnManager calls RunEnemyTurn() after ProcessMovementOrders.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the enemy AI manager.
        /// </summary>
        public static EnemyAI Instance { get; private set; }

        /// <summary>
        /// The Frigate ShipDefinition used when the AI queues construction.
        /// Assign the Frigate.asset ScriptableObject in the Inspector.
        /// </summary>
        [SerializeField] private ShipDefinition frigateDefinition;

        private const int FrigateCostMetal  = 50;
        private const int FrigateCostEnergy = 20;

        private static readonly Vector2Int AIHomeworldPosition     = new Vector2Int(8, 8);
        private static readonly Vector2Int PlayerHomeworldPosition = new Vector2Int(1, 1);

        private const int MaxBuildsPerTurn = 1;
        private const int MaxMovesPerTurn  = 2;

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
        /// Executes the full AI turn: build, move, and claim planets.
        /// Called by GalacticTurnManager.EnterExecutionPhase after ProcessMovementOrders.
        /// </summary>
        public void RunEnemyTurn()
        {
            Debug.Log("EnemyAI: RunEnemyTurn started.");

            TryBuildShip();
            List<ShipInstance> movedShips = TryMoveShips();
            TryClaimPlanets(movedShips);

            Debug.Log("EnemyAI: RunEnemyTurn complete.");
        }

        // ─── Build logic ──────────────────────────────────────────────────────

        private void TryBuildShip()
        {
            if (frigateDefinition == null)
            {
                Debug.LogWarning("EnemyAI.TryBuildShip: frigateDefinition is not assigned — skipping build.", this);
                return;
            }

            if (ResourceManager.Instance == null)
            {
                Debug.LogWarning("EnemyAI.TryBuildShip: ResourceManager.Instance is null — skipping build.", this);
                return;
            }

            // Read AI stockpile directly from the public dictionary.
            ResourceManager.Instance.aiResources.TryGetValue(ResourceType.Metal,  out int metal);
            ResourceManager.Instance.aiResources.TryGetValue(ResourceType.Energy, out int energy);

            if (metal < FrigateCostMetal || energy < FrigateCostEnergy)
            {
                Debug.Log($"EnemyAI.TryBuildShip: insufficient resources (Metal={metal}/{FrigateCostMetal}, Energy={energy}/{FrigateCostEnergy}) — skipping build.");
                return;
            }

            if (PlanetManager.Instance == null)
            {
                Debug.LogWarning("EnemyAI.TryBuildShip: PlanetManager.Instance is null — skipping build.", this);
                return;
            }

            Planet homeworld = PlanetManager.Instance.GetPlanet(AIHomeworldPosition);
            if (homeworld == null)
            {
                Debug.LogWarning($"EnemyAI.TryBuildShip: no planet found at AI homeworld {AIHomeworldPosition} — skipping build.", this);
                return;
            }

            if (!homeworld.improvements.Contains("Shipyard_L1"))
            {
                Debug.Log("EnemyAI.TryBuildShip: AI homeworld has no Shipyard_L1 — skipping build.");
                return;
            }

            if (ShipBuildManager.Instance == null)
            {
                Debug.LogWarning("EnemyAI.TryBuildShip: ShipBuildManager.Instance is null — skipping build.", this);
                return;
            }

            bool queued = ShipBuildManager.Instance.StartConstruction(frigateDefinition, AIHomeworldPosition, ShipTeam.Enemy);
            if (queued)
            {
                // Deduct the cost from the AI stockpile directly, since ShipBuildManager.SpendResources
                // operates on the player stockpile only.
                ResourceManager.Instance.aiResources[ResourceType.Metal]  = metal  - FrigateCostMetal;
                ResourceManager.Instance.aiResources[ResourceType.Energy] = energy - FrigateCostEnergy;

                Debug.Log($"EnemyAI: queued Frigate construction at {AIHomeworldPosition}. Remaining AI resources — Metal={ResourceManager.Instance.aiResources[ResourceType.Metal]}, Energy={ResourceManager.Instance.aiResources[ResourceType.Energy]}.");
            }
            else
            {
                Debug.Log("EnemyAI.TryBuildShip: StartConstruction returned false — build slot may already be occupied.");
            }
        }

        // ─── Move logic ───────────────────────────────────────────────────────

        private List<ShipInstance> TryMoveShips()
        {
            List<ShipInstance> movedShips = new List<ShipInstance>();

            if (UnitManager.Instance == null)
            {
                Debug.LogWarning("EnemyAI.TryMoveShips: UnitManager.Instance is null — skipping move.", this);
                return movedShips;
            }

            List<ShipInstance> enemyShips = new List<ShipInstance>(UnitManager.Instance.enemyShips);
            if (enemyShips.Count == 0)
            {
                Debug.Log("EnemyAI.TryMoveShips: no enemy ships on the map.");
                return movedShips;
            }

            int moveCount = 0;

            foreach (ShipInstance ship in enemyShips)
            {
                if (ship == null) continue;
                if (moveCount >= MaxMovesPerTurn) break;

                Vector2Int target = FindNearestPlayerTarget(ship.gridPosition);
                if (target == ship.gridPosition) continue;

                Vector2Int nextHex = StepToward(ship.gridPosition, target);
                if (nextHex == ship.gridPosition) continue;

                MoveShipToHex(ship, nextHex);
                movedShips.Add(ship);
                moveCount++;

                Debug.Log($"EnemyAI: moved '{ship.customName}' from {ship.gridPosition} — ship is now at {nextHex} (target {target}).");
            }

            return movedShips;
        }

        /// <summary>
        /// Returns the grid position of the nearest player-owned planet,
        /// or the player homeworld if no player planets are found.
        /// </summary>
        private Vector2Int FindNearestPlayerTarget(Vector2Int from)
        {
            if (PlanetManager.Instance == null)
                return PlayerHomeworldPosition;

            List<Planet> playerPlanets = PlanetManager.Instance.GetPlayerPlanets();
            if (playerPlanets == null || playerPlanets.Count == 0)
                return PlayerHomeworldPosition;

            Vector2Int nearest = PlayerHomeworldPosition;
            int minDist = int.MaxValue;

            foreach (Planet planet in playerPlanets)
            {
                int dist = HexUtils.HexDistance(from, planet.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = planet.position;
                }
            }

            return nearest;
        }

        /// <summary>
        /// Returns the adjacent hex that is one step closer to <paramref name="target"/>
        /// using cube-coordinate rounding to stay on valid hex positions.
        /// </summary>
        private static Vector2Int StepToward(Vector2Int from, Vector2Int target)
        {
            // Convert odd-Q offset → cube coordinates.
            Vector3Int fromCube   = OffsetToCube(from);
            Vector3Int targetCube = OffsetToCube(target);

            // Move one unit in cube space toward the target along the dominant axis.
            int dx = Mathf.Clamp(targetCube.x - fromCube.x, -1, 1);
            int dy = Mathf.Clamp(targetCube.y - fromCube.y, -1, 1);
            int dz = Mathf.Clamp(targetCube.z - fromCube.z, -1, 1);

            // Cube coordinates must satisfy x+y+z=0; pick the two largest deltas.
            Vector3Int step = PickValidCubeStep(dx, dy, dz);

            return CubeToOffset(fromCube + step);
        }

        /// <summary>
        /// Selects a unit cube step (dx, dy, dz) that satisfies x+y+z=0 by zeroing
        /// the component whose delta is smallest in magnitude.
        /// </summary>
        private static Vector3Int PickValidCubeStep(int dx, int dy, int dz)
        {
            // Sum must be 0 for a valid cube move; drop the smallest contribution.
            if (dx + dy + dz == 0)
                return new Vector3Int(dx, dy, dz);

            int absDx = Mathf.Abs(dx);
            int absDy = Mathf.Abs(dy);
            int absDz = Mathf.Abs(dz);

            // Zero out the component with the smallest magnitude to restore x+y+z=0.
            if (absDx <= absDy && absDx <= absDz)
                return new Vector3Int(0, dy, dz);

            if (absDy <= absDx && absDy <= absDz)
                return new Vector3Int(dx, 0, dz);

            return new Vector3Int(dx, dy, 0);
        }

        private static Vector3Int OffsetToCube(Vector2Int offset)
        {
            int x = offset.x;
            int z = offset.y - (offset.x - (offset.x & 1)) / 2;
            int y = -x - z;
            return new Vector3Int(x, y, z);
        }

        private static Vector2Int CubeToOffset(Vector3Int cube)
        {
            int col = cube.x;
            int row = cube.z + (cube.x - (cube.x & 1)) / 2;
            return new Vector2Int(col, row);
        }

        /// <summary>
        /// Updates the ship's grid position and repositions its visual GameObject.
        /// </summary>
        private static void MoveShipToHex(ShipInstance ship, Vector2Int destination)
        {
            ship.gridPosition = destination;

            HexRenderer hexGrid = UnitManager.Instance.hexGrid;
            if (hexGrid == null || hexGrid.Grid == null)
            {
                Debug.LogWarning($"EnemyAI.MoveShipToHex: hexGrid not available — visual not updated for '{ship.customName}'.", UnitManager.Instance);
                return;
            }

            GameObject visual = UnitManager.Instance.GetShipVisual(ship.instanceID);
            if (visual == null)
            {
                Debug.LogWarning($"EnemyAI.MoveShipToHex: no visual found for ship '{ship.customName}'.", UnitManager.Instance);
                return;
            }

            visual.transform.position = hexGrid.Grid.GetWorldPosition(destination);
        }

        // ─── Claim logic ──────────────────────────────────────────────────────

        private static void TryClaimPlanets(List<ShipInstance> movedShips)
        {
            if (PlanetManager.Instance == null)
            {
                Debug.LogWarning("EnemyAI.TryClaimPlanets: PlanetManager.Instance is null — skipping claim.");
                return;
            }

            foreach (ShipInstance ship in movedShips)
            {
                if (ship == null) continue;

                Planet planet = PlanetManager.Instance.GetPlanet(ship.gridPosition);
                if (planet == null) continue;

                if (planet.owner == PlanetOwner.Neutral || planet.owner == PlanetOwner.Player)
                {
                    PlanetManager.Instance.ClaimPlanet(ship.gridPosition, PlanetOwner.AI);
                    Debug.Log($"EnemyAI: claimed planet '{planet.planetName}' at {ship.gridPosition} for AI.");
                }
            }
        }
    }
}
