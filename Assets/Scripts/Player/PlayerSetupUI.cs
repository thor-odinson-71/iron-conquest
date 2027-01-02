using System.Collections.Generic;
using IronConquest.Localization;
using System.Linq;
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using IronConquest.Core.Strategy;

public class PlayerSetupPanelUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private ModalRootUI modalRoot;
    [SerializeField] private Transform playerListContainer;
    [SerializeField] private PlayerSetupRowUI playerRowPrefab;
    [SerializeField] private Button addPlayerButton;
    [SerializeField] private Button okButton;
    [SerializeField] private Button cancelButton;

    [Header("Settings")]
    [SerializeField]
    private List<Color> playerColors = new()
    {
        Color.red,
        Color.blue,
        Color.green,
        Color.yellow,
        Color.magenta,
        Color.black
    };

    [SerializeField] private int defaultPlayerCount = 4;
    [SerializeField] private int minPlayerCount = 2;
    [SerializeField] private int maxPlayerCount = 6;
    [SerializeField] private TMP_Dropdown victoryModeDropdown;
    [SerializeField] private TMP_Dropdown aiDifficultyDropdown;

    private readonly List<Player> setupPlayers = new();
    private readonly List<PlayerSetupRowUI> rows = new();
    private AIDifficultyMode setupDifficulty;
    private VictoryMode setupVictoryMode;

    private void Awake()
    {
        if (addPlayerButton != null)
            addPlayerButton.onClick.AddListener(AddPlayer);

        if (okButton != null)
            okButton.onClick.AddListener(Confirm);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(Cancel);

        BindEvents();
    }
    public void Show(List<Player> existingPlayers)
    {
        setupPlayers.Clear();

        if (existingPlayers != null && existingPlayers.Count >= minPlayerCount && existingPlayers.Count <= maxPlayerCount)
        {
            foreach (Player p in existingPlayers.OrderBy(p=>p.id, StringComparer.Ordinal))
            {
                setupPlayers.Add(new Player
                {
                    id = p.id,
                    displayName = p.controlType == PlayerControlType.AI && p.opponentMode != OpponentMode.Classic
                        ? OpponentRoster.SlotLabel(p) : p.displayName,
                    color = p.color,
                    controlType = p.controlType,
                    opponentMode = p.opponentMode,
                    aiPersonalityId = p.opponentMode == OpponentMode.Selected ? p.aiPersonalityId : null
                });
            }
        }
        else
        {
            CreateDefaultPlayers();
        }

        LoadValuesIntoUI();
        RefreshUI();
        // The old game remains paused until a new setup is confirmed.
        modalRoot.Show("PlayerSetupPanel");
        GameManager.Instance.DisplayMenu();
    }
    private void CreateDefaultPlayers()
    {
        setupPlayers.Clear();

        for (int i = 0; i < defaultPlayerCount; i++)
            setupPlayers.Add(CreatePlayer(i));
    }

    private Player CreatePlayer(int index)
    {
        Color color = index < playerColors.Count ? playerColors[index] : Color.white;

        return new Player
        {
            id = $"player_{index + 1}",
            displayName = index == 0 ? GameText.Get("Setup.PlayerName", index + 1) : GameText.Get("Setup.AIName", index + 1),
            color = color,
            controlType = index == 0 ? PlayerControlType.Human : PlayerControlType.AI,
            opponentMode = index == 0 ? OpponentMode.Classic : OpponentMode.Hidden
        };
    }

    private void AddPlayer()
    {
        if (setupPlayers.Count >= maxPlayerCount)
            return;

        setupPlayers.Add(CreatePlayer(setupPlayers.Count));
        RefreshUI();
    }

    private void RemovePlayer(Player player)
    {
        if (setupPlayers.Count <= minPlayerCount)
            return;

        setupPlayers.Remove(player);
        RebuildPlayerIdsAndColors();
        RefreshUI();
    }

    private void RebuildPlayerIdsAndColors()
    {
        for (int i = 0; i < setupPlayers.Count; i++)
        {
            setupPlayers[i].id = $"player_{i + 1}";
            if (setupPlayers[i].controlType == PlayerControlType.AI &&
                setupPlayers[i].opponentMode != OpponentMode.Classic)
                setupPlayers[i].displayName = OpponentRoster.SlotLabel(setupPlayers[i]);

            if (i < playerColors.Count)
                setupPlayers[i].color = playerColors[i];
        }
    }

    private void RefreshUI()
    {
        rows.Clear();
        foreach (Transform child in playerListContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        bool canRemove = setupPlayers.Count > minPlayerCount;

        foreach (Player player in setupPlayers)
        {
            PlayerSetupRowUI row = Instantiate(playerRowPrefab, playerListContainer);
            row.Setup(player, RemovePlayer, canRemove, RefreshChoices);
            rows.Add(row);
        }

        RefreshChoices();
        if (addPlayerButton != null)
            addPlayerButton.interactable = setupPlayers.Count < maxPlayerCount;

        if (okButton != null)
            okButton.interactable = setupPlayers.Count >= minPlayerCount;
    }

    private void RefreshChoices()
    {
        var occupied = new HashSet<string>();
        foreach (var p in setupPlayers)
            if (p.controlType == PlayerControlType.AI && p.opponentMode == OpponentMode.Selected)
            {
                if (OpponentSelection.Find(p.aiPersonalityId) == null || !occupied.Add(p.aiPersonalityId))
                {
                    p.opponentMode = OpponentMode.Hidden;
                    p.aiPersonalityId = null;
                    p.displayName = OpponentRoster.SlotLabel(p);
                }
            }
        foreach (var row in rows)
            row.RefreshChoices(occupied, setupDifficulty == AIDifficultyMode.Easy);
    }

    private void Confirm()
    {
        GameManager.Instance.SetVictoryMode(setupVictoryMode);
        GameManager.Instance.SetDefaultAIDifficultyMode(setupDifficulty);
        modalRoot.Hide("PlayerSetupPanel");
        GameManager.Instance.StartGameWithPlayers(new List<Player>(setupPlayers));
    }

    private void Cancel()
    {
        modalRoot.Hide("PlayerSetupPanel");
        GameManager.Instance.DisplayMenu();
    }
    private void LoadValuesIntoUI()
    {
        GameText.Options(victoryModeDropdown, "Settings.Victory.Missions", "Settings.Victory.WorldDomination");
        GameText.Options(aiDifficultyDropdown, "Settings.Difficulty.Easy", "Settings.Difficulty.Normal",
            "Settings.Difficulty.Hard", "Settings.Difficulty.Random");
        setupVictoryMode = GameManager.Instance.VictoryMode;
        setupDifficulty = GameManager.Instance.DefaultAIDifficultyMode;
        victoryModeDropdown.SetValueWithoutNotify((int)setupVictoryMode);
        aiDifficultyDropdown.SetValueWithoutNotify((int)setupDifficulty);
    }
    private void BindEvents()
    {
        victoryModeDropdown.onValueChanged.AddListener(value =>
        {
            setupVictoryMode = (VictoryMode)value;
        });

        aiDifficultyDropdown.onValueChanged.AddListener(value =>
        {
            setupDifficulty = (AIDifficultyMode)value;
            RefreshChoices();
        });
    }

}