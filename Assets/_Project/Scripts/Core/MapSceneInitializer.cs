using System.Collections;
using UnityEngine;
using FleetCommand.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// Runs on GameMap scene load to re-wire UnitManager to the map's HexRenderer
    /// so hex selection and ship visuals work after returning from combat.
    /// </summary>
    public class MapSceneInitializer : MonoBehaviour
    {
        /// <summary>
        /// The map scene's hex grid renderer to assign to UnitManager.
        /// </summary>
        public HexRenderer mapHexGrid;

        private void Start()
        {
            StartCoroutine(InitializeMapScene());
        }

        /// <summary>
        /// Waits one frame for singletons to initialize, then re-wires UnitManager.
        /// </summary>
        private IEnumerator InitializeMapScene()
        {
            yield return null;

            if (UnitManager.Instance == null)
            {
                Debug.LogWarning("MapSceneInitializer: UnitManager.Instance not found, skipping re-wire.", this);
                yield break;
            }

            if (mapHexGrid == null)
            {
                Debug.LogWarning("MapSceneInitializer: mapHexGrid is not assigned.", this);
                yield break;
            }

            UnitManager.Instance.AssignHexGrid(mapHexGrid);
            UnitManager.Instance.ResetMovement();
            Debug.Log("MapSceneInitializer: UnitManager re-wired to map hex grid.", this);
        }
    }
}
