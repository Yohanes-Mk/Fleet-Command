using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FleetCommand.Core
{
    /// <summary>
    /// Tracks the state of a single in-progress research project.
    /// </summary>
    [System.Serializable]
    public class ResearchProject
    {
        public TechnologyDefinition tech;
        public int turnsRemaining;
        public int labsAllocated;
    }

    /// <summary>
    /// Singleton MonoBehaviour that owns the research queue, tracks lab allocation,
    /// and processes turn-by-turn research progress.
    /// </summary>
    public class TechManager : MonoBehaviour
    {
        /// <summary>
        /// Gets the singleton instance of the tech manager.
        /// </summary>
        public static TechManager Instance { get; private set; }

        public List<TechnologyDefinition> unlockedTechs = new List<TechnologyDefinition>();
        public List<ResearchProject> activeResearch = new List<ResearchProject>();

        public int availableLabs = 1;
        public int totalLabs = 1;

        /// <summary>Fired when a technology finishes research. Passes the completed TechnologyDefinition.</summary>
        public UnityEvent<TechnologyDefinition> OnTechUnlocked = new UnityEvent<TechnologyDefinition>();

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
        /// Returns true when the technology can be started:
        /// not already unlocked, not already in activeResearch,
        /// previous tier in the same tree is unlocked (or tier == 1),
        /// and availableLabs > 0.
        /// </summary>
        public bool CanResearch(TechnologyDefinition tech)
        {
            if (tech == null)
            {
                Debug.LogError("TechManager.CanResearch: tech is null.", this);
                return false;
            }

            if (unlockedTechs.Contains(tech))
            {
                return false;
            }

            if (activeResearch.Exists(p => p.tech == tech))
            {
                return false;
            }

            if (availableLabs <= 0)
            {
                return false;
            }

            if (tech.tier > 1)
            {
                bool prerequisiteMet = unlockedTechs.Exists(t => t.tree == tech.tree && t.tier == tech.tier - 1);
                if (!prerequisiteMet)
                {
                    Debug.LogWarning($"TechManager.CanResearch: prerequisite for '{tech.techName}' (tree: {tech.tree}, tier: {tech.tier}) not met — no tier {tech.tier - 1} tech unlocked in this tree.", this);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Creates a ResearchProject for tech, clamping labs to availableLabs.
        /// Deducts labs from availableLabs. No-ops if CanResearch returns false.
        /// </summary>
        public void StartResearch(TechnologyDefinition tech, int labs)
        {
            if (!CanResearch(tech))
            {
                return;
            }

            int allocate = Mathf.Clamp(labs, 1, availableLabs);

            ResearchProject project = new ResearchProject
            {
                tech = tech,
                turnsRemaining = tech.baseTurns,
                labsAllocated = allocate
            };

            activeResearch.Add(project);
            availableLabs -= allocate;

            Debug.Log($"TechManager.StartResearch: Started research on '{tech.techName}' with {allocate} lab(s). Turns remaining: {project.turnsRemaining}.", this);
        }

        /// <summary>
        /// Removes project from activeResearch and returns its labsAllocated to availableLabs.
        /// Progress is intentionally not banked (discarded on cancel).
        /// </summary>
        public void CancelResearch(ResearchProject project)
        {
            if (project == null)
            {
                Debug.LogError("TechManager.CancelResearch: project is null.", this);
                return;
            }

            if (!activeResearch.Contains(project))
            {
                Debug.LogWarning("TechManager.CancelResearch: project not found in activeResearch — no changes made.", this);
                return;
            }

            activeResearch.Remove(project);
            availableLabs += project.labsAllocated;

            Debug.Log($"TechManager.CancelResearch: Cancelled research on '{project.tech?.techName}'. Labs returned: {project.labsAllocated}.", this);
        }

        /// <summary>
        /// Called by GalacticTurnManager during the Resolution phase.
        /// Decrements turnsRemaining on each active project by its labsAllocated.
        /// Calls CompleteResearch for any project whose turnsRemaining reaches &lt;= 0.
        /// Iterates a snapshot list to allow safe removal during iteration.
        /// </summary>
        public void ProcessResearchProgress()
        {
            List<ResearchProject> snapshot = new List<ResearchProject>(activeResearch);

            foreach (ResearchProject project in snapshot)
            {
                project.turnsRemaining -= project.labsAllocated;

                if (project.turnsRemaining <= 0)
                {
                    CompleteResearch(project);
                }
            }
        }

        /// <summary>
        /// Adds tech to unlockedTechs, returns labsAllocated to availableLabs,
        /// removes project from activeResearch, fires OnTechUnlocked, fires tech.OnUnlocked.
        /// </summary>
        public void CompleteResearch(ResearchProject project)
        {
            unlockedTechs.Add(project.tech);
            availableLabs += project.labsAllocated;
            activeResearch.Remove(project);

            OnTechUnlocked.Invoke(project.tech);

            if (project.tech != null)
            {
                project.tech.OnUnlocked.Invoke();
            }

            Debug.Log($"TechManager.CompleteResearch: '{project.tech?.techName}' research complete.", this);
        }
    }
}
