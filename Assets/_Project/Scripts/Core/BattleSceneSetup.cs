using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FleetCommand.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// Assigns the battle scene hex grid reference to the unit manager after scene load,
    /// spawns the player ship, then starts combat once all spawners have registered their ships.
    /// </summary>
    public class BattleSceneSetup : MonoBehaviour
    {
        /// <summary>
        /// Fired after the battle scene grid is assigned and enemy spawners have been notified.
        /// Listeners (e.g. TestEnemySpawner) must complete their spawns synchronously inside this event.
        /// </summary>
        public static event System.Action OnBattleSceneReady;

        /// <summary>
        /// The battle hex grid renderer to assign to the unit manager.
        /// </summary>
        public HexRenderer battleHexGrid;

        /// <summary>
        /// The ship definition to spawn for the player at the start of each battle.
        /// </summary>
        public ShipDefinition playerShipDefinition;

        /// <summary>
        /// The hex grid position at which the player ship spawns.
        /// </summary>
        public Vector2Int playerSpawnPosition = new Vector2Int(4, 4);

        private void Start()
        {
            StartCoroutine(SetupBattleScene());
        }

        /// <summary>
        /// Waits one frame, assigns the hex grid, spawns the player ship, notifies all listeners,
        /// then starts combat with the ship lists collected from UnitManager.
        /// </summary>
        private IEnumerator SetupBattleScene()
        {
            if (UnitManager.Instance != null)
            {
                UnitManager.Instance.ClearAllShips();
                Debug.Log("BattleSceneSetup: UnitManager ships cleared.", this);
            }

            yield return null;

            if (battleHexGrid == null)
            {
                Debug.LogError("BattleSceneSetup requires battleHexGrid to be assigned.", this);
                yield break;
            }

            if (UnitManager.Instance == null)
            {
                Debug.LogError("BattleSceneSetup could not find UnitManager.Instance.", this);
                yield break;
            }

            UnitManager.Instance.hexGrid = battleHexGrid;
            Debug.Log("BattleSceneSetup: hex grid assigned to UnitManager.", this);

            // Spawn ships from encounter data when available, or fall back to hardcoded definition.
            if (CombatTransition.PendingEncounter != null)
            {
                SpawnEncounterShips(CombatTransition.PendingEncounter);
            }
            else
            {
                // Fallback: hardcoded single player ship for standalone battle testing.
                if (playerShipDefinition != null)
                {
                    ShipInstance playerShip = UnitManager.Instance.SpawnShip(playerShipDefinition, playerSpawnPosition, ShipTeam.Player);
                    if (playerShip != null)
                        Debug.Log($"BattleSceneSetup: spawned player ship '{playerShip.customName}' (fallback).", this);
                    else
                        Debug.LogError("BattleSceneSetup: SpawnShip returned null for fallback player ship.", this);
                }
                else
                {
                    Debug.LogWarning("BattleSceneSetup: playerShipDefinition not assigned — no player ship spawned.", this);
                }
            }

            // Notify other spawners (e.g. TestEnemySpawner). They must register ships synchronously.
            OnBattleSceneReady?.Invoke();

            // Both player and enemy ships are now registered in UnitManager — start combat.
            if (CombatTurnManager.Instance == null)
            {
                Debug.LogError("BattleSceneSetup could not find CombatTurnManager.Instance.", this);
                yield break;
            }

            CombatTurnManager.Instance.StartCombat(
                UnitManager.Instance.playerShips,
                UnitManager.Instance.enemyShips);

            if (CombatHUD.Instance != null)
                CombatHUD.Instance.InitializeHUD(UnitManager.Instance.playerShips, UnitManager.Instance.enemyShips);
            else
                Debug.LogWarning("BattleSceneSetup: CombatHUD.Instance is null — fleet status will not display.", this);

            Debug.Log($"BattleSceneSetup: combat started — {UnitManager.Instance.playerShips.Count} player ship(s), {UnitManager.Instance.enemyShips.Count} enemy ship(s).", this);
        }
        private void SpawnEncounterShips(EncounterData encounter)
        {
            Vector2Int[] playerSlots = { new Vector2Int(2, 4), new Vector2Int(2, 5), new Vector2Int(2, 6), new Vector2Int(1, 4), new Vector2Int(1, 5) };
            Vector2Int[] enemySlots  = { new Vector2Int(6, 4), new Vector2Int(6, 5), new Vector2Int(6, 6), new Vector2Int(7, 4), new Vector2Int(7, 5) };

            for (int i = 0; i < encounter.playerShips.Count && i < playerSlots.Length; i++)
            {
                ShipInstance src = encounter.playerShips[i];
                if (src?.definition == null) continue;
                ShipInstance spawned = UnitManager.Instance.SpawnShip(src.definition, playerSlots[i], ShipTeam.Player);
                if (spawned != null)
                {
                    spawned.currentHP      = src.currentHP;
                    spawned.currentShields = src.currentShields;
                    spawned.customName     = src.customName;
                    Debug.Log($"BattleSceneSetup: spawned player ship '{spawned.customName}' from encounter.", this);
                }
            }

            for (int i = 0; i < encounter.enemyShips.Count && i < enemySlots.Length; i++)
            {
                ShipInstance src = encounter.enemyShips[i];
                if (src?.definition == null) continue;
                ShipInstance spawned = UnitManager.Instance.SpawnShip(src.definition, enemySlots[i], ShipTeam.Enemy);
                if (spawned != null)
                {
                    spawned.currentHP      = src.currentHP;
                    spawned.currentShields = src.currentShields;
                    spawned.customName     = src.customName;
                    Debug.Log($"BattleSceneSetup: spawned enemy ship '{spawned.customName}' from encounter.", this);
                }
            }
        }
    }
}
