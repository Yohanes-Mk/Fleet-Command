using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// Renders the current hand as instantiated card slots in a UI container.
    /// Refreshes reactively via DeckManager events.
    /// </summary>
    public class HandDisplayUI : MonoBehaviour
    {
        /// <summary>
        /// The UI container that will receive spawned card slot instances.
        /// </summary>
        public Transform handContainer;

        /// <summary>
        /// The prefab used for each displayed card slot.
        /// </summary>
        public GameObject cardSlotPrefab;

        private List<GameObject> spawnedCardSlots = new List<GameObject>();

        private void OnEnable()
        {
            if (DeckManager.Instance == null) return;
            DeckManager.Instance.OnCardDrawn.AddListener(OnCardDrawn);
            DeckManager.Instance.OnCardPlayed.AddListener(OnCardPlayed);
        }

        private void OnDisable()
        {
            if (DeckManager.Instance == null) return;
            DeckManager.Instance.OnCardDrawn.RemoveListener(OnCardDrawn);
            DeckManager.Instance.OnCardPlayed.RemoveListener(OnCardPlayed);
        }

        private void OnCardDrawn(CardInstance card)  => RefreshHand();
        private void OnCardPlayed(CardInstance card) => RefreshHand();

        /// <summary>
        /// Rebuilds the hand UI from the current hand state.
        /// </summary>
        public void RefreshHand()
        {
            for (int i = 0; i < spawnedCardSlots.Count; i++)
            {
                if (spawnedCardSlots[i] != null)
                    Destroy(spawnedCardSlots[i]);
            }

            spawnedCardSlots.Clear();
            PopulateHand();
        }

        private void PopulateHand()
        {
            if (DeckManager.Instance == null)
            {
                Debug.LogError("HandDisplayUI could not find DeckManager.Instance.", this);
                return;
            }

            if (handContainer == null)
            {
                Debug.LogError("HandDisplayUI requires handContainer to be assigned.", this);
                return;
            }

            if (cardSlotPrefab == null)
            {
                Debug.LogError("HandDisplayUI requires cardSlotPrefab to be assigned.", this);
                return;
            }

            List<CardInstance> hand = DeckManager.Instance.GetHand();
            if (hand == null)
                return;

            Debug.Log($"HandDisplayUI.PopulateHand: {hand.Count} cards to display");

            foreach (CardInstance card in hand)
            {
                GameObject slot = Instantiate(cardSlotPrefab, handContainer);
                CardUI cardUI = slot.GetComponent<CardUI>();
                if (cardUI != null)
                {
                    cardUI.cardData = card;
                }
                else
                {
                    Debug.LogWarning("HandDisplayUI card slot prefab is missing a CardUI component.", slot);
                }

                TextMeshProUGUI label = slot.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.text = card != null && card.definition != null ? card.definition.cardName : "Unknown Card";
                }
                else
                {
                    Debug.LogWarning("HandDisplayUI card slot prefab is missing a TextMeshProUGUI component.", slot);
                }

                var artImage = slot.transform.Find("CardArtwork")?.GetComponent<Image>();
                if (artImage != null && card != null && card.definition != null && card.definition.artwork != null)
                    artImage.sprite = card.definition.artwork;

                var descText = slot.transform.Find("CardDescriptionText")?.GetComponent<TextMeshProUGUI>();
                if (descText != null && card?.definition != null)
                    descText.text = BuildEffectDescription(card.definition);

                // Grey out cards from destroyed ships.
                bool isPlayable = !card.isDisabled && CombatTurnManager.Instance != null && CombatTurnManager.Instance.isPlayerTurn;
                Image cardBackground = slot.GetComponent<Image>();
                if (cardBackground != null)
                    cardBackground.color = isPlayable ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);

                spawnedCardSlots.Add(slot);
            }
        }

        private static string BuildEffectDescription(CardDefinition def)
        {
            if (!string.IsNullOrEmpty(def.description))
                return def.description;

            if (def.effects == null || def.effects.Length == 0)
                return string.Empty;

            var lines = new System.Text.StringBuilder();
            foreach (CardEffect effect in def.effects)
            {
                if (effect == null) continue;
                if (lines.Length > 0) lines.Append('\n');

                switch (effect.effectType)
                {
                    case CardEffectType.DealDamage:   lines.Append($"Deal {effect.value} damage");    break;
                    case CardEffectType.HealHP:        lines.Append($"Restore {effect.value} HP");    break;
                    case CardEffectType.AddShields:    lines.Append($"Add {effect.value} shields");   break;
                    case CardEffectType.DrawCards:     lines.Append($"Draw {effect.value} cards");    break;
                    default:                           lines.Append($"{effect.effectType} {effect.value}"); break;
                }
            }

            return lines.ToString();
        }
    }
}
