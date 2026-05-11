using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FleetCommand.Core
{
    /// <summary>
    /// Handles click-to-select behavior for procedural hex tiles.
    /// Left-click fires OnHexSelected (inspect/select).
    /// Right-click fires OnHexRightClicked (move/command).
    /// </summary>
    public class HexSelector : MonoBehaviour
    {
        /// <summary>
        /// Fired when a hex cell is left-clicked (inspect / select intent).
        /// </summary>
        public event Action<HexCell> OnHexSelected;

        /// <summary>
        /// Fired when a hex cell is right-clicked (move / command intent).
        /// </summary>
        public event Action<HexCell> OnHexRightClicked;

        /// <summary>
        /// Gets the currently selected cell.
        /// </summary>
        public HexCell SelectedCell { get; private set; }

        /// <summary>
        /// Gets the coordinates of the currently selected cell.
        /// </summary>
        public Vector2Int SelectedCoordinates { get; private set; } = new Vector2Int(-1, -1);

        private HexGrid hexGrid;
        private MeshRenderer selectedRenderer;
        private Material selectedPreviousMaterial;
        private Material highlightMaterial;
        private bool collidersPrepared;

        private void Awake()
        {
            hexGrid = GetComponent<HexGrid>();
            if (hexGrid == null)
            {
                Debug.LogError("HexSelector requires a HexGrid component on the same GameObject.", this);
                enabled = false;
                return;
            }

            highlightMaterial = CreateHighlightMaterial();
        }

        private void Start()
        {
            StartCoroutine(PrepareCollidersNextFrame());
        }

        private void Update()
        {
            if (Mouse.current == null) return;

            if (!collidersPrepared)
            {
                PrepareChildColliders();
            }

            bool leftPressed  = Mouse.current.leftButton.wasPressedThisFrame;
            bool rightPressed = Mouse.current.rightButton.wasPressedThisFrame;

            if (!leftPressed && !rightPressed) return;

            HexCell cell = RaycastToHexCell(out Vector2Int coordinates, out MeshRenderer hitRenderer);
            if (cell == null) return;

            if (leftPressed)
            {
                ApplySelection(cell, coordinates, hitRenderer);
            }
            else
            {
                // Right-click — fire command event without altering the visual selection highlight.
                OnHexRightClicked?.Invoke(cell);
            }
        }

        /// <summary>
        /// Casts a ray from the camera at the current mouse position and returns the hit HexCell,
        /// its grid coordinates, and the hit MeshRenderer. Returns null if nothing was hit.
        /// </summary>
        private HexCell RaycastToHexCell(out Vector2Int coordinates, out MeshRenderer hitRenderer)
        {
            coordinates = default;
            hitRenderer = null;

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogWarning("HexSelector requires a camera tagged MainCamera for raycasting.", this);
                return null;
            }

            Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit))
            {
                return null;
            }

            Transform hitTransform = hit.collider != null ? hit.collider.transform : hit.transform;
            if (hitTransform == null || !hitTransform.IsChildOf(transform))
            {
                return null;
            }

            if (!TryParseHexCoordinates(hitTransform.gameObject.name, out coordinates))
            {
                return null;
            }

            hitRenderer = hitTransform.GetComponent<MeshRenderer>();
            return hexGrid.GetCell(coordinates);
        }

        private IEnumerator PrepareCollidersNextFrame()
        {
            yield return null;
            PrepareChildColliders();
        }

        private void PrepareChildColliders()
        {
            bool foundHexChildren = false;

            foreach (Transform child in transform)
            {
                if (!child.name.StartsWith("Hex_"))
                {
                    continue;
                }

                foundHexChildren = true;
                MeshFilter meshFilter = child.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                MeshCollider meshCollider = child.GetComponent<MeshCollider>();
                if (meshCollider == null)
                {
                    meshCollider = child.gameObject.AddComponent<MeshCollider>();
                }

                meshCollider.sharedMesh = meshFilter.sharedMesh;
            }

            collidersPrepared = foundHexChildren;
        }

        private void ApplySelection(HexCell cell, Vector2Int coordinates, MeshRenderer hitRenderer)
        {
            if (hitRenderer == null)
            {
                return;
            }

            if (selectedRenderer != hitRenderer)
            {
                RestorePreviousSelectionMaterial();
                selectedRenderer = hitRenderer;
                selectedPreviousMaterial = hitRenderer.sharedMaterial;
            }

            if (highlightMaterial != null)
            {
                hitRenderer.sharedMaterial = highlightMaterial;
            }

            SelectedCell = cell;
            SelectedCoordinates = coordinates;
            OnHexSelected?.Invoke(cell);
        }

        private void RestorePreviousSelectionMaterial()
        {
            if (selectedRenderer != null)
            {
                selectedRenderer.sharedMaterial = selectedPreviousMaterial;
            }
        }

        private static bool TryParseHexCoordinates(string objectName, out Vector2Int coordinates)
        {
            coordinates = default;

            if (string.IsNullOrEmpty(objectName))
            {
                return false;
            }

            string[] parts = objectName.Split('_');
            if (parts.Length != 3 || parts[0] != "Hex")
            {
                return false;
            }

            if (!int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
            {
                return false;
            }

            coordinates = new Vector2Int(x, y);
            return true;
        }

        private static Material CreateHighlightMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                return null;
            }

            Material material = new Material(shader);
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", Color.yellow);
            }
            else if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", Color.yellow);
            }
            else
            {
                material.color = Color.yellow;
            }

            return material;
        }

        private void OnDisable()
        {
            RestorePreviousSelectionMaterial();
            selectedRenderer = null;
            selectedPreviousMaterial = null;
            SelectedCell = null;
            SelectedCoordinates = new Vector2Int(-1, -1);
        }
    }
}
