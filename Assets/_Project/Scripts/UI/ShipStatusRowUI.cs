using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Data-binding component for a single ship status row — displays name, HP bar, and shield bar.
    /// </summary>
    public class ShipStatusRowUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private Image hpFill;
        [SerializeField] private Image shieldFill;

        /// <summary>
        /// Updates all displayed values from the provided ship instance.
        /// </summary>
        /// <param name="ship">The ship whose data should be reflected in this row.</param>
        public void SetData(ShipInstance ship)
        {
            if (ship == null)
                return;

            // Diagnostic: confirm SetData is reached and report fill reference state.
            string defName = ship.definition != null ? ship.definition.shipName : "null-def";
            Debug.Log($"ShipStatusRowUI.SetData: ship={defName}, " +
                      $"HP={ship.currentHP}/{ship.maxHP}, " +
                      $"hpFill null={hpFill == null}, " +
                      $"shieldFill null={shieldFill == null}", this);

            if (hpFill == null)
                Debug.LogWarning("ShipStatusRowUI.SetData: hpFill is not wired in the prefab.", this);
            if (shieldFill == null)
                Debug.LogWarning("ShipStatusRowUI.SetData: shieldFill is not wired in the prefab.", this);

            if (nameText != null)
            {
                nameText.text = !string.IsNullOrEmpty(ship.customName)
                    ? ship.customName
                    : ship.definition != null ? ship.definition.shipName : "Unknown";
                nameText.color = Color.white;
            }

            if (hpFill != null)
            {
                hpFill.type    = Image.Type.Simple;
                hpFill.sprite  = null;
                hpFill.enabled = true;

                float hpPercent = ship.maxHP > 0
                    ? Mathf.Clamp01(ship.currentHP / (float)ship.maxHP)
                    : 0f;
                RectTransform rt = hpFill.rectTransform;
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = new Vector2(hpPercent, 1f);
                rt.sizeDelta        = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                hpFill.color = Color.green;

                RectTransform parentRt = rt.parent?.GetComponent<RectTransform>();
                Debug.Log($"HPBarFill runtime: enabled={hpFill.enabled}, color={hpFill.color}, " +
                          $"rect={rt.rect}, anchorMin={rt.anchorMin}, anchorMax={rt.anchorMax}, " +
                          $"parent={rt.parent?.name}, parentRect={parentRt?.rect}", this);
            }

            if (shieldFill != null)
            {
                shieldFill.type    = Image.Type.Simple;
                shieldFill.sprite  = null;
                shieldFill.enabled = true;

                float shieldPercent = ship.maxShields > 0
                    ? Mathf.Clamp01(ship.currentShields / (float)ship.maxShields)
                    : 0f;
                RectTransform rt = shieldFill.rectTransform;
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = new Vector2(shieldPercent, 1f);
                rt.sizeDelta        = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                shieldFill.color = Color.cyan;

                RectTransform parentRt = rt.parent?.GetComponent<RectTransform>();
                Debug.Log($"ShieldBarFill runtime: enabled={shieldFill.enabled}, color={shieldFill.color}, " +
                          $"rect={rt.rect}, anchorMin={rt.anchorMin}, anchorMax={rt.anchorMax}, " +
                          $"parent={rt.parent?.name}, parentRect={parentRt?.rect}", this);
            }
        }
    }
}
