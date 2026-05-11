using UnityEngine;
using UnityEngine.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// Coordinates combat UI actions such as ending the player's turn.
    /// </summary>
    public class CombatUIController : MonoBehaviour
    {
        /// <summary>
        /// The button used to end the player's turn.
        /// </summary>
        public Button endTurnButton;

        private void Start()
        {
            if (endTurnButton == null)
            {
                Debug.LogError("CombatUIController requires endTurnButton to be assigned.", this);
                return;
            }

            endTurnButton.onClick.AddListener(OnEndTurnClicked);
        }

        /// <summary>
        /// Ends the player's turn through the combat turn manager.
        /// </summary>
        public void OnEndTurnClicked()
        {
            if (CombatTurnManager.Instance == null)
            {
                Debug.LogError("CombatUIController could not find CombatTurnManager.Instance.", this);
                return;
            }

            CombatTurnManager.Instance.EndPlayerTurn();
            Debug.Log("Player ended turn", this);
        }

        private void OnDestroy()
        {
            if (endTurnButton != null)
            {
                endTurnButton.onClick.RemoveListener(OnEndTurnClicked);
            }
        }
    }
}
