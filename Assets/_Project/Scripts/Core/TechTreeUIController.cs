using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FleetCommand.Core
{
    /// <summary>
    /// MonoBehaviour on TechTreePanel that owns panel toggle logic, column routing, and research callbacks.
    /// </summary>
    public class TechTreeUIController : MonoBehaviour
    {
        [Header("Panel Root")]
        public GameObject techTreePanel;

        [Header("Tree Column Parents")]
        public Transform industryColumn;
        public Transform explorationColumn;
        public Transform militaryColumn;
        public Transform humanityColumn;

        [Header("Tech Definitions")]
        public List<TechnologyDefinition> allTechs;

        [Header("Row Prefab")]
        public TechRowUI techRowPrefab;

        [Header("Buttons")]
        public Button closeButton;
        public Button openButton;

        private bool _rowsBuilt;

        private void Start()
        {
            if (techTreePanel == null)
            {
                Debug.LogError("TechTreeUIController: techTreePanel is not assigned.", this);
                return;
            }
            if (closeButton == null)
            {
                Debug.LogError("TechTreeUIController: closeButton is not assigned.", this);
                return;
            }
            if (openButton == null)
            {
                Debug.LogError("TechTreeUIController: openButton is not assigned.", this);
                return;
            }

            Debug.Log("TechTreeUIController started", this);
            techTreePanel.SetActive(false);
        }

        /// <summary>Toggles the panel; builds rows on first open, then refreshes state.</summary>
        public void TogglePanel()
        {
            if (techTreePanel == null)
            {
                return;
            }

            bool willBeActive = !techTreePanel.activeSelf;
            techTreePanel.SetActive(willBeActive);

            if (willBeActive)
            {
                techTreePanel.transform.SetAsLastSibling();
                RectTransform rt = techTreePanel.GetComponent<RectTransform>();
                if (rt != null)
                {
                    Debug.Log($"TechTreePanel Active. Rect: {rt.rect.width}x{rt.rect.height}", this);
                }

                if (!_rowsBuilt)
                {
                    BuildRows();

                    foreach (Transform column in new[] { industryColumn, explorationColumn, militaryColumn, humanityColumn })
                    {
                        if (column != null)
                        {
                            LayoutRebuilder.ForceRebuildLayoutImmediate(column.GetComponent<RectTransform>());
                        }
                    }

                    _rowsBuilt = true;
                }

                RefreshRows();
            }
        }

        /// <summary>Closes the panel.</summary>
        public void ClosePanel()
        {
            if (techTreePanel != null)
            {
                techTreePanel.SetActive(false);
            }
        }

        /// <summary>Rebuilds label and button state on all spawned rows from TechManager.</summary>
        public void RefreshRows()
        {
            if (TechManager.Instance == null)
            {
                Debug.LogError("TechTreeUIController.RefreshRows: TechManager.Instance is null.", this);
                return;
            }

            foreach (Transform column in new[] { industryColumn, explorationColumn, militaryColumn, humanityColumn })
            {
                if (column == null)
                {
                    continue;
                }

                foreach (Transform child in column)
                {
                    TechRowUI row = child.GetComponent<TechRowUI>();
                    if (row != null)
                    {
                        row.Refresh(TechManager.Instance);
                    }
                }
            }
        }

        private void BuildRows()
        {
            if (techRowPrefab == null)
            {
                Debug.LogError("TechTreeUIController.BuildRows: techRowPrefab is not assigned.", this);
                return;
            }

            if (allTechs == null)
            {
                return;
            }

            foreach (TechnologyDefinition tech in allTechs)
            {
                if (tech == null)
                {
                    continue;
                }

                Transform column = GetColumnForTree(tech.tree);
                if (column == null)
                {
                    Debug.LogWarning($"TechTreeUIController.BuildRows: No column found for tree '{tech.tree}'.", this);
                    continue;
                }

                TechRowUI row = Instantiate(techRowPrefab, column);
                row.Initialize(tech, OnResearchClicked);
            }
        }

        private Transform GetColumnForTree(TechTree tree)
        {
            switch (tree)
            {
                case TechTree.Industry:    return industryColumn;
                case TechTree.Exploration: return explorationColumn;
                case TechTree.Military:    return militaryColumn;
                case TechTree.Humanity:    return humanityColumn;
                default:                   return null;
            }
        }

        private void OnResearchClicked(TechnologyDefinition tech)
        {
            if (TechManager.Instance == null)
            {
                Debug.LogError("TechTreeUIController.OnResearchClicked: TechManager.Instance is null.", this);
                return;
            }

            TechManager.Instance.StartResearch(tech, 1);
            RefreshRows();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePanel);
            }

            if (openButton != null)
            {
                openButton.onClick.RemoveListener(TogglePanel);
            }
        }
    }
}
