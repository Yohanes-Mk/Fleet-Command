using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FleetCommand.Core;

namespace FleetCommand.UI
{
    /// <summary>
    /// Singleton controller for the fleet status panels. Instantiates ShipStatusRow prefabs
    /// per ship and refreshes all rows on demand.
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the combat HUD.
        /// </summary>
        public static CombatHUD Instance { get; private set; }

        [SerializeField] private Transform playerFleetPanel;
        [SerializeField] private Transform enemyFleetPanel;
        [SerializeField] private GameObject shipStatusPrefab;

        private List<ShipStatusRowUI> playerRows = new List<ShipStatusRowUI>();
        private List<ShipStatusRowUI> enemyRows  = new List<ShipStatusRowUI>();
        private List<ShipInstance>    playerShips;
        private List<ShipInstance>    enemyShips;

        private void Awake()
        {
            // Scene-local singleton — no DontDestroyOnLoad.
            // If a stale instance exists from a previous scene load, replace it rather than
            // destroying this object (which would wipe the wired serialized references).
            if (Instance != null && Instance != this)
                Instance = null;

            Instance = this;
            Debug.Log("CombatHUD.Awake: Instance set", this);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Populates both fleet panels with one row per ship and stores references for refresh.
        /// </summary>
        /// <param name="inPlayerShips">The player fleet to display.</param>
        /// <param name="inEnemyShips">The enemy fleet to display.</param>
        public void InitializeHUD(List<ShipInstance> inPlayerShips, List<ShipInstance> inEnemyShips)
        {
            ClearPanel(playerFleetPanel);
            ClearPanel(enemyFleetPanel);
            playerRows.Clear();
            enemyRows.Clear();

            // Diagnostic: serialized reference null state.
            Debug.Log($"CombatHUD: playerFleetPanel={playerFleetPanel != null}, " +
                      $"enemyFleetPanel={enemyFleetPanel != null}, " +
                      $"shipStatusPrefab={shipStatusPrefab != null}", this);

            // Diagnostic: panel active-in-hierarchy state.
            if (playerFleetPanel != null)
                Debug.Log($"CombatHUD: playerFleetPanel.activeInHierarchy={playerFleetPanel.gameObject.activeInHierarchy}", this);
            if (enemyFleetPanel != null)
                Debug.Log($"CombatHUD: enemyFleetPanel.activeInHierarchy={enemyFleetPanel.gameObject.activeInHierarchy}", this);

            // Diagnostic: full hierarchy path of playerFleetPanel.
            if (playerFleetPanel != null)
            {
                System.Text.StringBuilder path = new System.Text.StringBuilder(playerFleetPanel.name);
                Transform current = playerFleetPanel.parent;
                while (current != null)
                {
                    path.Insert(0, current.name + "/");
                    current = current.parent;
                }
                Debug.Log($"CombatHUD: playerFleetPanel full path = {path}", this);
            }

            playerShips = inPlayerShips;
            enemyShips  = inEnemyShips;

            if (playerShips != null)
                foreach (ShipInstance ship in playerShips)
                    playerRows.Add(SpawnRow(ship, playerFleetPanel));

            if (enemyShips != null)
                foreach (ShipInstance ship in enemyShips)
                    enemyRows.Add(SpawnRow(ship, enemyFleetPanel));

            int pCount = playerShips?.Count ?? 0;
            int eCount = enemyShips?.Count  ?? 0;
            Debug.Log($"CombatHUD.InitializeHUD: {pCount} player, {eCount} enemy ships", this);
        }

        /// <summary>
        /// Re-applies current ship data to all existing rows.
        /// </summary>
        public void RefreshHUD()
        {
            if (playerShips != null)
                for (int i = 0; i < playerRows.Count && i < playerShips.Count; i++)
                    playerRows[i]?.SetData(playerShips[i]);

            if (enemyShips != null)
                for (int i = 0; i < enemyRows.Count && i < enemyShips.Count; i++)
                    enemyRows[i]?.SetData(enemyShips[i]);
        }

        private ShipStatusRowUI SpawnRow(ShipInstance ship, Transform parent)
        {
            if (shipStatusPrefab == null || parent == null)
                return null;

            GameObject row = Instantiate(shipStatusPrefab, parent);

            RectTransform rt = row.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = Vector2.one;
                rt.sizeDelta        = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.localScale       = Vector3.one;
            }

            ShipStatusRowUI rowUI = row.GetComponent<ShipStatusRowUI>();

            // Diagnostic: row instantiation state and RectTransform values.
            string shipName = ship?.definition?.shipName ?? "Unknown";
            RectTransform rect = rt;
            Debug.Log($"CombatHUD: Instantiated row for '{shipName}', " +
                      $"parent={parent.name}, " +
                      $"activeInHierarchy={row.gameObject.activeInHierarchy}, " +
                      $"position={row.transform.position}, " +
                      $"sizeDelta={rect?.sizeDelta}, " +
                      $"anchorMin={rect?.anchorMin}, " +
                      $"anchorMax={rect?.anchorMax}", this);

            // Ensure row has a LayoutElement so the VerticalLayoutGroup gives it height.
            LayoutElement rowLayout = row.GetComponent<LayoutElement>();
            if (rowLayout == null)
                rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight       = 50f;
            rowLayout.preferredHeight = 50f;

            // Ensure HPBarBackground has an explicit height.
            Transform hpBg = row.transform.Find("HPBarBackground");
            if (hpBg != null)
            {
                LayoutElement hpBgLayout = hpBg.GetComponent<LayoutElement>();
                if (hpBgLayout == null)
                    hpBgLayout = hpBg.gameObject.AddComponent<LayoutElement>();
                hpBgLayout.minHeight       = 16f;
                hpBgLayout.preferredHeight = 16f;

                RectTransform hpBgRt = hpBg.GetComponent<RectTransform>();
                if (hpBgRt != null)
                    hpBgRt.sizeDelta = new Vector2(hpBgRt.sizeDelta.x, 16f);
            }

            // Ensure ShieldBarBackground has an explicit height.
            Transform shieldBg = row.transform.Find("ShieldBarBackground");
            if (shieldBg != null)
            {
                LayoutElement shieldBgLayout = shieldBg.GetComponent<LayoutElement>();
                if (shieldBgLayout == null)
                    shieldBgLayout = shieldBg.gameObject.AddComponent<LayoutElement>();
                shieldBgLayout.minHeight       = 10f;
                shieldBgLayout.preferredHeight = 10f;

                RectTransform shieldBgRt = shieldBg.GetComponent<RectTransform>();
                if (shieldBgRt != null)
                    shieldBgRt.sizeDelta = new Vector2(shieldBgRt.sizeDelta.x, 10f);
            }

            rowUI?.SetData(ship);
            return rowUI;
        }

        private static void ClearPanel(Transform panel)
        {
            if (panel == null)
                return;

            for (int i = panel.childCount - 1; i >= 0; i--)
                Destroy(panel.GetChild(i).gameObject);
        }
    }
}
