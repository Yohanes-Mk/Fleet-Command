using System.Collections.Generic;
using FleetCommand.UI;
using UnityEngine;
using UnityEngine.Events;

namespace FleetCommand.Core
{
    /// <summary>
    /// Defines the phases of a galactic strategic map turn.
    /// </summary>
    public enum GalacticPhase
    {
        Planning,
        Execution,
        Resolution
    }

    /// <summary>
    /// Holds the context for a combat encounter triggered on a hex during the Execution phase.
    /// </summary>
    [System.Serializable]
    public class EncounterData
    {
        public Vector2Int hexPosition;
        public List<ShipInstance> playerShips = new List<ShipInstance>();
        public List<ShipInstance> enemyShips  = new List<ShipInstance>();
    }

    /// <summary>
    /// Singleton MonoBehaviour that owns the galactic turn loop and all phase transitions.
    /// Follows the same pattern as CombatTurnManager: DontDestroyOnLoad, UnityEvent fields,
    /// private phase-entry helpers, and null-guarded manager access.
    /// </summary>
    public class GalacticTurnManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the galactic turn manager.
        /// </summary>
        public static GalacticTurnManager Instance { get; private set; }

        /// <summary>
        /// The current galactic turn number.
        /// </summary>
        public int currentTurn = 1;

        /// <summary>
        /// The phase the galactic map is currently in.
        /// </summary>
        public GalacticPhase currentPhase = GalacticPhase.Planning;

        /// <summary>
        /// True when one or more encounters were detected during the Execution phase.
        /// </summary>
        public bool combatPending = false;

        /// <summary>
        /// All encounters queued for combat resolution this turn.
        /// </summary>
        public List<EncounterData> pendingEncounters = new List<EncounterData>();

        [Header("Galactic Turn Events")]
        public UnityEvent OnTurnStart       = new UnityEvent();
        public UnityEvent OnPlanningPhase   = new UnityEvent();
        public UnityEvent OnExecutionPhase  = new UnityEvent();
        public UnityEvent OnResolutionPhase = new UnityEvent();
        public UnityEvent OnTurnEnd         = new UnityEvent();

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

