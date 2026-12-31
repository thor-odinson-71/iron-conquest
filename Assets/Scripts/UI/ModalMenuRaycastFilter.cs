using System;
using UnityEngine;

// The AI's small gameplay dialogs may cover the menu icon with the full-screen
// blocker. Exempt ONLY that icon while a menu request is allowed.
public sealed class ModalMenuRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
{
    private RectTransform menuButton;
    private Func<bool> allowed;

    public void Configure(RectTransform button, Func<bool> requestAllowed)
    {
        menuButton = button;
        allowed = requestAllowed;
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (menuButton == null || !menuButton.gameObject.activeInHierarchy
            || allowed == null || !allowed())
            return true;

        var canvas = menuButton.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas != null && canvas.worldCamera != null ? canvas.worldCamera : eventCamera;
        return !RectTransformUtility.RectangleContainsScreenPoint(menuButton, screenPoint, camera);
    }
}
