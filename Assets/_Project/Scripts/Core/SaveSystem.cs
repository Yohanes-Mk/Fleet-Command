using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace FleetCommand.Core
{
    /// <summary>
    /// Container for all game data that needs to be persisted.
    /// JSON compatible structure.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        // Galactic Turn Data
        public int currentTurn;
        public GalacticPhase currentPhase;

        // Resource Data (Flattened Dictionaries)
        public List<string> playerResourceKeys;
        public List<int> playerResourceValues;
        public List<string> aiResourceKeys;
        public List<int> aiResourceValues;

        // Planet Data
        public List<PlanetSaveData> planets;

        // Unit Data
        public List<ShipSaveData> ships;

        // Research Data
        public List<string> unlockedTechNames;
        public List<ResearchProjectSaveData> activeResearch;
        public int availableLabs;
        public int totalLabs;
    }

    [Serializable]
    public class PlanetSaveData
    {
        public string planetName;
        public Vector2Int position;
        public PlanetOwner owner;
        public List<string> improvements;
        public bool hasOutpost;
        public PlanetOwner outpostOwner;
        // baseProduction is a dictionary, flatten it
        public List<string> productionKeys;
        public List<int> productionValues;
    }

    [Serializable]
    public class ShipSaveData
    {
        public string instanceID;
        public string definitionName;
        public string customName;
        public int currentHP;
        public int currentShields;
        public Vector2Int gridPosition;
        public ShipTeam team;
        public DamageState damageState;
    }

    [Serializable]
    public class ResearchProjectSaveData
    {
        public string techName;
        public int turnsRemaining;
        public int labsAllocated;
    }

    /// <summary>
    /// Static utility class for serializing and deserializing game state to JSON.
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFolderName = "Saves";
        private const string FileExtension = ".json";

        /// <summary>
        /// Captures the current game state and writes it to a JSON file.
        /// </summary>
        /// <param name="saveName">The name of the save file (without extension).</param>
        public static void SaveGame(string saveName)
        {
            SaveData data = new SaveData();

            // 1. Galactic Turn
            if (GalacticTurnManager.Instance != null)
            {
                data.currentTurn = GalacticTurnManager.Instance.currentTurn;
                data.currentPhase = GalacticTurnManager.Instance.currentPhase;
            }

            // 2. Resources
            if (ResourceManager.Instance != null)
            {
                data.playerResourceKeys = new List<string>();
                data.playerResourceValues = new List<int>();
                foreach (var kvp in ResourceManager.Instance.playerResources)
                {
                    data.playerResourceKeys.Add(kvp.Key.ToString());
                    data.playerResourceValues.Add(kvp.Value);
                }

                data.aiResourceKeys = new List<string>();
                data.aiResourceValues = new List<int>();
                foreach (var kvp in ResourceManager.Instance.aiResources)
                {
                    data.aiResourceKeys.Add(kvp.Key.ToString());
                    data.aiResourceValues.Add(kvp.Value);
                }
            }

            // 3. Planets
            if (PlanetManager.Instance != null)
            {
                data.planets = new List<PlanetSaveData>();
                foreach (var planet in PlanetManager.Instance.planets)
                {
                    var pData = new PlanetSaveData
                    {
                        planetName = planet.planetName,
                        position = planet.position,
                        owner = planet.owner,
                        improvements = new List<string>(planet.improvements),
                        hasOutpost = planet.hasOutpost,
                        outpostOwner = planet.outpostOwner,
                        productionKeys = new List<string>(),
                        productionValues = new List<int>()
                    };

                    foreach (var kvp in planet.baseProduction)
                    {
                        pData.productionKeys.Add(kvp.Key.ToString());
                        pData.productionValues.Add(kvp.Value);
                    }
                    data.planets.Add(pData);
                }
            }

            // 4. Ships
            if (UnitManager.Instance != null)
            {
                data.ships = new List<ShipSaveData>();
                foreach (var ship in UnitManager.Instance.GetAllShips())
                {
                    data.ships.Add(new ShipSaveData
                    {
                        instanceID = ship.instanceID,
                        definitionName = ship.definition.name,
                        customName = ship.customName,
                        currentHP = ship.currentHP,
                        currentShields = ship.currentShields,
                        gridPosition = ship.gridPosition,
                        team = ship.team,
                        damageState = ship.damageState
                    });
                }
            }

            // 5. Research
            if (TechManager.Instance != null)
            {
                data.unlockedTechNames = TechManager.Instance.unlockedTechs.Select(t => t.name).ToList();
                data.activeResearch = TechManager.Instance.activeResearch.Select(p => new ResearchProjectSaveData
                {
                    techName = p.tech.name,
                    turnsRemaining = p.turnsRemaining,
                    labsAllocated = p.labsAllocated
                }).ToList();
                data.availableLabs = TechManager.Instance.availableLabs;
                data.totalLabs = TechManager.Instance.totalLabs;
            }

            string json = JsonUtility.ToJson(data, true);
            string directoryPath = Path.Combine(Application.persistentDataPath, SaveFolderName);
            
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string filePath = Path.Combine(directoryPath, saveName + FileExtension);
            File.WriteAllText(filePath, json);
            Debug.Log($"Game saved to: {filePath}");
        }

        /// <summary>
        /// Reads a save file and restores the game state.
        /// </summary>
        /// <param name="saveName">The name of the save file to load.</param>
        /// <returns>True if load was successful.</returns>
        public static bool LoadGame(string saveName)
        {
            string filePath = Path.Combine(Application.persistentDataPath, SaveFolderName, saveName + FileExtension);
            
            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"Save file not found: {filePath}");
                return false;
            }

            string json = File.ReadAllText(filePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            // 1. Galactic Turn
            if (GalacticTurnManager.Instance != null)
            {
                GalacticTurnManager.Instance.currentTurn = data.currentTurn;
                GalacticTurnManager.Instance.currentPhase = data.currentPhase;
            }

            // 2. Resources
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.playerResources.Clear();
                for (int i = 0; i < data.playerResourceKeys.Count; i++)
                {
                    if (Enum.TryParse(data.playerResourceKeys[i], out ResourceType type))
                    {
                        ResourceManager.Instance.playerResources[type] = data.playerResourceValues[i];
                    }
                }

                ResourceManager.Instance.aiResources.Clear();
                for (int i = 0; i < data.aiResourceKeys.Count; i++)
                {
                    if (Enum.TryParse(data.aiResourceKeys[i], out ResourceType type))
                    {
                        ResourceManager.Instance.aiResources[type] = data.aiResourceValues[i];
                    }
                }
            }

            // 3. Planets
            if (PlanetManager.Instance != null)
            {
                // We assume planets are already placed by PlanetManager.Start() or can be cleared and rebuilt.
                // The plan says "Capture planetName, position, owner, and improvements".
                // We'll update existing planets matching by position.
                foreach (var pData in data.planets)
                {
                    Planet planet = PlanetManager.Instance.GetPlanet(pData.position);
                    if (planet != null)
                    {
                        planet.owner = pData.owner;
                        planet.improvements = new List<string>(pData.improvements);
                        planet.hasOutpost = pData.hasOutpost;
                        planet.outpostOwner = pData.outpostOwner;
                        
                        planet.baseProduction.Clear();
                        for (int i = 0; i < pData.productionKeys.Count; i++)
                        {
                            if (Enum.TryParse(pData.productionKeys[i], out ResourceType type))
                            {
                                planet.baseProduction[type] = pData.productionValues[i];
                            }
                        }
                        
                        // Refresh visualization
                        PlanetManager.Instance.ClaimPlanet(planet.position, planet.owner);
                    }
                }
            }

            // 4. Ships
            if (UnitManager.Instance != null)
            {
                UnitManager.Instance.ClearAllShips();
                
                // Find all ShipDefinitions in the project
                ShipDefinition[] allDefs = Resources.FindObjectsOfTypeAll<ShipDefinition>();

                foreach (var sData in data.ships)
                {
                    ShipDefinition def = Array.Find(allDefs, d => d.name == sData.definitionName);
                    if (def != null)
                    {
                        ShipInstance ship = UnitManager.Instance.SpawnShip(def, sData.gridPosition, sData.team);
                        if (ship != null)
                        {
                            ship.instanceID = sData.instanceID;
                            ship.customName = sData.customName;
                            ship.currentHP = sData.currentHP;
                            ship.currentShields = sData.currentShields;
                            ship.damageState = sData.damageState;
                        }
                    }
                    else
                    {
                        Debug.LogError($"Could not find ShipDefinition: {sData.definitionName}");
                    }
                }
            }

            // 5. Research
            if (TechManager.Instance != null)
            {
                TechnologyDefinition[] allTechs = Resources.FindObjectsOfTypeAll<TechnologyDefinition>();

                TechManager.Instance.unlockedTechs.Clear();
                foreach (var techName in data.unlockedTechNames)
                {
                    TechnologyDefinition tech = Array.Find(allTechs, t => t.name == techName);
                    if (tech != null) TechManager.Instance.unlockedTechs.Add(tech);
                }

                TechManager.Instance.activeResearch.Clear();
                foreach (var pData in data.activeResearch)
                {
                    TechnologyDefinition tech = Array.Find(allTechs, t => t.name == pData.techName);
                    if (tech != null)
                    {
                        TechManager.Instance.activeResearch.Add(new ResearchProject
                        {
                            tech = tech,
                            turnsRemaining = pData.turnsRemaining,
                            labsAllocated = pData.labsAllocated
                        });
                    }
                }

                TechManager.Instance.availableLabs = data.availableLabs;
                TechManager.Instance.totalLabs = data.totalLabs;
            }

            Debug.Log($"Game loaded from: {filePath}");
            return true;
        }

        /// <summary>
        /// Returns a list of all save file names in the Saves directory.
        /// </summary>
        public static List<string> GetSaveFileNames()
        {
            string directoryPath = Path.Combine(Application.persistentDataPath, SaveFolderName);
            if (!Directory.Exists(directoryPath)) return new List<string>();

            string[] files = Directory.GetFiles(directoryPath, "*" + FileExtension);
            return files.Select(Path.GetFileNameWithoutExtension).ToList();
        }

        /// <summary>
        /// Convenience method for an automated save.
        /// </summary>
        public static void AutoSave()
        {
            SaveGame("Autosave");
        }
    }
}
