using UnityEngine;
using UnityEngine.UI;
using IronConquest.Core.Strategy;

// Single texture atlas, read-only, without duplicating textures per player.
public static class CommanderPortraits
{
    private static Texture2D atlas;

    public static int TileFor(Player player, bool easyPreview = false)
    {
        if (player == null) return 7;
        if (player.controlType == PlayerControlType.Human) return 6;
        if (easyPreview || player.opponentMode == OpponentMode.Classic) return 8;
        // Never expose the resolved ID of a hidden opponent.
        if (player.opponentMode == OpponentMode.Hidden) return 7;
        switch (player.aiPersonalityId)
        {
            case "napoleon": return 0;
            case "genghis": return 1;
            case "hannibal": return 2;
            case "fabius": return 3;
            case "alexander": return 4;
            case "caesar": return 5;
            default: return 7;
        }
    }

    public static void Apply(RawImage image, Player player, bool easyPreview = false)
    {
        if (image == null) return;
        if (atlas == null) atlas = Resources.Load<Texture2D>("Portraits/Commanders");
        image.texture = atlas;
        image.enabled = atlas != null && player != null;
        image.raycastTarget = false;
        int tile = TileFor(player, easyPreview);
        const float side = 1f / 3f;
        const float inset = 0.003f;
        image.uvRect = new Rect(tile % 3 * side + inset,
            (2 - tile / 3) * side + inset, side - 2 * inset, side - 2 * inset);
    }
}
