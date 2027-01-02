using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Samples the map in its own coordinate system, independent of pan and zoom.
public sealed class MapContrastService
{
    public static readonly Color Ivory = new Color(.99f, .96f, .87f, 1f);
    public static readonly Color Dark = new Color(.04f, .025f, .015f, 1f);

    private readonly RawImage map;
    private readonly Color32[] pixels;
    private readonly int width;
    private readonly int height;
    private readonly bool linearRendering;
    private readonly float[] luminances = new float[15];
    private RawImage neighbors;
    private RawImage highlight;
    private Color32[] neighborPixels;
    private Color32[] highlightPixels;

    public MapContrastService(RawImage image, Texture2D texture)
    {
        map = image;
        width = texture.width;
        height = texture.height;
        pixels = texture.GetPixels32();
        linearRendering = QualitySettings.activeColorSpace == ColorSpace.Linear;
    }

    public void SetOverlays(RawImage neighborImage, Color32[] neighborData,
        RawImage highlightImage, Color32[] highlightData)
    {
        neighbors = neighborImage;
        neighborPixels = neighborData;
        highlight = highlightImage;
        highlightPixels = highlightData;
    }

    public void ApplyText(TMP_Text text, Material lightOutline, Material darkOutline)
    {
        if (text == null || lightOutline == null || darkOutline == null) return;
        // The text's generated bounds include long translations and wrapped lines.
        text.ForceMeshUpdate(true);
        var bounds = text.textBounds;
        var rect = bounds.size.x > 0f && bounds.size.y > 0f
            ? Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y)
            : text.rectTransform.rect;
        Sample(text.rectTransform, rect);
        bool useIvory = Score(Ivory) >= Score(Dark);
        var face = useIvory ? Ivory : Dark;
        var preset = useIvory ? darkOutline : lightOutline;
        if (text.color != face) text.color = face;
        if (text.fontSharedMaterial != preset)
        {
            text.fontSharedMaterial = preset;
            text.UpdateMeshPadding();
        }
    }

    public void ApplyIcon(Image icon, Outline outline)
    {
        if (icon == null || outline == null) return;
        Sample(icon.rectTransform, icon.rectTransform.rect);
        // Prefer the edge visible against the map, with a smaller weight for
        // contrast against the unchanged player hue (e.g. red on red).
        float light = Score(Ivory) + .25f * Mathf.Log(Contrast(Luminance(Ivory), Luminance(icon.color)));
        float dark = Score(Dark) + .25f * Mathf.Log(Contrast(Luminance(Dark), Luminance(icon.color)));
        Color edge = light >= dark ? Ivory : Dark;
        if (outline.effectColor != edge) outline.effectColor = edge;
    }

    private void Sample(RectTransform target, Rect rect)
    {
        int i = 0;
        for (int y = 0; y < 3; y++)
        for (int x = 0; x < 5; x++)
        {
            var point = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, (x + .5f) / 5f),
                Mathf.Lerp(rect.yMin, rect.yMax, (y + .5f) / 3f), 0);
            Vector3 world = target.TransformPoint(point);
            luminances[i++] = Luminance(BackgroundAt(world));
        }
    }

    private Color BackgroundAt(Vector3 world)
    {
        Vector2 uv = UVAt(map, world);
        Color baseColor = Read(pixels, width, height, uv) * map.color;
        // Same order as the map canvas: neighbor layer then selected highlight.
        if (neighbors != null && highlight != null &&
            neighbors.transform.parent == highlight.transform.parent &&
            neighbors.transform.GetSiblingIndex() > highlight.transform.GetSiblingIndex())
        {
            baseColor = Composite(baseColor, highlight, highlightPixels, world);
            return Composite(baseColor, neighbors, neighborPixels, world);
        }
        baseColor = Composite(baseColor, neighbors, neighborPixels, world);
        return Composite(baseColor, highlight, highlightPixels, world);
    }

    private static Vector2 UVAt(RawImage image, Vector3 world)
    {
        Rect rect = image.rectTransform.rect;
        Vector3 p = image.rectTransform.InverseTransformPoint(world);
        Rect uv = image.uvRect;
        return new Vector2(
            uv.x + uv.width * Mathf.InverseLerp(rect.xMin, rect.xMax, p.x),
            uv.y + uv.height * Mathf.InverseLerp(rect.yMin, rect.yMax, p.y));
    }

    private static Color Read(Color32[] data, int w, int h, Vector2 uv)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * w), 0, w - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * h), 0, h - 1);
        return data[y * w + x];
    }

    private Color Composite(Color background, RawImage image, Color32[] data, Vector3 world)
    {
        if (image == null || !image.isActiveAndEnabled || data == null || image.texture == null)
            return background;
        int w = image.texture.width, h = image.texture.height;
        if (w <= 0 || h <= 0 || data.Length != w * h) return background;
        Color over = Read(data, w, h, UVAt(image, world)) * image.color;
        float alpha = over.a;
        if (alpha <= 0f) return background;
        Color result = linearRendering
            ? Color.Lerp(background.linear, over.linear, alpha).gamma
            : Color.Lerp(background, over, alpha);
        result.a = 1f;
        return result;
    }

    private float Score(Color face)
    {
        float foreground = Luminance(face);
        float sum = 0f, worst = float.PositiveInfinity;
        foreach (float background in luminances)
        {
            float contrast = Mathf.Log(Contrast(foreground, background));
            sum += contrast;
            worst = Mathf.Min(worst, contrast);
        }
        // Reward average legibility without ignoring a dark/light boundary
        // crossing part of the text.
        return .8f * sum / luminances.Length + .2f * worst;
    }

    public static float Luminance(Color color)
    {
        Color c = color.linear;
        return .2126f * c.r + .7152f * c.g + .0722f * c.b;
    }

    public static float Contrast(float a, float b)
        => (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
}
