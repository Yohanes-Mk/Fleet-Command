using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Spawns a test player ship and a test enemy ship at startup for quick runtime validation.
    /// Moving the player ship onto the enemy ship's hex will trigger a combat encounter.
    /// </summary>
    public class TestShipSpawner : MonoBehaviour
    {
        /// <summary>
        /// The ship definition used for both the player and enemy test spawns.
        /// </summary>
        public ShipDefinition shipToSpawn;

        /// <summary>
        /// The grid position where the test player ship should be spawned.
        /// </summary>
        public Vector2Int spawnPosition = new Vector2Int(5, 5);

        private const int EnemySpawnX = 7;
        private const int EnemySpawnY = 7;

        private void Start()
        {
            if (UnitManager.Instance == null)
            {
                Debug.LogError("TestShipSpawner could not find UnitManager.Instance.", this);
                return;
            }

            ShipInstance spawnedShip = UnitManager.Instance.SpawnShip(shipToSpawn, spawnPosition);
            if (spawnedShip != null)
            {
                Debug.Log($"Spawned ship '{spawnedShip.customName}' at ({spawnPosition.x}, {spawnPosition.y}).", this);
            }

            ShipInstance enemyShip = UnitManager.Instance.SpawnShip(shipToSpawn, new Vector2Int(EnemySpawnX, EnemySpawnY), ShipTeam.Enemy);
            if (enemyShip != null)
            {
                Debug.Log($"Spawned enemy ship '{enemyShip.customName}' at ({EnemySpawnX}, {EnemySpawnY}).", this);
            }
        }
    }
}
