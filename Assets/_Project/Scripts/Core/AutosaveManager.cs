using System.Collections;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// MonoBehaviour that triggers periodic background saves.
    /// Only saves during the Planning phase to avoid issues during turn processing or combat.
    /// </summary>
    public class AutosaveManager : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("Interval between autosaves in seconds.")]
        public float saveInterval = 300f; // 5 minutes

        private void Start()
        {
            StartCoroutine(AutosaveRoutine());
        }

        private IEnumerator AutosaveRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(saveInterval);

                if (GalacticTurnManager.Instance != null && 
                    GalacticTurnManager.Instance.currentPhase == GalacticPhase.Planning)
                {
                    Debug.Log("AutosaveManager: Triggering autosave.");
                    SaveSystem.AutoSave();
                }
                else
                {
                    Debug.Log("AutosaveManager: Skipping autosave (not in Planning phase).");
                }
            }
        }
    }
}
