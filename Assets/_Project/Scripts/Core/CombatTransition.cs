using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Static handoff carrier between the galactic map and the Battle scene.
    /// All encounter state is stored in static fields so it survives the scene load
    /// without requiring DontDestroyOnLoad. The MonoBehaviour shell keeps the
    /// GameObject alive in the GameMap scene.
    /// </summary>
    public class CombatTransition : MonoBehaviour
    {
        /// <summary>
        /// The encounter data waiting to be consumed by BattleSceneSetup.
        /// Null when no battle transition is in progress.
        /// </summary>
        public static EncounterData PendingEncounter { get; private set; }

        /// <summary>
        /// Stores encounter data and loads the Battle scene.
        /// No-ops if a transition is already pending.
        /// </summary>
        /// <param name="playerShips">The player ships involved in the encounter.</param>
        /// <param name="enemyShips">The enemy ships involved in the encounter.</param>
        /// <param name="hexPosition">The galactic-map hex where the encounter occurs.</param>
        public static void TriggerCombat(List<ShipInstance> playerShips, List<ShipInstance> enemyShips, Vector2Int hexPosition)
        {
            if (PendingEncounter != null)
            {
                Debug.LogWarning("CombatTransition.TriggerCombat: a transition is already pending — ignoring new trigger.");
                return;
            }

            PendingEncounter = new EncounterData
            {
                hexPosition = hexPosition,
                playerShips = new List<ShipInstance>(playerShips),
                enemyShips  = new List<ShipInstance>(enemyShips)
            };

            if (SceneLoader.Instance == null)
            {
                Debug.LogError("CombatTransition.TriggerCombat: SceneLoader.Instance is null — cannot load Battle scene.");
                PendingEncounter = null;
                return;
            }

            Debug.Log($"CombatTransition: triggering combat at hex {hexPosition} — {playerShips.Count} player ship(s), {enemyShips.Count} enemy ship(s).");
            SceneLoader.Instance.LoadSceneAsync("Battle");
        }

        /// <summary>
        /// Called by VictoryConditionChecker after combat resolves.
        /// Removes the losing side's ships from UnitManager, then clears PendingEncounter.
        /// </summary>
        /// <param name="outcome">The result of the combat encounter.</param>
        public static void ReportOutcome(CombatOutcome outcome)
        {
            if (PendingEncounter == null)
            {
                Debug.LogWarning("CombatTransition.ReportOutcome: called with no PendingEncounter — ignoring.");
                return;
            }

            if (outcome == CombatOutcome.PlayerWins)
            {
                RemoveShipsFromMap(PendingEncounter.enemyShips);
            }
            else if (outcome == CombatOutcome.PlayerLoses)
            {
                RemoveShipsFromMap(PendingEncounter.playerShips);
            }

            Debug.Log($"CombatTransition: outcome '{outcome}' reported for hex {PendingEncounter.hexPosition}.");
            PendingEncounter = null;
        }

        /// <summary>
        /// Unregisters each ship in the list from UnitManager.
        /// </summary>
        /// <param name="ships">Ships to remove from the galactic map.</param>
        private static void RemoveShipsFromMap(List<ShipInstance> ships)
        {
            if (UnitManager.Instance == null)
            {
                Debug.LogError("CombatTransition.RemoveShipsFromMap: UnitManager.Instance is null.");
                return;
            }

            foreach (ShipInstance ship in ships)
            {
                UnitManager.Instance.UnregisterShip(ship);
            }
        }
    }
}
