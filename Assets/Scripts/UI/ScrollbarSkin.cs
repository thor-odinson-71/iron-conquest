using System;
using UnityEngine;
using UnityEngine.UI;

public static class ScrollbarSkin
{
    // Match the authored slider: the movable part stays inside its ornamental caps.
    private const float TrackEndMarginRatio = .13f;

    public static bool Apply(Scrollbar bar, Slider style,
        Action<GameObject> created = null, Func<GameObject, ScrollbarArtworkLayout> addLayout = null)
    {
        if (bar == null || style == null || bar.handleRect == null) return false;
        var root = bar.transform as RectTransform;
        var handle = bar.handleRect;
        var area = handle.parent as RectTransform;
        var track = root.GetComponent<Image>();
        var hit = handle.GetComponent<Image>();
        var background = style.transform.Find("Background")?.GetComponent<Image>();
        var fill = style.fillRect?.GetComponent<Image>();
        var gem = style.handleRect?.GetComponent<Image>();
        if (area == null || area.parent != root || track == null || hit == null ||
            background == null || background.sprite == null || fill == null || fill.sprite == null ||
            gem == null || gem.sprite == null) return false;

        bool vertical = bar.direction == Scrollbar.Direction.BottomToTop ||
                        bar.direction == Scrollbar.Direction.TopToBottom;
        area.localScale = Vector3.one;
        area.localRotation = Quaternion.identity;
        area.anchorMin = vertical ? new Vector2(0, TrackEndMarginRatio) :
            new Vector2(TrackEndMarginRatio, 0);
        area.anchorMax = vertical ? new Vector2(1, 1f - TrackEndMarginRatio) :
            new Vector2(1f - TrackEndMarginRatio, 1);
        area.pivot = new Vector2(.5f, .5f);
        area.offsetMin = area.offsetMax = Vector2.zero;

        // Scrollbar drives its handle anchors; stale authored offsets must be cleared.
        float size = Mathf.Clamp01(bar.size);
        float start = (1f - size) * Mathf.Clamp01(bar.value);
        if (bar.direction == Scrollbar.Direction.TopToBottom ||
            bar.direction == Scrollbar.Direction.RightToLeft) start = 1f - size - start;
        handle.localScale = Vector3.one;
        handle.localRotation = Quaternion.identity;
        handle.pivot = new Vector2(.5f, .5f);
        handle.anchorMin = vertical ? new Vector2(0, start) : new Vector2(start, 0);
        handle.anchorMax = vertical ? new Vector2(1, start + size) : new Vector2(start + size, 1);
        handle.offsetMin = handle.offsetMax = Vector2.zero;

        HideGraphic(track);
        HideGraphic(hit);
        var trackArt = Art(root, "SliderTrackArtwork", background, vertical, created);
        trackArt.transform.SetAsFirstSibling();
        var fillArt = Art(handle, "SliderThumbFill", fill, vertical, created);
        fillArt.transform.SetAsFirstSibling();
        var gemArt = Art(handle, "SliderThumbGem", gem, false, created);
        gemArt.transform.SetAsLastSibling();
        bar.targetGraphic = gemArt;
        Configure(root, trackArt.rectTransform, null, vertical, addLayout);
        Configure(handle, fillArt.rectTransform, gemArt.rectTransform, vertical, addLayout);
        return true;
    }

    private static void HideGraphic(Image image)
    {
        var c = image.color;
        c.a = 0;
        image.color = c;
    }

    private static Image Art(RectTransform parent, string name, Image source, bool vertical,
        Action<GameObject> created)
    {
        var image = parent.Find(name)?.GetComponent<Image>();
        if (image == null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);
            created?.Invoke(obj);
            image = obj.GetComponent<Image>();
        }
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = vertical ? Quaternion.Euler(0, 0, 90) : Quaternion.identity;
        image.sprite = source.sprite;
        image.type = Image.Type.Simple;
        image.color = source.color;
        image.material = source.material;
        image.preserveAspect = false;
        image.raycastTarget = false;
        return image;
    }

    private static void Configure(RectTransform parent, RectTransform art, RectTransform gem,
        bool vertical, Func<GameObject, ScrollbarArtworkLayout> addLayout)
    {
        var layout = parent.GetComponent<ScrollbarArtworkLayout>();
        if (layout == null)
            layout = addLayout != null ? addLayout(parent.gameObject) :
                parent.gameObject.AddComponent<ScrollbarArtworkLayout>();
        layout.Configure(art, gem, vertical);
    }
}
