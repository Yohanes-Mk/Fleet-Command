using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Spawns a temporary enemy ship at startup for combat testing.
    /// </summary>
    public class TestEnemySpawner : MonoBehaviour
    {
        /// <summary>
        /// The enemy ship definition to spawn at startup.
        /// </summary>
        public ShipDefinition enemyShipDefinition;

        /// <summary>
        /// The grid position where the enemy ship should spawn.
        /// </summary>
        public Vector2Int spawnPosition = new Vector2Int(5, 5);

        private void Start()
        {
            BattleSceneSetup.OnBattleSceneReady += SpawnEnemy;
        }

        /// <summary>
        /// Spawns the test enemy ship after the battle scene setup signals readiness.
        /// No-ops when encounter data is present — ships are spawned by BattleSceneSetup.
        /// </summary>
        private void SpawnEnemy()
        {
            if (CombatTransition.PendingEncounter != null)
            {
                Debug.Log("TestEnemySpawner: encounter data present — skipping hardcoded spawn.", this);
                return;
            }

            if (UnitManager.Instance == null)
            {
                Debug.LogError("TestEnemySpawner could not find UnitManager.Instance.", this);
                return;
            }

            if (enemyShipDefinition == null)
            {
                Debug.LogError("TestEnemySpawner requires an enemyShipDefinition assignment.", this);
                return;
            }

            ShipInstance spawnedShip = UnitManager.Instance.SpawnShip(enemyShipDefinition, spawnPosition, ShipTeam.Enemy);
            if (spawnedShip == null)
            {
                Debug.LogError("TestEnemySpawner failed to spawn enemy ship.", this);
                return;
            }

            spawnedShip.customName = "Enemy Frigate";
            Debug.Log($"Enemy ship team lists - enemies: {UnitManager.Instance.enemyShips.Count}, players: {UnitManager.Instance.playerShips.Count}");
            Debug.Log($"Spawned enemy ship at {spawnPosition}", this);
        }

        private void OnDestroy()
        {
            BattleSceneSetup.OnBattleSceneReady -= SpawnEnemy;
        }
    }
}
