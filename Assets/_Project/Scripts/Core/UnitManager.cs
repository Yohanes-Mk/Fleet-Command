using System.Collections.Generic;
using FleetCommand.UI;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Manages ship instances and their spawned visual representations.
    /// </summary>
    public class UnitManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the unit manager.
        /// </summary>
        public static UnitManager Instance { get; private set; }

        private static readonly Color PlayerShipColor = new Color(0f, 0.8f, 0f, 1f);
        private static readonly Color EnemyShipColor  = new Color(1f, 0f,   0f, 1f);

        /// <summary>
        /// The hex grid used to resolve ship world positions.
        /// </summary>
        public HexRenderer hexGrid;

        /// <summary>
        /// The prefab used to create ship visuals.
        /// </summary>
        public GameObject unitPrefab;

        private Dictionary<string, ShipInstance> allShips = new Dictionary<string, ShipInstance>();
        private Dictionary<string, GameObject> shipVisuals = new Dictionary<string, GameObject>();

        /// <summary>
        /// Tracks all ships currently registered to the player team.
        /// </summary>
        public List<ShipInstance> playerShips = new List<ShipInstance>();

        /// <summary>
        /// Tracks all ships currently registered to the enemy team.
        /// </summary>
        public List<ShipInstance> enemyShips = new List<ShipInstance>();

        private ShipInstance selectedShip;

        /// <summary>
        /// Tracks the hex coordinates of the last left-clicked hex,
        /// used to detect a repeat click on the same hex for ship/planet tooltip toggling.
        /// </summary>
        private Vector2Int selectedShipHex = new Vector2Int(-1, -1);

        /// <summary>
        /// Tracks whether the current tooltip shown for selectedShipHex is the ship (true) or planet (false).
        /// </summary>
        private bool showingShipTooltip;

        private static readonly Color PlayerShipMovedColor = new Color(0f,  0.5f, 0f, 1f);
        private static readonly Color EnemyShipMovedColor  = new Color(0.5f, 0f,  0f, 1f);

        private readonly HashSet<string> movedShipsThisTurn = new HashSet<string>();
        private readonly List<GameObject> highlightedHexObjects = new List<GameObject>();
        private readonly Dictionary<GameObject, Color> originalHexColors = new Dictionary<GameObject, Color>();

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

        private void Start()
        {
            if (hexGrid == null)
            {
                Debug.LogError("UnitManager cannot subscribe to hex selection because hexGrid is not assigned.", this);
                return;
            }

            HexSelector hexSelector = hexGrid.GetComponent<HexSelector>();
            if (hexSelector == null)
            {
                Debug.LogError("UnitManager requires HexSelector on the assigned HexGrid GameObject.", this);
                return;
            }

            hexSelector.OnHexSelected     += HandleHexSelected;
            hexSelector.OnHexRightClicked += HandleHexRightClicked;

            if (GalacticTurnManager.Instance != null)
                GalacticTurnManager.Instance.OnPlanningPhase.AddListener(ResetMovement);
        }

        /// <summary>
        /// Re-wires the hex grid reference, re-subscribes to hex selection events,
        /// and rebuilds all ship visuals. Use this after returning from a scene transition.
        /// </summary>
        /// <param name="newGrid">The new HexRenderer to bind to.</param>
        public void AssignHexGrid(HexRenderer newGrid)
        {
            // Unsubscribe from old hex selector events if the old grid is still alive.
            if (hexGrid != null)
            {
                HexSelector oldSelector = hexGrid.GetComponent<HexSelector>();
                if (oldSelector != null)
                {
                    oldSelector.OnHexSelected     -= HandleHexSelected;
                    oldSelector.OnHexRightClicked -= HandleHexRightClicked;
                }
            }

            hexGrid = newGrid;

            if (hexGrid != null)
            {
                HexSelector newSelector = hexGrid.GetComponent<HexSelector>();
                if (newSelector != null)
                {
                    newSelector.OnHexSelected     += HandleHexSelected;
                    newSelector.OnHexRightClicked += HandleHexRightClicked;
                }
                else
                {
                    Debug.LogWarning("UnitManager.AssignHexGrid: new HexRenderer has no HexSelector component.", this);
                }
            }

            if (GalacticTurnManager.Instance != null)
            {
                GalacticTurnManager.Instance.OnPlanningPhase.RemoveListener(ResetMovement);
                GalacticTurnManager.Instance.OnPlanningPhase.AddListener(ResetMovement);
            }

            RebuildAllVisuals();
        }

        /// <summary>
        /// Destroys all existing ship visual GameObjects and re-instantiates them
        /// from the current ship data at their grid positions.
        /// </summary>
        public void RebuildAllVisuals()
        {
            foreach (GameObject visual in shipVisuals.Values)
            {
                if (visual != null)
                    Destroy(visual);
            }
            shipVisuals.Clear();

            if (hexGrid == null || hexGrid.Grid == null || unitPrefab == null)
            {
                Debug.LogWarning("UnitManager.RebuildAllVisuals: hexGrid or unitPrefab not available, skipping visual rebuild.", this);
                return;
            }

            foreach (ShipInstance ship in allShips.Values)
            {
                if (ship == null) continue;

                Vector3 worldPosition = hexGrid.Grid.GetWorldPosition(ship.gridPosition);
                GameObject visual = Instantiate(unitPrefab, worldPosition, Quaternion.identity);
                visual.transform.SetParent(transform, true);
                ApplyTeamColor(visual, ship.team);
                shipVisuals[ship.instanceID] = visual;
            }
        }

        /// <summary>
        /// Creates and registers a ship instance and its visual at the specified grid position.
        /// </summary>
        /// <param name="definition">The ship definition used to initialize the ship instance.</param>
        /// <param name="gridPosition">The grid position where the ship should spawn.</param>
        /// <returns>The created ship instance, or null if spawn prerequisites are missing.</returns>
        public ShipInstance SpawnShip(ShipDefinition definition, Vector2Int gridPosition)
        {
            return SpawnShip(definition, gridPosition, ShipTeam.Player);
        }

        /// <summary>
        /// Creates and registers a ship instance and its visual at the specified grid position and team.
        /// </summary>
        /// <param name="definition">The ship definition used to initialize the ship instance.</param>
        /// <param name="gridPosition">The grid position where the ship should spawn.</param>
        /// <param name="team">The team assigned to the spawned ship.</param>
        /// <returns>The created ship instance, or null if spawn prerequisites are missing.</returns>
        public ShipInstance SpawnShip(ShipDefinition definition, Vector2Int gridPosition, ShipTeam team)
        {
            if (definition == null)
            {
                Debug.LogError("UnitManager cannot spawn a ship because definition is null.", this);
                return null;
            }

            if (hexGrid == null || hexGrid.Grid == null)
            {
                Debug.LogError("UnitManager cannot spawn a ship because hexGrid is not assigned.", this);
                return null;
            }

            if (unitPrefab == null)
            {
                Debug.LogError("UnitManager cannot spawn a ship because unitPrefab is not assigned.", this);
                return null;
            }

            ShipInstance shipInstance = new ShipInstance(definition, gridPosition);
            shipInstance.team = team;
            Vector3 worldPosition = hexGrid.Grid.GetWorldPosition(gridPosition);
            GameObject visual = Instantiate(unitPrefab, worldPosition, Quaternion.identity);
            visual.transform.SetParent(transform, true);

            ApplyTeamColor(visual, team);

            RegisterShip(shipInstance);
            shipVisuals[shipInstance.instanceID] = visual;

            return shipInstance;
        }

        /// <summary>
        /// Registers a ship into global and team-specific tracking collections.
        /// </summary>
        /// <param name="ship">The ship instance to register.</param>
        public void RegisterShip(ShipInstance ship)
        {
            Debug.Log($"RegisterShip called: {ship.customName}, team: {ship.team}", this);

            if (ship == null || string.IsNullOrEmpty(ship.instanceID))
            {
                Debug.LogError("UnitManager cannot register a ship because ship or instanceID is invalid.", this);
                return;
            }

            allShips[ship.instanceID] = ship;

            if (ship.team == ShipTeam.Player)
            {
                if (!playerShips.Contains(ship))
                {
                    playerShips.Add(ship);
                }

                enemyShips.Remove(ship);
            }
            else
            {
                if (!enemyShips.Contains(ship))
                {
                    enemyShips.Add(ship);
                }

                playerShips.Remove(ship);
            }
        }

        /// <summary>
        /// Removes a ship from all tracking collections.
        /// </summary>
        /// <param name="ship">The ship instance to remove.</param>
        public void UnregisterShip(ShipInstance ship)
        {
            if (ship == null || string.IsNullOrEmpty(ship.instanceID))
            {
                Debug.LogError("UnitManager.UnregisterShip: ship or instanceID is invalid.", this);
                return;
            }

            allShips.Remove(ship.instanceID);
            playerShips.Remove(ship);
            enemyShips.Remove(ship);
            Debug.Log($"UnitManager: unregistered ship '{ship.customName}'.", this);
        }

        /// <summary>
        /// Clears all tracked ship collections used for combat state.
        /// </summary>
        public void ClearAllShips()
        {
            // Destroy all visual GameObjects that are children of this transform
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            allShips.Clear();
            playerShips.Clear();
            enemyShips.Clear();
        }

        /// <summary>
        /// Gets the spawned visual GameObject for a ship instance ID.
        /// </summary>
        /// <param name="instanceID">The ship instance ID.</param>
        /// <returns>The ship visual GameObject, or null if none exists.</returns>
        public GameObject GetShipVisual(string instanceID)
        {
            return shipVisuals.TryGetValue(instanceID, out GameObject visual) ? visual : null;
        }

        /// <summary>
        /// Gets a snapshot list of all tracked ship instances.
        /// </summary>
        /// <returns>A new list containing all current ship instances.</returns>
        public List<ShipInstance> GetAllShips()
        {
            return new List<ShipInstance>(allShips.Values);
        }

        /// <summary>
        /// Gets the first ship instance found at the provided grid position.
        /// </summary>
        /// <param name="gridPosition">The grid position to search.</param>
        /// <returns>The matching ship instance, or null if none exists at that position.</returns>
        public ShipInstance GetShipAt(Vector2Int gridPosition)
        {
            foreach (ShipInstance ship in allShips.Values)
            {
                if (ship != null && ship.gridPosition == gridPosition)
                {
                    return ship;
                }
            }

            return null;
        }

        /// <summary>
        /// Selects the ship located at the provided grid position.
        /// </summary>
        /// <param name="gridPosition">The grid position to query for a ship.</param>
        public void SelectShipAt(Vector2Int gridPosition)
        {
            ShipInstance ship = GetShipAt(gridPosition);
            if (ship != null)
            {
                selectedShip = ship;
                Debug.Log($"Selected: {ship.customName}", this);
            }
            else
            {
                Debug.Log("No ship at position", this);
            }
        }

        /// <summary>
        /// Moves the currently selected ship to a target grid position.
        /// </summary>
        /// <param name="targetPosition">The destination grid position.</param>
        /// <returns>True if the move succeeded; otherwise false.</returns>
        public bool MoveSelectedShip(Vector2Int targetPosition)
        {
            if (selectedShip == null)
            {
                Debug.LogError("No ship is currently selected.", this);
                return false;
            }

            // Same-hex guard
            if (targetPosition == selectedShip.gridPosition)
                return false;

            // One-move-per-turn guard
            if (movedShipsThisTurn.Contains(selectedShip.instanceID))
            {
                Debug.Log($"Ship already moved this turn: {selectedShip.customName}", this);
                return false;
            }

            // Range guard
            int distance = HexUtils.HexDistance(selectedShip.gridPosition, targetPosition);
            if (distance > selectedShip.definition.speed)
            {
                Debug.Log($"Out of range! Ship speed is {selectedShip.definition.speed}, distance is {distance}.", this);
                return false;
            }

            ShipInstance occupant = GetShipAt(targetPosition);
            if (occupant != null)
            {
                if (occupant.team == selectedShip.team)
                {
                    Debug.LogError("Cannot move ship: target position is occupied by a friendly ship.", this);
                    return false;
                }
                // Cross-team: allow positional move — combat will be triggered below.
            }

            if (hexGrid == null || hexGrid.Grid == null)
            {
                Debug.LogError("Cannot move ship: hexGrid is not assigned.", this);
                return false;
            }

            GameObject visual = GetShipVisual(selectedShip.instanceID);
            if (visual == null)
            {
                Debug.LogError("Cannot move ship: visual GameObject not found.", this);
                return false;
            }

            selectedShip.gridPosition = targetPosition;
            visual.transform.position = hexGrid.Grid.GetWorldPosition(targetPosition);
            Debug.Log($"Moved {selectedShip.customName} to {targetPosition}", this);

            movedShipsThisTurn.Add(selectedShip.instanceID);
            ApplyMovedColor(selectedShip);
            ClearMovementRange();

            // Planet capture — claim Neutral or AI-owned planets when a player ship moves onto them.
            if (selectedShip.team == ShipTeam.Player && PlanetManager.Instance != null)
            {
                Planet planetAtTarget = PlanetManager.Instance.GetPlanet(targetPosition);
                if (planetAtTarget != null &&
                    (planetAtTarget.owner == PlanetOwner.Neutral || planetAtTarget.owner == PlanetOwner.AI))
                {
                    PlanetManager.Instance.ClaimPlanet(targetPosition, PlanetOwner.Player);
                    Debug.Log($"Claimed planet: {planetAtTarget.planetName}!", this);

                    // Refresh the planet tooltip if it is currently visible for this hex.
                    if (!showingShipTooltip && selectedShipHex == targetPosition)
                        MapTooltipController.Instance?.ShowPlanetInfo(planetAtTarget);
                }
            }

            if (occupant != null && occupant.team != selectedShip.team)
            {
                List<ShipInstance> attackers = new List<ShipInstance> { selectedShip };
                List<ShipInstance> defenders = new List<ShipInstance> { occupant };
                if (selectedShip.team == ShipTeam.Player)
                    CombatTransition.TriggerCombat(attackers, defenders, targetPosition);
                else
                    CombatTransition.TriggerCombat(defenders, attackers, targetPosition);
            }

            return true;
        }

        private void ApplyTeamColor(GameObject visual, ShipTeam team)
        {
            MeshRenderer meshRenderer = visual.GetComponentInChildren<MeshRenderer>();
            if (meshRenderer == null)
            {
                Debug.LogWarning("UnitManager.ApplyTeamColor: no MeshRenderer found on unit prefab.", this);
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("UnitManager.ApplyTeamColor: URP Unlit shader not found, falling back to Standard.", this);
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                Debug.LogError("UnitManager.ApplyTeamColor: no usable shader found for ship material.", this);
                return;
            }

            Color color = team == ShipTeam.Player ? PlayerShipColor : EnemyShipColor;
            Material mat = new Material(shader);

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);

            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);

            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 0f); // 0 = Opaque

            meshRenderer.material = mat;
        }

        private void HandleHexSelected(HexCell cell)
        {
            if (cell == null) return;

            Vector2Int coords = cell.Coordinates;
            ShipInstance shipAtHex   = GetShipAt(coords);
            Planet       planetAtHex = PlanetManager.Instance?.GetPlanet(coords);

            // ── Repeat click on the same hex: toggle between ship and planet tooltip ──
            if (coords == selectedShipHex && shipAtHex != null && planetAtHex != null)
            {
                if (showingShipTooltip)
                {
                    MapTooltipController.Instance?.ShowPlanetInfo(planetAtHex);
                    showingShipTooltip = false;
                }
                else
                {
                    MapTooltipController.Instance?.ShowShipInfo(shipAtHex);
                    showingShipTooltip = true;
                }
                return;
            }

            selectedShipHex = coords;

            // ── Hex has a ship ─────────────────────────────────────────────────────────
            if (shipAtHex != null)
            {
                if (shipAtHex.team == ShipTeam.Player)
                {
                    selectedShip = shipAtHex;
                    Debug.Log($"UnitManager: selected player ship '{shipAtHex.customName}' at {coords}.", this);
                    ClearMovementRange();
                    ShowMovementRange(shipAtHex.gridPosition, shipAtHex.definition.speed);
                }
                else
                {
                    // Enemy ship — inspect only, do not change selection.
                    Debug.Log($"UnitManager: inspecting enemy ship '{shipAtHex.customName}' at {coords}.", this);
                }

                MapTooltipController.Instance?.ShowShipInfo(shipAtHex);
                showingShipTooltip = true;
                return;
            }

            // ── Hex has a planet (no ship) ─────────────────────────────────────────────
            if (planetAtHex != null)
            {
                MapTooltipController.Instance?.ShowPlanetInfo(planetAtHex);
                showingShipTooltip = false;
                return;
            }

            // ── Empty hex — deselect and hide ──────────────────────────────────────────
            selectedShip    = null;
            selectedShipHex = new Vector2Int(-1, -1);
            ClearMovementRange();
            MapTooltipController.Instance?.HideAll();
        }

        /// <summary>
        /// Handles right-click on a hex: issues a move order for the currently selected player ship.
        /// </summary>
        private void HandleHexRightClicked(HexCell cell)
        {
            if (cell == null) return;

            if (selectedShip == null)
            {
                Debug.Log("UnitManager: no ship selected — right-click move ignored.", this);
                return;
            }

            bool moved = MoveSelectedShip(cell.Coordinates);
            if (moved)
            {
                Debug.Log($"UnitManager: '{selectedShip?.customName}' moved to {cell.Coordinates}, deselecting.", this);
                selectedShip    = null;
                selectedShipHex = new Vector2Int(-1, -1);
                MapTooltipController.Instance?.HideAll();
            }
        }

        private void OnDestroy()
        {
            if (hexGrid == null) return;

            HexSelector hexSelector = hexGrid.GetComponent<HexSelector>();
            if (hexSelector != null)
            {
                hexSelector.OnHexSelected     -= HandleHexSelected;
                hexSelector.OnHexRightClicked -= HandleHexRightClicked;
            }

            if (GalacticTurnManager.Instance != null)
                GalacticTurnManager.Instance.OnPlanningPhase.RemoveListener(ResetMovement);
        }

        /// <summary>
        /// Clears per-turn movement tracking and restores all ship colors.
        /// Called at the start of each Planning phase.
        /// </summary>
        public void ResetMovement()
        {
            movedShipsThisTurn.Clear();
            ClearMovementRange();

            foreach (ShipInstance ship in allShips.Values)
            {
                if (ship == null) continue;
                RestoreShipColor(ship);
            }
        }

        private void ApplyMovedColor(ShipInstance ship)
        {
            if (!shipVisuals.TryGetValue(ship.instanceID, out GameObject visual)) return;
            MeshRenderer meshRenderer = visual.GetComponentInChildren<MeshRenderer>();
            if (meshRenderer == null || meshRenderer.material == null) return;

            Color movedColor = ship.team == ShipTeam.Player ? PlayerShipMovedColor : EnemyShipMovedColor;
            SetMeshColor(meshRenderer.material, movedColor);
        }

        private void RestoreShipColor(ShipInstance ship)
        {
            if (!shipVisuals.TryGetValue(ship.instanceID, out GameObject visual)) return;
            MeshRenderer meshRenderer = visual.GetComponentInChildren<MeshRenderer>();
            if (meshRenderer == null || meshRenderer.material == null) return;

            Color brightColor = ship.team == ShipTeam.Player ? PlayerShipColor : EnemyShipColor;
            SetMeshColor(meshRenderer.material, brightColor);
        }

        private static void SetMeshColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))     mat.SetColor("_Color",     color);
        }

        /// <summary>
        /// Tints all hex tiles within <paramref name="range"/> of <paramref name="center"/> with a blue highlight.
        /// </summary>
        public void ShowMovementRange(Vector2Int center, int range)
        {
            if (hexGrid == null) return;

            int gridWidth  = hexGrid.Grid.width;
            int gridHeight = hexGrid.Grid.height;

            for (int col = 0; col < gridWidth; col++)
            {
                for (int row = 0; row < gridHeight; row++)
                {
                    Vector2Int coords = new Vector2Int(col, row);
                    if (coords == center) continue;
                    if (HexUtils.HexDistance(center, coords) > range) continue;

                    GameObject hexObj = FindHexObject(col, row);
                    if (hexObj == null) continue;

                    MeshRenderer mr = hexObj.GetComponent<MeshRenderer>();
                    if (mr == null) continue;

                    // Instantiate a per-object material so sharedMaterial is never mutated
                    Material instanceMat = mr.material;
                    if (!originalHexColors.ContainsKey(hexObj))
                    {
                        Color original = instanceMat.HasProperty("_BaseColor")
                            ? instanceMat.GetColor("_BaseColor")
                            : instanceMat.HasProperty("_Color")
                                ? instanceMat.GetColor("_Color")
                                : Color.white;
                        originalHexColors[hexObj] = original;
                    }

                    Color tinted = originalHexColors[hexObj] * 0.6f + new Color(0f, 0.2f, 0.6f, 0f);
                    tinted.a = 1f;
                    SetMeshColor(instanceMat, tinted);
                    highlightedHexObjects.Add(hexObj);
                }
            }
        }

        /// <summary>
        /// Removes the movement-range blue highlight from all previously tinted hex tiles.
        /// </summary>
        public void ClearMovementRange()
        {
            foreach (GameObject hexObj in highlightedHexObjects)
            {
                if (hexObj == null) continue;
                MeshRenderer mr = hexObj.GetComponent<MeshRenderer>();
                if (mr == null) continue;

                if (originalHexColors.TryGetValue(hexObj, out Color original))
                    SetMeshColor(mr.material, original);
            }

            highlightedHexObjects.Clear();
            originalHexColors.Clear();
        }

        private GameObject FindHexObject(int col, int row)
        {
            if (hexGrid == null) return null;
            Transform hexTransform = hexGrid.transform.Find($"Hex_{col}_{row}");
            return hexTransform != null ? hexTransform.gameObject : null;
        }
    }
}
