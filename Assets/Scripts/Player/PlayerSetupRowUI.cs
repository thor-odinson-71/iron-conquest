using TMPro;
using IronConquest.Localization;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Strategy;

public class PlayerSetupRowUI : MonoBehaviour
{
    [SerializeField] private Image colorPreview;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_Dropdown typeDropdown;
    [SerializeField] private Button removeButton;

    private RawImage portrait;
    private Player player;
    private Action<Player> onRemove;
    private Action onChanged;
    private readonly List<OpponentChoice> options = new();
    public Player PlayerData => player;

    public void Setup(Player playerData, Action<Player> removeCallback, bool canRemove, Action changed = null)
    {
        player = playerData;
        onRemove = removeCallback;
        onChanged = changed;
        if (colorPreview != null) colorPreview.color = player.color;
        if (portrait == null)
        {
            var obj = new GameObject("CommanderPortrait", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
            obj.layer = gameObject.layer;
            obj.transform.SetParent(transform, false);
            obj.transform.SetSiblingIndex(1);
            portrait = obj.GetComponent<RawImage>();
            var item = obj.GetComponent<LayoutElement>();
            item.minWidth = item.preferredWidth = 30;
            item.minHeight = item.preferredHeight = 30;
            // Keep the existing setup row width with the new thumbnail.
            var nameLayout = nameInput != null ? nameInput.GetComponent<LayoutElement>() : null;
            if (nameLayout != null) nameLayout.preferredWidth = 140;
        }
        CommanderPortraits.Apply(portrait, player);

        if (nameInput != null)
        {
            nameInput.onValueChanged.RemoveAllListeners();
            nameInput.onValueChanged.AddListener(value => player.displayName = value);
        }

        if (typeDropdown != null)
        {
            // Use the existing prefab, with more room for names.
            var layout = typeDropdown.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = 190;
                layout.preferredWidth = 190;
            }
            if (typeDropdown.captionText != null)
            {
                typeDropdown.captionText.enableAutoSizing = true;
                typeDropdown.captionText.fontSizeMin = 12;
            }
            if (typeDropdown.itemText != null)
            {
                typeDropdown.itemText.enableAutoSizing = true;
                typeDropdown.itemText.fontSizeMin = 12;
            }
            typeDropdown.onValueChanged.RemoveAllListeners();
            typeDropdown.onValueChanged.AddListener(ChangeChoice);
        }
        if (removeButton != null)
        {
            removeButton.onClick.RemoveAllListeners();
            removeButton.interactable = canRemove;
            removeButton.onClick.AddListener(() => onRemove?.Invoke(player));
        }
    }

    public void RefreshChoices(ISet<string> occupied, bool easyOnly)
    {
        if (typeDropdown == null) return;
        options.Clear();
        var labels = new List<string>();
        // Null denotes a human, not a generic AI.
        options.Add(null);
        labels.Add(GameText.Get("Setup.Human"));
        if (!easyOnly)
        {
            options.Add(new OpponentChoice(OpponentMode.Random));
            labels.Add(GameText.Get("Setup.Random"));
            options.Add(new OpponentChoice(OpponentMode.Hidden));
            labels.Add(GameText.Get("Setup.Hidden"));
            foreach (var profile in PersonalityCatalog.All)
            {
                if (occupied.Contains(profile.Id) && !(player.controlType == PlayerControlType.AI &&
                    player.opponentMode == OpponentMode.Selected && player.aiPersonalityId == profile.Id))
                    continue;
                options.Add(new OpponentChoice(OpponentMode.Selected, profile.Id));
                labels.Add(GameText.Get("Setup.Character", profile.Id=="alexander" ? "Alexander" : profile.Name));
            }
        }
        options.Add(new OpponentChoice(OpponentMode.Classic));
        labels.Add(easyOnly ? GameText.Get("Setup.Easy") : GameText.Get("Setup.Classic"));

        int index=0;
        if (player.controlType == PlayerControlType.AI)
        {
            index=options.FindIndex(o=>o!=null && o.Mode==player.opponentMode &&
                (o.Mode!=OpponentMode.Selected || o.RequestedId==player.aiPersonalityId));
            if (index<0)
            {
                // Keep the requested character while browsing difficulty settings.
                // The roster resolves Easy to classic only when the game actually starts.
                index=easyOnly ? options.Count-1 : 1;
                if (!easyOnly)
                {
                    player.opponentMode=options[index].Mode;
                    player.aiPersonalityId=null;
                    player.displayName=OpponentRoster.SlotLabel(player);
                }
            }
        }
        // The currently open dropdown retains its option objects while its value event runs.
        if (!typeDropdown.options.Select(o=>o.text).SequenceEqual(labels))
        {
            typeDropdown.ClearOptions();
            typeDropdown.AddOptions(labels);
        }
        typeDropdown.SetValueWithoutNotify(index);
        typeDropdown.RefreshShownValue();
        RefreshName(easyOnly);
    }

    private void ChangeChoice(int index)
    {
        if (index<0 || index>=options.Count) return;
        var choice=options[index];
        bool wasHuman=player.controlType==PlayerControlType.Human;
        if (choice==null)
        {
            player.controlType=PlayerControlType.Human;
            player.opponentMode=OpponentMode.Classic;
            player.aiPersonalityId=null;
            if (!wasHuman) player.displayName=GameText.Get("Setup.PlayerName", player.id != null && player.id.StartsWith("player_", StringComparison.Ordinal) ? player.id.Substring(7) : player.id);
        }
        else
        {
            player.controlType=PlayerControlType.AI;
            player.opponentMode=choice.Mode;
            player.aiPersonalityId=choice.RequestedId;
            player.displayName=OpponentRoster.SlotLabel(player);
        }
        RefreshName();
        onChanged?.Invoke();
    }

    private void RefreshName(bool easyOnly = false)
    {
        CommanderPortraits.Apply(portrait, player, easyOnly);
        if (nameInput==null) return;
        nameInput.readOnly=player.controlType==PlayerControlType.AI && player.opponentMode!=OpponentMode.Classic;
        nameInput.SetTextWithoutNotify(player.controlType == PlayerControlType.AI && player.opponentMode != OpponentMode.Classic &&
            (easyOnly || player.opponentMode != OpponentMode.Selected)
            ? GameText.Get("Setup.AIName", player.id != null && player.id.StartsWith("player_", StringComparison.Ordinal) ? player.id.Substring(7) : player.id)
            : OpponentRoster.SetupLabel(player));
    }
}
