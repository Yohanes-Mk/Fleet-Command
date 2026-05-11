using UnityEngine;
using UnityEngine.SceneManagement;

namespace FleetCommand.UI
{
    /// <summary>
    /// Controller for the main menu scene logic.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private const string GameMapSceneName = "GameMap";

        /// <summary>
        /// Loads the main game map scene to start a new game.
        /// </summary>
        public void OnNewGameClicked()
        {
            SceneManager.LoadScene(GameMapSceneName);
        }

        /// <summary>
        /// Exits the application. Logs for Editor testing.
        /// </summary>
        public void OnQuitClicked()
        {
            Debug.Log("Quit clicked");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
