using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presentation only. All figures come from the public live board, never the AI's plans.
internal sealed class BattleSidebarUI
{
    private readonly RawImage portrait;
    private readonly Image playerColor;
    private readonly TextMeshProUGUI statistics, title, action, details;
    public RectTransform PreviewArea { get; }

    public BattleSidebarUI(RectTransform box, TMP_Text template, RawImage preview)
    {
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.one;
        box.offsetMin = new Vector2(32, 30);
        box.offsetMax = new Vector2(-32, -98);
        var portraitArea = Region(box, "PortraitArea", 0, .69f, .43f, 1);
        var portraitRect = Region(portraitArea, "CommanderPortrait", 0, 0, 1, 1);
        portrait = portraitRect.gameObject.AddComponent<RawImage>();
        var fitter = portraitRect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 1;
        playerColor = Region(portraitRect, "PlayerColor", 0, 0, 1, .055f).gameObject.AddComponent<Image>();
        playerColor.raycastTarget = false;
        statistics = Label(box, template, "PublicStatistics", .47f, .69f, 1, 1, 20, false);
        var line = Region(box, "SectionRule", 0, .655f, 1, .663f).gameObject.AddComponent<Image>();
        line.color = new Color(.35f, .22f, .10f, .6f);
        line.raycastTarget = false;
        title = Label(box, template, "TerritoryTitle", 0, .55f, 1, .645f, 23, true);
        action = Label(box, template, "ActionDetails", 0, .32f, 1, .55f, 19, false);
        details = Label(box, template, "TerritoryDetails", 0, 0, .65f, .31f, 18, false);
        PreviewArea = Region(box, "SmallTerritoryPreview", .67f, .025f, 1, .30f);
        if (preview != null) preview.rectTransform.SetParent(PreviewArea, false);
    }

    private static RectTransform Region(RectTransform parent, string name, float x1, float y1, float x2, float y2)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TextMeshProUGUI Label(RectTransform parent, TMP_Text template, string name,
        float x1, float y1, float x2, float y2, float maxFont, bool bold)
    {
        var t = Region(parent, name, x1, y1, x2, y2).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = template.font;
        t.fontSharedMaterial = template.fontSharedMaterial;
        t.color = new Color(.22f, .13f, .065f);
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.fontSize = maxFont;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = maxFont;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.richText = false;
        t.raycastTarget = false;
        return t;
    }

    public void Refresh(Player active, GameState state, IEnumerable<TerritoryData> board,
        IReadOnlyList<ContinentBonus> bonuses, TerritoryData selected, TerritoryData target, string operation)
    {
        var territories = board.ToArray();
        CommanderPortraits.Apply(portrait, active);
        playerColor.enabled = active != null && portrait.enabled;
        if (active != null) playerColor.color = active.color;
        if (active == null)
            statistics.text = "";
        else
        {
            var owned = territories.Where(t => t.owner == active).ToArray();
            int continents = territories.GroupBy(t => t.continentEnum)
                .Count(g => g.All(t => t.owner == active));
            statistics.text = $"Gebiete: {owned.Length}/{territories.Length}\nArmeen: {owned.Sum(t => t.armyCount)}\nKontinente: {continents}\nKarten: {active.bonusCards?.Count ?? 0}";
        }
        if (selected == null)
        {
            title.text = PhaseName(state);
            action.text = active == null ? "" : "Kein Gebiet ausgewählt";
            details.text = "";
            return;
        }
        title.text = target != null ? operation : selected.displayName;
        action.text = target != null
            ? $"{selected.displayName} · {selected.owner?.displayName ?? "–"}\n{selected.armyCount} Armeen\n→ {target.displayName} · {target.owner?.displayName ?? "–"}\n{target.armyCount} Armeen"
            : $"Eigentümer: {selected.owner?.displayName ?? "–"}\nArmeen: {selected.armyCount}";
        var focus = target ?? selected;
        var neighbors = territories.Where(t => focus.neighbors != null && focus.neighbors.Contains(t.id)).ToArray();
        var continent = territories.Where(t => t.continentEnum == focus.continentEnum).ToArray();
        int held = focus.owner == null ? 0 : continent.Count(t => t.owner == focus.owner);
        int bonus = bonuses?.FirstOrDefault(b => b.continent == focus.continentEnum)?.bonusArmies ?? 0;
        int hostile = neighbors.Count(t => t.owner != null && t.owner != focus.owner);
        details.text = $"{ContinentName(focus.continentEnum)}\nBesitz: {held}/{continent.Length}\nKontinentbonus: +{bonus}\nFeindliche Nachbarn: {hostile}/{neighbors.Length}";
    }

    private static string ContinentName(Continent c)
    {
        switch (c)
        {
            case Continent.NorthAmerica: return "Nordamerika";
            case Continent.SouthAmerica: return "Südamerika";
            case Continent.Europe: return "Europa";
            case Continent.Africa: return "Afrika";
            case Continent.Asia: return "Asien";
            case Continent.Australia: return "Australien";
            default: return c.ToString();
        }
    }

    private static string PhaseName(GameState state)
    {
        if ((state & GameState.MenuMode) != 0) return "Spielübersicht";
        if ((state & GameState.InitialPlacement) != 0) return "Startaufstellung";
        if ((state & GameState.AllocatingArmies) != 0) return "Verstärkung";
        if ((state & GameState.PlacingArmies) != 0) return "Platzieren";
        if ((state & GameState.Attacking) != 0) return "Angriff";
        if ((state & GameState.Regrouping) != 0) return "Stationieren";
        if ((state & GameState.FinishRound) != 0) return "Zugende";
        return "Spielübersicht";
    }
}
