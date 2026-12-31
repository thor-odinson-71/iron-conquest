using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using System.Collections.Generic;

public class GameHelper
{
    public static bool loggingEnabled = false;
    public static bool IsPointerOverBlockedUI(RectTransform blockedUIArea, Mouse mouse)
    {
        if (blockedUIArea == null || mouse == null)
            return false;

        Canvas canvas = blockedUIArea.GetComponentInParent<Canvas>();

        Camera uiCamera = null;

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = canvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(
            blockedUIArea,
            mouse.position.ReadValue(),
            uiCamera
        );
    }
    public static ButtonControl GetDragButton(int dragMouseButton, Mouse mouse)
    {
        return dragMouseButton switch
        {
            0 => mouse.leftButton,
            1 => mouse.rightButton,
            2 => mouse.middleButton,
            _ => mouse.leftButton
        };
    }
    public static void Log(string message)
    {
        if (loggingEnabled) Debug.Log(message);
    }
    public static bool IsAIPlayer()
    {
        return GameManager.Instance != null &&
               GameManager.Instance.CurrentPlayer != null &&
               GameManager.Instance.CurrentPlayer.controlType == PlayerControlType.AI;
    }
    public static int CountTerritoriesOwnedBy(Player player, Map map)
    {
        if (player == null)
            return 0;

        int count = 0;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner != null && territory.owner.id == player.id)
                count++;
        }

        return count;
    }
    public static void ShuffleDeck<T>(List<T> deck)
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            T temp = deck[i];
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }
}
