using UnityEngine;

// Rotate the artwork, never the Scrollbar or its hit targets.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class ScrollbarArtworkLayout : MonoBehaviour
{
    [SerializeField] private RectTransform artwork;
    [SerializeField] private RectTransform gemstone;
    [SerializeField] private bool vertical;

    public void Configure(RectTransform art, RectTransform gem, bool isVertical)
    {
        artwork = art;
        gemstone = gem;
        vertical = isVertical;
        Fit();
    }

    private void OnEnable() => Fit();
    private void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        if (artwork == null) return;
        var size = ((RectTransform)transform).rect.size;
        size = Vector2.Max(size, Vector2.zero);
        var desired = vertical ? new Vector2(size.y, size.x) : size;
        if (artwork.sizeDelta != desired) artwork.sizeDelta = desired;
        if (gemstone != null)
        {
            float side = Mathf.Min(16f, Mathf.Min(size.x, size.y));
            var gemSize = new Vector2(side, side);
            if (gemstone.sizeDelta != gemSize) gemstone.sizeDelta = gemSize;
        }
    }
}
