using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IronConquest.EditorTools
{
    // One-time authoring migration. No runtime scripts or listeners are added.
    internal static class DropdownPaddingMigration
    {
        private const string MenuPath = "Tools/Iron Conquest/Fix Dropdown Padding";
        private const string PlayerRowPath = "Assets/Prefabs/UI/PlayerSeupRowPrefab.prefab";
        private const string FrameName = "DecorativeDropdownFrame";
        private const float FramePadding = 12f;
        private const float RowHeight = 24f;
        private const float MaximumRows = 6f;

        [MenuItem(MenuPath, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        private static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != "Assets/Scenes/SampleScene.unity")
            {
                EditorUtility.DisplayDialog("Dropdown padding", "Open SampleScene outside Play Mode first.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Dropdown padding",
                "Update the TMP dropdown templates in SampleScene and the player setup row prefab. " +
                "The scene remains unsaved for review. The prefab is saved immediately if changed. " +
                "Use Git to review or revert the prefab changes.", "Apply", "Cancel"))
                return;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix dropdown padding");

            int sceneCount = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
                    if (FixTemplate(dropdown, true)) sceneCount++;
            }

            if (sceneCount > 0) EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);

            int prefabCount = FixPlayerPrefab();
            Debug.Log($"Dropdown padding: {sceneCount} scene template(s), {prefabCount} prefab template(s) changed.");
            EditorUtility.DisplayDialog("Dropdown padding",
                $"Scene templates changed: {sceneCount}\nPrefab templates changed: {prefabCount}\n\n" +
                "Save SampleScene, then test settings and player setup in Play Mode.", "OK");
        }

        private static int FixPlayerPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRowPath) == null)
            {
                Debug.LogWarning("Dropdown padding: player row prefab not found at " + PlayerRowPath);
                return 0;
            }

            var root = PrefabUtility.LoadPrefabContents(PlayerRowPath);
            try
            {
                int count = 0;
                foreach (var dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
                    if (FixTemplate(dropdown, false)) count++;

                if (count > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, PlayerRowPath, out bool success);
                    if (!success) throw new System.InvalidOperationException("Could not save player setup row prefab.");
                }

                return count;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool FixTemplate(TMP_Dropdown dropdown, bool useUndo)
        {
            var template = dropdown.template;
            if (template == null || template.Find(FrameName) != null) return false;

            var sourceFrame = template.GetComponent<Image>();
            var scroll = template.GetComponent<ScrollRect>();
            var viewport = scroll != null ? scroll.viewport : null;
            var content = scroll != null ? scroll.content : null;
            var item = content != null ? content.GetComponentInChildren<Toggle>(true) : null;
            var itemRect = item != null ? item.transform as RectTransform : null;
            var itemLabel = dropdown.itemText;
            var caption = dropdown.captionText;
            var bar = scroll != null ? scroll.verticalScrollbar : null;
            var barRect = bar != null ? bar.transform as RectTransform : null;
            var handle = bar != null ? bar.handleRect : null;
            var slidingArea = handle != null ? handle.parent as RectTransform : null;
            var checkmark = item != null && item.graphic != null
                ? item.graphic.rectTransform : null;

            // Limit the migration to the existing authored hierarchy; never try to
            // repair an unrelated or structurally different dropdown by guessing.
            if (sourceFrame == null || sourceFrame.sprite == null || scroll == null ||
                viewport == null || viewport.parent != template || content == null ||
                content.parent != viewport || itemRect == null || itemRect.parent != content ||
                itemLabel == null || itemLabel.rectTransform.parent != itemRect ||
                caption == null || checkmark == null || checkmark.parent != itemRect ||
                barRect == null || barRect.parent != template || handle == null ||
                slidingArea == null || slidingArea.parent != barRect ||
                (viewport.GetComponent<Mask>() == null && viewport.GetComponent<RectMask2D>() == null))
            {
                Debug.LogWarning("Dropdown padding skipped (unexpected template): " + dropdown.name, dropdown);
                return false;
            }

            if (useUndo)
            {
                Undo.RecordObjects(new Object[] { template, sourceFrame, scroll, viewport, content,
                    itemRect, itemLabel, itemLabel.rectTransform, caption, caption.rectTransform,
                    barRect, checkmark, slidingArea, handle }, "Fix dropdown padding");
            }

            // TMP shrinks the list root to the generated content height. Put the
            // decorative sprite outside that logical rectangle, rather than asking
            // the scrolling viewport to consume the first and last text rows.
            var decoration = new GameObject(FrameName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            if (useUndo) Undo.RegisterCreatedObjectUndo(decoration, "Create dropdown frame");
            decoration.layer = template.gameObject.layer;
            var frame = (RectTransform)decoration.transform;
            frame.SetParent(template, false);
            frame.SetAsFirstSibling();
            Stretch(frame, new Vector2(0f, -FramePadding), new Vector2(0f, FramePadding));

            var frameImage = decoration.GetComponent<Image>();
            frameImage.sprite = sourceFrame.sprite;
            frameImage.type = sourceFrame.type;
            frameImage.color = sourceFrame.color;
            frameImage.material = sourceFrame.material;
            frameImage.preserveAspect = sourceFrame.preserveAspect;
            frameImage.fillCenter = sourceFrame.fillCenter;
            frameImage.pixelsPerUnitMultiplier = sourceFrame.pixelsPerUnitMultiplier;
            frameImage.raycastTarget = false;

            // Keep the template's original Image present for the root hit area.
            var invisible = sourceFrame.color;
            invisible.a = 0f;
            sourceFrame.color = invisible;

            // Leave a one-unit gap between the closed box and the expanded frame.
            var position = template.anchoredPosition;
            position.y = -FramePadding - 1f;
            template.anchoredPosition = position;
            var size = template.sizeDelta;
            size.y = RowHeight * MaximumRows;
            template.sizeDelta = size;

            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = RowHeight;
            // Do not allow ScrollRect to drive/expand the viewport again.
            Stretch(viewport, new Vector2(10f, 0f), new Vector2(-24f, 0f));

            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, RowHeight);

            itemRect.anchorMin = new Vector2(0f, 0.5f);
            itemRect.anchorMax = new Vector2(1f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.anchoredPosition = Vector2.zero;
            itemRect.sizeDelta = new Vector2(0f, RowHeight);

            checkmark.anchorMin = checkmark.anchorMax = new Vector2(0f, 0.5f);
            checkmark.pivot = new Vector2(0.5f, 0.5f);
            checkmark.anchoredPosition = new Vector2(10f, 0f);
            checkmark.sizeDelta = new Vector2(16f, 16f);

            Stretch(itemLabel.rectTransform, new Vector2(24f, 2f), new Vector2(-3f, -2f));
            Stretch(caption.rectTransform, new Vector2(10f, 3f), new Vector2(-28f, -3f));
            FitText(itemLabel);
            FitText(caption);

            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.offsetMin = new Vector2(-18f, 0f);
            barRect.offsetMax = new Vector2(-8f, 0f);
            Stretch(slidingArea, Vector2.zero, Vector2.zero);
            handle.sizeDelta = Vector2.zero;

            if (useUndo)
            {
                foreach (var obj in new Object[] { template, sourceFrame, scroll, viewport, content,
                    itemRect, itemLabel, itemLabel.rectTransform, caption, caption.rectTransform,
                    barRect, checkmark, slidingArea, handle })
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }

            return true;
        }

        private static void Stretch(RectTransform rect, Vector2 minimum, Vector2 maximum)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = minimum;
            rect.offsetMax = maximum;
        }

        private static void FitText(TMP_Text text)
        {
            float originalSize = text.fontSize;
            text.fontSizeMax = originalSize;
            text.fontSizeMin = Mathf.Min(12f, originalSize);
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }
}
