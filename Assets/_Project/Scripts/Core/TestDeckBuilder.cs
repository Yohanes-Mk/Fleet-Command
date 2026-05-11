using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FleetCommand.Core
{
    /// <summary>
    /// Test script: spawns a Frigate, Destroyer, and Battleship, builds the deck via DeckManager,
    /// then logs every card in the deck to the console. Runs on Start in the GameMap scene.
    /// Remove before shipping.
    /// </summary>
    public class TestDeckBuilder : MonoBehaviour
    {
        private const string GameMapSceneName = "GameMap";

        [Header("Ship Definitions")]
        public ShipDefinition frigateDefinition;
        public ShipDefinition destroyerDefinition;
        public ShipDefinition battleshipDefinition;

        /// <summary>
        /// No-op kept for backward compatibility with BattleSceneSetup.
        /// </summary>
        public void TriggerBuild() { }

        private void Start()
        {
            if (SceneManager.GetActiveScene().name != GameMapSceneName)
            {
                return;
            }

            if (!ValidateReferences())
            {
                return;
            }

            List<ShipInstance> ships = CreateTestFleet();
            DeckManager.Instance.BuildDeck(ships);
            LogDeckContents();
        }

        private bool ValidateReferences()
        {
            if (DeckManager.Instance == null)
            {
                Debug.LogError("TestDeckBuilder: DeckManager.Instance is null. Add a DeckManager to the scene.", this);
                return false;
            }

            if (frigateDefinition == null)
            {
                Debug.LogError("TestDeckBuilder: frigateDefinition is not assigned.", this);
                return false;
            }

            if (destroyerDefinition == null)
            {
                Debug.LogError("TestDeckBuilder: destroyerDefinition is not assigned.", this);
                return false;
            }

            if (battleshipDefinition == null)
            {
                Debug.LogError("TestDeckBuilder: battleshipDefinition is not assigned.", this);
                return false;
            }

            return true;
        }

        private List<ShipInstance> CreateTestFleet()
        {
            return new List<ShipInstance>
            {
                new ShipInstance(frigateDefinition,   new Vector2Int(0, 0)),
                new ShipInstance(destroyerDefinition,  new Vector2Int(1, 0)),
                new ShipInstance(battleshipDefinition, new Vector2Int(2, 0)),
            };
        }

        private void LogDeckContents()
        {
            List<CardInstance> deck = DeckManager.Instance.deck;

            if (deck.Count == 0)
            {
                Debug.LogWarning("TestDeckBuilder: deck is empty. Verify that starterCards are assigned on each ShipDefinition.", this);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"TestDeckBuilder: {deck.Count} card(s) in deck after BuildDeck:");

            for (int i = 0; i < deck.Count; i++)
            {
                CardInstance card    = deck[i];
                string cardName      = card?.definition != null ? card.definition.cardName : "(null definition)";
                string sourceName    = card?.sourceShip != null ? card.sourceShip.customName : "(no ship)";
                string disabledFlag  = card != null && card.isDisabled ? " [DISABLED]" : string.Empty;
                sb.AppendLine($"  [{i + 1:D2}] {cardName}  —  {sourceName}{disabledFlag}");
            }

            Debug.Log(sb.ToString(), this);
        }
    }
}
