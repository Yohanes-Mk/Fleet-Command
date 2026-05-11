using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Singleton MonoBehaviour that creates, tracks, and visualizes all planets on the hex grid.
    /// </summary>
    public class PlanetManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the planet manager.
        /// </summary>
        public static PlanetManager Instance { get; private set; }

        /// <summary>
        /// The HexRenderer whose child transforms represent individual hex tiles.
        /// Assign the /HexGrid GameObject in the Inspector.
        /// </summary>
        public HexRenderer hexGrid;

        /// <summary>
        /// All planets currently registered in the galaxy.
        /// </summary>
        public List<Planet> planets = new List<Planet>();

        private Dictionary<PlanetOwner, Material> ownerMaterials = new Dictionary<PlanetOwner, Material>();

        // Fully saturated colors for the URP Unlit shader — not modulated by scene lighting.
        private static readonly Color PlayerColor  = new Color(0f,    1f,    1f,    1f); // bright cyan
        private static readonly Color AIColor      = new Color(0.5f,  0f,    0.5f,  1f); // dark purple
        private static readonly Color NeutralColor = new Color(1f,    0.85f, 0f,    1f); // bright yellow

        private static readonly Vector2Int[] PlanetPositions = new Vector2Int[]
        {
            new Vector2Int(1, 1), // index 0 — Player home
            new Vector2Int(8, 8), // index 1 — AI home
            new Vector2Int(1, 5),
            new Vector2Int(2, 8),
            new Vector2Int(3, 3),
            new Vector2Int(4, 6),
            new Vector2Int(5, 1),
            new Vector2Int(5, 8),
            new Vector2Int(6, 4),
            new Vector2Int(7, 2),
            new Vector2Int(7, 7),
            new Vector2Int(9, 4),
        };

        private static readonly int[] SpecialResourceIndices = new int[] { 2, 5, 8, 10 };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildOwnerMaterials();
        }

        private void Start()
        {
            // HexRenderer also runs in Start, so yield one frame to ensure all Hex_x_y
            // child GameObjects have been created before we search for them.
            StartCoroutine(PlacePlanetsNextFrame());
        }

        private IEnumerator PlacePlanetsNextFrame()
        {
            yield return null;
            PlacePlanets();
        }

        /// <summary>
        /// Populates the planets list with 12 fixed planets and renders them on the hex grid.
        /// </summary>
        public void PlacePlanets()
        {
            if (hexGrid == null)
            {
                Debug.LogError("PlanetManager cannot place planets because hexGrid is not assigned.", this);
                return;
            }

            planets.Clear();

            Debug.Log($"PlanetManager.PlacePlanets: hexGrid='{hexGrid.name}', childCount={hexGrid.transform.childCount}", this);

            string[] planetNames = new string[]
            {
                "Planet A", "Planet B", "Planet C", "Planet D",
                "Planet E", "Planet F", "Planet G", "Planet H",
                "Planet I", "Planet J", "Planet K", "Planet L"
            };

            for (int i = 0; i < PlanetPositions.Length; i++)
            {
                Planet planet = new Planet
                {
                    planetName = planetNames[i],
                    position = PlanetPositions[i],
                    owner = i == 0 ? PlanetOwner.Player : (i == 1 ? PlanetOwner.AI : PlanetOwner.Neutral)
                };

                planet.baseProduction[ResourceType.Metal] = Random.Range(10, 21);
                planet.baseProduction[ResourceType.Energy] = Random.Range(10, 21);
                planet.baseProduction[ResourceType.Food] = Random.Range(5, 16);

                if (System.Array.IndexOf(SpecialResourceIndices, i) >= 0)
                {
                    planet.hasSpecialResource = true;
                    planet.specialResourceType = "Exotics";
                }

                planets.Add(planet);
                VisualizePlanet(planet);
            }

            Debug.Log($"PlanetManager placed {planets.Count} planets.", this);
        }

        /// <summary>
        /// Returns the planet at the given hex coordinate, or null if none exists there.
        /// </summary>
        /// <param name="position">The hex grid coordinate to query.</param>
        public Planet GetPlanet(Vector2Int position)
        {
            foreach (Planet planet in planets)
            {
                if (planet.position == position)
                {
                    return planet;
                }
            }

            return null;
        }

        /// <summary>
        /// Changes a planet's owner and refreshes its tile color on the hex grid.
        /// </summary>
        /// <param name="position">The hex grid coordinate of the planet to claim.</param>
        /// <param name="newOwner">The faction that now owns the planet.</param>
        public void ClaimPlanet(Vector2Int position, PlanetOwner newOwner)
        {
            Planet planet = GetPlanet(position);
            if (planet == null)
            {
                Debug.LogWarning($"PlanetManager.ClaimPlanet: no planet found at {position}.", this);
                return;
            }

            planet.owner = newOwner;
            VisualizePlanet(planet);
        }

        /// <summary>
        /// Returns all planets currently owned by the player.
        /// </summary>
        public List<Planet> GetPlayerPlanets()
        {
            List<Planet> result = new List<Planet>();
            foreach (Planet planet in planets)
            {
                if (planet.owner == PlanetOwner.Player)
                {
                    result.Add(planet);
                }
            }

            return result;
        }

        /// <summary>
        /// Returns all planets currently owned by the AI.
        /// </summary>
        public List<Planet> GetAIPlanets()
        {
            List<Planet> result = new List<Planet>();
            foreach (Planet planet in planets)
            {
                if (planet.owner == PlanetOwner.AI)
                {
                    result.Add(planet);
                }
            }

            return result;
        }

        private void VisualizePlanet(Planet planet)
        {
            string childName = $"Hex_{planet.position.x}_{planet.position.y}";
            Transform hexTransform = hexGrid.transform.Find(childName);

            if (hexTransform == null)
            {
                Debug.LogWarning($"PlanetManager.VisualizePlanet: child '{childName}' not found under '{hexGrid.name}' (childCount={hexGrid.transform.childCount}). Skipping.", this);
                return;
            }

            MeshRenderer meshRenderer = hexTransform.GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                Debug.LogWarning($"PlanetManager.VisualizePlanet: no MeshRenderer on '{childName}'.", this);
                return;
            }

            if (!ownerMaterials.TryGetValue(planet.owner, out Material mat))
            {
                Debug.LogWarning($"PlanetManager.VisualizePlanet: no material cached for owner '{planet.owner}'.", this);
                return;
            }

            // Assign an instance copy so each planet hex gets its own material slot.
            meshRenderer.material = mat;

            Color appliedColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
            Debug.Log($"PlanetManager.VisualizePlanet: '{childName}' → owner={planet.owner}, shader='{mat.shader.name}', color={appliedColor}", this);
        }

        private void BuildOwnerMaterials()
        {
            // Unlit shader is lighting-independent — color is always fully visible.
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("PlanetManager: URP Unlit shader not found, falling back to Standard.", this);
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                Debug.LogError("PlanetManager: no usable shader found for planet materials.", this);
                return;
            }

            Debug.Log($"PlanetManager.BuildOwnerMaterials: using shader '{shader.name}'", this);

            ownerMaterials[PlanetOwner.Player]  = CreateOwnerMaterial(shader, PlayerColor);
            ownerMaterials[PlanetOwner.AI]      = CreateOwnerMaterial(shader, AIColor);
            ownerMaterials[PlanetOwner.Neutral]  = CreateOwnerMaterial(shader, NeutralColor);
        }

        private static Material CreateOwnerMaterial(Shader shader, Color color)
        {
            Material mat = new Material(shader);

            // URP Unlit uses _BaseColor; Standard uses _Color. Set both defensively.
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            // Ensure the surface is opaque and fully written to the depth buffer.
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 0f); // 0 = Opaque
            }

            return mat;
        }
    }
}
