using System;
using IronConquest.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the credits panel from the existing game's visual vocabulary without
// changing scene or prefab GUIDs. State ownership remains in GameManager.
internal static class CreditsPanelUI
{
    internal const string PanelName = "CreditsPanel";
    private static readonly Color Ink = new Color32(68, 35, 18, 255);
    private static readonly Color Gold = new Color32(191, 144, 73, 255);
    private static readonly Color Paper = new Color32(238, 207, 151, 255);

    public static Button CreateMenuButton(RectTransform parent, Button style)
    {
        // MainMenu's six full-size buttons and its footer remain in place.
        // Put a separate, understated control at the right of the footer.
        var button = MakeButton("CreditsButton", parent, "Mitwirkende", style, null);
        GameText.Bind(button.GetComponentInChildren<TMP_Text>(true), "Menu.Credits");
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-42f, -25f);
        rect.sizeDelta = new Vector2(230f, 32f);
        return button;
    }

    public static GameObject Create(ModalRootUI root, SettiongsUI settings, MainMenuUI menu, Action close)
    {
        var panel = new GameObject(PanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.SetActive(false);
        var rect = (RectTransform)panel.transform;
        if (!root.RegisterRuntimePanel(panel))
        {
            UnityEngine.Object.Destroy(panel);
            return null;
        }
        panel.layer = rect.parent.gameObject.layer;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(600f, 470f);

        var background = panel.GetComponent<Image>();
        var sourceImage = settings != null ? settings.GetComponent<Image>() : null;
        if (sourceImage != null && sourceImage.sprite != null)
        {
            background.sprite = sourceImage.sprite;
            background.type = sourceImage.type;
            background.color = sourceImage.color;
        }
        else background.color = Paper;

        TMP_Text headline = settings != null
            ? settings.transform.Find("HeadlineText")?.GetComponent<TMP_Text>() : null;
        TMP_Text bodyTemplate = settings != null
            ? settings.transform.Find("ItemLine/GameGoalText")?.GetComponent<TMP_Text>() : null;
        var title = MakeText("Headline", rect, headline, "Mitwirkende", 25f);
        title.alignment = TextAlignmentOptions.Center;
        GameText.Bind(title, "Menu.Credits");
        SetStretch(title.rectTransform, new Vector2(42, -63), new Vector2(-42, -27), true);

        var viewport = ChildRect("CreditsViewport", rect);
        SetStretch(viewport, new Vector2(47, 68), new Vector2(-57, -78));
        viewport.gameObject.AddComponent<RectMask2D>();
        var hitArea = viewport.gameObject.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        hitArea.raycastTarget = true;

        var body = MakeText("CreditsText", viewport, bodyTemplate, GameText.Get("Credits.Body"), 17f);
        body.alignment = TextAlignmentOptions.TopLeft;
        body.raycastTarget = false;
        body.richText = true;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.rectTransform.anchorMin = new Vector2(0f, 1f);
        body.rectTransform.anchorMax = new Vector2(1f, 1f);
        body.rectTransform.pivot = new Vector2(0.5f, 1f);
        body.rectTransform.anchoredPosition = Vector2.zero;
        GameText.Bind(body, "Credits.Body");
        var fitter = body.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var track = ChildRect("CreditsScrollbar", rect);
        track.anchorMin = new Vector2(1f, 0f);
        track.anchorMax = new Vector2(1f, 1f);
        track.offsetMin = new Vector2(-48f, 68f);
        track.offsetMax = new Vector2(-30f, -78f);
        var trackImage = track.gameObject.AddComponent<Image>();
        trackImage.color = new Color(0.4f, 0.21f, 0.08f, 0.22f);
        var slidingArea = ChildRect("SlidingArea", track);
        SetStretch(slidingArea, new Vector2(1f, 1f), new Vector2(-1f, -1f));
        var handle = ChildRect("Handle", slidingArea);
        SetStretch(handle, Vector2.zero, Vector2.zero);
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = Gold;
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.targetGraphic = handleImage;
        scrollbar.handleRect = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        ScrollbarSkin.Apply(scrollbar, settings != null ? settings.GetComponentInChildren<Slider>(true) : null);

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = body.rectTransform;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalNormalizedPosition = 1f;

        var back = MakeButton("CloseCredits", rect, "Zurück", menu != null ? menu.CreditsStyle : null,
            menu != null ? menu.CreditsBackIcon : null);
        GameText.Bind(back.GetComponentInChildren<TMP_Text>(true), "Menu.Back");
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = new Vector2(1f, 0f);
        backRect.pivot = new Vector2(1f, 0f);
        backRect.anchoredPosition = new Vector2(-42f, 25f);
        backRect.sizeDelta = new Vector2(215f, 32f);
        back.onClick.AddListener(() =>
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            close?.Invoke();
        });

        return panel;
    }

    private static RectTransform ChildRect(string name, RectTransform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void SetStretch(RectTransform rect, Vector2 min, Vector2 max, bool topOnly = false)
    {
        rect.anchorMin = topOnly ? new Vector2(0f, 1f) : Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private static TextMeshProUGUI MakeText(string name, RectTransform parent,
        TMP_Text template, string value, float size)
    {
        var rect = ChildRect(name, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (template != null && template.font != null)
        {
            text.font = template.font;
            text.fontSharedMaterial = template.fontSharedMaterial;
        }
        text.color = Ink;
        text.fontSize = size;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(string name, RectTransform parent, string label,
        Button style, Sprite icon)
    {
        var rect = ChildRect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        // Borrow only the visual properties, never clone a menu item with its
        // existing command scripts or persistent click listeners.
        var sourceImage = style != null ? style.targetGraphic as Image : null;
        var sourceText = style != null ? style.GetComponentInChildren<TMP_Text>(true) : null;
        if (sourceImage != null && sourceImage.sprite != null)
        {
            // sprite, not overrideSprite: the template may currently be disabled.
            image.sprite = sourceImage.sprite;
            image.type = sourceImage.type;
            image.color = sourceImage.color;
            image.material = sourceImage.material;
            image.preserveAspect = sourceImage.preserveAspect;
            button.colors = style.colors;
            button.spriteState = style.spriteState;
            button.transition = style.transition == Selectable.Transition.Animation
                ? Selectable.Transition.ColorTint : style.transition;
        }
        else
        {
            // Keep the dialog operable if a custom scene lacks the menu art.
            Debug.LogWarning("Credits: Menübutton-Grafik fehlt.");
            image.color = Paper;
        }

        var text = MakeText("Label", rect, sourceText, label, 18f);
        if (sourceText != null)
        {
            text.color = sourceText.color;
            text.fontStyle = sourceText.fontStyle;
        }
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14f;
        text.fontSizeMax = 18f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        SetStretch(text.rectTransform, new Vector2(icon != null ? 38f : 20f, 3f),
            new Vector2(-20f, -3f));

        if (icon != null)
        {
            var iconRect = ChildRect("Icon", rect);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(30f, 0f);
            iconRect.sizeDelta = new Vector2(25f, 25f);
            var iconImage = iconRect.gameObject.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        rect.gameObject.AddComponent<UISounds>();
        return button;
    }
}
