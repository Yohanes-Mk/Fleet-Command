--- Page 1 ---
Fleet Command: Strategic Conquest

Software Design Document (SDD)

Version: 1.0

Date: January 27, 2026

Technical Lead: Mark Gill

Target Platform: Unity 2022.3 LTS or newer

Status: Pre-Production

Table of Contents

1. Document Purpose
Technical Overview

Architecture Overview

YON

Core Systems
Data Structures
Scene Architecture

Input System

Al Integration

ee ND YY

Save System
10. Designer-Friendly Patterns

11. Implementation Guidelines

12. Testing Strategy

Document Purpose

This Software Design Document (SDD) outlines the technical architecture and implementation strategy for
Fleet Command: Strategic Conquest. Unlike the Game Design Document (GDD) which describes what the
game does, this document describes how it's built.

Target Audience

Â¢ Unity developers implementing the game
Â¢ Students learning game engine scripting

e Technical reviewers and collaborators


--- Page 2 ---
e Future maintainers of the codebase

Scope

This document covers:

e System architecture and design patterns

e Data structures and serialization

Â¢ Component responsibilities and communication
Â¢ Technical implementation details

Â¢ Code organization and standards

This document does NOT cover:

Â¢ Game mechanics and balance (see GDD)
e Art pipeline and asset creation
Â¢ Sound design and audio implementation

e Marketing or business requirements

Technical Overview
Technology Stack
Engine: Unity 2022.3 LTS

e Leverages Unity's MVC architecture naturally
Â¢ Scene-based game state management

Â¢ ScriptableObject data architecture

Language: C# 9.0+

e = Async/await for API calls
Â¢ Properties and auto-properties for clean data access

Â¢ Unity-specific patterns (MonoBehaviour, ScriptableObject)

Input: Unity Input System (New)

Â¢ Action-based input mapping

e Support for multiple control schemes


--- Page 3 ---
Â¢ Remappable controls
API Integration: Anthropic Claude API

eÂ¢ RESTful HTTP requests via UnityWebRequest or HttpClient
e JSON serialization for game state

e Asynce operations with proper error handling

Serialization: JSON
e Human-readable save files
e Easy debugging and editing

eÂ¢ Compatible with version control

Design Principles

1. Unity MVC Pattern Unity naturally follows Model-View-Controller:
Â¢ Model: ScriptableObjects and data classes
e View: GameObjects, UI, visual representation

Â¢ Controller: MonoBehaviour scripts managing logic

2. Separation of Concerns

Â¢ Game logic separate from presentation
e Data separate from behavior

e Systems communicate through well-defined interfaces

3. Designer-Friendly Architecture

e All balance values in Inspector-editable ScriptableObjects
Â¢ UnityEvents for designer-controlled behaviors

Â¢ No code changes required for balance tweaks

4. Testability

Â¢ Pure C# classes for game logic (testable without Unity)
e Manager classes with clear responsibilities

Â¢ Serializable game state for testing specific scenarios

5. Maintainability


--- Page 4 ---
e Clear naming conventions
e Single responsibility per class
Â¢ Documentation for complex systems

Â¢ Consistent code style

Architecture Overview

High-Level System Diagram

r
ae |
Persistent Layer |

(DontDestroyOnLoad - survives scene transitions)

GameStateManager |

