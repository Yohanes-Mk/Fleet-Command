using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Scene-local singleton controller for the galactic-map win/lose end screen.
    /// Displays a full-screen overlay when the player captures the AI homeworld (victory)
    /// or the AI captures the player homeworld (defeat).
    /// </summary>
    public class GameEndUI : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the game end UI (scene-local, no DontDestroyOnLoad).
        /// </summary>
        public static GameEndUI Instance { get; private set; }

        private const string MainMenuSceneName = "MainMenu";

        [SerializeField] private GameObject            endPanel;
        [SerializeField] private TextMeshProUGUI       titleText;
        [SerializeField] private TextMeshProUGUI       messageText;
        [SerializeField] private Button                returnButton;

        private void Awake()
        {
            // Scene-local singleton pattern — matches CombatHUD.
            if (Instance != null && Instance != this)
                Instance = null;

            Instance = this;

            if (endPanel != null)
                endPanel.SetActive(false);
        }

        private void Start()
        {
            if (returnButton != null)
                returnButton.onClick.AddListener(OnReturnClicked);
            else
                Debug.LogWarning("GameEndUI: returnButton is not assigned — Return to Menu will not work.", this);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ─── Public API ───────────────────────────────────────────────────────

        /// <summary>
        /// Shows the full-screen victory overlay.
        /// </summary>
        public void ShowVictory()
        {
            if (endPanel != null) endPanel.SetActive(true);

            if (titleText != null)
            {
                titleText.text  = "VICTORY";
                titleText.color = Color.green;
            }

            if (messageText != null)
                messageText.text = "You captured the enemy homeworld!\nThe galaxy is yours.";
        }

        /// <summary>
        /// Shows the full-screen defeat overlay.
        /// </summary>
        public void ShowDefeat()
        {
            if (endPanel != null) endPanel.SetActive(true);

            if (titleText != null)
            {
                titleText.text  = "DEFEAT";
                titleText.color = Color.red;
            }

            if (messageText != null)
                messageText.text = "The enemy captured your homeworld!\nYour empire has fallen.";
        }

        // ─── Button handler ───────────────────────────────────────────────────

        private void OnReturnClicked()
        {
            if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadSceneAsync(MainMenuSceneName);
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(MainMenuSceneName);
        }
    }
}
