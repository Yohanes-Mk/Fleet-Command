using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FleetCommand.Core
{
    /// <summary>
    /// Manages deck, hand, and discard pile state for card draws and card flow.
    /// </summary>
    public class DeckManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the deck manager.
        /// </summary>
        public static DeckManager Instance { get; private set; }

        /// <summary>
        /// The number of cards to draw into hand each refill cycle.
        /// </summary>
        public int handSize = 8;

        /// <summary>
        /// The maximum number of cards that can be played per turn.
        /// </summary>
        public int maxPlaysPerTurn = 5;

        public List<CardInstance> deck = new List<CardInstance>();
        public List<CardInstance> hand = new List<CardInstance>();
        public List<CardInstance> discardPile = new List<CardInstance>();

        private int playsThisTurn = 0;

        [System.Serializable] public class CardInstanceEvent : UnityEvent<CardInstance> { }

        public CardInstanceEvent OnCardDrawn    = new CardInstanceEvent();
        public CardInstanceEvent OnCardPlayed   = new CardInstanceEvent();
        public UnityEvent        OnDeckShuffled = new UnityEvent();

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
        /// Builds a fresh deck from the supplied ships and their starter cards.
        /// </summary>
        /// <param name="ships">The ships whose starter cards should populate the deck.</param>
        public void BuildDeck(List<ShipInstance> ships) => BuildDeck(ships, null);

        /// <summary>
        /// Builds a fresh deck from ships and optional fleet-level cards.
        /// Fleet cards are added as CardInstances with a null sourceShip.
        /// </summary>
        /// <param name="ships">The ships whose starter cards should populate the deck.</param>
        /// <param name="fleetCards">Optional fleet-level card definitions to include.</param>
        public void BuildDeck(List<ShipInstance> ships, List<CardDefinition> fleetCards)
        {
            deck.Clear();
            hand.Clear();
            discardPile.Clear();
            playsThisTurn = 0;

            if (ships != null)
            {
                foreach (ShipInstance ship in ships)
                {
                    if (ship == null || ship.definition == null || ship.definition.starterCards == null)
                    {
                        continue;
                    }

                    foreach (CardDefinition cardDef in ship.definition.starterCards)
                    {
                        if (cardDef == null)
                        {
                            continue;
                        }

                        deck.Add(new CardInstance(cardDef, ship));
                    }
                }
            }

            if (fleetCards != null)
            {
                foreach (CardDefinition cardDef in fleetCards)
                {
                    if (cardDef == null)
                    {
                        continue;
                    }

                    deck.Add(new CardInstance(cardDef, null));
                }
            }

            ShuffleDeck();
            Debug.Log($"Deck built with {deck.Count} cards.", this);
        }

        /// <summary>
        /// Draws cards until the hand reaches the configured hand size or no cards remain to draw.
        /// </summary>
        public void DrawToHandSize()
        {
            while (hand.Count < handSize)
            {
                if (deck.Count == 0)
                {
                    if (discardPile.Count == 0)
                    {
                        break;
                    }

                    deck.AddRange(discardPile);
                    discardPile.Clear();
                    ShuffleDeck();
                }

                if (deck.Count == 0)
                {
                    break;
                }

                CardInstance card = deck[deck.Count - 1];
                deck.RemoveAt(deck.Count - 1);
                hand.Add(card);
                OnCardDrawn.Invoke(card);

                string cardName = card != null && card.definition != null ? card.definition.cardName : "Unknown Card";
                Debug.Log($"Drew card: {cardName}", this);
            }
        }

        /// <summary>
        /// Moves a card from hand to the discard pile and records a play for this turn.
        /// </summary>
        /// <param name="card">The card to play.</param>
        /// <param name="target">The target ship for the card's effect, or null.</param>
        /// <returns>True if the card was played successfully; false otherwise.</returns>
        public bool PlayCard(CardInstance card, ShipInstance target = null)
        {
            if (card == null)
            {
                Debug.LogWarning("DeckManager.PlayCard: card is null.", this);
                return false;
            }

            if (!hand.Contains(card))
            {
                Debug.LogWarning($"DeckManager.PlayCard: card '{card.definition?.cardName}' is not in hand.", this);
                return false;
            }

            if (card.isDisabled)
            {
                Debug.LogWarning($"DeckManager.PlayCard: card '{card.definition?.cardName}' is disabled and cannot be played.", this);
                return false;
            }

            if (playsThisTurn >= maxPlaysPerTurn)
            {
                Debug.Log($"DeckManager.PlayCard: max cards played this turn ({maxPlaysPerTurn}). Play blocked.", this);
                return false;
            }

            hand.Remove(card);
            discardPile.Add(card);
            playsThisTurn++;
            OnCardPlayed.Invoke(card);

            string cardName = card.definition != null ? card.definition.cardName : "Unknown Card";
            Debug.Log($"DeckManager played card: {cardName}", this);
            return true;
        }

        /// <summary>
        /// Moves a card from hand to the discard pile.
        /// </summary>
        /// <param name="card">The card to discard.</param>
        public void DiscardCard(CardInstance card)
        {
            if (card == null)
            {
                return;
            }

            if (hand.Remove(card))
            {
                discardPile.Add(card);
            }
        }

        /// <summary>
        /// Discards a random number of cards from hand to the discard pile.
        /// </summary>
        /// <param name="count">The number of cards to discard from hand.</param>
        public void DiscardRandomFromHand(int count)
        {
            if (count <= 0)
            {
                return;
            }

            int toDiscard = Mathf.Min(count, hand.Count);
            for (int i = 0; i < toDiscard; i++)
            {
                int randomIndex = Random.Range(0, hand.Count);
                CardInstance card = hand[randomIndex];
                hand.RemoveAt(randomIndex);
                discardPile.Add(card);

                string cardName = card != null && card.definition != null ? card.definition.cardName : "Unknown Card";
                Debug.Log($"Discarded {cardName} to discard pile", this);
            }
        }

        /// <summary>
        /// Randomizes the deck order in-place.
        /// </summary>
        public void ShuffleDeck()
        {
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                CardInstance temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }

            OnDeckShuffled.Invoke();
        }

        /// <summary>
        /// Gets the current hand list.
        /// </summary>
        /// <returns>The current hand list.</returns>
        public List<CardInstance> GetHand()
        {
            return hand;
        }

        /// <summary>
        /// Gets the number of cards currently in the deck.
        /// </summary>
        /// <returns>The number of cards in the deck.</returns>
        public int GetDeckCount()
        {
            return deck.Count;
        }

        /// <summary>
        /// Gets the number of cards currently in the discard pile.
        /// </summary>
        /// <returns>The number of cards in the discard pile.</returns>
        public int GetDiscardCount()
        {
            return discardPile.Count;
        }

        /// <summary>
        /// Marks all CardInstances sourced from the given ship as disabled.
        /// Call when the ship enters DamageState.EngineFailure.
        /// </summary>
        /// <param name="ship">The ship whose cards should be disabled.</param>
        public void DisableShipCards(ShipInstance ship)
        {
            MarkDisabledInList(deck, ship);
            MarkDisabledInList(hand, ship);
            MarkDisabledInList(discardPile, ship);
        }

        /// <summary>Resets the per-turn play counter. Call at the start of each player turn.</summary>
        public void ResetPlaysForNewTurn() => playsThisTurn = 0;

        /// <summary>Returns whether the player has remaining card plays this turn.</summary>
        public bool CanPlayCard() => playsThisTurn < maxPlaysPerTurn;

        /// <summary>Returns the number of card plays remaining this turn.</summary>
        public int GetRemainingPlays() => maxPlaysPerTurn - playsThisTurn;

        private void MarkDisabledInList(List<CardInstance> list, ShipInstance ship)
        {
            foreach (CardInstance card in list)
            {
                if (card != null && card.sourceShip == ship)
                {
                    card.isDisabled = true;
                }
            }
        }
    }
}