[â€” Galactic Game State (planets, fleets, resources) |

/â€” Combat Game State (when in combat) |

Lâ€” Phase tracking (Menu/Galactic/Combat/Victory) |
|

FleetManager |

|â€” All ship instances |

[/â€” Battle group organization |

L_ Deployment selection |

|â€” Research progress |
|â€” Unlocked technologies |
Lâ€” Lab allocation |

ResourceManager |
[/â€” Galactic resource stockpile |
[/â€” Per-turn income tracking |

'â€”â€” Production costs

AlIManager |
-â€” Claude API integration |
[-â€” Game state serialization |

[-â€” Decision parsing |

|
|
|
|
|
|
|
|
|
|
|
| TechManager |
|
|
|
|
|
|
|
|
|
|

'â€” Fallback AI behaviors |
| |



--- Page 5 ---
-â€”â€”WT_.H#_â€”_,

| |
a
Galactic Map Scene | | Combat Scene |
DS

Manager Pattern

All persistent managers follow the singleton pattern and survive scene transitions:

r

esharp

public class GameStateManager : MonoBehaviour {
private static GameStateManager instance;
public static GameStateManager Instance {
get {
if (instance == null) {
_ instance = FindObjectOfType<GameStateManager>();
}

return instance;

private void Awake() {
if (instance != null && _instance != this) {
Destroy(gameObject);
return;
}
_instance = this;

DontDestroyOnLoad(gameObject);

Communication Patterns

1. Direct References

Â¢ Used within single systems

Â¢ Example: CombatTurManager â€” DeckManager

2. UnityEvents

e Cross-system communication

e Designer-configurable responses



--- Page 6 ---
e Example: OnTurmmEnd event triggers multiple systems

3. Static Accessors

Â¢ Managers accessible globally

e Example: GameStateManager.Instance.GetCurrentTurn()

Core Systems

1. GameStateManager

Responsibility: Central authority for game state and phase management

Key Components:
a

esharp

public class GameStateManager : MonoBehaviour {

public enum GamePhase {
MainMenu,
GalacticMap,
Combat,

Victory

public GamePhase currentPhase;

public GalacticGameState galacticState;

public CombatGameState combatState;

public UnityEvent<GamePhase> OnPhaseChanged;

public void TransitionToPhase(GamePhase newPhase);
public void SaveGame(string filename);

public void LoadGame(string filename);

public string SerializeForAIQ);

X /

Responsibilities:


--- Page 7 ---
e Track current game phase

Â¢ Own authoritative game state data

Â¢ Coordinate scene transitions

Â¢ Serialize/deserialize for saves and API

e Emit phase change events

2. FleetManager
Responsibility: Manage all ships, battle groups, and fleet composition

Key Components:

(CO

esharp

public class FleetManager : MonoBehaviour {

Co
â‚¬

blic List<ShipInstance> playerFleet;

=]

ublic List<BattleGroup> battleGroups;

=)

ublic List<ShipInstance> deployedShips;

public UnityEvent<ShipInstance> OnShipDestroyed;
public UnityEvent<ShipInstance> OnShipLevelUp;
public UnityEvent<BattleGroup> OnGroupMoved;

public ShipInstance CreateShip(ShipDefinition definition, string customName);
public void AssignShipToGroup(ShipInstance ship, BattleGroup group);
public List<ShipInstance> GetShipsInRange(Vector2 Int position, int range);

public int CalculateFleetCapacity(List<ShipInstance> ships);

XQ S

Responsibilities:
Â¢ Create and destroy ship instances
Â¢ Organize ships into battle groups
Â¢ Track ship locations and states

Â¢ Validate fleet composition rules


--- Page 8 ---
e Provide ship data to other systems

3. DeckManager

Responsibility: Build and manage combat decks during battles

Key Components:

r

esharp
public class DeckManager : MonoBehaviour {
public List<CardInstance> deck;

public List<CardInstance> hand;

public List<CardInstance> discardPile;

public int handSize = 8;

public int maxPlaysPerTurn = 5;

public UnityEvent<CardInstance> OnCardDrawn;

=)
<

blic UnityEvent<CardInstance> OnCardPlayed;
blic UnityEvent OnDeckShuffled;

=]
i=]

=]
c=

blic void BuildDeck(List<ShipInstance> ships, List<CardDefinition> fleetCards);
blic void DrawToHandSize(Q);

-]
cj

=]

ublic void PlayCard(CardInstance card, CardTarget target);
public void ShuffleDeckQ);

X

Responsibilities:
Â¢ Construct deck from ship contributions
Â¢ Manage draw/discard piles
e Handle card play validation
e Track card state (disabled ships = dead cards)

e Provide deck statistics

4. GalacticTurnManager

Responsibility: Manage turn flow on the galactic map


--- Page 9 ---
Key Components:

r

esharp

public class GalacticTurnManager : MonoBchaviour {
public enum GalacticPhase {
Planning,
Execution,

Resolution

~

public int currentTurn = 1;

public GalacticPhase currentPhase = GalacticPhase.Planning;

i=]

public UnityEvent OnTurnStart;
public UnityEvent OnPlanningPhase;
public UnityEvent OnExecutionPhase;

public UnityEvent OnResolutionPhase;

<

public UnityEvent OnTurnEnd;

<

public void AdvancePhase();
public void ProcessMovementOrders();

public void ResolveProductionQ;

public void CheckForEncounters();

XR

Responsibilities:
e Track current turn number
Â¢ Manage turn phases
e Execute movement orders
Â¢ Trigger production completion
Â¢ Detect combat encounters

e Call AI for decisions

5. CombatTurnManager

Responsibility: Manage turn flow during tactical combat

Key Components:


--- Page 10 ---
X

esharp

public class CombatTurnManager : MonoBehaviour {
public int combatTurn = 1;

public bool isPlayerTurn = true;

public UnityEvent OnCombatStart;
public UnityEvent OnPlayerTurnStart;
public UnityEvent OnEnemyTurnStart;

public UnityEvent OnCombatEnd;

public void StartCombat(List<ShipInstance> playerShips, List<ShipInstance> enemyShips);
public void EndPlayerTurn();
public void ResolveCardEffects();

public void Check VictoryConditionsQ);

Responsibilities:

6.

e Initialize combat state

e Alternate between player and AI turns

Â¢ Resolve card effects and damage

Â¢ Update lasting effects (duration countdown)
Â¢ Check for victory/defeat

e Return to galactic map on combat end

TechManager

Responsibility: Track research progress and technology unlocks

Key Components:

rc

esharp



--- Page 11 ---
public class TechManager : MonoBehaviour {

public List<TechnologyDefinition> unlockedTechs;

public List<ResearchProject> activeResearch;

public List<ResearchProject> queuedResearch;

public int availableLabs;

public int totalLabs;

public UnityEvent<TechnologyDefinition> OnTechUnlocked;
public UnityEvent<ResearchProject> OnResearchStarted;

public UnityEvent<ResearchProject> OnResearchCompleted;

public bool CanResearch(TechnologyDefinition tech);
public void StartResearch(TechnologyDefinition tech, int labsAllocated);

public void CancelResearch(ResearchProject project);

public void ProcessResearchProgress();

X

Responsibilities:
e Track unlocked technologies
eÂ¢ Manage research lab allocation
e Process research timers
e Validate tech prerequisites
e Apply tech effects on unlock

e Emit unlock events for systems to respond

7. ResourceManager

Responsibility: Track and manage galactic resources

Key Components:

esharp


--- Page 12 ---
public class ResourceManager : MonoBehaviour {

public Dictionary<ResourceType, int> resources;

public Dictionary<ResourceType, int> incomePerTurn;

public UnityEvent<ResourceType, int> OnResourceChanged;

public UnityEvent OnIncomeLow;

<

public bool CanA fford(Dictionary<ResourceType, int> cost);

Pp
public void AddResources(Dictionary<ResourceType, int> gain);
Pp

i=]

blic void SpendResources(Dictionary<ResourceType, int> cost);

i=]

blic void CalculateIncome(List<Planct> planets);

Responsibilities:

e Maintain resource stockpile
e Calculate per-turn income from planets
e Validate resource costs

e Track resource changes for UI updates

8. AIManager

Responsibility: Interface with Claude API for opponent decisions

Key Components:

X ee,

esharp



--- Page 13 ---
public class AIManager : MonoBehaviour {
private const string API_URL = "https://api.anthropic.com/v1/messages";
private const string MODEL = "claude-sonnet-4-20250514";

public UnityEvent<AIDecision> OnDecisionReceived;

public UnityEvent<string> OnAPIError;

public async Task<AIDecision> GetStrategicDecision(GalacticGameState state);
public asyne Task<AIDecision> GetCombatDecision(CombatGameState state);
public AlDecision GetFallbackDecision(GameState state);

private string SerializeGameState(GameState state);

private AIDecision ParseAPIResponse(string json);

Responsibilities:
Â¢ Serialize game state to JSON
e Make HTTP requests to Claude API
e Parse API responses into decisions
e Handle API errors gracefully
e Provide fallback AI when offline

e Track API usage and costs (for teaching)

X es

Data Structures

ScriptableObject Definitions

Ship Definition:

cr

esharp



--- Page 14 ---
XxX

[CreateAssetMenu(menuName = "Fleet Command/Ship Definition")]

public class ShipDefinition : ScriptableObject {

[Header("Identity")]
public string shipName;
public ShipType type;

public Sprite icon;

[Header("Stats")]

public int baseHP = 100;
public int baseShields = 50;
public int speed = 2;

public int fleetCapacityCost = 1;

[Header("Cards")]
public List<CardDefinition> starterCards; // Ships begin with these

public List<CardDefinition> cardPool; // Available through leveling

[Header("Construction")]

public Dictionary<ResourceType, int> buildCost;

public int buildTurns = 2;

Card Definition:

r

esharp



--- Page 15 ---
[CreateAssetMenu(menuName = "Fleet Command/Card Definition")]
public class CardDefinition : ScriptableObject {
Header("Identity")]

public string cardName;

=]

public Sprite artwork;
TextArea(3, 5)]

public string description;

Header("Card Type")]
ublic CardType type;

oS

public bool isFleetCard = false;

public bool canUpgrade = true;

[Header("Effects")]
public CardEffect[] effects;

public bool oncePerEncounter = false;

[Header("Upgrade Chain")]
public CardDefinition[] upgradeChain;

XR

Card Effect:

r

esharp



--- Page 16 ---
XY

[System. Serializable]

public class CardEffect {
public CardEffectType effectType;
public int value;
public TargetType target;

public int duration;

public enum CardEffectType {
DealDamage,
HealHP,
AddShields,
DrawCards,
DiscardCards,
ModifyDamage,
ModifyDefense,
ModifySpeed

public enum TargetType {
Self,
SingleEnemy,
AllEnemies,
SingleAlly,
AllAllies,
Fleet

Technology Definition:

r

esharp



--- Page 17 ---
[CreateAssetMenu(menuName = "Fleet Command/Technology")]
public class TechnologyDefinition : ScriptableObject {
[Header("Identity")]
public string techName;
public TechTree tree; // /ndustry, Exploration, Military, Humanity
public int tier; // /-8
public Sprite icon;
TextArea(3, 5)]

public string description;

Header("Research")]

public int baseTurns = 5; // fier * 5

Header("Unlocks")]
public List<CardDefinition> cardsToUnlock;
public List<ImprovementDefinition> improvementsToUnlock;

public List<ShipDefinition> shipsToUnlock;

[Header("Effects")]
public UnityEvent OnUnlocked; // Designer wires effects here

XxX

Game Balance ScriptableObject:

r

esharp



--- Page 18 ---
[CreateAssetMenu(menuName = "Fleet Command/Game Balance")]
public class GameBalance : ScriptableObject {

[Header("Fleet Rules")]

public int startingFleetCapacity = 15;

public int maxFleetCapacity = 25;

public int maxShipsOwned = 60;

public int maxDreadnaughtsPerF leet = 1;

public int maxShipsOfTypePerFleet = 2;

public int minShipsToEngage = 3;

[Header("Combat")]

public int handSize = 8;

public int maxCardsPerTurn = 5;

Header("Ship Costs")]
public ShipCostData[] shipCosts;

Header("Damage Thresholds")]

public float shieldFailureThreshold = 0.75f;
public float hullBreachThreshold = 0.50f;
public float weaponsFailureThreshold = 0.25f;

=]

public float engineFailureThreshold = 0.0f;

-]

Header("Research")]

public int baseTurnsPerTier = 5;

public float neutralTreeMultiplier = 1.5f;

public float opposedTreeMultiplier = 2.0f;

Runtime Data Classes

Ship Instance:

esharp



--- Page 19 ---
[System. Serializable]

public class ShipInstance {
public string instanceID; // Unique identifier
public ShipDefinition definition;

public string customName; // Player-assigned name

// Current state

public int currentHP;
public int maxHP;
public int currentShields;
public int maxShields;
public int level = 1;

public DamageState damageState = DamageState.Operational;

// Card progression

public Dictionary<CardDefinition, CardData> learnedCards;

// Location

public int battleGroupID; // Which group this ship belongs to
public Vector2Int position; // Only relevant if not in group

// Experience (future feature)

public int xp = 0;

// Serialization constructor

public ShipInstance(ShipDefinition def, string name) {
instanceID = System.Guid.NewGuidQ). ToStringQ;
definition = def;
customName = name;
maxHP = def.baseHP;
currentHP = maxHP;
maxShields = def. baseShields;
currentShields = maxShields;
learnedCards = new Dictionary<CardDefinition, CardData>Q);
InitializeStarterCards();

private void InitializeStarterCards() {
foreach (var card in definition.starterCards) {
learnedCards[card] = new CardData {
baseCard = card,
upgradeLevel = 0,

copiesInDeck = |


--- Page 20 ---
X J

Card Data:

222222 Lâ€”Lâ€”
esharp

[System. Serializable]

public class CardData {
public CardDefinition baseCard;
public int upgradeLevel;

public int copiesInDeck;

public bool IsMaxedOut() {
if (!baseCard.canUpgrade) {
return copiesInDeck >= 3;

}

return upgradeLevel >= 3 && copiesInDeck >= 3;

public CardDefinition GetCurrentCard() {
if (upgradeLevel == 0) return baseCard;

return baseCard.upgradeChain[upgradeLevel - 1];

X /

Battle Group:

r

esharp



--- Page 21 ---
[System. Serializable]
public class BattleGroup {
public int groupID;
public string groupName;
public List<ShipInstance> ships;
public Vector2Int position;

public int GetGroupSpeed() {

if (ships.Count == 0) return 0;

return ships.Min(s => s.definition.speed);

public int GetFleetCapacity() {

return ships.Sum(s => s.definition.fleetCapacityCost);

XR

Galactic Game State:

r

esharp



--- Page 22 ---
[System. Serializable]
public class GalacticGameState {
public int currentTurn = 1;

public GalacticTurnManager.GalacticPhase currentPhase;

// Resources
public Dictionary<ResourceType, int> playerResources;

public Dictionary<ResourceType, int> aiResources;

// Planets

public List<Planet> planets;

// Fleets
public List<BattleGroup> playerGroups;
public List<BattleGroup> aiGroups;

// Tech
public List<string> playerUnlockedTechs; // Tech names or IDs
public List<ResearchProject> playerActiveResearch;

public List<string> aiUnlockedTechs;

// Serialization

public string ToJson() {
return JsonUtility.ToJson(this, true);

public static GalacticGameState FromJson(string json) {

return JsonUtility.FromJson<GalacticGameState>(json);

X

Combat Game State:

rc

esharp



--- Page 23 ---
[System. Serializable]
public class CombatGameState {
public int combatTurn = 1;

public bool isPlayerTurn = true;

// Combatants
public List<ShipInstance> playerShips;

public List<ShipInstance> enemyShips;

// Deck state
public List<CardInstance> playerDeck;
public List<CardInstance> playerHand;

public List<CardInstance> playerDiscard;

Active effects (buffs/debuffs with duration)
public List<ActiveEffect> activeEffects;

Serialization

public string ToJsonQ) {
return JsonUtility.ToJson(this, true);

X

Card Instance:

(Co
csharp

[System. Serializable]
public class CardInstance {
public string instanceID;
public CardDefinition definition;
public ShipInstance sourceShip; // nu/l if fleet card

public bool isDisabled; // true if source ship is disabled

public CardInstance(CardDefinition def, ShipInstance source = null) {
instanceID = System.Guid.NewGuid(). ToStringQ);
definition = def;
sourceShip = source;
isDisabled = false;

YL
s

Ce )
Planet:



--- Page 24 ---
rc
esharp

[System. Serializable]

public class Planet {
public string planetName;
public Vector2Int position;

public PlanetOwner owner = PlanetOwner.Neutral;

public Dictionary<ResourceType, int> baseProduction;
public bool hasSpecialResource = false;

public string specialResourceType;

<

public List<Improvement> improvements;

public bool hasOutpost = false;

public PlanetOwner outpostOwner;

public List<ConstructionProject> constructionQueue;

Scene Architecture

Scene Structure

1. MainMenu Scene

Purpose: Entry point, persistent manager initialization

Hierarchy:


--- Page 25 ---
MainMenu

J PersistentManagers (DontDestroyOnLoad)
| |â€” GameStateManager
| [- FlectManager

| [-â€” TechManager

| [/â€” ResourceManager

| LH ATManager

[â€”UuI

| /â€” Canvas

| FE TitleScreen

| KE StartGamePanel

| [/â€” StartingConditionButtons
| Lâ€” $tartButton

| /â€” LoadGamePanel

| L_ OptionsPanel

|

â€” EventSystem

/â€” AudioManager
L_ Camera

Key Scripts:

Â¢  (MainMenuController.cs }: Handles UI navigation
e (StartGameSetup.cs): Configures starting condition, transitions to GalacticMap
e (SaveFileManager.cs): Lists and loads save files

Scene Load Flow:

â€”

Initialize all persistent managers

2. Load configuration (GameBalance ScriptableObject)

Ww

Wait for player input
4. On"New Game": Apply starting condition â€” Load GalacticMap

5. On"Load Game": Deserialize save file + Load appropriate scene

2. GalacticMap Scene
Purpose: Strategic layer gameplay

Hierarchy:


--- Page 26 ---
GalacticMap

|â€” GridManager

| |â€” HexGrid (procedural or prefab-based)
| Lâ€” GridVisuals

| Planets

| [/â€” Planet_01 (with visuals, interaction)

|; Planet_02

_â€”
[/e Fleets
| [-â€” PlayerFleetVisuals (instantiated at runtime)
| L_ A|IFleetVisuals (instantiated at runtime)
[â€” UI

| -â€”â€” Canvas

| /â€” TopBar (resources, turn, tech button)
| |-â€” SidePanel

| | }â€” PlanetDetailPanel

| | L_ FleetDetailPanel

| /â€” TechTreePanel (overlay)

| /â€” FleetManagementPanel (overlay)
| â€˜a ShipDetailPanel (overlay)

| Lâ€” EndTurnButton

| -â€”EventSystem

[J CameraController (pan, zoom)

[â€” GalacticTurnManager

[/eâ€” PlanetManager

|-â€” MovementController

Lâ€” SensorManager

X

Key Scripts:

Â¢ (GalacticTurnManager.cs): Turn flow, phase management

. (HexGridManager.cs): Grid coordinates, pathfinding, line-of-sight
. (PlanetManager.cs) Planet state, improvements, production

. (MovementController.cs): Fleet movement orders, path display

. (SensorManager.cs): Fog of war, vision calculations

. (GalacticUIController.cs): UI panel management

Scene Flow:

1. Load galactic state from GameStateManager

2. Instantiate planet visuals at grid positions


--- Page 27 ---
Instantiate fleet visuals for battle groups

FY

Planning Phase: Player issues orders
Execution Phase: Resolve movement, check encounters

Resolution Phase: Production, tech progress, income

ena y

If turn complete: Increment turn, return to Planning

If encounter detected: Package combat data â€” Load TacticalCombat

3. TacticalCombat Scene
Purpose: Card-based ship combat

Hierarchy:

r
TacticalCombat
|~ Battlefield
| [-â€” PlayerShipPositions (visual ship representations)
| [/â€” EnemyShipPositions
| 'â€” EffectsContainer (VFX for attacks, shields, etc.)
|/â€”uI

| |â€” Canvas

| /â€” TopBar (turn, phase indicator)

| /â€” EnemyStatusPanel (ship HP bars)

| /â€” PlayerStatusPanel (ship HP bars)

| /â€” HandDisplay (8 card slots)

| | H- CardSlot_01

| | HE CardSlot_02

| | | tâ€”..

| | PlayCardButton

| |-â€” EndTurnButton

| |-â€” WithdrawButton

| _ DeckInfoPanel (cards remaining, discard pile)

| lL EventSystem

Je CameraController (fixed or slight rotation)
[/e- CombatTurnManager

[â€” DeckManager

/â€” CombatUIManager

L_ VFX Manager

XM

Key Scripts:

Â¢ (CombatTurnManager.cs ): Combat turn flow, victory checks


--- Page 28 ---
. (DeckManager.cs): Deck, hand, discard management
(CardPlayController.cs): Card selection, targeting, validation

. (DamageCalculator.cs): Resolve damage, apply effects

. (ShipVisualController.cs): Update ship visuals based on damage state
Â© (CombatUIController.cs): UI updates, hand display

Scene Flow:

1. Receive combat parameters from GameStateManager
2. Initialize DeckManager: build deck from selected ships
3. Instantiate ship visuals on battlefield
4. Draw initial hand (8 cards)
5. Player Turn:
e Select up to 5 cards
e Play cards (with targeting if needed)
e Resolve effects
e End turn
6. Enemy Turn:
e Alselects cards (via AIManager)
e Resolve AI effects
e End turn
7. Update lasting effects (countdown durations)
8. Check victory/defeat conditions

9. If combat ends: Package results â€” Return to GalacticMap

Input System

Input Action Asset Structure

Input Actions Asset: ( FleetCommandInputs.inputactions

Action Maps:

1. UI (Active in all scenes)


--- Page 29 ---
Actions:

- Navigate (D-Pad/WASD/Atrrows)
- Submit (Enter/Space/Button A)

- Cancel (Escape/Button B)

- Point (Mouse position)

- Click (Left Mouse/Touch)

- RightClick (Right Mouse)

X /

2. Galactic Map
aS
Actions:

- SelectPlanet (Click on planet)

- SelectFleet (Click on fleet)

- MoveFleet (Right-click destination)
- CameraMove (WASD or edge pan)
- CameraZoom (Mouse wheel)

- OpenTechTree (T key)

- OpenFleetManager (F key)

- EndTurn (Enter or button)

X /

3. Combat
ss
Actions:

- SelectCard (Click on card)

- TargetShip (Click on ship)

- PlaySelectedCards (Space or button)
- EndCombatTurn (Enter or button)

- Withdraw (Escape or button)

X )
Input Handler Example
(â€” >)

esharp



--- Page 30 ---
public class GalacticInputHandler : MonoBehaviour {
private PlayerInput playerInput;
private InputAction selectAction;

private InputAction moveAction;

private void Awake() {
playerInput = GetComponent<PlayerInput>();
selectAction = playerInput.actions["SelectPlanet"];

moveAction = playerInput.actions["MoveFleet"];

selectAction.performed += OnSelectPerformed;

moveAction.performed += OnMovePerformed;

private void OnSelectPerformed(InputAction.CallbackContext context) {
Vector2 mousePos = Mouse.current.position.Read Valuc();

Ray ray = Camera.main.ScreenPointToRay(mousePos);

if (Physics.Raycast(ray, out RaycastHit hit)) {
if (hit.collider. TryGetComponent<Planet>(out var planet)) {
Handle planet selection
}
else if (hit.collider. TryGetComponent<FleetVisual>(out var fleet)) {

Handle fleet selection

private void OnMovePerformed(InputAction.CallbackContext context) {

Handle fleet movement order

private void OnDestroy() {
selectAction.performed -= OnSelectPerformed;

moveAction.performed -= OnMovePerformed;

AI Integration

Claude API Architecture


--- Page 31 ---
Purpose: Generate intelligent strategic and tactical decisions for AI opponent

API Communication Flow

â€”â€”_â€”_â€”_â€”_â€”_â€”_â€”_____â€”___â€”_â€”_â€”_â€”_â€”_â€”_â€”_â€”_â€”_â€”_â€” aaa.
Game State

GameStateManager.SerializeForAI()

JSON representation of current state

Â¥

AIManager.GetDecision(JSON)

Â¥

HTTP POST to Claude API

Â¥

Await response (2-5 seconds)

Â¥

Parse JSON response to AIDecision

Apply decision to game state

Serialization Strategy

Strategic Decision Context:

json



--- Page 32 ---
{
"game_type": "strategic",
"turn": 15,
"ai resources": {
"metal": 500,
"exotics": 120,
"food": 300,
"energy": 400,

"commerce": 150

}s
"ai_planets": [
{
"name": "Homeworld",
"position": {"x": 0, "y": 0},
"production": {"metal": 50, "energy": 40},
"improvements": ["Shipyard_L2", "ResearchLab_L1"]
}
],
"ai fleets": [
{
"group_id": 1,
"position": {"x": 3, "y": 2},
"ships": ["Battleship", "Destroyer", "Destroyer", "Frigate"],
"fleet_capacity": 9
}
1

"player_visible_info": {
"planets_controlled": 4,
"visible_fleets": [
{"position": {"x": 5, "y": 3}, "estimated_capacity": 12}
]
I
"available actions": [
{"type": "move fleet", "group id": 1, "valid_destinations": [...]},
{"type": "build_ship", "planet": "Homeworld", "ship_types": ['"Frigate", "Destroyer"]},
{"type": "research", "available techs": ["Military T2", "Industry _T1"]}

]
}

SS

Tactical Combat Context:

json



--- Page 33 ---
{

"game_type": "combat",

"combat_turn": 3,

"is ai_turn": true,

"ai_fleet": {

"ships": [

t
"type": "Destroyer",
"hp": 120,
"max_hp": 150,
"shields": 30,
"damage state": "Operational"

a)
Â§

]
}
"ai hand": [
{
"card_name": "Tactical Strike",
"type": "Attack",
"effects": [{"type": "DealDamage", "value": 25, "target": "SingleEnemy"}]
}
1,
"enemy_fleet": {
"ships": [
{
"type": "Battleship",
"hp": 180,
"max_hp": 250,
"shields": 50,
"damage state": "ShieldFailure"

a)
sf

]
}
"valid_plays": [
{"card_index": 0, "valid_targets": [0, 1]},
{"card_index": 1, "valid_targets": [0]}
]
}

API Request Implementation

csharp



--- Page 34 ---
public class AIManager : MonoBehaviour {
private const string API_URL = "https://api.anthropic.com/v1/messages";
private const string MODEL = "claude-sonnet-4-20250514";

public async Task<AIDecision> GetStrategicDecision(GalacticGameState state) {
string gameStateJson = SerializeStrategicState(state);

string systemPrompt = "You are an AI admiral commanding a space fleet...";

var request = new APIRequest {
model = MODEL,
max_tokens = 1000,
messages = new[] {
new Message {

role = "user",

content = $"Analyze this game state and return your strategic decision as JSON:\n{gameStateJson}"

}
}

try {
string responseJson = await SendAPIRequest(request);
return ParseStrategicDecision(responseJson);

}

catch (Exception e) {
Debug.LogError($"API Error: {e.Message}");

return GetFallbackStrategicDecision(state);

private async Task<string> SendAPIRequest(APIRequest request) {
using (UnityWebRequest www = new UnityWebRequest(APL URL, "POST")) {
byte[] bodyRaw = System.Text.Encoding. UTF8.GetBytes(JsonUtility. ToJson(request));
www.uploadHandler = new UploadHandlerRaw(bodyRaw);
www.downloadHandler = new DownloadHandlerBuffer();
www.SetRequestHeader("Content-Type", "application/json");
www.SetRequestHeader("anthropic-version", "2023-06-01");

// Note: API key should be retrieved securely, not hardcoded

await www.SendWebRequest();

if (www.result != UnityWebRequest.Result.Success) {

throw new Exception(www.error);


--- Page 35 ---
return www.downloadHandler.text;

private AlDecision ParseStrategicDecision(string json) {

return JsonUtility.FromJson<A|Decision>(json);

private AlDecision GetFallbackStrategicDecision(GalacticGameState state) {

return new AlDecision {
action = "build_ship",
parameters = new Dictionary<string, object> {
{"ship_type", "Frigate"},
{"planet", state.aiPlanets[0].planetName}

Fallback AI Behavior

When API is unavailable or errors occur, fallback to simple rule-based AI:
Strategic Rules:

1. Ifresources > threshold: Build ships at random planet
2. Ifenemy fleet within 3 hexes: Move nearest fleet to intercept
3. Ifno active research: Start researching lowest available tier

4. Default: Move fleets toward nearest unclaimed planet

Combat Rules:

1. Target lowest HP enemy ship
2. Prioritize attack cards
3. Use defense cards if own HP < 50%

4. Withdraw if own fleet capacity < 30% of starting



--- Page 36 ---
Save System

Save File Structure

File Location: (Application.persistentDataPath/Saves/)

File Format: JSON (human-readable, version control friendly)

Save File Example:

(- >)

json

{

"save_version": "1.0",

"timestamp": "2026-01-27T 14:30:00",

"game name": "Campaign 001",

"galactic state": {
"current_turn": 45,
"current_phase": "Planning",
"player_resources": {...},
"ai_resources": {...},
"planets": [...],
"player_groups": [...],
"ai_groups": [...]

}s

"tech_state": {
"player_unlocked": [...],
"player_researching": [...],
"ai unlocked": [...]

}

"fleet_state": {
"player_ships": [...],
"ai ships": [...]

}

}
QC )

Save/Load Implementation

r

cesharp



--- Page 37 ---
public class SaveSystem {
private static string SaveDirectory =>

Path.Combine(Application.persistentDataPath, "Saves");

public static void SaveGame(string saveName) {
if (!Directory.Exists(SaveDirectory)) {
Directory.CreateDirectory(SaveDirectory);

var saveData = new SaveData {
save Version = "1.0",
timestamp = System.DateTime.Now. ToString("o"),
gameName = saveName,
galacticState = GameStateManager.Instance.galacticState,
techState = TechManager.Instance.GetSaveData(),
fleetState = FleetManager.Instance.GetSaveData()

}

string json = JsonUtility. ToJson(saveData, true);
string filePath = Path.Combine(SaveDirectory, $" {saveName} json");
File. WriteAllText(filePath, json);

Debug.Log($"Game saved to {filePath}");

public static void LoadGame(string saveName) {

string filePath = Path.Combine(SaveDirectory, $" {saveName} json");

if (!File.Exists(filePath)) {
Debug.LogError($"Save file not found: {filePath}");

return;

string json = File.ReadAIIText(filePath);

SaveData saveData = JsonUtility.FromJson<SaveData>(json);

// Validate version compatibility
if (saveData.saveVersion != "1.0") {

Debug.LogWarning("Save file version mismatch. Attempting to load anyway.");

// Restore state to managers

GameStateManager. Instance.LoadState(saveData.galacticState);


--- Page 38 ---
TechManager.Instance.LoadState(saveData.techState);
FleetManager.Instance.LoadState(saveData.fleetState);

if (saveData.galacticState.currentPhase != GalacticTurnManager.GalacticPhase.Combat) {
SceneManager.LoadScene("GalacticMap");
} else {

SceneManager.LoadScene("TacticalCombat");

public static List<string> GetSaveFileNames() {
if (!Directory.Exists(SaveDirectory)) {

return new List<string>(Q);

return Directory.GetFiles(SaveDirectory, "*.json")
-Select(Path.GetFileName WithoutExtension)
.ToListQ);

Autosave System

r

esharp

public class AutosaveManager : MonoBehaviour {
public float autosaveIntervalMinutes = 5f;

private float timeSinceLastSave = Of;

private void Update() {
if (GameStateManager.Instance.currentPhase == GamePhase.GalacticMap) {

timeSinceLastSave += Time.deltaTime;

if (timeSinceLastSave >= autosaveIntervalMinutes * 60f) {
SaveSystem.SaveGame("Autosave");
timeSinceLastSave = Of;

Debug.Log("Autosave completed");



--- Page 39 ---
Designer-Friendly Patterns
Core Principle
Engineers build systems. Designers configure behaviors.

All balance values, costs, effects, and behaviors should be editable in the Unity Inspector without touching

code.

Pattern 1: UnityEvents for Behaviors

Use Case: When X happens, trigger Y

Example - Tech Unlock:

rc

esharp

[CreateAssetMenu]
public class TechnologyDefinition : ScriptableObject {

public string techName;

public UnityEvent OnUnlocked;
public UnityEvent<int> OnUnlockedWithValue;

XR

In Inspector: Designer adds listeners:

e (OnUnlocked ) â€” [FleetManager.IncreaseFleetCapacity(5)
Â¢ (OnUnlocked } â€” |UIManager.ShowTechUnlockedPopup(techName)
e (OnUnlocked ) â€” |AudioManager.PlayTechUnlockedSound()

No code changes needed to add new behaviors when tech unlocks.

Pattern 2: ScriptableObject Configurations

Use Case: All balance values in one place

GameBalance ScriptableObject:

esharp



--- Page 40 ---
[CreateAssetMenu]

public class GameBalance : ScriptableObject {
Header("Ship Stats")]

public int frigateBaseHP = 100;

public int frigateBaseShields = 50;

public int destroyerBaseHP = 150;

Header("Costs")]
public int frigateMetal = 50;

public int frigateEnergy = 20;

XR S

Usage in Code:

(~ >)
csharp

public class ShipFactory : MonoBehaviour {

public GameBalance balance;

public ShipInstance CreateFrigate() {
return new ShipInstance {
maxHP = balance.frigateBaseHP,
maxShields = balance.frigateBaseShields,

Designer tweaks from 100 to 120 â€” all Frigates instantly affected.

Pattern 3: Data-Driven Card Effects

Use Case: Create new cards without coding

CardDefinition with Effect Array:

esharp



--- Page 41 ---
[CreateAssetMenu]

public class CardDefinition : ScriptableObject {
public string cardName = "New Card";
public Sprite artwork;

public string description;

[Header("Effects")]
public CardEffect[] effects;

[System. Serializable]

public class CardEffect {
public CardEffectType type;
public int value;

public TargetType target;

XR

Designer creates "Mega Blast" card:

e Effect 1: (DealDamage), value 50, target ( SingleEnemy
e Effect 2: (ModifyShields), value -10, target

Engineer provides:

r

esharp

public class CardEffectResolver {
public void ResolveEffect(CardEffect effect, ShipInstance target) {
switch (effect.type) {
case CardEffectType.DealDamage:
target. TakeDamage(effect.valuc);
break;
case CardEffectType.ModifyShields:
target. ModifyShields(effect.value);

break;

Pattern 4: Prefabs for Iteration

Use Case: Visual and gameplay iteration without rebuilding


--- Page 42 ---
Ship Prefab Structure:

r

ShipPrefab Battleship

/â€” Model (3D mesh or sprite)

[â€” HealthBar UI

[J Ship VisualController (script)

| References GameBalance for HP/shields
[J VFXContainer (particle systems)

Lâ€” AudioSource

X

Designer can:

Â¢ Swap model without code changes
e Adjust health bar positioning
Â¢ Change VFX without programming

e Tune audio directly

Pattern 5: Inspector-Driven UI Wiring

Use Case: Connect UI to systems without code

Example - EndTurnButton:

r

esharp
public class EndTurnButton : MonoBehaviour {

public UnityEvent OnClicked;

public void OnButtonClick(Q) {
OnClicked?.Invoke();

XN

In Inspector: ( OnClicked ) â€” | GalacticTurnManager. AdvanceTurn()

Designer can rewire button behaviors without touching scripts.

Implementation Guidelines

Code Style and Standards

Naming Conventions:


--- Page 43 ---
e Classes: (PascalCase) (e.g., (F leetManager))

Â¢ Public fields/properties: ( PascalCase} (e.g., (CurrentTurn })
e = Private fields: (camelCase) with underscore (e.g., (_privateField

Â¢ Methods: (PascalCase) (e.g., (CalculateDamage() )

* Constants: (UPPER_SNAKE CASE) (e.g.,(MAX_HAND SIZE))

File Organization:

r
Assets/
|-â€” Scripts/
[/â€” Managers/

|

| |-â€” GameStateManager.cs
| KE FleetManager.cs

JJ me.

| -â€”â€” Combat/

| /â€” CombatTurnManager.cs
| fe DeckManager.cs

JJ te.

| /â€” Galactic/

| -â€” GalacticTurnManager.cs
| /â€” PlanetManager.cs

pp ie.

| -/-Data/

| /â€” ShipInstance.cs

|

|

|

|

|

|

|

|-â€” CardInstance.cs
L_

|â€” UI/
|-â€” GalacticUIController.cs

|-â€” CombatUIController.cs

'â€” Utilities/
[â€” SaveSystem.cs
L_â€” Extensions.cs

/â€” ScriptableObjects/

| [-_Ships/

| [â€” Cards/

| |â€” Technologies/
| Lâ€” Balance/

[}â€” Prefabs/
/â€” Scenes/

L_ Resources/



--- Page 44 ---
Documentation Standards:

r

esharp

<summary>

</summary>

public class FleetManager : MonoBehaviour {

<summary>

</summary>

<param name="definition"> </param>
<param name="customName"> </param>
<returns> </returns>

public ShipInstance CreateShip(ShipDefinition definition, string customName) {

}

Error Handling

Defensive Programming:

r

cesharp



--- Page 45 ---
public void PlayCard(CardInstance card, ShipInstance target) {

if (card == null) {
Debug.LogError("Cannot play null card");

return;

if (target == null) {
Debug.LogError("Invalid target for card play");

return;

if ({hand.Contains(card)) {
Debug.LogWarning($"Card {card.definition.cardName} not in hand");

return;

if ({IsValidTarget(card, target)) {
Debug.LogWarning($"Invalid target for {card.definition.cardName}");

return;

ResolveCardE ffect(card, target);

X

Null Reference Prevention:

cr
esharp

GameStateManager.Instance?.SaveGame("autosave");

if (selectedShip != null && selectedShip.definition != null) {
DisplayShipInfo(selectedShip);

Performance Considerations

Avoid in Update():


--- Page 46 ---
esharp

void UpdateQ) {
List<Ship> allShips = FindObjectsOfType<Ship>();
string json = JsonUtility.ToJson(gameState);

void Start() {
_allShips = FindObjectsOfType<Ship>(). ToListQ);

void OnShipDestroyed(Ship ship) {
_allShips.Remove(ship);

}

|

Object Pooling for Cards:

(

esharp

public class CardPool : MonoBehaviour {
public GameObject cardPrefab;

private Queue<GameObject> pool = new Queue<GameObject>();

public GameObject GetCard(Q) {
if (pool.Count > 0) {
var card = pool.Dequeue();
card.SetActive(true);
return card;
}

return Instantiate(cardPrefab);

public void ReturnCard(GameObject card) {
card.SetActive(false);
pool.Enqueue(card);

Async/Await Best Practices
API Calls:


--- Page 47 ---
esharp

public asyne Task<AIDecision> GetAIDecision() {
try {

UIManager.Instance.ShowLoadingSpinner();

AlDecision decision = await AIManager.Instance.GetStrategicDecision(gameState);

UIManager.Instance. HideLoadingSpinner();

return decision;

}

catch (Exception e) {
Debug.LogError($"AI decision failed: {e.Message}");
UIManager.Instance.ShowErrorMessage("AI opponent unavailable, using fallback");

return AIManager.Instance.GetFallbackDecision(gameState);

X

Timeout Handling:

cr

esharp

public async Task<AIDecision> GetAIDecisionWithTimeout(int timeoutSeconds = 10) {
var apiTask = AIManager.Instance.GetStrategicDecision(gameState);

var timeoutTask = Task.Delay(timeoutSeconds * 1000);
var completedTask = await Task. WhenAny(apiTask, timeoutTask);
if (completedTask == timeoutTask) {

Debug.LogWarning("API request timed out");

return AlIManager.Instance.GetFallbackDecision(gameState);

return await apiTask;



--- Page 48 ---
Testing Strategy

Unit Testing

Test Framework: Unity Test Framework (UTF)

Example Test - Damage Calculation:

csharp



--- Page 49 ---
using NUnit.Framework;

public class DamageCalculatorTests {
[Test]
public void TakeDamage_WithFullShields_AbsorbsDamage() {
// Arrange
var ship = new ShipInstance {
currentHP = 100,
maxHP = 100,
currentShields = 50,
maxShields = 50

/ Act
var calculator = new DamageCalculator();

calculator. Apply Damage(ship, 30);

// Assert
Assert.AreEqual(100, ship.currentHP, "HP should be unchanged");
Assert. AreEqual(20, ship.currentShields, "Shields should absorb damage");

[Test]
public void TakeDamage_ShieldsExhausted_DamagesHP() {
// Arrange
var ship = new ShipInstance {
currentHP = 100,
maxHP = 100,
currentShields = 20,
maxShields = 50

// Act
var calculator = new DamageCalculator();

calculator. Apply Damage(ship, 30);

// Assert
Assert.AreEqual(90, ship.currentHP, "HP should take overflow damage");
Assert.AreEqual(0, ship.currentShields, "Shields should be depleted");

Integration Testing


--- Page 50 ---
Test Scenario - Complete Turn:

r

esharp

[Test]
public void GalacticTurn_CompleteFlow_UpdatesStateQ) {

var manager = new GalacticTurnManager();
manager.currentTurn = |;

manager.currentPhase = GalacticPhase.Planning;

manager.AdvancePhase();

Assert.ArcEqual(GalacticPhase.Execution, manager.currentPhase);

manager.AdvancePhase();

Assert.AreEqual(GalacticPhase.Resolution, manager.currentPhase);

manager.AdvancePhase();

Assert.AreEqual(GalacticPhase.Planning, manager.currentPhase);

Assert.AreEqual(2, manager.currentTurn);

Playtesting Framework

Debug Tools:

esharp



--- Page 51 ---
public class DebugCommands : MonoBehaviour {
[Header("Debug Options")]
public bool enableCheats = false;

private void Update() {

if (!enableCheats) return;

Instant resource cheat
if (Input.GetKeyDown(KeyCode.F1)) {
ResourceManager.Instance.AddResources(new Dictionary<ResourceType, int> {
{ResourceType.Metal, 1000},
{ResourceType.Energy, 1000}
Ds
Debug.Log("Added 1000 of each resource");

// Skip to next turn

if (Input.GetKeyDown(KeyCode.F2)) {
GalacticTurnManager.Instance.AdvanceTurn();
Debug.Log("Advanced turn");

Instant tech unlock
if (Input.GetKeyDown(KeyCode.F3)) {

// Unlock random tech

Spawn test fleet
if (Input.GetkKeyDown(KeyCode.F4)) {

// Create test fleet at mouse position

~

}

|

Analytics Tracking:

(ON

esharp



--- Page 52 ---
public class PlaytestAnalytics : MonoBehaviour {
private float sessionStartTime;

private List<string> eventsLog = new List<string>();

private void Start() {
sessionStartTime = Time.time;

LogEvent("Session started");

~

public void LogEvent(string eventName) {
float timestamp = Time.time - sessionStartTime;
string entry = $"[{timestamp:F2}s] {eventName}";
eventsLog.Add(entry);
Debug.Log(entry);

~~

private void OnApplicationQuit() {

string analyticsPath = Path.Combine(Application.persistentDataPath, "analytics.txt");
File. WriteAllLines(analyticsPath, eventsLog);

Appendices
Appendix A: Glossary of Key Classes

Class Name Purpose

GameStateManager Central authority for game state and phase management

FleetManager Manages all ships, battle groups, and fleet composition

eckManager Builds and manages combat decks during battles

TechManager Tracks research progress and technology unlocks

ResourceManager Tracks and manages galactic resource stockpile

AIManager Interfaces with Claude API for opponent decisions

GalacticTurnManager Manages turn flow on the galactic map



--- Page 53 ---
Class Name Purpose

Manages turn flow during tactical combat
ScriptableObject defining a ship type
ScriptableObject defining a card
ScriptableObject defining a technology
ScriptableObject containing all balance values
Runtime instance of a ship with current state
Runtime instance of a card in a deck
Serializable state of the galactic map
Serializable state of a combat encounter

Appendix B: Common Design Patterns Used

Singleton Pattern:

Â¢ Used for: Persistent managers (GameStateManager, FleetManager, etc.)

Â¢ Purpose: Single global instance accessible throughout game

Observer Pattern (via UnityEvents):

e Used for: Event-driven communication between systems

Â¢ Purpose: Decouple systems, enable designer-driven behaviors
Factory Pattern:

e Used for: Creating ships, cards, planets

Â¢ Purpose: Centralize object creation logic

State Pattern:

e Used for: Game phases (MainMenu, Galactic, Combat, Victory)

Â¢ Purpose: Manage different game modes cleanly

Command Pattern:

e Used for: Player actions (move fleet, play card, build ship)


--- Page 54 ---
Â¢ Purpose: Enable undo/redo (future feature), network sync

Strategy Pattern:

Â¢ Used for: AI decision-making (API vs fallback)

Â¢ Purpose: Swap AI implementations at runtime

Appendix C: Third-Party Assets Considerations
Potential Dependencies:
e DOTween: Smooth UI animations, camera transitions
e TextMeshPro: Rich text rendering for card descriptions
Â¢ Post-Processing Stack: Visual effects for combat

Â¢ Unity Analytics: Telemetry and playtesting data

Integration Guidelines:

Â¢ Keep third-party code separate from core game logic
e Use interfaces to abstract dependencies

e Ensure all dependencies are compatible with target platforms

Appendix D: Build and Deployment
Build Settings:
Â¢ Target Platform: PC (Windows/Mac/Linux)
e API Compatibility: NET Standard 2.1
Â¢ Scripting Backend: IL2CPP (for performance)

Â¢ Compression: LZ4 (faster load times)

Version Control:

Â¢ Git with .gitignore for Unity
e Exclude: Library/, Temp/, Logs/, UserSettings/

e Include: Assets/, Packages/, ProjectSettings/

CI/CD Considerations:

e Automated builds on commit (GitHub Actions, Unity Cloud Build)

Â¢ Automated testing before merge


--- Page 55 ---
e Versioning strategy (semantic versioning)

Document Revision History

Version 1.0 - January 27, 2026

Â¢ Initial Software Design Document

Â¢ Complete architecture specification

e System designs for all core managers

Â¢ Data structure definitions

e Scene architecture

Â¢ Input system specification

e Al integration architecture

e Save system design

Â¢ Designer-friendly patterns documentation
Â¢ Implementation guidelines

e 6Testing strategy

End of Software Design Document


