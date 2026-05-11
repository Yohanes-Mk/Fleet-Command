using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FleetCommand.Core
{
    /// <summary>
    /// Handles asynchronous scene loading and exposes load progress.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the scene loader.
        /// </summary>
        public static SceneLoader Instance { get; private set; }

        /// <summary>
        /// Fired with normalized loading progress values from 0 to 1.
        /// </summary>
        public event Action<float> OnLoadProgress;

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
        /// Starts loading a scene asynchronously.
        /// </summary>
        /// <param name="sceneName">The name of the scene to load.</param>
        public void LoadSceneAsync(string sceneName)
        {
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

            if (operation == null)
            {
                yield break;
            }

            while (!operation.isDone)
            {
                float progress = Mathf.Clamp01(operation.progress / 0.9f);
                OnLoadProgress?.Invoke(progress);
                yield return null;
            }

            OnLoadProgress?.Invoke(1f);
        }
    }
}
