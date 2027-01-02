using UnityEngine;
using IronConquest.Localization;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using IronConquest.Core;
using IronConquest.Core.Strategy;

public class GameManager : MonoBehaviour
{
    #region References
    [Header("References")]
    [SerializeField] private Map map;

    [SerializeField] private RectTransform menuPanel;

    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private TextAsset missionJson;

    [Header("UI")]
    [SerializeField] private int dragMouseButton = 1;
    [SerializeField] private bool blockInputOverUI = true;
    [SerializeField] private RectTransform blockedUIArea;
    [SerializeField] private Button actionButton;
    [SerializeField] private Button bonusCardButton;
    [SerializeField] private Button missionButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Image actionButtonIcon;
    [SerializeField] private TextMeshProUGUI actionButtonText;
    [SerializeField] private List<GameStateIconEntry> actionButtonIcons;

    [Header("Logic")]
    [SerializeField] private VictoryMode victoryMode = VictoryMode.Missions;
    [SerializeField] private List<ContinentBonus> continentBonuses = new();
    // [SerializeField] private AIPlayerController aiController;
    [Header("Player")]
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private List<Player> players = new();
    [SerializeField] private int maxAttackDice = 3;
    [SerializeField] private int maxDefenseDice = 2;
    [SerializeField] private AIDifficultyMode defaultAIDifficultyMode = AIDifficultyMode.Normal;

    [Header("Popup Panels")]
    [SerializeField] private CardHandelPanelUI cardHandPanel;
    [SerializeField] private MissionInfoPanelUI missionPanel;
    [SerializeField] private List<BonusCardIconEntry> bonusCardIcons;
    [SerializeField] private BonusCardRewardPanelUI cardRewardPanel;
    [SerializeField] private DiceRollPanelUI diceRollPanel;
    [SerializeField] private ArmyMoveDialog armyMoveDialog;
    [SerializeField] private WinAndLostPanelUI winAndLostPanel;
    [SerializeField] private SettiongsUI settingsPanel;
    [SerializeField] private InfoPopupUI infoPopup;

    [Header("Info icons")]
    [SerializeField] private Sprite saveIcon;
    [SerializeField] private Sprite cardTradeIcon;
    [SerializeField] private Sprite loadIcon;

    #endregion
    public static GameManager Instance { get; private set; }
    // private GameHelper gameHelper = new GameHelper();
    public List<Player> Players => players;
    public Map Map => map;
    private bool isDragging;
    private Mouse mouse;
    private GameState currentGameState = GameState.Undefined;
    private Player currentPlayer;
    private int currentPlayerIndex = -1;
    private int armiesToPlace;
    private bool earnedBonusCardThisRound;
    private TerritoryData selectedAttackSource;
    private TerritoryData selectedAttackTarget;
    private TerritoryData selectedRegroupSource;
    private TerritoryData selectedRegroupTarget;
    private readonly BonusCardService bonusCards = new();
    private readonly MissionService missions = new();
    private readonly InitialPlacementService initialPlacement = new();
    private readonly HashSet<Player> playersWithMissionShown = new();
    private float aiRegroupVisibleUntil;
    private readonly MenuRequestGate menuRequest = new();
    private AIPlayerController aiController = new AIPlayerController();
    private GameObject creditsPanel;

    #region Properties
    public Dictionary<BonusCardType, Sprite> bonusCardIconLookup;
    public GameState CurrentGameState
    {
        get => currentGameState;
        set
        {
            if (currentGameState != value)
            {
                currentGameState = value;
                Debug.Log($"Game State changed to: {currentGameState}");
            }
        }
    }
    public int CurrentPlayerIndex => currentPlayerIndex;
    public bool IscardPanelOpen => cardHandPanel != null && cardHandPanel.gameObject.activeSelf;
    public Player CurrentPlayer
    {
        get => currentPlayer;
    }
    public int ArmiesToPlace => armiesToPlace;
    public IReadOnlyList<ContinentBonus> ContinentBonuses => continentBonuses;
    public bool EarnedBonusCardThisRound => earnedBonusCardThisRound;
    private const GameState PlayPhases = GameState.InitialPlacement | GameState.AllocatingArmies |
        GameState.PlacingArmies | GameState.Attacking | GameState.Regrouping | GameState.FinishRound;

    public bool IsGameRunning => currentPlayer != null
        && HasGameState(PlayPhases) && !HasGameState(GameState.GameOver);
    private bool IsAtMenuBoundary => !turnStart.IsPending && !roundCompletion.IsActive
        && (modalRoot == null || !modalRoot.IsOpen);
    public bool CanUseMainMenu => HasGameState(GameState.MenuMode) && IsAtMenuBoundary;
    public bool CanResumeGame => CanUseMainMenu && IsGameRunning;
    // The existing save format does not serialize initial-placement counters.
    public bool CanSaveGame => CanResumeGame && !HasGameState(GameState.InitialPlacement);
    public bool CanRequestMenu => IsGameRunning && !HasGameState(GameState.MenuMode)
        && !menuRequest.IsRequested;
    private bool CanClickMenuThroughModal => CanRequestMenu && GameHelper.IsAIPlayer();
    public VictoryMode VictoryMode => victoryMode;
    public AIDifficultyMode DefaultAIDifficultyMode => defaultAIDifficultyMode;
    #endregion
    #region Coroutines
    private readonly RoundCompletionGate roundCompletion = new();
    private readonly TurnStartGate turnStart = new();
    #endregion
    #region Initialize
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadGamePreferences();
        Application.runInBackground = true;
        if (map == null)
        {
            map = FindAnyObjectByType<Map>();
        }

