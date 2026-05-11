using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using FleetCommand.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// Tracks a duration-based card effect attached to a specific ship.
    /// </summary>
    [System.Serializable]
    public class ActiveEffect
    {
        public CardEffect sourceEffect;
        public ShipInstance affectedShip;
        public int turnsRemaining;

        public ActiveEffect(CardEffect effect, ShipInstance ship)
        {
            sourceEffect   = effect;
            affectedShip   = ship;
            turnsRemaining = effect.duration;
        }
    }

    /// <summary>
    /// Manages combat turn flow, card effect resolution, active effect tracking, and victory delegation.
    /// </summary>
    public class CombatTurnManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the combat turn manager.
        /// </summary>
        public static CombatTurnManager Instance { get; private set; }

        /// <summary>
        /// The current combat turn number.
        /// </summary>
        public int combatTurn = 1;

        /// <summary>
        /// Indicates whether it is currently the player's turn.
        /// </summary>
        public bool isPlayerTurn = true;

        /// <summary>
        /// Evaluates battle win/loss conditions after combat actions.
        /// </summary>
        public VictoryConditionChecker victoryConditionChecker;

        [Header("Combat Events")]
        public UnityEvent OnCombatStart     = new UnityEvent();
        public UnityEvent OnCombatEnd       = new UnityEvent();
        public UnityEvent OnPlayerTurnStart = new UnityEvent();
        public UnityEvent OnEnemyTurnStart  = new UnityEvent();
        public UnityEvent OnTurnEnd         = new UnityEvent();

        /// <summary>
        /// All duration-based effects currently active in the battle.
        /// </summary>
        public List<ActiveEffect> activeEffects = new List<ActiveEffect>();

        private const float EnemyTurnDelay   = 1.5f;
        private const int   EnemyCardsPerTurn = 3;

        private bool combatResolved;

        private List<ShipInstance>  playerShips = new List<ShipInstance>();
        private List<ShipInstance>  enemyShips  = new List<ShipInstance>();
        private List<CardInstance>  enemyHand   = new List<CardInstance>();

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

        /// <summary>
        /// Starts combat, initialises both ship lists, builds the deck, and fires the first player-turn event.
        /// </summary>
        /// <param name="inPlayerShips">The player's fleet for this battle.</param>
        /// <param name="inEnemyShips">The enemy fleet for this battle.</param>
        public void StartCombat(List<ShipInstance> inPlayerShips, List<ShipInstance> inEnemyShips)
        {
            combatTurn      = 1;
            isPlayerTurn    = true;
            combatResolved  = false;
            activeEffects.Clear();
            playerShips = inPlayerShips ?? new List<ShipInstance>();
            enemyShips  = inEnemyShips  ?? new List<ShipInstance>();
            BuildEnemyHand();

            if (DeckManager.Instance != null)
            {
                DeckManager.Instance.BuildDeck(playerShips);
                DeckManager.Instance.ResetPlaysForNewTurn();
                DeckManager.Instance.DrawToHandSize();
            }

            OnCombatStart.Invoke();
            OnPlayerTurnStart.Invoke();
        }

        /// <summary>
        /// Returns whether the player can currently play another card this turn.
        /// </summary>
        public bool CanPlayCard()
        {
            return isPlayerTurn && DeckManager.Instance != null && DeckManager.Instance.CanPlayCard();
        }

        /// <summary>
        /// Resolves all effects on the played card against the provided target, then checks victory conditions.
        /// </summary>
        /// <param name="card">The card whose effects will be resolved.</param>
        /// <param name="target">An explicit single-ship target, or null to use defaults.</param>
        public void ResolveCardEffects(CardInstance card, ShipInstance target)
        {
            if (card == null || card.definition == null || card.definition.effects == null)
                return;

            foreach (CardEffect effect in card.definition.effects)
            {
                if (effect == null) continue;

                if (effect.duration > 0)
                {
                    ShipInstance host = ResolveHostForEffect(effect, target, card.sourceShip);
                    activeEffects.Add(new ActiveEffect(effect, host));
                }
                else
                {
                    ApplySingleEffect(effect, target, card.sourceShip);
                }
            }

            CheckVictoryAfterEffects();
            CombatHUD.Instance?.RefreshHUD();
        }

        /// <summary>
        /// Ends the player's turn, ticks active effects, draws cards, and starts the enemy turn coroutine.
        /// </summary>
        public void EndPlayerTurn()
        {
            if (!isPlayerTurn) return;
            if (combatResolved) return;
            isPlayerTurn = false;
            TickActiveEffects();
            OnTurnEnd.Invoke();
            combatTurn++;

            if (DeckManager.Instance != null)
                DeckManager.Instance.DrawToHandSize();

            StartCoroutine(RunEnemyTurn());
        }

        /// <summary>
        /// Evaluates victory conditions and fires OnCombatEnd if the battle is over.
        /// </summary>
        public void CheckVictoryAfterEffects()
        {
            if (victoryConditionChecker == null)
            {
                Debug.LogWarning("CombatTurnManager has no VictoryConditionChecker assigned.", this);
                return;
            }

            CombatOutcome outcome = victoryConditionChecker.CheckVictoryConditions();
            if (outcome != CombatOutcome.None)
            {
                combatResolved = true;
                OnCombatEnd.Invoke();
            }
        }

        // ─── Private helpers ──────────────────────────────────────────────────

        private void ApplySingleEffect(CardEffect effect, ShipInstance explicitTarget, ShipInstance sourceShip)
        {
            switch (effect.target)
            {
                case TargetType.Self:
                    DamageCalculator.ApplyCardEffect(effect, sourceShip, sourceShip, playerShips, enemyShips);
                    break;

                case TargetType.SingleEnemy:
                {
                    ShipInstance t = explicitTarget ?? FirstAlive(enemyShips);
                    DamageCalculator.ApplyCardEffect(effect, sourceShip, t, playerShips, enemyShips);
                    break;
                }

                case TargetType.SingleAlly:
                {
                    ShipInstance t = explicitTarget ?? FirstAlive(playerShips);
                    DamageCalculator.ApplyCardEffect(effect, sourceShip, t, playerShips, enemyShips);
                    break;
                }

                case TargetType.AllEnemies:
                    foreach (ShipInstance enemy in enemyShips)
                        if (enemy != null && enemy.currentHP > 0)
                            DamageCalculator.ApplyCardEffect(effect, sourceShip, enemy, playerShips, enemyShips);
                    break;

                case TargetType.AllAllies:
                case TargetType.Fleet:
                    foreach (ShipInstance ally in playerShips)
                        if (ally != null && ally.currentHP > 0)
                            DamageCalculator.ApplyCardEffect(effect, sourceShip, ally, playerShips, enemyShips);
                    break;
            }
        }

        private ShipInstance ResolveHostForEffect(CardEffect effect, ShipInstance explicitTarget, ShipInstance sourceShip)
        {
            switch (effect.target)
            {
                case TargetType.Self:
                    return sourceShip;
                case TargetType.SingleEnemy:
                case TargetType.AllEnemies:
                    return explicitTarget ?? FirstAlive(enemyShips);
                case TargetType.SingleAlly:
                case TargetType.AllAllies:
                case TargetType.Fleet:
                    return explicitTarget ?? FirstAlive(playerShips);
                default:
                    return explicitTarget;
            }
        }

        private static ShipInstance FirstAlive(List<ShipInstance> ships)
        {
            foreach (ShipInstance ship in ships)
                if (ship != null && ship.currentHP > 0)
                    return ship;
            return null;
        }

        private void TickActiveEffects()
        {
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                activeEffects[i].turnsRemaining--;
                if (activeEffects[i].turnsRemaining <= 0)
                    activeEffects.RemoveAt(i);
            }
        }

        private void BuildEnemyHand()
        {
            enemyHand.Clear();
            if (enemyShips.Count == 0) return;

            ShipInstance lead = enemyShips[0];
            if (lead?.definition?.starterCards == null) return;

            foreach (CardDefinition cardDef in lead.definition.starterCards)
            {
                if (cardDef != null)
                    enemyHand.Add(new CardInstance(cardDef, lead));
            }
        }

        private IEnumerator RunEnemyTurn()
        {
            OnEnemyTurnStart.Invoke();
            yield return new WaitForSeconds(EnemyTurnDelay);

            int playsLeft = EnemyCardsPerTurn;
            while (playsLeft > 0 && enemyHand.Count > 0 && FirstAlive(playerShips) != null)
            {
                int index           = Random.Range(0, enemyHand.Count);
                CardInstance card   = enemyHand[index];
                ShipInstance target = FirstAlive(playerShips);

                if (card?.definition?.effects != null)
                    ResolveCardEffects(card, target);

                if (combatResolved)
                    yield break;

                playsLeft--;
                yield return new WaitForSeconds(0.3f);
            }

            if (combatResolved)
                yield break;

            if (DeckManager.Instance != null)
                DeckManager.Instance.ResetPlaysForNewTurn();

            CombatHUD.Instance?.RefreshHUD();

            isPlayerTurn = true;
            OnPlayerTurnStart.Invoke();
        }
    }
}
