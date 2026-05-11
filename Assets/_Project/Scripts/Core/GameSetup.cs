using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Initializes the game state by spawning fleets and setting resources based on a StartingCondition.
    /// </summary>
    public class GameSetup : MonoBehaviour
    {
        [Header("Starting Conditions")]
        [SerializeField] private StartingCondition playerCondition;

        [Header("Homeworld Setup")]
        [SerializeField] private Vector2Int playerHomeworld = new Vector2Int(1, 1);
        [SerializeField] private Vector2Int aiHomeworld = new Vector2Int(8, 8);

        private void Start()
        {
            StartCoroutine(InitializeGameCoroutine());
        }

        private IEnumerator InitializeGameCoroutine()
        {
            // Wait one frame to allow other singletons (PlanetManager, UnitManager, etc.) to initialize.
            yield return null;

            if (playerCondition == null)
            {
                Debug.LogError("GameSetup: playerCondition is null! Please assign a StartingCondition asset in the Inspector.", this);
                yield break;
            }

            SetupResources();
            SpawnFleets();
            SetupHomeworldImprovements();

            Debug.Log($"GameSetup: Initialization complete for {playerCondition.conditionName}.");
        }

        private void SetupResources()
        {
            if (ResourceManager.Instance == null)
            {
                Debug.LogError("GameSetup: ResourceManager instance not found.", this);
                return;
            }

            // Set Player Resources
            SetFactionResources(ResourceManager.Instance.playerResources, playerCondition);
            
            // Set AI Resources (mirroring player start as requested)
            SetFactionResources(ResourceManager.Instance.aiResources, playerCondition);

            Debug.Log("GameSetup: Resources initialized for both factions.");
        }

        private void SetFactionResources(Dictionary<ResourceType, int> stockpile, StartingCondition condition)
        {
            stockpile[ResourceType.Metal] = condition.startingMetal;
            stockpile[ResourceType.Energy] = condition.startingEnergy;
            stockpile[ResourceType.Food] = condition.startingFood;
            stockpile[ResourceType.Exotics] = condition.startingExotics;
            stockpile[ResourceType.Commerce] = condition.startingCommerce;
        }

        private void SpawnFleets()
        {
            if (UnitManager.Instance == null)
            {
                Debug.LogError("GameSetup: UnitManager instance not found.", this);
                return;
            }

            if (UnitManager.Instance.playerShips.Count > 0)
            {
                Debug.Log("GameSetup: skipping fleet spawn, ships already exist (returning from combat).");
                return;
            }

            // Player spread positions
            Vector2Int[] playerOffsets = {
                new Vector2Int(0, 0), // (1,1)
                new Vector2Int(0, 1), // (1,2)
                new Vector2Int(1, 0), // (2,1)
                new Vector2Int(1, 1), // (2,2)
                new Vector2Int(-1, 0), // (0,1) - Corrected based on (1,1) center: (1-1, 1) = (0,1)
                new Vector2Int(0, -1), // (1,0)
                new Vector2Int(-1, 1)  // (0,2)
            };

            // AI spread positions
            Vector2Int[] aiOffsets = {
                new Vector2Int(0, 0),  // (8,8)
                new Vector2Int(0, -1), // (8,7)
                new Vector2Int(-1, 0), // (7,8)
                new Vector2Int(-1, -1),// (7,7)
                new Vector2Int(1, 0),  // (9,8)
                new Vector2Int(0, 1),  // (8,9)
                new Vector2Int(1, -1)  // (9,7)
            };

            int playerSpawned = 0;
            int aiSpawned = 0;

            // Spawn Player Ships
            for (int i = 0; i < playerCondition.startingShips.Count; i++)
            {
                if (i >= playerOffsets.Length) break;
                
                Vector2Int pos = playerHomeworld + playerOffsets[i];
                UnitManager.Instance.SpawnShip(playerCondition.startingShips[i], pos, ShipTeam.Player);
                playerSpawned++;
            }

            // Spawn AI Ships (mirror composition)
            for (int i = 0; i < playerCondition.startingShips.Count; i++)
            {
                if (i >= aiOffsets.Length) break;

                Vector2Int pos = aiHomeworld + aiOffsets[i];
                UnitManager.Instance.SpawnShip(playerCondition.startingShips[i], pos, ShipTeam.Enemy);
                aiSpawned++;
            }

            Debug.Log($"GameSetup: Spawned {playerSpawned} player ships and {aiSpawned} enemy ships.");
        }

        private void SetupHomeworldImprovements()
        {
            if (PlanetManager.Instance == null)
            {
                Debug.LogError("GameSetup: PlanetManager instance not found.", this);
                return;
            }

            // Player Homeworld
            Planet playerPlanet = PlanetManager.Instance.GetPlanet(playerHomeworld);
            if (playerPlanet != null)
            {
                foreach (string improvement in playerCondition.homeworldImprovements)
                {
                    if (!playerPlanet.improvements.Contains(improvement))
                    {
                        playerPlanet.improvements.Add(improvement);
                    }
                }
            }

            // AI Homeworld (mirroring Shipyard_L1 from condition)
            Planet aiPlanet = PlanetManager.Instance.GetPlanet(aiHomeworld);
            if (aiPlanet != null)
            {
                foreach (string improvement in playerCondition.homeworldImprovements)
                {
                    if (!aiPlanet.improvements.Contains(improvement))
                    {
                        aiPlanet.improvements.Add(improvement);
                    }
                }
            }
        }
    }
}
