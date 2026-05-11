using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Represents the possible outcomes of a combat encounter.
    /// </summary>
    public enum CombatOutcome { None, PlayerWins, PlayerLoses }

    /// <summary>
    /// Evaluates battle victory and defeat conditions based on unit health state.
    /// </summary>
    public class VictoryConditionChecker : MonoBehaviour
    {
        /// <summary>
        /// Prevents duplicate victory/defeat handling once an outcome is resolved.
        /// </summary>
        private bool hasResolvedOutcome;

        /// <summary>
        /// Attempts to auto-wire this checker into the combat turn manager at startup.
        /// </summary>
        private void Awake()
        {
            CombatTurnManager combatTurnManager = CombatTurnManager.Instance;
            if (combatTurnManager != null)
            {
                combatTurnManager.victoryConditionChecker = this;
            }
            else
            {
                Debug.LogWarning("VictoryConditionChecker could not find CombatTurnManager.Instance.", this);
            }
        }

        /// <summary>
        /// Checks whether either side has been fully defeated and triggers the corresponding outcome flow.
        /// </summary>
        /// <returns>The combat outcome: PlayerWins, PlayerLoses, or None if battle continues.</returns>
        public CombatOutcome CheckVictoryConditions()
        {
            if (hasResolvedOutcome)
                return CombatOutcome.None;

            if (UnitManager.Instance == null)
            {
                Debug.LogWarning("VictoryConditionChecker could not find UnitManager.Instance.", this);
                return CombatOutcome.None;
            }

            List<ShipInstance> enemyShips  = UnitManager.Instance.enemyShips;
            List<ShipInstance> playerShips = UnitManager.Instance.playerShips;

            if (enemyShips == null || enemyShips.Count == 0 || playerShips == null || playerShips.Count == 0)
            {
                Debug.LogWarning("Victory condition check skipped because playerShips or enemyShips is empty.", this);
                return CombatOutcome.None;
            }

            bool allEnemiesDefeated  = AreAllShipsDefeated(enemyShips);
            bool allPlayersDefeated  = AreAllShipsDefeated(playerShips);

            if (allEnemiesDefeated)
            {
                hasResolvedOutcome = true;
                Debug.Log("Victory! All enemy ships defeated.", this);
                CombatTransition.ReportOutcome(CombatOutcome.PlayerWins);
                return CombatOutcome.PlayerWins;
            }
            else if (allPlayersDefeated)
            {
                hasResolvedOutcome = true;
                Debug.Log("Defeat! All player ships destroyed.", this);
                CombatTransition.ReportOutcome(CombatOutcome.PlayerLoses);
                return CombatOutcome.PlayerLoses;
            }

            return CombatOutcome.None;
        }

        /// <summary>
        /// Returns whether all ships in the provided list are null or have no remaining hull points.
        /// </summary>
        /// <param name="ships">The ship list to evaluate.</param>
        /// <returns>True when all entries are defeated; otherwise false.</returns>
        private bool AreAllShipsDefeated(List<ShipInstance> ships)
        {
            for (int i = 0; i < ships.Count; i++)
            {
                ShipInstance ship = ships[i];
                if (ship != null && ship.currentHP > 0)
                    return false;
            }

            return true;
        }
    }
}
