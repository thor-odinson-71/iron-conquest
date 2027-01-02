using System.Collections.Generic;
using IronConquest.Localization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Globalization;
using TMPro;
// using Unity.VisualScripting;

public class Map : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform mapRootRect;
    [SerializeField] private RectTransform viewportRect;
    [SerializeField] private RawImage visibleMapImage;
    [SerializeField] private RawImage highlightOverlay;
    [SerializeField] private RawImage neighborOverlay;
    [SerializeField] private Color32 neighborHighlightColor = new Color32(255, 255, 255, 45);

    [Header("Territory Detection")]
    [SerializeField] private Texture2D territoryIdMap;
    [SerializeField] private TextAsset territoryJson;
    [SerializeField] private RectTransform selectedTerritoryPreviewBox;
    [SerializeField] private RawImage selectedTerritoryPreview;
    [SerializeField] private Color32 selectedTerritoryPreviewColor = new Color32(255, 255, 255, 255);

    [Header("Zoom")]
    [SerializeField] private float zoomStep = 0.15f;
    [SerializeField] private float maxZoom = 3f;
    [Tooltip("Keep territory names visible at the fitted overview zoom.")]
    [SerializeField] private bool showNamesAtOverview = true;
    [SerializeField] private float nameLabelShowZoom = 1.0f;

    [Header("Pan")]
    [SerializeField] private float dragSensitivity = 1f;

    [Header("Highlight")]
    [SerializeField] private Color32 selectedHighlightColor = new Color32(255, 255, 255, 90);
    [SerializeField] private bool generateOutline = false;
    // [SerializeField] private int outlineThickness = 1;
    [SerializeField] private Color32 outlineColor = new Color32(0, 0, 0, 180);
    [SerializeField] private bool useGlow = true;
    [SerializeField] private int glowRadius = 4;
    // [SerializeField] private float glowFalloff = 0.6f;
    [SerializeField] private Color32 glowColor = new Color32(255, 255, 255, 180);

    [Header("UI Prefabs")]
    [SerializeField] private RectTransform nameLabelLayer;
    [SerializeField] private RectTransform armyBadgeLayer;

    [SerializeField] private TerritoryNameLabelUI nameLabelPrefab;
    [SerializeField] private TerritoryArmyBadgeUI armyBadgePrefab;

    [SerializeField] private Sprite army1Sprite;
    [SerializeField] private Sprite army5Sprite;
    [SerializeField] private Sprite army10Sprite;

    [Header("Player")]
    // [SerializeField] private List<Player> players = new();

    [Header("Territory Selection")]
    [SerializeField] private TextMeshProUGUI selectedTerritoryNameText;
    [SerializeField] private TextMeshProUGUI selectedTerritoryArmyText;
    [SerializeField] private TextMeshProUGUI selectedTerritoryOwnerText;
    private Texture2D visibleMapTexture;
    private MapContrastService mapContrast;
    private bool mapContrastDirty = true;
    private Vector2 lastContrastMapSize;
    private Texture2D highlightTexture;
    private Texture2D neighborTexture;

    private Color32[] highlightPixels;
    private Color32[] territoryIdPixels;
    private Color32[] neighborPixels;
    private TerritoryData selectedTerritory;

    private Canvas rootCanvas;
    private Vector2 lastPointerPosition;
    private bool dragging;
    private float currentZoom = 1f;

    private TerritoryDatabase territoryDatabase;
    private readonly Dictionary<string, TerritoryData> territoryById = new();
    private readonly Dictionary<Color32, TerritoryData> territoryByColor = new();
    private readonly Dictionary<string, TerritoryPixelCache> territoryPixelCache = new();
    private readonly Dictionary<string, TerritoryNameLabelUI> nameLabels = new();
    private readonly Dictionary<string, TerritoryArmyBadgeUI> armyBadges = new();
    private Texture2D selectedTerritoryPreviewTexture;
    private BattleSidebarUI sidebar;
    private TerritoryData actionTarget;
    private string actionLabel;
    private int? actionMovedArmies;
    private Player sidebarPlayer;
    private GameState sidebarState;
    private IReadOnlyList<ContinentBonus> sidebarBonuses;
    private RectTransform previewArea;
    private Vector2 lastPreviewSize;
    private TerritoryData previewTerritory;
    private Color32 previewColor;

    #region Properties
    public IEnumerable<TerritoryData> GetAllTerritories()
    {
        return territoryById.Values;
    }
    #endregion

    private void Awake()
    {
        if (mapRootRect == null)
            mapRootRect = GetComponent<RectTransform>();

        rootCanvas = GetComponentInParent<Canvas>();

        mapRootRect.pivot = new Vector2(0.5f, 0.5f);

        CacheVisibleMapTexture();
        if (visibleMapTexture != null && visibleMapTexture.isReadable)
        {
            try { mapContrast = new MapContrastService(visibleMapImage, visibleMapTexture); }
            catch (UnityException ex) { Debug.LogWarning("Map contrast: " + ex.Message); }
        }
        else Debug.LogWarning("Map contrast: visible map texture must be readable.");
        LoadTerritoryData();
        CacheTerritoryPixels();
        BuildTerritoryPixelCache();
        SyncVisualLayers();
        CreateNeighborTexture();
        CreateHighlightTexture();
        CreateSelectedTerritoryPreviewTexture();
        if (selectedTerritoryPreviewBox != null && selectedTerritoryNameText != null)
        {
            sidebar = new BattleSidebarUI(selectedTerritoryPreviewBox, selectedTerritoryNameText, selectedTerritoryPreview);
            previewArea = sidebar.PreviewArea;
            selectedTerritoryNameText.gameObject.SetActive(false);
            if (selectedTerritoryOwnerText != null) selectedTerritoryOwnerText.gameObject.SetActive(false);
            if (selectedTerritoryArmyText != null) selectedTerritoryArmyText.gameObject.SetActive(false);
        }
        FitMapToViewport();

    }
    // #if UNITY_EDITOR
    private void Start()
    {
        SyncVisualLayers();
        CreateTerritoryUI();
        mapContrastDirty = true;
        // AssignTestOwners();
        UpdateNameLabelVisibility();
        ClearSelectedTerritoryName();

        Debug.Log($"VisibleMap rect: {visibleMapImage.rectTransform.rect.size}");
        Debug.Log($"NameLayer rect: {nameLabelLayer.rect.size}");
        Debug.Log($"ArmyLayer rect: {armyBadgeLayer.rect.size}");
    }
    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null || visibleMapImage == null)
            return;

        // N = NamePosition
        if (Keyboard.current.nKey.wasPressedThisFrame)
        {
            PrintJsonPosition("namePosition");
        }

        // A = ArmyPosition
        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            PrintJsonPosition("armyPosition");
        }
    }
    // private void AssignTestOwners()
    // {
    //     if (GameManager.Instance.Players == null || GameManager.Instance.Players.Count == 0)
    //     {
    //         Debug.LogWarning("Keine Spieler definiert!");
    //         return;
    //     }

    //     int i = 0;

    //     foreach (var territory in territoryById.Values)
    //     {
    //         Player p = GameManager.Instance.Players[i % GameManager.Instance.Players.Count];

    //         territory.owner = p;
    //         territory.armyCount = Random.Range(1, 15);

    //         SetTerritoryVisuals(territory);

    //         i++;
    //     }
    // }
    // private void SetTerritoryVisuals(TerritoryData territory)
    // {
    //     if (armyBadges.TryGetValue(territory.id, out TerritoryArmyBadgeUI badge))
    //     {
    //         badge.SetArmyCount(territory.armyCount);
    //         badge.SetIcon(GetArmySpriteForCount(territory.armyCount));

    //         if (territory.owner != null)
    //         {
    //             badge.SetColor(territory.owner.color);
    //         }
    //     }
    // }
    public void FocusTerritory(
       TerritoryData territory,
       NeighborDisplayMode mode,
       Player player,
       bool centerOnTerritory = true)
    {
        if (territory == null)
            return;

        SelectTerritory(territory, mode, player);

        if (centerOnTerritory)
            CenterOnTerritory(territory);
    }
    private void CenterOnTerritory(TerritoryData territory)
    {
        if (territory == null || visibleMapImage == null || viewportRect == null || mapRootRect == null)
            return;

        MapPoint point = territory.armyPosition;

        if (!HasValidMapPoint(point))
            point = territory.namePosition;

        if (!HasValidMapPoint(point))
            point = GetDefaultPosition(territory);

        Vector2 localMapPoint = GetLocalMapPosition(point);

        RectTransform mapImageRect = visibleMapImage.rectTransform;

        Camera uiCamera = GetUICamera();

        Vector3 worldPoint = mapImageRect.TransformPoint(localMapPoint);

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, worldPoint);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect,
            screenPoint,
            uiCamera,
            out Vector2 currentViewportPoint
        );

        Vector2 targetViewportPoint = viewportRect.rect.center;

        Vector2 correction = targetViewportPoint - currentViewportPoint;

        mapRootRect.anchoredPosition += correction;

        ClampToViewport();
    }
    public void SetTerritoryOwnerVisual(string territoryId, Color playerColor)
    {
        if (armyBadges.TryGetValue(territoryId, out TerritoryArmyBadgeUI badge))
        {
            badge.SetColor(playerColor);
            mapContrastDirty = true;
        }
    }
    private void PrintJsonPosition(string fieldName)
    {
        Vector2 mouse = Mouse.current.position.ReadValue();

        Canvas canvas = visibleMapImage.GetComponentInParent<Canvas>();

        Camera uiCamera = null;

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                visibleMapImage.rectTransform,
                mouse,
                uiCamera,
                out Vector2 local))
        {
            return;
        }

        Rect rect = visibleMapImage.rectTransform.rect;

        float u = (local.x - rect.xMin) / rect.width;
        float v = (local.y - rect.yMin) / rect.height;

        u = Mathf.Clamp01(u);
        v = Mathf.Clamp01(v);

        string output = string.Format(
            CultureInfo.InvariantCulture,
            "\"{0}\": {{ \"x\": {1:F3}, \"y\": {2:F3} }},",
            fieldName,
            u,
            v
        );

        Debug.Log(output);
    }
    // #endif
    private void CacheVisibleMapTexture()
    {
        if (visibleMapImage == null)
        {
            Debug.LogError("Map: VisibleMap RawImage fehlt.");
            return;
        }

        visibleMapTexture = visibleMapImage.texture as Texture2D;

        if (visibleMapTexture == null)
        {
            Debug.LogError("Map: VisibleMap RawImage hat keine Texture2D zugewiesen.");
        }
    }

    private void LoadTerritoryData()
    {
        territoryById.Clear();
        territoryByColor.Clear();

        if (territoryJson == null)
        {
            Debug.LogError("Map: Keine territoryJson-Datei zugewiesen.");
            return;
        }

        territoryDatabase = JsonUtility.FromJson<TerritoryDatabase>(territoryJson.text);

        if (territoryDatabase == null || territoryDatabase.territories == null)
        {
            Debug.LogError("Map: Territory JSON konnte nicht geladen werden.");
            return;
        }

        foreach (TerritoryData territory in territoryDatabase.territories)
        {
            if (territory == null || string.IsNullOrWhiteSpace(territory.id))
                continue;
            if (!System.Enum.TryParse(territory.continent, true, out Continent parsedContinent))
            {
                Debug.LogWarning($"Ungültiger Kontinent: {territory.continent} ({territory.id})");
                continue;
            }

            territory.continentEnum = parsedContinent;
            territoryById[territory.id] = territory;

            if (ColorUtility.TryParseHtmlString(territory.color, out Color parsed))
            {
                Color32 color32 = (Color32)parsed;

                if (!territoryByColor.ContainsKey(color32))
                {
                    territoryByColor.Add(color32, territory);
                }
                else
                {
                    Debug.LogWarning($"Doppelte Farbzuweisung in JSON: {territory.color} ({territory.id})");
                }
            }
            else
            {
                Debug.LogWarning($"Ungültige Farbe in Territory JSON: {territory.id} -> {territory.color}");
            }
            if (!System.Enum.TryParse(territory.cardType, true, out BonusCardType parsedCardType))
            {
                Debug.LogWarning($"Ungültiger Kartentyp: {territory.cardType} ({territory.id})");
            }
            else
            {
                territory.cardTypeEnum = parsedCardType;
            }
        }
    }
    private void CreateTerritoryUI()
    {
        foreach (TerritoryData territory in territoryById.Values)
        {
            GameHelper.Log($"Erzeuge UI für {territory.id}");
            CreateNameLabel(territory);
            CreateArmyBadge(territory);
        }
    }
    private void CreateNameLabel(TerritoryData territory)
    {
        if (nameLabelPrefab == null || nameLabelLayer == null)
            return;

        MapPoint point = territory.namePosition;

        if (!HasValidMapPoint(point))
        {
            point = GetDefaultPosition(territory);
        }

        TerritoryNameLabelUI instance = Instantiate(nameLabelPrefab, nameLabelLayer);
        RectTransform rect = instance.GetComponent<RectTransform>();

        rect.anchoredPosition = GetLocalMapPosition(point);
        instance.SetName(GameText.Territory(territory));

        GameHelper.Log($"NameLabel {territory.id} at {rect.anchoredPosition} from ({point.x:F3}, {point.y:F3})");

        nameLabels[territory.id] = instance;
    }
    public void RefreshLocalizedNames()
    {
        foreach (var pair in nameLabels)
            if (pair.Value != null && territoryById.TryGetValue(pair.Key, out var territory))
                pair.Value.SetName(GameText.Territory(territory));
        mapContrastDirty = true;
        UpdateNameLabelVisibility();
        UpdateSelectedTerritoryName();
    }

    public string GetTerritoryDisplayName(string territoryId)
    {
        if (territoryById.TryGetValue(territoryId, out TerritoryData territory))
            return GameText.Territory(territory);

        return territoryId;
    }
    public TerritoryData GetTerritoryById(string territoryId)
    {
        if (territoryById.TryGetValue(territoryId, out TerritoryData territory))
            return territory;

        return null;
    }
    private void CreateArmyBadge(TerritoryData territory)
    {
        if (armyBadgePrefab == null || armyBadgeLayer == null)
            return;

        MapPoint point = territory.armyPosition;
        bool usedDefault = false;

        if (!HasValidMapPoint(point))
        {
            point = GetDefaultPosition(territory);
            usedDefault = true;
        }

        TerritoryArmyBadgeUI instance = Instantiate(armyBadgePrefab, armyBadgeLayer);
        RectTransform rect = instance.GetComponent<RectTransform>();

        Vector2 pos = GetLocalMapPosition(point);

        if (usedDefault)
        {
            pos.y -= 20f;
        }

        rect.anchoredPosition = pos;

        instance.SetArmyCount(territory.armyCount);
        instance.SetIcon(GetArmySpriteForCount(territory.armyCount));

        armyBadges[territory.id] = instance;
    }
    private Vector2 GetLocalMapPosition(MapPoint point)
    {
        RectTransform visibleRect = visibleMapImage.rectTransform;
        Rect rect = visibleRect.rect;

        float x = Mathf.Lerp(rect.xMin, rect.xMax, point.x);
        float y = Mathf.Lerp(rect.yMin, rect.yMax, point.y);

        return new Vector2(x, y);
    }
    private Sprite GetArmySpriteForCount(int count)
    {
        if (count >= 10)
            return army10Sprite;

        if (count >= 5)
            return army5Sprite;

        return army1Sprite;
    }
    public void SetTerritoryArmyCount(string territoryId, int newCount)
    {
        if (!territoryById.TryGetValue(territoryId, out TerritoryData territory))
            return;

        territory.armyCount = newCount;

        if (armyBadges.TryGetValue(territoryId, out TerritoryArmyBadgeUI badge))
        {
            badge.SetArmyCount(newCount);
            badge.SetIcon(GetArmySpriteForCount(newCount));
            mapContrastDirty = true;
        }
        UpdateSelectedTerritoryName();
    }
    private void CacheTerritoryPixels()
    {
        if (territoryIdMap == null)
        {
            Debug.LogError("Map: territoryIdMap fehlt.");
            return;
        }

        territoryIdPixels = territoryIdMap.GetPixels32();
    }

    private void BuildTerritoryPixelCache()
    {
        territoryPixelCache.Clear();

        if (territoryIdMap == null || territoryIdPixels == null)
        {
            Debug.LogError("Map: territoryIdMap oder territoryIdPixels fehlt.");
            return;
        }

        int width = territoryIdMap.width;
        int height = territoryIdMap.height;

        foreach (var pair in territoryById)
        {
            territoryPixelCache[pair.Key] = new TerritoryPixelCache();
        }

        // Fill-Indizes sammeln
        for (int y = 0; y < height; y++)
        {
            int row = y * width;

            for (int x = 0; x < width; x++)
            {
                int index = row + x;
                Color32 pixel = territoryIdPixels[index];

                if (territoryByColor.TryGetValue(pixel, out TerritoryData territory))
                {
                    territoryPixelCache[territory.id].fillIndices.Add(index);
                }
            }
        }

        // Edge-Indizes sammeln
        foreach (var pair in territoryById)
        {
            string territoryId = pair.Key;
            TerritoryData territory = pair.Value;

            if (!ColorUtility.TryParseHtmlString(territory.color, out Color parsed))
                continue;

            Color32 targetColor = (Color32)parsed;
            TerritoryPixelCache cache = territoryPixelCache[territoryId];

            foreach (int index in cache.fillIndices)
            {
                int x = index % width;
                int y = index / width;

                bool isEdge = false;

                for (int oy = -1; oy <= 1 && !isEdge; oy++)
                {
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (ox == 0 && oy == 0)
                            continue;

                        int nx = x + ox;
                        int ny = y + oy;

                        if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        {
                            isEdge = true;
                            break;
                        }

                        int neighborIndex = ny * width + nx;
                        if (!ColorsEqual(territoryIdPixels[neighborIndex], targetColor))
                        {
                            isEdge = true;
                            break;
                        }
                    }
                }

                if (isEdge)
                {
                    cache.edgeIndices.Add(index);
                }
            }
        }

        Debug.Log($"Map: Territory cache aufgebaut für {territoryPixelCache.Count} Territorien.");
    }
    private void CreateSelectedTerritoryPreviewTexture()
    {
        if (selectedTerritoryPreview != null)
            selectedTerritoryPreview.raycastTarget = false;
        ClearSelectedTerritoryPreview();
    }
    private void UpdateSelectedTerritoryPreview()
    {
        TerritoryData focus = actionTarget ?? selectedTerritory;
        if (selectedTerritoryPreview == null || focus == null)
        {
            ClearSelectedTerritoryPreview();
            return;
        }

        Color32 territoryColor = focus.owner != null ? (Color32)focus.owner.color : selectedTerritoryPreviewColor;
        if (selectedTerritoryPreviewTexture != null && previewTerritory == focus && previewColor.Equals(territoryColor))
            return;

        ClearSelectedTerritoryPreview();
        if (!territoryPixelCache.TryGetValue(focus.id, out TerritoryPixelCache cache))
            return;

        if (cache.fillIndices == null || cache.fillIndices.Count == 0)
            return;

        int mapWidth = territoryIdMap.width;
        int mapHeight = territoryIdMap.height;

        int minX = mapWidth;
        int minY = mapHeight;
        int maxX = 0;
        int maxY = 0;

        foreach (int index in cache.fillIndices)
        {
            int x = index % mapWidth;
            int y = index / mapWidth;

            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }

        int padding = 12;

        minX = Mathf.Max(0, minX - padding);
        minY = Mathf.Max(0, minY - padding);
        maxX = Mathf.Min(mapWidth - 1, maxX + padding);
        maxY = Mathf.Min(mapHeight - 1, maxY + padding);

        int cropWidth = maxX - minX + 1;
        int cropHeight = maxY - minY + 1;

        Texture2D previewTexture = new Texture2D(cropWidth, cropHeight, TextureFormat.RGBA32, false);
        previewTexture.filterMode = FilterMode.Bilinear;
        previewTexture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[cropWidth * cropHeight];
        Color32 transparent = new Color32(0, 0, 0, 0);

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = transparent;

        foreach (int index in cache.fillIndices)
        {
            int sourceX = index % mapWidth;
            int sourceY = index / mapWidth;

            int targetX = sourceX - minX;
            int targetY = sourceY - minY;

            if (targetX < 0 || targetX >= cropWidth || targetY < 0 || targetY >= cropHeight)
                continue;

            int targetIndex = targetY * cropWidth + targetX;
            pixels[targetIndex] = territoryColor;
        }

        previewTexture.SetPixels32(pixels);
        previewTexture.Apply();

        selectedTerritoryPreviewTexture = previewTexture;
        previewTerritory = focus;
        previewColor = territoryColor;
        selectedTerritoryPreview.texture = previewTexture;
        selectedTerritoryPreview.enabled = true;
        selectedTerritoryPreview.raycastTarget = false;

        ResizePreviewRawImage(cropWidth, cropHeight);
    }
    private void ResizePreviewRawImage(int textureWidth, int textureHeight)
    {
        if (selectedTerritoryPreview == null || selectedTerritoryPreviewBox == null)
            return;

        if (textureWidth <= 0 || textureHeight <= 0)
            return;

        RectTransform imageRect = selectedTerritoryPreview.rectTransform;

        RectTransform area = previewArea != null ? previewArea : selectedTerritoryPreviewBox;
        lastPreviewSize = area.rect.size;
        float boxWidth = lastPreviewSize.x;
        float boxHeight = lastPreviewSize.y;

        if (boxWidth <= 0f || boxHeight <= 0f)
            return;

        float scale = Mathf.Min(
            boxWidth / textureWidth,
            boxHeight / textureHeight
        );

        float displayWidth = textureWidth * scale;
        float displayHeight = textureHeight * scale;

        imageRect.anchorMin = new Vector2(0.5f, 0.5f);
        imageRect.anchorMax = new Vector2(0.5f, 0.5f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.anchoredPosition = Vector2.zero;
        imageRect.sizeDelta = new Vector2(displayWidth, displayHeight);
        imageRect.localScale = Vector3.one;
    }
    private void ClearSelectedTerritoryPreview()
    {
        if (selectedTerritoryPreview != null)
        {
            selectedTerritoryPreview.texture = null;
            selectedTerritoryPreview.enabled = false;
        }
        if (selectedTerritoryPreviewTexture != null)
            Destroy(selectedTerritoryPreviewTexture);
        selectedTerritoryPreviewTexture = null;
        previewTerritory = null;
    }

    private void LateUpdate()
    {
        RefreshMapContrastIfNeeded();
        if (selectedTerritoryPreviewTexture == null) return;
        RectTransform area = previewArea != null ? previewArea : selectedTerritoryPreviewBox;
        if (area != null && area.rect.size != lastPreviewSize)
            ResizePreviewRawImage(selectedTerritoryPreviewTexture.width, selectedTerritoryPreviewTexture.height);
    }

    private void RefreshMapContrastIfNeeded()
    {
        if (mapContrast == null || visibleMapImage == null) return;
        Vector2 size = visibleMapImage.rectTransform.rect.size;
        if (!mapContrastDirty && size == lastContrastMapSize) return;
        if (size.x <= 0f || size.y <= 0f) return;

        // Finish text and HorizontalLayoutGroup sizing before sampling.
        Canvas.ForceUpdateCanvases();
        lastContrastMapSize = visibleMapImage.rectTransform.rect.size;
        mapContrastDirty = false;
        mapContrast.SetOverlays(neighborOverlay, neighborPixels, highlightOverlay, highlightPixels);
        foreach (var label in nameLabels.Values)
            if (label != null) label.ApplyMapContrast(mapContrast);
        foreach (var badge in armyBadges.Values)
            if (badge != null) badge.ApplyMapContrast(mapContrast);
    }

    private void OnDestroy()
    {
        ClearSelectedTerritoryPreview();
    }
    private void SyncVisualLayers()
    {
        if (visibleMapImage == null)
            return;

        SyncOverlayRect(highlightOverlay);
        SyncOverlayRect(neighborOverlay);
        SyncLayerRect(nameLabelLayer);
        SyncLayerRect(armyBadgeLayer);

        if (highlightOverlay != null)
        {
            highlightOverlay.uvRect = visibleMapImage.uvRect;
            highlightOverlay.raycastTarget = false;
        }

        if (neighborOverlay != null)
        {
            neighborOverlay.uvRect = visibleMapImage.uvRect;
            neighborOverlay.raycastTarget = false;
        }

        visibleMapImage.raycastTarget = false;
    }

    private void SyncLayerRect(RectTransform layer)
    {
        if (layer == null || visibleMapImage == null)
            return;

        RectTransform visibleRect = visibleMapImage.rectTransform;

        layer.anchorMin = visibleRect.anchorMin;
        layer.anchorMax = visibleRect.anchorMax;
        layer.pivot = visibleRect.pivot;
        layer.anchoredPosition = visibleRect.anchoredPosition;
        layer.sizeDelta = visibleRect.sizeDelta;
        layer.localScale = Vector3.one;
        layer.localRotation = Quaternion.identity;
    }
    private void SyncOverlayRect(RawImage overlay)
    {
        if (overlay == null || visibleMapImage == null)
            return;

        RectTransform visibleRect = visibleMapImage.rectTransform;
        RectTransform overlayRect = overlay.rectTransform;

        overlayRect.anchorMin = visibleRect.anchorMin;
        overlayRect.anchorMax = visibleRect.anchorMax;
        overlayRect.pivot = visibleRect.pivot;
        overlayRect.anchoredPosition = visibleRect.anchoredPosition;
        overlayRect.sizeDelta = visibleRect.sizeDelta;
        overlayRect.localScale = Vector3.one;
        overlayRect.localRotation = Quaternion.identity;
    }
    private void CreateNeighborTexture()
    {
        if (territoryIdMap == null || neighborOverlay == null)
        {
            Debug.LogWarning("Map: NeighborOverlay oder territoryIdMap fehlt.");
            return;
        }

        neighborTexture = new Texture2D(territoryIdMap.width, territoryIdMap.height, TextureFormat.RGBA32, false);
        neighborTexture.filterMode = FilterMode.Point;
        neighborTexture.wrapMode = TextureWrapMode.Clamp;

        neighborPixels = new Color32[territoryIdMap.width * territoryIdMap.height];
        ClearNeighborPixels();

        neighborTexture.SetPixels32(neighborPixels);
        neighborTexture.Apply();
        mapContrastDirty = true;

        neighborOverlay.texture = neighborTexture;
    }
    private void ClearNeighborPixels()
    {
        if (neighborPixels == null)
            return;

        Color32 transparent = new Color32(0, 0, 0, 0);

        for (int i = 0; i < neighborPixels.Length; i++)
        {
            neighborPixels[i] = transparent;
        }
    }
    private void CreateHighlightTexture()
    {
        if (territoryIdMap == null || highlightOverlay == null)
        {
            Debug.LogWarning("Map: HighlightOverlay oder territoryIdMap fehlt.");
            return;
        }

        highlightTexture = new Texture2D(territoryIdMap.width, territoryIdMap.height, TextureFormat.RGBA32, false);
        highlightTexture.filterMode = FilterMode.Point;
        highlightTexture.wrapMode = TextureWrapMode.Clamp;

        highlightPixels = new Color32[territoryIdMap.width * territoryIdMap.height];
        ClearHighlightPixels();

        highlightTexture.SetPixels32(highlightPixels);
        highlightTexture.Apply();
        mapContrastDirty = true;

        highlightOverlay.texture = highlightTexture;
    }

    private void ClearHighlightPixels()
    {
        if (highlightPixels == null)
            return;

        Color32 transparent = new Color32(0, 0, 0, 0);

        for (int i = 0; i < highlightPixels.Length; i++)
        {
            highlightPixels[i] = transparent;
        }
    }

    public void SelectTerritory(
    TerritoryData territory,
    NeighborDisplayMode neighborMode = NeighborDisplayMode.All,
    Player currentPlayer = null)
    {
        selectedTerritory = territory;
        actionTarget = null;
        actionLabel = null;

        UpdateNeighbors(neighborMode, currentPlayer);
        UpdateHighlight();
        UpdateSelectedTerritoryPreview();
        UpdateSelectedTerritoryName();
    }

    public void ClearSelectedTerritory()
    {
        selectedTerritory = null;
        actionTarget = null;
        actionLabel = null;
        UpdateNeighbors(NeighborDisplayMode.None, null);
        UpdateHighlight();
        ClearSelectedTerritoryPreview();
        ClearSelectedTerritoryName();
        RefreshSidebar();
    }

    // Unlike candidate selection, an active action paints exactly its two endpoints.
    public void ShowActionPair(TerritoryData source, TerritoryData target, string label, bool attack,
        bool center = false, int? movedArmies = null)
    {
        if (source == null || target == null || source == target) return;
        selectedTerritory = source;
        actionTarget = target;
        actionLabel = label;
        actionMovedArmies = movedArmies;
        UpdateHighlight();
        if (neighborTexture != null && neighborPixels != null)
        {
            ClearNeighborPixels();
            if (territoryPixelCache.TryGetValue(target.id, out TerritoryPixelCache cache))
            {
                Color32 fill = attack ? new Color32(205, 62, 40, 100) : new Color32(245, 193, 65, 110);
                Color32 edge = attack ? new Color32(220, 48, 25, 255) : new Color32(250, 215, 90, 255);
                foreach (int i in cache.fillIndices) neighborPixels[i] = fill;
                foreach (int i in cache.edgeIndices) neighborPixels[i] = edge;
            }
            neighborTexture.SetPixels32(neighborPixels);
            neighborTexture.Apply();
            mapContrastDirty = true;
        }
        UpdateSelectedTerritoryPreview();
        UpdateSelectedTerritoryName();
        if (center) CenterOnTerritory(source);
    }

    public void RefreshTurnSidebar(Player player, GameState state, IReadOnlyList<ContinentBonus> bonuses)
    {
        sidebarPlayer = player;
        sidebarState = state;
        sidebarBonuses = bonuses;
        RefreshSidebar();
    }

    private void RefreshSidebar()
    {
        sidebar?.Refresh(sidebarPlayer, sidebarState, territoryById.Values,
            sidebarBonuses, selectedTerritory, actionTarget, actionLabel == null ? null :
                (actionMovedArmies.HasValue ? GameText.Get(actionLabel, actionMovedArmies.Value) : GameText.Get(actionLabel)));
    }

    private void UpdateSelectedTerritoryName()
    {
        RefreshSidebar();
        if (selectedTerritory != null)
        {
            if (selectedTerritoryNameText != null) selectedTerritoryNameText.text = GameText.Territory(selectedTerritory);
            if (selectedTerritoryArmyText != null) selectedTerritoryArmyText.text = GameText.Get("Sidebar.ArmyCount", selectedTerritory.armyCount);
            if (selectedTerritoryOwnerText != null) selectedTerritoryOwnerText.text = GameText.Get("Sidebar.Owner", selectedTerritory.owner?.displayName ?? "–");
        }
    }
    private void ClearSelectedTerritoryName()
    {
        if (selectedTerritoryNameText != null) selectedTerritoryNameText.text = "";
        if (selectedTerritoryArmyText != null) selectedTerritoryArmyText.text = "";
        if (selectedTerritoryOwnerText != null) selectedTerritoryOwnerText.text = "";
    }
    private void UpdateHighlight()
    {
        if (highlightTexture == null || highlightPixels == null)
            return;

        ClearHighlightPixels();

        if (selectedTerritory == null)
        {
            highlightTexture.SetPixels32(highlightPixels);
            highlightTexture.Apply();
            mapContrastDirty = true;
            return;
        }

        if (!territoryPixelCache.TryGetValue(selectedTerritory.id, out TerritoryPixelCache cache))
            return;

        foreach (int index in cache.fillIndices)
        {
            highlightPixels[index] = selectedHighlightColor;
        }

        if (generateOutline)
        {
            foreach (int index in cache.edgeIndices)
            {
                highlightPixels[index] = outlineColor;
            }
        }

        highlightTexture.SetPixels32(highlightPixels);
        highlightTexture.Apply();
        mapContrastDirty = true;
    }
    private void UpdateNeighbors(NeighborDisplayMode mode, Player currentPlayer)
    {
        if (neighborTexture == null || neighborPixels == null)
            return;

        ClearNeighborPixels();

        if (selectedTerritory == null || selectedTerritory.neighbors == null || mode == NeighborDisplayMode.None)
        {
            neighborTexture.SetPixels32(neighborPixels);
            neighborTexture.Apply();
            mapContrastDirty = true;
            return;
        }

        foreach (string neighborId in selectedTerritory.neighbors)
        {
            if (!territoryById.TryGetValue(neighborId, out TerritoryData neighbor))
                continue;

            if (mode == NeighborDisplayMode.EnemyOnly && neighbor.owner == currentPlayer)
                continue;

            if (mode == NeighborDisplayMode.OwnOnly && neighbor.owner != currentPlayer)
                continue;

            if (!territoryPixelCache.TryGetValue(neighbor.id, out TerritoryPixelCache cache))
                continue;

            foreach (int index in cache.fillIndices)
                neighborPixels[index] = neighborHighlightColor;

            if (useGlow)
                ApplyGlowFromCache(neighbor.id, neighborPixels, glowColor, glowRadius);
        }

        neighborTexture.SetPixels32(neighborPixels);
        neighborTexture.Apply();
        mapContrastDirty = true;
    }
    private void ClearNeighbors()
    {
        if (neighborTexture == null || neighborPixels == null)
            return;

        ClearNeighborPixels();
        neighborTexture.SetPixels32(neighborPixels);
        neighborTexture.Apply();
        mapContrastDirty = true;
    }
    private void ApplyGlowFromCache(string territoryId, Color32[] targetPixels, Color32 glow, int glowRadius)
    {
        if (!territoryPixelCache.TryGetValue(territoryId, out TerritoryPixelCache cache))
            return;

        int width = territoryIdMap.width;
        int height = territoryIdMap.height;

        foreach (int edgeIndex in cache.edgeIndices)
        {
            int x = edgeIndex % width;
            int y = edgeIndex / width;

            for (int oy = -glowRadius; oy <= glowRadius; oy++)
            {
                for (int ox = -glowRadius; ox <= glowRadius; ox++)
                {
                    int nx = x + ox;
                    int ny = y + oy;

                    if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        continue;

                    float dist = Mathf.Sqrt(ox * ox + oy * oy);
                    if (dist > glowRadius)
                        continue;

                    int nIndex = ny * width + nx;

                    float t = 1f - (dist / glowRadius);
                    byte alpha = (byte)(glow.a * t);

                    Color32 current = targetPixels[nIndex];
                    if (alpha > current.a)
                    {
                        targetPixels[nIndex] = new Color32(glow.r, glow.g, glow.b, alpha);
                    }
                }
            }
        }
    }
    private bool ColorsEqual(Color32 a, Color32 b)
    {
        return a.r == b.r && a.g == b.g && a.b == b.b;
    }

    public void BeginDrag(Vector2 pointerScreenPosition)
    {
        dragging = true;
        lastPointerPosition = pointerScreenPosition;
    }

    public void DragTo(Vector2 pointerScreenPosition)
    {
        if (!dragging)
            return;

        float canvasScale = rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        Vector2 delta = (pointerScreenPosition - lastPointerPosition) / canvasScale;

        mapRootRect.anchoredPosition += delta * dragSensitivity;
        lastPointerPosition = pointerScreenPosition;

        ClampToViewport();
    }

    public void EndDrag()
    {
        dragging = false;
    }

    // public void ZoomAtScreenPoint(float scrollDelta, Vector2 screenPoint)
    // {
    //     float minZoom = GetMinZoomToCoverViewport();
    //     float oldZoom = currentZoom;
    //     float newZoom = Mathf.Clamp(currentZoom + scrollDelta * zoomStep, minZoom, maxZoom);

    //     if (Mathf.Approximately(oldZoom, newZoom))
    //         return;

    //     RectTransformUtility.ScreenPointToLocalPointInRectangle(
    //         viewportRect,
    //         screenPoint,
    //         null,
    //         out Vector2 viewportLocalPoint
    //     );

    //     Vector2 mapCenterBefore = mapRootRect.anchoredPosition;
    //     Vector2 pointOnMapBeforeZoom = (viewportLocalPoint - mapCenterBefore) / oldZoom;

    //     currentZoom = newZoom;
    //     mapRootRect.localScale = Vector3.one * currentZoom;
    //     mapRootRect.anchoredPosition = viewportLocalPoint - pointOnMapBeforeZoom * currentZoom;

    //     ClampToViewport();
    //     UpdateNameLabelVisibility();
    // }
    public void ZoomAtScreenPoint(float scrollDelta, Vector2 screenPoint)
    {
        float minZoom = GetMinZoomToCoverViewport();
        float oldZoom = currentZoom;
        float newZoom = Mathf.Clamp(currentZoom + scrollDelta * zoomStep, minZoom, maxZoom);

        if (Mathf.Approximately(oldZoom, newZoom))
            return;

        Camera uiCamera = GetUICamera();

        RectTransform mapImageRect = visibleMapImage.rectTransform;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapImageRect,
                screenPoint,
                uiCamera,
                out Vector2 localPointOnMapBeforeZoom))
        {
            return;
        }

        currentZoom = newZoom;
        mapRootRect.localScale = Vector3.one * currentZoom;

        Vector3 worldPointAfterZoom = mapImageRect.TransformPoint(localPointOnMapBeforeZoom);
        Vector2 screenPointAfterZoom = RectTransformUtility.WorldToScreenPoint(uiCamera, worldPointAfterZoom);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect,
            screenPoint,
            uiCamera,
            out Vector2 wantedViewportPoint
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect,
            screenPointAfterZoom,
            uiCamera,
            out Vector2 actualViewportPoint
        );

        Vector2 correction = wantedViewportPoint - actualViewportPoint;

        mapRootRect.anchoredPosition += correction;

        ClampToViewport();
        UpdateNameLabelVisibility();
    }
    private Camera GetUICamera()
    {
        if (rootCanvas == null)
            return null;

        if (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return rootCanvas.worldCamera;
    }
    public void ResetView()
    {
        FitMapToViewport();
    }
    private void UpdateNameLabelVisibility()
    {
        bool visible = showNamesAtOverview || currentZoom >= nameLabelShowZoom;

        foreach (var label in nameLabels.Values)
        {
            if (label != null && label.gameObject.activeSelf != visible)
            {
                label.gameObject.SetActive(visible);
                mapContrastDirty = true;
            }
        }
    }
    public TerritoryData TryGetTerritoryAtScreenPoint(Vector2 screenPoint)
    {
        if (territoryIdMap == null || visibleMapImage == null || territoryIdPixels == null)
        {
            Debug.LogWarning("Map: Cannot detect territory - missing references.");
            return null;
        }

        RectTransform visibleRect = visibleMapImage.rectTransform;

        Camera uiCamera = null;
        if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = rootCanvas.worldCamera;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                visibleRect,
                screenPoint,
                uiCamera,
                out Vector2 localPoint))
        {
            Debug.Log("Map: ScreenPointToLocalPointInRectangle failed.");
            return null;
        }

        Rect rect = visibleRect.rect;

        float u = (localPoint.x - rect.xMin) / rect.width;
        float v = (localPoint.y - rect.yMin) / rect.height;

        Debug.Log($"ScreenPoint {screenPoint} -> LocalPoint {localPoint} -> UV ({u:F3}, {v:F3})");

        if (u < 0f || u > 1f || v < 0f || v > 1f)
        {
            Debug.Log("Map: Click outside visible map rect.");
            return null;
        }

        int pixelX = Mathf.Clamp(Mathf.FloorToInt(u * territoryIdMap.width), 0, territoryIdMap.width - 1);
        int pixelY = Mathf.Clamp(Mathf.FloorToInt(v * territoryIdMap.height), 0, territoryIdMap.height - 1);

        Color32 pixelColor = territoryIdPixels[pixelY * territoryIdMap.width + pixelX];
        Debug.Log($"Pixel at ({pixelX}, {pixelY}) = {pixelColor.r},{pixelColor.g},{pixelColor.b},{pixelColor.a}");

        if (territoryByColor.TryGetValue(pixelColor, out TerritoryData territory))
        {
            return territory;
        }

        Debug.Log("Map: No territory mapped to pixel color.");
        return null;
    }
    private void FitMapToViewport()
    {
        currentZoom = GetMinZoomToCoverViewport();
        mapRootRect.localScale = Vector3.one * currentZoom;
        mapRootRect.pivot = new Vector2(0.5f, 0.5f);
        mapRootRect.anchoredPosition = Vector2.zero;
        ClampToViewport();
        UpdateNameLabelVisibility();
    }

    private float GetMinZoomToCoverViewport()
    {
        if (visibleMapImage == null || viewportRect == null)
            return 1f;

        RectTransform visibleRect = visibleMapImage.rectTransform;

        float mapWidth = visibleRect.rect.width;
        float mapHeight = visibleRect.rect.height;
        float viewportWidth = viewportRect.rect.width;
        float viewportHeight = viewportRect.rect.height;

        if (mapWidth <= 0f || mapHeight <= 0f)
            return 1f;

        float zoomX = viewportWidth / mapWidth;
        float zoomY = viewportHeight / mapHeight;

        return Mathf.Max(zoomX, zoomY);
    }

    // private void ClampToViewport()
    // {
    //     if (mapRootRect == null || viewportRect == null || visibleMapImage == null)
    //         return;

    //     RectTransform visibleRect = visibleMapImage.rectTransform;

    //     Vector2 viewportSize = viewportRect.rect.size;
    //     Vector2 scaledMapSize = new Vector2(
    //         visibleRect.rect.width * currentZoom,
    //         visibleRect.rect.height * currentZoom
    //     );

    //     Vector2 pos = mapRootRect.anchoredPosition;

    //     float limitX = Mathf.Max(0f, (scaledMapSize.x - viewportSize.x) * 0.5f);
    //     float limitY = Mathf.Max(0f, (scaledMapSize.y - viewportSize.y) * 0.5f);

    //     pos.x = Mathf.Clamp(pos.x, -limitX, limitX);
    //     pos.y = Mathf.Clamp(pos.y, -limitY, limitY);

    //     if (scaledMapSize.x <= viewportSize.x)
    //         pos.x = 0f;

    //     if (scaledMapSize.y <= viewportSize.y)
    //         pos.y = 0f;

    //     mapRootRect.anchoredPosition = pos;
    // }
    private void ClampToViewport()
    {
        if (mapRootRect == null || viewportRect == null || visibleMapImage == null)
            return;

        Camera uiCamera = GetUICamera();

        RectTransform mapImageRect = visibleMapImage.rectTransform;

        Vector3[] worldCorners = new Vector3[4];
        mapImageRect.GetWorldCorners(worldCorners);

        Vector2[] localCorners = new Vector2[4];

        for (int i = 0; i < 4; i++)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCorners[i]);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect,
                screenPoint,
                uiCamera,
                out localCorners[i]
            );
        }

        float mapMinX = localCorners[0].x;
        float mapMaxX = localCorners[2].x;
        float mapMinY = localCorners[0].y;
        float mapMaxY = localCorners[2].y;

        Rect viewport = viewportRect.rect;

        float mapWidth = mapMaxX - mapMinX;
        float mapHeight = mapMaxY - mapMinY;

        Vector2 correction = Vector2.zero;

        if (mapWidth > viewport.width)
        {
            if (mapMinX > viewport.xMin)
                correction.x = viewport.xMin - mapMinX;
            else if (mapMaxX < viewport.xMax)
                correction.x = viewport.xMax - mapMaxX;
        }
        else
        {
            correction.x = viewport.center.x - ((mapMinX + mapMaxX) * 0.5f);
        }

        if (mapHeight > viewport.height)
        {
            if (mapMinY > viewport.yMin)
                correction.y = viewport.yMin - mapMinY;
            else if (mapMaxY < viewport.yMax)
                correction.y = viewport.yMax - mapMaxY;
        }
        else
        {
            correction.y = viewport.center.y - ((mapMinY + mapMaxY) * 0.5f);
        }

        mapRootRect.anchoredPosition += correction;
    }
    private void OnRectTransformDimensionsChange()
    {
        if (!gameObject.activeInHierarchy)
            return;

        float minZoom = GetMinZoomToCoverViewport();

        if (currentZoom < minZoom)
        {
            currentZoom = minZoom;
            mapRootRect.localScale = Vector3.one * currentZoom;
        }

        // mapRootRect.pivot = new Vector2(0.5f, 0.5f);
        // SyncVisualLayers();
        ClampToViewport();
        UpdateNameLabelVisibility();
    }
    private MapPoint GetDefaultPosition(TerritoryData territory)
    {
        if (territory == null || !territoryPixelCache.TryGetValue(territory.id, out TerritoryPixelCache cache) || cache.fillIndices.Count == 0)
            return new MapPoint { x = 0.5f, y = 0.5f };

        int width = territoryIdMap.width;

        float sumX = 0f;
        float sumY = 0f;

        foreach (int index in cache.fillIndices)
        {
            int px = index % width;
            int py = index / width;

            sumX += px;
            sumY += py;
        }

        float avgX = sumX / cache.fillIndices.Count;
        float avgY = sumY / cache.fillIndices.Count;

        float u = avgX / territoryIdMap.width;
        float v = avgY / territoryIdMap.height;

        return new MapPoint { x = u, y = v };
    }
    private bool HasValidMapPoint(MapPoint point)
    {
        if (point == null)
            return false;

        // 0,0 behandeln wir hier als "nicht gesetzt"
        // Falls du wirklich einmal absichtlich oben links brauchst,
        // müsstest du die Regel anpassen.
        if (Mathf.Approximately(point.x, 0f) && Mathf.Approximately(point.y, 0f))
            return false;

        if (point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f)
            return false;

        return true;
    }
}