        private void Start()
        {
            // Enter the planning phase directly; OnTurnStart is not fired because
            // the game opens mid-turn rather than at a clean turn boundary.
            EnterPlanningPhase();
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Advances the galactic phase: Planning → Execution → Resolution → Planning.
        /// On the Resolution → Planning transition the turn counter increments and
        /// OnTurnEnd / OnTurnStart are fired.
        /// </summary>
        public void AdvancePhase()
        {
            switch (currentPhase)
            {
                case GalacticPhase.Planning:
                    EnterExecutionPhase();
                    break;

                case GalacticPhase.Execution:
                    EnterResolutionPhase();
                    break;

                case GalacticPhase.Resolution:
                    OnTurnEnd.Invoke();
                    currentTurn++;
                    OnTurnStart.Invoke();
                    EnterPlanningPhase();
                    break;
            }
        }

        /// <summary>
        /// Completes the current turn by cycling through all three phases synchronously.
        /// Guarded: only callable during the Planning phase.
        /// </summary>
        public void EndTurn()
        {
            if (currentPhase != GalacticPhase.Planning)
            {
                Debug.LogWarning($"GalacticTurnManager.EndTurn: called outside Planning phase (current: {currentPhase}). Ignoring.", this);
                return;
            }

            AdvancePhase(); // Planning  → Execution
            AdvancePhase(); // Execution → Resolution
            AdvancePhase(); // Resolution → Planning (increments turn)
        }

        // ─── Phase-entry helpers ──────────────────────────────────────────────

        private void EnterPlanningPhase()
        {
            currentPhase = GalacticPhase.Planning;
            SetGameState(GameState.PlayerTurn);
            OnPlanningPhase.Invoke();
            Debug.Log($"GalacticTurnManager: Entered Planning phase (Turn {currentTurn}).");
        }

        private void EnterExecutionPhase()
        {
            currentPhase = GalacticPhase.Execution;
            SetGameState(GameState.EnemyTurn);
            OnExecutionPhase.Invoke();
            ProcessMovementOrders();

            if (EnemyAI.Instance == null)
            {
                Debug.LogWarning("GalacticTurnManager.EnterExecutionPhase: EnemyAI.Instance is null — AI turn skipped.", this);
            }
            else
            {
                EnemyAI.Instance.RunEnemyTurn();
            }

            CheckForEncounters();
        }

        private void EnterResolutionPhase()
        {
            currentPhase = GalacticPhase.Resolution;
            OnResolutionPhase.Invoke();

            if (ResourceManager.Instance == null)
            {
                Debug.LogError("GalacticTurnManager.EnterResolutionPhase: ResourceManager.Instance is null — income not collected.", this);
            }
            else
            {
                ResourceManager.Instance.CollectIncome();
            }

            if (TechManager.Instance == null)
            {
                Debug.LogError("GalacticTurnManager.EnterResolutionPhase: TechManager.Instance is null — research not processed.", this);
            }
            else
            {
                TechManager.Instance.ProcessResearchProgress();
            }

            if (ShipBuildManager.Instance == null)
            {
                Debug.LogError("GalacticTurnManager.EnterResolutionPhase: ShipBuildManager.Instance is null — construction not processed.", this);
            }
            else
            {
                ShipBuildManager.Instance.ProcessConstruction();
            }

            LogTurnSummary();
            CheckWinConditions();
        }

        // ─── Win-condition check ──────────────────────────────────────────────

        private void CheckWinConditions()
        {
            if (PlanetManager.Instance == null)
            {
                Debug.LogWarning("GalacticTurnManager.CheckWinConditions: PlanetManager.Instance is null — win condition check skipped.", this);
                return;
            }

            Planet playerHomeworld = PlanetManager.Instance.GetPlanet(new Vector2Int(1, 1));
            if (playerHomeworld != null && playerHomeworld.owner == PlanetOwner.AI)
            {
                Debug.Log("GalacticTurnManager: Player homeworld captured by AI — triggering defeat.", this);
                if (GameEndUI.Instance != null)
                    GameEndUI.Instance.ShowDefeat();
                else
                    Debug.LogWarning("GalacticTurnManager.CheckWinConditions: GameEndUI.Instance is null — defeat screen not shown.", this);
                return;
            }

            Planet aiHomeworld = PlanetManager.Instance.GetPlanet(new Vector2Int(8, 8));
            if (aiHomeworld != null && aiHomeworld.owner == PlanetOwner.Player)
            {
                Debug.Log("GalacticTurnManager: AI homeworld captured by Player — triggering victory.", this);
                if (GameEndUI.Instance != null)
                    GameEndUI.Instance.ShowVictory();
                else
                    Debug.LogWarning("GalacticTurnManager.CheckWinConditions: GameEndUI.Instance is null — victory screen not shown.", this);
            }
        }

        // ─── Execution-phase sub-tasks ────────────────────────────────────────

        private void ProcessMovementOrders()
        {
            Debug.Log("GalacticTurnManager: Processing movement orders.");
        }

        private void CheckForEncounters()
        {
            pendingEncounters.Clear();
            combatPending = false;

            if (UnitManager.Instance == null)
            {
                Debug.LogWarning("GalacticTurnManager.CheckForEncounters: UnitManager.Instance is null — encounter check skipped.", this);
                return;
            }

            List<ShipInstance> allShips = UnitManager.Instance.GetAllShips();
            Dictionary<Vector2Int, List<ShipInstance>> shipsByHex = new Dictionary<Vector2Int, List<ShipInstance>>();

            foreach (ShipInstance ship in allShips)
            {
                if (ship == null) continue;

                if (!shipsByHex.TryGetValue(ship.gridPosition, out List<ShipInstance> shipsOnHex))
                {
                    shipsOnHex = new List<ShipInstance>();
                    shipsByHex[ship.gridPosition] = shipsOnHex;
                }

                shipsOnHex.Add(ship);
            }

            foreach (KeyValuePair<Vector2Int, List<ShipInstance>> entry in shipsByHex)
            {
                bool hasPlayer  = false;
                bool hasEnemy   = false;

                EncounterData encounter = new EncounterData { hexPosition = entry.Key };

                foreach (ShipInstance ship in entry.Value)
                {
                    if (ship.team == ShipTeam.Player)
                    {
                        hasPlayer = true;
                        encounter.playerShips.Add(ship);
                    }
                    else
                    {
                        hasEnemy = true;
                        encounter.enemyShips.Add(ship);
                    }
                }

                if (hasPlayer && hasEnemy)
                {
                    pendingEncounters.Add(encounter);
                    combatPending = true;
                    Debug.Log($"GalacticTurnManager: Encounter detected at hex {entry.Key} — {encounter.playerShips.Count} player ship(s) vs {encounter.enemyShips.Count} enemy ship(s).");
                }
            }
        }

        // ─── Resolution-phase sub-tasks ───────────────────────────────────────

        private void LogTurnSummary()
        {
            if (ResourceManager.Instance == null)
            {
                Debug.LogWarning("GalacticTurnManager.LogTurnSummary: ResourceManager.Instance is null — resource totals unavailable.", this);
                Debug.Log($"GalacticTurnManager: Turn {currentTurn} summary — combat pending: {combatPending}.");
                return;
            }

            int metal   = ResourceManager.Instance.GetPlayerResource(ResourceType.Metal);
            int energy  = ResourceManager.Instance.GetPlayerResource(ResourceType.Energy);
            int food    = ResourceManager.Instance.GetPlayerResource(ResourceType.Food);
            int exotics = ResourceManager.Instance.GetPlayerResource(ResourceType.Exotics);

            Debug.Log($"GalacticTurnManager: Turn {currentTurn} summary — Metal:{metal} Energy:{energy} Food:{food} Exotics:{exotics} | combatPending:{combatPending}.");
        }

        // ─── GameStateManager bridge ──────────────────────────────────────────

        private static void SetGameState(GameState state)
        {
            if (GameStateManager.Instance == null)
            {
                Debug.LogWarning($"GalacticTurnManager.SetGameState: GameStateManager.Instance is null — state '{state}' not applied.");
                return;
            }

            GameStateManager.Instance.SetState(state);
        }
    }
}
