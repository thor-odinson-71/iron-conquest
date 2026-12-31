using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Strategy;

// Unity roster adapter: names are public labels, IDs and decision seeds are private configuration.
internal static class OpponentRoster
{
    public static string SlotLabel(Player player)
    {
        var id=player.id ?? "";
        return id.StartsWith("player_",StringComparison.Ordinal) && id.Length>7
            ? "KI " + id.Substring(7) : "KI " + id;
    }

    public static string SetupLabel(Player player)
    {
        if (player.controlType == PlayerControlType.Human || player.opponentMode == OpponentMode.Classic)
            return player.displayName;
        if (player.opponentMode == OpponentMode.Selected)
            return OpponentSelection.Find(player.aiPersonalityId)?.Name ?? SlotLabel(player);
        return SlotLabel(player);
    }

    public static bool Assign(List<Player> players, int seed)
    {
        var ai=players.Where(p=>p.controlType==PlayerControlType.AI).ToArray();
        var choices=ai.Select(p=>new OpponentChoice(
            p.aiDifficulty==AIDifficulty.Easy ? OpponentMode.Classic : p.opponentMode,p.aiPersonalityId)).ToArray();
        string[] ids;
        try { ids=OpponentSelection.Resolve(choices,seed); }
        catch (ArgumentException) { return false; }
        for (int i=0;i<ai.Length;i++)
        {
            var player=ai[i];
            bool wasNamed=player.opponentMode!=OpponentMode.Classic;
            player.opponentMode=choices[i].Mode;
            player.aiPersonalityId=ids[i];
            player.aiDecisionSeed=seed;
            if (ids[i]!=null)
                player.displayName=OpponentSelection.PublicName(player.opponentMode,ids[i],SlotLabel(player));
            else if (wasNamed || string.IsNullOrWhiteSpace(player.displayName))
                player.displayName=SlotLabel(player);
        }
        foreach(var human in players.Where(p=>p.controlType==PlayerControlType.Human))
        {
            human.opponentMode=OpponentMode.Classic;
            human.aiPersonalityId=null;
            human.aiDecisionSeed=0;
        }
        return true;
    }

    public static string Reveal(List<Player> players)
    {
        // Reveal only at final result; never overwrite the public nickname or mission text.
        return string.Join("\n",players.Where(p=>p.controlType==PlayerControlType.AI &&
                p.opponentMode==OpponentMode.Hidden && OpponentSelection.Find(p.aiPersonalityId)!=null)
            .OrderBy(p=>p.id,StringComparer.Ordinal)
            .Select(p=>p.displayName+"  –  "+OpponentSelection.Find(p.aiPersonalityId).Name));
    }
}