        if (map == null)
        {
            Debug.LogError("GameManager: Keine Map-Referenz gefunden.");
        }
        aiController.Initialize(this, map);
        if (modalRoot != null && menuButton != null)
            modalRoot.AllowMenuRequestThroughBlocker((RectTransform)menuButton.transform, () => CanClickMenuThroughModal);
        BuildIconLookup();
        DisplayMenu();
    }

    private void Update()
    {
        mouse = Mouse.current;
        // Handle the request before the AI can start another phase.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ToggleMainMenu();
        TryOpenRequestedMenu();

        if (map == null || turnStart.IsPending || menuRequest.IsRequested)
            return;

        if (HasGameState(GameState.MenuMode) || HasGameState(GameState.Paused) || HasGameState(GameState.GameOver))
            return;

        if (modalRoot != null && modalRoot.IsOpen)
            return;
        if (currentPlayer != null &&
        currentPlayer.controlType == PlayerControlType.AI &&
        aiController.IsAIActionPending &&
        modalRoot != null &&
        !modalRoot.IsOpen)
        {
            // Give the observer time to see the AI's completed transfer.
            if (HasGameState(GameState.FinishRound) && Time.unscaledTime < aiRegroupVisibleUntil)
                return;
            aiController.IsAIActionPending = false;
            aiController.HandleAIPhase(currentPlayer, CurrentGameState);
            return;
        }
        if (mouse != null)
        {
            HandleZoom();
            HandleDrag();
            if (currentPlayer != null && currentPlayer.controlType == PlayerControlType.Human)
                HandleSelection();
        }
    }

    private IsleOfByte.Localization.IAppLocalization languageSubscription;

    private void OnDestroy()
    {
        if (languageSubscription != null) languageSubscription.SettingsChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(object sender, System.EventArgs args)
    {
        map?.RefreshLocalizedNames();
        RefreshActionUI();
    }

    private void Start()
    {
        languageSubscription = GameLocalization.Service;
        languageSubscription.SettingsChanged += OnLanguageChanged;
        SetGameState(GameState.AllocatingArmies);

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(OnActionButtonClicked);
        }
        // StartGame();
        InitializeGameShell();
    }
    private void InitializeGameShell()
    {
        bonusCards.StartNewGame(map);

        SetGameState(GameState.MenuMode);

        map.ClearSelectedTerritory();

        Debug.Log("Spiel initialisiert. Hauptmenü geöffnet.");
    }
    private void BuildIconLookup()
    {
        bonusCardIconLookup = new Dictionary<BonusCardType, Sprite>();

        foreach (var entry in bonusCardIcons)
        {
            if (!bonusCardIconLookup.ContainsKey(entry.type))
                bonusCardIconLookup.Add(entry.type, entry.icon);
        }
    }
    private void LoadGamePreferences()
    {
        int savedVictory = PlayerPrefs.GetInt("Game.VictoryMode", (int)victoryMode);
        int savedDifficulty = PlayerPrefs.GetInt("Game.AIDifficultyMode", (int)defaultAIDifficultyMode);
        if (System.Enum.IsDefined(typeof(VictoryMode), savedVictory))
            victoryMode = (VictoryMode)savedVictory;
        if (System.Enum.IsDefined(typeof(AIDifficultyMode), savedDifficulty))
            defaultAIDifficultyMode = (AIDifficultyMode)savedDifficulty;
    }

    public void SetVictoryMode(VictoryMode mode)
    {
        victoryMode = mode;
        SaveGamePreference("Game.VictoryMode", (int)mode);
    }

    public void ApplyAIDifficultyModeToPlayers()
    {
        foreach (Player player in players)
        {
            if (player.controlType != PlayerControlType.AI)
                continue;

            switch (defaultAIDifficultyMode)
            {
                case AIDifficultyMode.Easy:
                    player.aiDifficulty = AIDifficulty.Easy;
                    break;

                case AIDifficultyMode.Normal:
                    player.aiDifficulty = AIDifficulty.Normal;
                    break;

                case AIDifficultyMode.Hard:
                    player.aiDifficulty = AIDifficulty.Hard;
                    break;

                case AIDifficultyMode.Random:
                    // Named characters were validated on Normal/Hard. Classic AI retains all three levels.
                    player.aiDifficulty = (AIDifficulty)Random.Range(
                        player.opponentMode == OpponentMode.Classic ? 0 : 1, 3);
                    break;
            }

            Debug.Log($"{player.displayName} KI-Schwierigkeit: {player.aiDifficulty}");
        }
    }
    public void SetDefaultAIDifficultyMode(AIDifficultyMode mode)
    {
        defaultAIDifficultyMode = mode;
        SaveGamePreference("Game.AIDifficultyMode", (int)mode);
    }

    private static void SaveGamePreference(string key, int value)
    {
        try
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Spieleinstellung '{key}' konnte nicht gespeichert werden: {ex.Message}");
        }
    }

    private void AssignTerritoriesRandomly()
    {
        List<TerritoryData> territories = new(map.GetAllTerritories());
        GameHelper.ShuffleDeck(territories);

        int playerIndex = 0;

        foreach (TerritoryData territory in territories)
        {
            Player owner = players[playerIndex];

            territory.owner = owner;
            territory.armyCount = 1;

            map.SetTerritoryArmyCount(territory.id, territory.armyCount);
            map.SetTerritoryOwnerVisual(territory.id, owner.color);

            playerIndex++;
            if (playerIndex >= players.Count)
                playerIndex = 0;
        }
    }
    private bool TryPlaceInitialArmyInternal(TerritoryData territory)
    {
        if (!HasGameState(GameState.InitialPlacement) || !initialPlacement.TryPlace(currentPlayer, territory))
            return false;

        map.SetTerritoryArmyCount(territory.id, territory.armyCount);
        Debug.Log($"{currentPlayer.displayName} setzt 1 Startarmee auf {territory.displayName}. Übrig: {initialPlacement.Remaining(currentPlayer)}");
        if (initialPlacement.AllPlaced())
            FinishInitialPlacement();
        else
            StartNextInitialPlacementPlayer();
        return true;
    }
    private void TryPlaceInitialArmy(TerritoryData territory)
    {
        TryPlaceInitialArmyInternal(territory);
    }

    private void StartNextInitialPlacementPlayer()
    {
        Player candidate = initialPlacement.NextPlayer(players);
        if (candidate == null)
        {
            if (initialPlacement.AllPlaced())
                FinishInitialPlacement();
            else
                Debug.LogError("Startaufstellung: Kein Spieler mit offenen Startarmeen gefunden.");
            return;
        }

        currentPlayer = candidate;
        map.ClearSelectedTerritory();
        Debug.Log($"{currentPlayer.displayName} ist mit Startplatzierung dran. Übrig: {initialPlacement.Remaining(currentPlayer)}");
        RefreshActionUI();
        aiController.IsAIActionPending = currentPlayer.controlType == PlayerControlType.AI;
        if (currentPlayer.controlType == PlayerControlType.Human && playersWithMissionShown.Add(currentPlayer))
            ShowMissionPanelForCurrentPlayer();
    }

    #endregion
    #region IO
    public void SaveGame()
    {
        if (!CanSaveGame)
            return;

        try
        {
            // Menus and pauses are transient UI state, not part of a saved turn.
            SaveGameData data = GameSaveMapper.Capture(players, map.GetAllTerritories(),
                currentGameState & PlayPhases, currentPlayerIndex, armiesToPlace, earnedBonusCardThisRound);
            bonusCards.Capture(data);
            GameSaveStore.Save(data);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Spielstand konnte nicht gespeichert werden: {ex.Message}");
            infoPopup?.Show(saveIcon, GameText.Get("Save.Title"), GameText.Get("Save.Failed"), 2f);
            return;
        }

        ResumeGame();
        infoPopup?.Show(saveIcon, GameText.Get("Save.Title"), GameText.Get("Save.Success"), 2f);
    }
    public bool HasSavedGame() => GameSaveStore.Exists();
    public void LoadGame()
    {
        if (!CanUseMainMenu)
            return;

        SaveGameData data;
        try
        {
            data = GameSaveStore.Load();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Spielstand konnte nicht geladen werden: {ex.Message}");
            infoPopup?.Show(loadIcon, GameText.Get("Save.Title"), GameText.Get("Save.LoadFailed"), 2f);
            return;
        }
        // Older files include MenuMode. Normalize only the saved gameplay phase.
        GameState phase = data != null ? data.gameState & PlayPhases : GameState.Undefined;
        int phaseBits = (int)phase;
        if (data == null || data.players == null || data.currentPlayerIndex < 0
            || data.currentPlayerIndex >= data.players.Count || phaseBits == 0
            || (phaseBits & (phaseBits - 1)) != 0 || phase == GameState.InitialPlacement
            || (data.gameState & GameState.GameOver) != 0)
        {
            Debug.LogWarning("Spielstand enthält keine ladbare Spielphase.");
            infoPopup?.Show(loadIcon, GameText.Get("Save.Title"), GameText.Get("Save.LoadFailed"), 2f);
            return;
        }

        menuRequest.Cancel();
        selectedAttackSource = selectedAttackTarget = null;
        selectedRegroupSource = selectedRegroupTarget = null;
        aiRegroupVisibleUntil = 0;
        turnStart.Cancel();
        aiController.ResetTurnMemory();
        aiController.IsAIActionPending = false;
        players.Clear();
        players.AddRange(GameSaveMapper.RestorePlayers(data));
        // Existing saves contain mission IDs but no separate victory-mode field.
        // Restore the match's mode without changing the saved preference.
        victoryMode = data.players.Exists(p => !string.IsNullOrEmpty(p.victoryConditionId))
            ? VictoryMode.Missions : VictoryMode.WorldDomination;
        missions.Restore(data, players, missionJson);
        GameSaveMapper.RestoreTerritories(data, players, map);
        bonusCards.Restore(data);
        currentPlayerIndex = data.currentPlayerIndex;
        armiesToPlace = data.armiesToPlace;
        earnedBonusCardThisRound = data.earnedBonusCardThisRound;
        currentPlayer = currentPlayerIndex >= 0 && currentPlayerIndex < players.Count
            ? players[currentPlayerIndex]
            : null;

        SetGameState(phase);
        RefreshLoadedGameVisuals();
        Debug.Log("Spielstand geladen.");
        infoPopup?.Show(loadIcon, GameText.Get("Save.Title"), GameText.Get("Save.Loaded"), 2f);
    }

    private void RefreshLoadedGameVisuals()
    {
        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            map.SetTerritoryArmyCount(territory.id, territory.armyCount);

            if (territory.owner != null)
            {
                map.SetTerritoryOwnerVisual(territory.id, territory.owner.color);
                Debug.Log("Owner: " + territory.owner.displayName);
            }
            else
                map.SetTerritoryOwnerVisual(territory.id, Color.white); // oder neutrale Farbe
        }

        map.ClearSelectedTerritory();
        RefreshActionUI();
    }

    #endregion

    private void HandleRegroupSelection(TerritoryData territory)
    {
        if (territory == null || currentPlayer == null)
            return;

        if (territory.owner != currentPlayer)
            return;

        if (selectedRegroupSource == null)
        {
            if (territory.armyCount <= 1)
            {
                Debug.Log($"{territory.displayName} hat nicht genug Armeen zum Stationieren.");
                return;
            }

            selectedRegroupSource = territory;
            selectedRegroupTarget = null;

            map.SelectTerritory(selectedRegroupSource, NeighborDisplayMode.OwnOnly, currentPlayer);
            Debug.Log($"Stationierungsquelle gewählt: {territory.displayName}");
            return;
        }

        if (territory == selectedRegroupSource)
        {
            selectedRegroupSource = null;
            selectedRegroupTarget = null;
            map.ClearSelectedTerritory();
            return;
        }

        if (!IsNeighbor(selectedRegroupSource, territory))
        {
            GameHelper.Log($"{territory.displayName} ist kein Nachbar von {selectedRegroupSource.displayName}.");
            return;
        }

        selectedRegroupTarget = territory;
        map.ShowActionPair(selectedRegroupSource, selectedRegroupTarget, "Phase.Regroup", false);

        int min = 1;
        int max = selectedRegroupSource.armyCount - 1;

        if (GameHelper.IsAIPlayer())
        {
            int moveArmies = aiController.DecideArmyMove(
                selectedRegroupSource,
                selectedRegroupTarget,
                min,
                max
            );

            armyMoveDialog.Show(
                selectedRegroupSource,
                selectedRegroupTarget,
                min,
                max,
                moveArmies,
                false,
                ConfirmRegroupMove
            );
        }
        else
        {
            armyMoveDialog.Show(
                selectedRegroupSource,
                selectedRegroupTarget,
                min,
                max,
                min,
                true,
                ConfirmRegroupMove
            );
        }
    }
    private void ConfirmRegroupMove(TerritoryData source, TerritoryData target, int moveArmies)
    {
        if (source == null || target == null)
            return;

        if (source.owner != currentPlayer || target.owner != currentPlayer)
            return;

        if (!IsNeighbor(source, target))
            return;

        moveArmies = Mathf.Clamp(moveArmies, 1, source.armyCount - 1);

        source.armyCount -= moveArmies;
        target.armyCount += moveArmies;

        map.SetTerritoryArmyCount(source.id, source.armyCount);
        map.SetTerritoryArmyCount(target.id, target.armyCount);

        Debug.Log($"{moveArmies} Armeen von {source.displayName} nach {target.displayName} verschoben.");

        selectedRegroupSource = null;
        selectedRegroupTarget = null;

        map.ShowActionPair(source, target, "Phase.Moved", false, movedArmies: moveArmies);

        SetGameState(GameState.FinishRound);
    }
    private void HandleAttackSelection(TerritoryData territory)
    {
        if (territory == null || currentPlayer == null)
            return;

        // 1. Eigenes Gebiet als Quelle wählen
        if (territory.owner == currentPlayer)
        {
            if (territory.armyCount <= 1)
            {
                Debug.Log($"{territory.displayName} kann nicht angreifen: mindestens 2 Armeen nötig.");
                selectedAttackSource = null;
                selectedAttackTarget = null;
                map.SelectTerritory(territory, NeighborDisplayMode.None, currentPlayer);
                return;
            }

            selectedAttackSource = territory;
            selectedAttackTarget = null;

            map.SelectTerritory(selectedAttackSource, NeighborDisplayMode.EnemyOnly, currentPlayer);

            Debug.Log($"Angriffsquelle gewählt: {selectedAttackSource.displayName}");
            return;
        }

        // 2. Feindliches Gebiet als Ziel wählen
        if (selectedAttackSource == null)
        {
            Debug.Log("Erst ein eigenes Gebiet mit mehr als 1 Armee auswählen.");
            return;
        }

        if (!IsNeighbor(selectedAttackSource, territory))
        {
            Debug.Log($"{territory.displayName} ist kein Nachbar von {selectedAttackSource.displayName}.");
            return;
        }

        if (territory.owner == currentPlayer)
        {
            Debug.Log("Eigene Gebiete können nicht angegriffen werden.");
            return;
        }

        selectedAttackTarget = territory;

        Debug.Log($"Angriffsziel gewählt: {selectedAttackTarget.displayName}");

        StartAttack(selectedAttackSource, selectedAttackTarget);
    }
    private void StartAttack(TerritoryData source, TerritoryData target)
    {
        if (source == null || target == null)
            return;

        if (source.owner != currentPlayer)
            return;

        if (target.owner == currentPlayer)
            return;

        if (!IsNeighbor(source, target))
            return;

        if (source.armyCount <= 1)
        {
            Debug.Log($"{source.displayName} hat nicht genug Armeen zum Angriff.");
            return;
        }

        map.ShowActionPair(source, target, "Phase.Attack", true, GameHelper.IsAIPlayer());
        ResolveAttack(source, target);
    }
    private void ResolveAttack(TerritoryData source, TerritoryData target)
    {
        AttackRollResult result = CreateAttackRollResult(source, target);

        string message = BuildAttackResultText(result);

        modalRoot.Show("RollingDicePanel");

        diceRollPanel.Show(
            GameText.Territory(source),
            GameText.Territory(target),
            result.attackDice,
            result.defenseDice,
            message,
            GetDiceResultSound(result),
            () => ApplyAttackRollResult(result)
        );
    }
    private AttackRollResult CreateAttackRollResult(TerritoryData source, TerritoryData target)
    {
        int attackDiceCount = CombatRules.AttackDiceCount(source.armyCount, maxAttackDice);
        int defenseDiceCount = CombatRules.DefenseDiceCount(target.armyCount, maxDefenseDice);
        CombatOutcome outcome = CombatRules.Resolve(RollDice(attackDiceCount), RollDice(defenseDiceCount));

        return new AttackRollResult
        {
            source = source,
            target = target,
            attackDice = outcome.AttackDice,
            defenseDice = outcome.DefenseDice,
            sourceLosses = outcome.AttackerLosses,
            targetLosses = outcome.DefenderLosses,
            territoryWillBeConquered = target.armyCount - outcome.DefenderLosses <= 0,
            attackerCanNoLongerAttack = source.armyCount - outcome.AttackerLosses <= 1
        };
    }
    private void ApplyAttackRollResult(AttackRollResult result)
    {
        result.source.armyCount -= result.sourceLosses;
        result.target.armyCount -= result.targetLosses;

        map.SetTerritoryArmyCount(result.source.id, result.source.armyCount);
        map.SetTerritoryArmyCount(result.target.id, result.target.armyCount);

        if (currentPlayer != null && currentPlayer.controlType == PlayerControlType.AI)
            aiController.RecordAttackRoll(currentPlayer, result);

        if (result.target.armyCount <= 0)
        {
            ConquerTerritory(result.source, result.target);
            AudioManager.Instance.PlayClip(SoundEffect.TerritoryCaptured);
            return;
        }
        map.ShowActionPair(result.source, result.target, "Phase.Attack", true);
        if (currentPlayer != null && currentPlayer.controlType == PlayerControlType.AI)
        {
            aiController.IsAIActionPending = true;
        }
    }
    private SoundEffect GetDiceResultSound(AttackRollResult result)
    {
        return result.targetLosses > result.sourceLosses
            ? SoundEffect.DiceWin
            : SoundEffect.DiceLoss;
    }
    private string BuildAttackResultText(AttackRollResult result)
    {
        string attacker = result.source.owner.displayName;
        string targetName = GameText.Territory(result.target);
        if (result.territoryWillBeConquered)
            return GameText.Get("Combat.Conquered", targetName, attacker);
        if (result.attackerCanNoLongerAttack)
            return GameText.Get("Combat.Repelled", targetName, attacker);
        return GameText.Get("Combat.Losses", targetName, result.targetLosses, attacker, result.sourceLosses);
    }
    private int[] RollDice(int count)
    {
        int[] results = new int[count];

        for (int i = 0; i < count; i++)
        {
            results[i] = Random.Range(1, 7);
        }

        return results;
    }
    private void ConquerTerritory(TerritoryData source, TerritoryData target)
    {
        Player oldOwner = target.owner;
        target.owner = currentPlayer;
        target.armyCount = 0;
        earnedBonusCardThisRound = true;
        map.SetTerritoryOwnerVisual(target.id, currentPlayer.color);
        map.SetTerritoryArmyCount(target.id, target.armyCount);
        Debug.Log($"{currentPlayer.displayName} erobert {target.displayName} von {oldOwner?.displayName}.");
        StartPostAttackMove(source, target, oldOwner);
    }

    private bool IsNeighbor(TerritoryData source, TerritoryData target)

    {
        if (source == null || target == null || source.neighbors == null)
            return false;

        return source.neighbors.Contains(target.id);
    }

    private void StartPostAttackMove(TerritoryData source, TerritoryData target, Player oldOwner)
    {
        if (source == null || target == null)
            return;

        int min = 1;
        int max = source.armyCount - 1;

        if (max < min)
        {
            Debug.LogError($"StartPostAttackMove unmöglich: {source.displayName} hat nur {source.armyCount} Armeen.");
            return;
        }

        selectedAttackSource = source;
        selectedAttackTarget = target;

        map.ShowActionPair(source, target, "Phase.PostConquest", false);

        if (GameHelper.IsAIPlayer())
        {
            int moveArmies = aiController.DecideArmyMove(source, target, min, max);
            armyMoveDialog.Show(source, target, min, max, moveArmies, false, (from, to, count) => ConfirmPostAttackMove(from, to, count, oldOwner));
        }
        else
        {
            armyMoveDialog.Show(source, target, min, max, min, true, (from, to, count) => ConfirmPostAttackMove(from, to, count, oldOwner));
        }

        GameHelper.Log("Wähle Anzahl der Armeen zum Verschieben.");
    }
    private void ConfirmPostAttackMove(TerritoryData source, TerritoryData target, int moveArmies, Player oldOwner)
    {
        moveArmies = Mathf.Clamp(moveArmies, 1, source.armyCount - 1);

        source.armyCount -= moveArmies;
        target.armyCount += moveArmies;

        map.SetTerritoryArmyCount(source.id, source.armyCount);
        map.SetTerritoryArmyCount(target.id, target.armyCount);

        selectedAttackSource = target;
        selectedAttackTarget = null;

        bool playerDefeated = VictoryService.MarkDefeated(oldOwner, map);
        if (CheckWinCondition())
            return;

        if (playerDefeated)
        {
            winAndLostPanel.Show(oldOwner, GameText.Get("Result.Eliminated"),
                () => ResumeAttackAfterConquest(target));
            return;
        }
        ResumeAttackAfterConquest(target);
    }

    private void ResumeAttackAfterConquest(TerritoryData target)
    {
        SetGameState(GameState.Attacking);

        if (target.armyCount > 1)
            map.SelectTerritory(target, GameHelper.IsAIPlayer() ? NeighborDisplayMode.None : NeighborDisplayMode.EnemyOnly, currentPlayer);
        else
            map.ClearSelectedTerritory();
    }
    private void RefreshActionUI()
    {
        map?.RefreshTurnSidebar(currentPlayer, turnStart.IsPending ? GameState.AllocatingArmies : currentGameState, continentBonuses);
        if (currentPlayer != null && playerNameText != null)
        {
            playerNameText.richText = false;
            playerNameText.enableAutoSizing = true;
            playerNameText.fontSizeMin = 14;
            playerNameText.fontSizeMax = 25;
            playerNameText.text = currentPlayer.displayName;
            playerNameText.color = currentPlayer.color;
        }
        if (actionButton == null || actionButtonText == null)
            return;

        actionButton.gameObject.SetActive(true);
        actionButton.interactable = !GameHelper.IsAIPlayer();

        if (HasGameState(GameState.AllocatingArmies))
        {
            actionButtonText.text = GameText.Get("Action.Receive", armiesToPlace);
        }
        else if (HasGameState(GameState.InitialPlacement))
        {
            int remaining = initialPlacement.Remaining(currentPlayer);

            actionButtonText.text = GameText.Get("Action.Initial", remaining);
            actionButton.interactable = false;

        }
        else if (HasGameState(GameState.PlacingArmies))
        {
            actionButtonText.text = GameText.Get("Action.Place", armiesToPlace);
            actionButton.interactable = armiesToPlace <= 0;
        }
        else if (HasGameState(GameState.Attacking))
        {
            actionButtonText.text = GameText.Get("Action.EndAttack");
        }
        else if (HasGameState(GameState.Regrouping))
        {
            actionButtonText.text = GameText.Get("Action.EndRegroup");
        }
        else if (HasGameState(GameState.FinishRound))
        {
            actionButtonText.text = GameText.Get("Action.EndTurn");
        }
        else
        {
            actionButtonText.text = GameText.Get("Action.Default");
            actionButton.interactable = false;
            actionButton.gameObject.SetActive(false);
        }
        if (turnStart.IsPending || HasGameState(GameState.MenuMode | GameState.Paused | GameState.GameOver))
            actionButton.interactable = false;
        if (menuRequest.IsRequested)
        {
            actionButton.gameObject.SetActive(true);
            actionButton.interactable = false;
            actionButtonText.text = GameText.Get("Action.MenuPending");
        }
        SetActionIconForCurrentState();
        if (bonusCardButton != null)
        {
            ShowBonusCardCommand script = bonusCardButton.GetComponent<ShowBonusCardCommand>();
            if (script != null)
            {
                script.SetInteractable(IsGameRunning && !turnStart.IsPending && !HasGameState(GameState.InitialPlacement | GameState.MenuMode | GameState.Paused) && !GameHelper.IsAIPlayer());
            }
        }
        if (missionButton != null)
        {
            ShowMissionCommand script = missionButton.GetComponent<ShowMissionCommand>();
            if (script != null)
                script.SetInteractable(IsGameRunning && !turnStart.IsPending && !HasGameState(GameState.MenuMode | GameState.Paused) && !GameHelper.IsAIPlayer());
        }
        if (menuButton != null)
        {
            MenuUI menuScript = menuButton.GetComponent<MenuUI>();
            if (menuScript != null)
            {
                menuScript.SetMenuButtonInteractable(CanRequestMenu);
            }
        }
    }
    private void SetActionIconForCurrentState()
    {
        if (actionButtonIcon == null || actionButtonIcons == null)
            return;

        foreach (var kvp in actionButtonIcons)
        {
            if (HasGameState(kvp.state))
            {
                actionButtonIcon.sprite = kvp.icon;
                return;
            }
        }

        // Standard-Icon oder kein Icon
        actionButtonIcon.sprite = null;
    }
    #region Bonus Cards

    private bool TradeCardSet(Player player, List<BonusCard> selectedCards)
    {
        if (!bonusCards.TryTrade(player, selectedCards, map, out int bonus, out List<TerritoryData> reinforced))
            return false;

        armiesToPlace += bonus;
        foreach (TerritoryData territory in reinforced)
        {
            map.SetTerritoryArmyCount(territory.id, territory.armyCount);
            Debug.Log($"{player.displayName} erhält +2 Armeen auf {territory.displayName} durch Bonuskarte.");
        }
        if (player.controlType == PlayerControlType.AI)
            infoPopup.Show(cardTradeIcon, GameText.Get("Card.Trade"), GameText.Get("Card.TradeResult", player.displayName, bonus), 2.0f);
        Debug.Log($"{player.displayName} tauscht Karten ein und erhält {bonus} Armeen.");
        RefreshActionUI();
        return true;
    }

    private void OnCardsTraded(List<BonusCard> cards)
    {
        TryTradeCardsForCurrentPlayer(cards);
    }
    #endregion
    #region Gameplay Logic
    public void StartGameWithPlayers(List<Player> configuredPlayers)
    {
        players.Clear();

        foreach (Player player in configuredPlayers)
        {
            players.Add(player);
        }

        StartGame();
    }
    public void StartGame()
    {
        if (players == null || players.Count == 0)
        {
            Debug.LogError("StartGame fehlgeschlagen: Keine Spieler vorhanden.");
            return;
        }

        menuRequest.Cancel();
        currentPlayer = null;
        selectedAttackSource = selectedAttackTarget = null;
        selectedRegroupSource = selectedRegroupTarget = null;
        aiRegroupVisibleUntil = 0;
        turnStart.Cancel();
        foreach (Player player in players)
        {
            player.RemoveState(PlayerState.Defeated | PlayerState.Won);
            player.bonusCards.Clear();
        }
        aiController.ResetTurnMemory();
        aiController.IsAIActionPending = false;
        ApplyAIDifficultyModeToPlayers();
        // Seed independent of Unity's gameplay RNG, stored per player for save/load.
        int decisionSeed = System.BitConverter.ToInt32(System.Guid.NewGuid().ToByteArray(), 0);
        if (!OpponentRoster.Assign(players, decisionSeed))
        {
            Debug.LogError("Ungültige Gegnerauswahl. Jede Persönlichkeit darf nur einmal vorkommen.");
            SetGameState(GameState.GameOver | GameState.MenuMode);
            DisplayMenu();
            return;
        }
        currentPlayerIndex = -1;
        map.ClearSelectedTerritory();
        SetGameState(GameState.AllocatingArmies);
        bonusCards.StartNewGame(map);
        missions.Clear(players);
        if (victoryMode == VictoryMode.Missions)
            missions.Assign(players, missionJson);

        AssignTerritoriesRandomly();
        initialPlacement.Prepare(players, map);
        GameHelper.ShuffleDeck(players);
        StartInitialArmyPlacement();
    }
    private void StartInitialArmyPlacement()
    {
        currentPlayerIndex = -1;
        initialPlacement.ResetOrder();

        playersWithMissionShown.Clear();

        SetGameState(GameState.InitialPlacement);
        StartNextInitialPlacementPlayer();
    }
    private void FinishInitialPlacement()
    {
        Debug.Log("Startaufstellung abgeschlossen.");

        initialPlacement.ResetOrder();
        currentPlayerIndex = -1;

        StartNextPlayerTurn();
    }
    private void StartNextPlayerTurn()
    {
        Player nextPlayer = GetNextActivePlayer();

        if (nextPlayer == null)
        {
            Debug.LogError("Kein aktiver Spieler mehr vorhanden.");
            SetGameState(GameState.GameOver);
            return;
        }

        currentPlayer = nextPlayer;
        StartPlayerTurn(currentPlayer);
    }
    private void StartPlayerTurn(Player player)
    {
        aiRegroupVisibleUntil = 0;
        long ticket = turnStart.Begin();
        aiController.ResetTurnMemory();
        aiController.IsAIActionPending = false;
        currentPlayer = player;
        selectedAttackSource = selectedAttackTarget = null;
        selectedRegroupSource = selectedRegroupTarget = null;
        map.ClearSelectedTerritory();
        earnedBonusCardThisRound = false;

        armiesToPlace = LogicHelper.CalculateReinforcements(currentPlayer, map, continentBonuses);

        string infoText = LogicHelper.BuildReinforcementInfoText(currentPlayer, map, continentBonuses);

        RefreshActionUI();
        Debug.Log($"Zugübergabe: Spielerindex {currentPlayerIndex}, {currentPlayer.displayName}, {armiesToPlace} neue Armeen.");

        RoundInfoPanelUI roundInfoPanel = modalRoot != null
            ? modalRoot.GetModalComponent<RoundInfoPanelUI>("RoundInfoPanel")
            : null;
        if (roundInfoPanel != null)
            roundInfoPanel.Show(currentPlayer, infoText, () => ConfirmStartPlayerTurn(ticket));
        else
        {
            Debug.LogWarning("RoundInfoPanel fehlt; Zug wird ohne Dialog gestartet.");
            ConfirmStartPlayerTurn(ticket);
        }
    }
    private void ConfirmStartPlayerTurn(long ticket)
    {
        if (!turnStart.TryConfirm(ticket))
            return;

        SetGameState(GameState.AllocatingArmies);
        RefreshActionUI();

        Debug.Log($"{currentPlayer.displayName} beginnt den Zug mit {armiesToPlace} neuen Armeen.");
    }

    #endregion

    private Player GetNextActivePlayer()
    {
        int nextIndex = TurnOrderRules.FindNext(players?.Count ?? 0, currentPlayerIndex,
            i => players[i] != null && !players[i].HasState(PlayerState.Defeated));
        if (nextIndex < 0)
            return null;
        currentPlayerIndex = nextIndex;
        return players[nextIndex];
    }
    #region GameState Methods
    private void StartPlacingArmies()
    {
        if (currentPlayer == null)
        {
            Debug.LogError("Kein aktueller Spieler gesetzt.");
            return;
        }

        // The new turn already granted its reinforcements; never grant them again here.
        if (turnStart.IsPending || !HasGameState(GameState.AllocatingArmies))
            return;

        SetGameState(armiesToPlace > 0 ? GameState.PlacingArmies : GameState.Attacking);
        RefreshActionUI();
    }

    private void TryFinishPlacingArmies()
    {
        if (armiesToPlace > 0)
            return;
        SetGameState(GameState.Attacking);
    }

    private void StartRegrouping()
    {
        selectedAttackSource = null;
        selectedAttackTarget = null;
        selectedRegroupSource = null;
        selectedRegroupTarget = null;
        map.ClearSelectedTerritory();
        SetGameState(GameState.Regrouping);
    }

    private void StartFinishRound()
    {
        map.ClearSelectedTerritory();
        SetGameState(GameState.FinishRound);
    }

    private void EndRoundAndStartNextPlayer()
    {
        if (currentPlayer == null || turnStart.IsPending || !HasGameState(GameState.FinishRound) || !roundCompletion.TryEnter())
            return;
        StartCoroutine(EndRoundRoutine());
    }

    private IEnumerator EndRoundRoutine()
    {
        try
        {
            BonusCard receivedCard = null;
            Player finishingPlayer = currentPlayer;

            if (earnedBonusCardThisRound)
            {
                receivedCard = bonusCards.GiveBonusCard(finishingPlayer);
                earnedBonusCardThisRound = false;
                RefreshActionUI();
            }

            CheckDefeatedPlayers();

            if (CheckWinCondition())
            {
                yield break;
            }

            if (receivedCard != null && finishingPlayer.controlType == PlayerControlType.Human)
            {
                bool closed = false;

                cardRewardPanel.Show(
                    receivedCard,
                    () => closed = true,
                    2f
                );

                yield return new WaitUntil(() => closed);
            }

            StartNextPlayerTurn();
        }
        finally
        {
            roundCompletion.Exit();
        }
    }
    #endregion
    public bool TryPlaceArmyOnTerritory(TerritoryData territory)
    {
        if (!HasGameState(GameState.PlacingArmies))
            return false;

        if (territory == null || currentPlayer == null)
            return false;

        if (territory.owner != currentPlayer)
            return false;

        if (armiesToPlace <= 0)
            return false;

        territory.armyCount++;
        armiesToPlace--;

        map.SetTerritoryArmyCount(territory.id, territory.armyCount);
        map.FocusTerritory(territory, NeighborDisplayMode.None, currentPlayer, GameHelper.IsAIPlayer());

        GameHelper.Log($"{currentPlayer.displayName} platziert 1 Armee auf {territory.displayName}. Übrig: {armiesToPlace}");

        RefreshActionUI();

        if (armiesToPlace <= 0 && currentPlayer.controlType == PlayerControlType.AI)
        {
            SetGameState(GameState.Attacking);
        }

        return true;
    }

    #region Victory Conditions

    private void CheckDefeatedPlayers()
    {
        foreach (Player player in players)
            VictoryService.MarkDefeated(player, map);
    }

    private bool CheckWinCondition()
    {
        Player winner = VictoryService.FindWinner(players, map, victoryMode, out string reason);
        if (winner == null)
            return false;
        DeclareWinner(winner, reason);
        return true;
    }

    private void DeclareWinner(Player winner, string reason)
    {
        currentPlayer = winner;
        map.ClearSelectedTerritory();
        RefreshActionUI();

        winner.AddState(PlayerState.Won);
        string info = string.Empty;
        if (winner.victoryCondition != null)
            info = GameText.Get("Result.Mission") + "\n\n" + GameText.Mission(winner.victoryCondition);
        else info = GameText.Get("Result.World");

        winAndLostPanel.Show(winner, info, () =>
        {
            string reveal = OpponentRoster.Reveal(players);
            if (!string.IsNullOrEmpty(reveal))
                winAndLostPanel.ShowOpponents(reveal, FinishGame);
            else
                FinishGame();
        });

        GameHelper.Log($"{winner.displayName} hat gewonnen! {reason}");

    }

    private void FinishGame()
    {
        SetGameState(GameState.GameOver | GameState.MenuMode);
        DisplayMenu();
    }

    #endregion

    #region UI Management
    public void DisplayMenu()
    {
        if (menuPanel == null) return;
        // The menu is never rendered underneath an active modal blocker.
        bool show = CanUseMainMenu;
        menuPanel.gameObject.SetActive(show);
        if (show)
            menuPanel.GetComponent<MainMenuUI>()?.RefreshButtons();
    }

    public void ToggleMainMenu()
    {
        if (creditsPanel != null && creditsPanel.activeSelf)
        {
            CloseCredits();
            return;
        }
        if (HasGameState(GameState.MenuMode))
        {
            ResumeGame();
            return;
        }
        if (!CanRequestMenu)
            return;

        menuRequest.Request();
        RefreshActionUI();
        // An AI turn intro is only a confirmation of already calculated
        // reinforcements, not a game action. Finish it through its normal gate.
        if (turnStart.IsPending && GameHelper.IsAIPlayer() && modalRoot != null)
            modalRoot.GetModalComponent<RoundInfoPanelUI>("RoundInfoPanel")?.ConfirmForMenu();
        TryOpenRequestedMenu();
    }

    private void TryOpenRequestedMenu()
    {
        if (!menuRequest.TryConsume(IsGameRunning, IsAtMenuBoundary))
            return;

        // Finish a map drag before blocking input.
        if (isDragging)
        {
            isDragging = false;
            map?.EndDrag();
        }
        AddGameState(GameState.MenuMode);
    }

    public void ResumeGame()
    {
        if (!CanResumeGame)
            return;
        menuRequest.Cancel();
        RemoveGameState(GameState.MenuMode);
    }
    public void ShowBonusCardsForCurrentPlayer()
    {
        if (currentPlayer == null)
            return;
        cardHandPanel.Show(currentPlayer, OnCardsTraded);
    }
    private void ShowMissionPanelForCurrentPlayer()
    {
        if (currentPlayer == null)
            return;
        if (currentPlayer.victoryCondition == null)
            return;
        modalRoot.Show("MissionPanel");

        MissionInfoPanelUI missionPanel = modalRoot.GetModalComponent<MissionInfoPanelUI>("MissionPanel");

        if (missionPanel != null)
            missionPanel.Show(currentPlayer, GameText.Mission(currentPlayer.victoryCondition));
    }
    private void ShowMissionForPlayer()
    {
        if (currentPlayer == null || turnStart.IsPending)
            return;
        // MissionInfoPanelUI missionInfoPanel = missionInfo.GetComponent<MissionInfoPanelUI>();
        if (missionPanel != null)
        {
            // Player currentplayer = GameManager.Instance.CurrentPlayer;
            // string infoText = currentPlayer.victoryCondition != null ?
            //  GameText.Mission(currentPlayer.victoryCondition) :
            //  "Erringe die Weltherrschaft und erobere alle Gebiete.";
            // Debug.Log("Mission: " + currentPlayer.victoryCondition != null ? GameText.Mission(currentPlayer.victoryCondition) : "Weltherrschaft");
            string infoText = string.Empty;
            if (currentPlayer.victoryCondition != null)
                infoText = GameText.Mission(currentPlayer.victoryCondition);
            else infoText = GameText.Get("Mission.World");
            missionPanel.Show(currentPlayer, infoText);
        }
    }
    public void ToggleCardPanel()
    {
        if (turnStart.IsPending || cardHandPanel == null || GameHelper.IsAIPlayer()
            || !IsGameRunning || HasGameState(GameState.MenuMode | GameState.Paused))
            return;

        if (cardHandPanel.gameObject.activeSelf)
        {
            modalRoot.HideAll();
        }
        else
        {
            ShowBonusCardsForCurrentPlayer();
        }
    }
    public void ToggleMissionPanel()
    {
        if (turnStart.IsPending || missionPanel == null || GameHelper.IsAIPlayer()
            || !IsGameRunning || HasGameState(GameState.MenuMode | GameState.Paused))
            return;
        if (missionPanel.gameObject.activeSelf)
        {
            modalRoot.Hide("MissionPanel");
        }
        else ShowMissionForPlayer();
    }
    public void ShowCredits()
    {
        if (modalRoot == null || !CanUseMainMenu)
            return;

        if (creditsPanel == null)
        {
            creditsPanel = CreditsPanelUI.Create(modalRoot, settingsPanel,
                menuPanel != null ? menuPanel.GetComponent<MainMenuUI>() : null, CloseCredits);
            if (creditsPanel == null) return;
        }
        // Keep MenuMode set throughout the dialog, even if an AI turn is paused.
        modalRoot.Show(CreditsPanelUI.PanelName);
        var scroll = creditsPanel.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null)
        {
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    private void CloseCredits()
    {
        if (creditsPanel == null || !creditsPanel.activeSelf || modalRoot == null)
            return;

        modalRoot.Hide(CreditsPanelUI.PanelName);
    }

    public void ToggleSettingsPanel()
    {
        if (settingsPanel == null || !HasGameState(GameState.MenuMode))
            return;
        if (settingsPanel.gameObject.activeSelf)
        {
            modalRoot.Hide("SettingsPanel");
            DisplayMenu();
        }
        else if (CanUseMainMenu)
        {
            // Keep the pause flag set for the entire submenu lifetime.
            settingsPanel.Show();
            DisplayMenu();
        }
    }
    private void OnActionButtonClicked()
    {
        if (turnStart.IsPending || menuRequest.IsRequested || currentPlayer == null || currentPlayer.controlType != PlayerControlType.Human
            || HasGameState(GameState.MenuMode | GameState.Paused | GameState.GameOver)
            || (modalRoot != null && modalRoot.IsOpen))
            return;

        if (HasGameState(GameState.AllocatingArmies))
        {
            StartPlacingArmies();
        }
        else if (HasGameState(GameState.PlacingArmies))
        {
            TryFinishPlacingArmies();
        }
        else if (HasGameState(GameState.Attacking))
        {
            StartRegrouping();
        }
        else if (HasGameState(GameState.Regrouping))
        {
            StartFinishRound();
        }
        else if (HasGameState(GameState.FinishRound))
        {
            EndRoundAndStartNextPlayer();
        }
        AudioManager.Instance.PlayClip(SoundEffect.Transition);
    }
    #endregion
    #region Game State Management
    public void ToggleGameState(GameState stateToToggle)
    {
        if (stateToToggle == GameState.MenuMode)
        {
            ToggleMainMenu();
            return;
        }
        if (HasGameState(stateToToggle))
        {
            RemoveGameState(stateToToggle);
        }
        else
        {
            AddGameState(stateToToggle);
        }
    }
    public void AddGameState(GameState stateToAdd)
    {
        FlagHelper.AddFlag(ref currentGameState, stateToAdd);
        SetAIActionPendingIfNeeded();
        RefreshActionUI();
        DisplayMenu();
    }
    public void RemoveGameState(GameState stateToRemove)
    {
        FlagHelper.RemoveFlag(ref currentGameState, stateToRemove);
        SetAIActionPendingIfNeeded();
        RefreshActionUI();
        DisplayMenu();
    }
    public bool HasGameState(GameState stateToCheck)
    {
        return FlagHelper.HasFlag(currentGameState, stateToCheck);
    }
    public void SetGameState(GameState newState)
    {
        if ((newState & GameState.GameOver) != 0)
            menuRequest.Cancel();
        FlagHelper.SetFlag(ref currentGameState, newState);
        SetAIActionPendingIfNeeded();
        RefreshActionUI();
        DisplayMenu();
    }
    #endregion
    #region Map Interaction Logic
    private void HandleSelection()
    {
        if (isDragging)
        {
            GameHelper.Log("Selection blocked: isDragging");
            return;
        }

        if (blockInputOverUI && GameHelper.IsPointerOverBlockedUI(blockedUIArea, mouse))
        {
            GameHelper.Log("Selection blocked: pointer over blocked UI");
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            Debug.Log("Left click detected");
            TerritoryData territory = map.TryGetTerritoryAtScreenPoint(mouse.position.ReadValue());
            Debug.Log("Left click detected");
            NeighborDisplayMode neighborMode = NeighborDisplayMode.None;
            if (HasGameState(GameState.InitialPlacement))
            {
                TryPlaceInitialArmy(territory);
                return;
            }
            if (HasGameState(GameState.Attacking))
            {
                neighborMode = NeighborDisplayMode.EnemyOnly;
            }
            else if (HasGameState(GameState.Regrouping))
            {
                HandleRegroupSelection(territory);
                return;
            }

            if (territory != null)
            {
                if (HasGameState(GameState.PlacingArmies))
                {
                    if (territory.owner != currentPlayer)
                        return;

                    map.SelectTerritory(territory, neighborMode, currentPlayer);
                    // TryPlaceArmy(territory);
                    TryPlaceArmyOnTerritory(territory);
                    return;
                }

                if (HasGameState(GameState.Attacking))
                {
                    HandleAttackSelection(territory);
                    return;
                }

                if (HasGameState(GameState.Regrouping))
                {
                    if (territory.owner != currentPlayer)
                        return;

                    map.SelectTerritory(territory, neighborMode, currentPlayer);
                    return;
                }

                if (territory.owner != currentPlayer)
                    return;

                map.SelectTerritory(territory, neighborMode, currentPlayer);
            }
        }
    }
    private void HandleZoom()
    {
        if (blockInputOverUI && GameHelper.IsPointerOverBlockedUI(blockedUIArea, mouse))
            return;

        float scroll = mouse.scroll.ReadValue().y;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        Vector2 mouseScreenPosition = mouse.position.ReadValue();
        float normalizedScroll = Mathf.Sign(scroll);

        map.ZoomAtScreenPoint(normalizedScroll, mouseScreenPosition);
    }
    private void HandleDrag()
    {
        ButtonControl dragButton = GameHelper.GetDragButton(dragMouseButton, mouse);

        if (dragButton == null)
            return;
        if (dragButton.wasPressedThisFrame)
        {
            if (blockInputOverUI && GameHelper.IsPointerOverBlockedUI(blockedUIArea, mouse))
                return;

            isDragging = true;
            map.BeginDrag(mouse.position.ReadValue());
        }

        if (dragButton.wasReleasedThisFrame)
        {
            isDragging = false;
            map.EndDrag();
        }

        if (!isDragging)
            return;

        map.DragTo(mouse.position.ReadValue());
    }
    #endregion
    #region Public Methods for AI Interaction

    public void SetAIActionPending()
    {
        if (currentPlayer != null && currentPlayer.controlType == PlayerControlType.AI)
            aiController.IsAIActionPending = true;
    }
    public bool IsValidCardSetPublic(List<BonusCard> cards) => bonusCards.IsValidCardSet(cards);

    public bool CanTradeCardsForCurrentPlayer(List<BonusCard> cards)
    {
        return HasGameState(GameState.AllocatingArmies | GameState.PlacingArmies)
            && !HasGameState(GameState.MenuMode | GameState.Paused | GameState.GameOver)
            && bonusCards.CanTrade(currentPlayer, cards);
    }
    public bool TryTradeCardsForCurrentPlayer(List<BonusCard> cards)
    {
        return CanTradeCardsForCurrentPlayer(cards) && TradeCardSet(currentPlayer, cards);
    }
    public void PlaceArmy(TerritoryData territory) { }
    public bool TryPlaceInitialArmyForAI(TerritoryData territory)
    {
        return TryPlaceInitialArmyInternal(territory);
    }
    public bool ExecuteAttack(TerritoryData source, TerritoryData target)
    {
        if (!HasGameState(GameState.Attacking))
            return false;

        if (currentPlayer == null)
            return false;

        if (source == null || target == null)
            return false;

        if (source.owner != currentPlayer)
            return false;

        if (target.owner == currentPlayer)
            return false;

        if (!IsNeighbor(source, target))
            return false;

        if (source.armyCount <= 1)
            return false;
        selectedAttackSource = source;
        selectedAttackTarget = target;

        StartAttack(source, target);
        return true;
    }
    public void FinishAttackPhaseForAI()
    {
        if (!HasGameState(GameState.Attacking))
            return;

        StartRegrouping();
    }
    public void FinishCurrentPhase() { }
    private void SetAIActionPendingIfNeeded()
    {
        if (turnStart.IsPending || currentPlayer == null ||
            HasGameState(GameState.MenuMode | GameState.Paused | GameState.GameOver))
            return;

        if (currentPlayer.controlType != PlayerControlType.AI)
            return;

        if (HasGameState(GameState.InitialPlacement) ||
            HasGameState(GameState.AllocatingArmies) ||
            HasGameState(GameState.PlacingArmies) ||
            HasGameState(GameState.Attacking) ||
            HasGameState(GameState.Regrouping) ||
            HasGameState(GameState.FinishRound))
        {
            aiController.IsAIActionPending = true;
            Debug.Log($"AI pending gesetzt: {currentPlayer.displayName} / {CurrentGameState}");
        }
    }
    public bool ExecuteRegroup(TerritoryData source, TerritoryData target, int moveArmies)
    {
        if (!HasGameState(GameState.Regrouping))
            return false;

        if (currentPlayer == null || source == null || target == null)
            return false;

        if (source.owner != currentPlayer || target.owner != currentPlayer)
            return false;

        if (!IsNeighbor(source, target))
            return false;

        int max = source.armyCount - 1;

        if (max <= 0)
            return false;

        moveArmies = Mathf.Clamp(moveArmies, 1, max);

        // map.SelectTerritory(source, NeighborDisplayMode.OwnOnly, currentPlayer);

        source.armyCount -= moveArmies;
        target.armyCount += moveArmies;

        map.SetTerritoryArmyCount(source.id, source.armyCount);
        map.SetTerritoryArmyCount(target.id, target.armyCount);

        Debug.Log($"{currentPlayer.displayName} stationiert {moveArmies} Armeen von {source.displayName} nach {target.displayName}.");
        map.ShowActionPair(source, target, "Phase.Moved", false, GameHelper.IsAIPlayer(), moveArmies);
        if (GameHelper.IsAIPlayer())
            aiRegroupVisibleUntil = Time.unscaledTime + 0.65f;
        SetGameState(GameState.FinishRound);
        return true;
    }
    public void EndRoundForAI()
    {
        if (!HasGameState(GameState.FinishRound))
            return;

        EndRoundAndStartNextPlayer();
    }
    #endregion
}
