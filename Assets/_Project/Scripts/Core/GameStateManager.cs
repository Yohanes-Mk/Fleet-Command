using System;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Defines the game flow states.
    /// </summary>
    public enum GameState
    {
        /// <summary>
        /// The main menu state.
        /// </summary>
        MainMenu,

        /// <summary>
        /// The deployment preparation state.
        /// </summary>
        Deployment,

        /// <summary>
        /// The player's active turn state.
        /// </summary>
        PlayerTurn,

        /// <summary>
        /// The enemy's active turn state.
        /// </summary>
        EnemyTurn,

        /// <summary>
        /// The paused state.
        /// </summary>
        Paused,

        /// <summary>
        /// The game over state.
        /// </summary>
        GameOver
    }

    /// <summary>
    /// Tracks and transitions the current game state.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the game state manager.
        /// </summary>
        public static GameStateManager Instance { get; private set; }

        /// <summary>
        /// Fired when the game state changes.
        /// </summary>
        public event Action<GameState> OnStateChanged;

        /// <summary>
        /// Gets the current game state.
        /// </summary>
        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Sets the current game state and notifies listeners when it changes.
        /// </summary>
        /// <param name="newState">The next state to apply.</param>
        public void SetState(GameState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            CurrentState = newState;
            OnStateChanged?.Invoke(CurrentState);
        }
    }
}
