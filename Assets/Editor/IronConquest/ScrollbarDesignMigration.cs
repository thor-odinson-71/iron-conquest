using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IronConquest.EditorTools
{
    internal static class ScrollbarDesignMigration
    {
        private const string Menu = "Tools/Iron Conquest/Apply Scrollbar Design";
        private const string PlayerRow = "Assets/Prefabs/UI/PlayerSeupRowPrefab.prefab";
        private const float Padding = 22f;

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity" || !scene.isLoaded)
            {
                EditorUtility.DisplayDialog("Scrollbar design", "Open SampleScene outside Play Mode.", "OK");
                return;
            }
            var style = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Slider.prefab")?.GetComponent<Slider>();
            if (style == null || AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRow) == null)
            {
                EditorUtility.DisplayDialog("Scrollbar design", "Could not locate the authored slider or player row prefab.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Scrollbar design",
                "Update existing dropdown frames and scrollbars. The player row prefab is saved immediately; save the scene after reviewing it. Run the prior Fix Dropdown Padding migration first.", "Apply", "Cancel")) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply scrollbar design");
            int count = 0;
            foreach (var root in scene.GetRootGameObjects()) count += ApplyTo(root, style, true);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);

            var prefab = PrefabUtility.LoadPrefabContents(PlayerRow);
            int prefabCount;
            try
            {
                prefabCount = ApplyTo(prefab, style, false);
                if (prefabCount > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefab, PlayerRow, out bool ok);
                    if (!ok) throw new System.InvalidOperationException("Could not save player row prefab.");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            EditorUtility.DisplayDialog("Scrollbar design", $"Styled {count} scene and {prefabCount} prefab scrollbars. Save SampleScene and test scrolling.", "OK");
        }

        private static int ApplyTo(GameObject root, Slider style, bool undo)
        {
            AlignPlayerListScrollbar(root, undo);
            foreach (var dropdown in root.GetComponentsInChildren<TMP_Dropdown>(true))
            {
                var template = dropdown.template;
                var frame = template != null ? template.Find("DecorativeDropdownFrame") as RectTransform : null;
                var scroll = template != null ? template.GetComponent<ScrollRect>() : null;
                if (frame == null || scroll == null || scroll.viewport == null || scroll.verticalScrollbar == null)
                {
                    Debug.LogWarning("Scrollbar design: run Fix Dropdown Padding first for " + dropdown.name, dropdown);
                    continue;
                }
                var bar = (RectTransform)scroll.verticalScrollbar.transform;
                if (bar.parent != template || scroll.viewport.parent != template) continue;
                if (undo) Undo.RegisterFullObjectHierarchyUndo(template.gameObject, "Correct dropdown geometry");
                frame.offsetMin = new Vector2(0, -Padding);
                frame.offsetMax = new Vector2(0, Padding);
                template.anchoredPosition = new Vector2(template.anchoredPosition.x, -Padding - 1);
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                if (dropdown.itemText != null && dropdown.captionText != null)
                {
                    dropdown.itemText.font = dropdown.captionText.font;
                    dropdown.itemText.fontSharedMaterial = dropdown.captionText.fontSharedMaterial;
                    dropdown.itemText.color = dropdown.captionText.color;
                }
                scroll.viewport.anchorMin = Vector2.zero;
                scroll.viewport.anchorMax = Vector2.one;
                scroll.viewport.offsetMin = new Vector2(10, 0);
                scroll.viewport.offsetMax = new Vector2(-30, 0);
                bar.localScale = Vector3.one;
                bar.localRotation = Quaternion.identity;
                bar.anchorMin = new Vector2(1, 0);
                bar.anchorMax = Vector2.one;
                bar.pivot = new Vector2(1, .5f);
                bar.offsetMin = new Vector2(-25, 0);
                bar.offsetMax = new Vector2(-7, 0);
            }
            int count = 0;
            foreach (var bar in root.GetComponentsInChildren<Scrollbar>(true))
            {
                if (undo) Undo.RegisterFullObjectHierarchyUndo(bar.gameObject, "Style scrollbar");
                if (ScrollbarSkin.Apply(bar, style,
                    undo ? obj => Undo.RegisterCreatedObjectUndo(obj, "Scrollbar artwork") : null,
                    undo ? obj => Undo.AddComponent<ScrollbarArtworkLayout>(obj) : null)) count++;
                else Debug.LogWarning("Scrollbar design skipped unsupported scrollbar " + bar.name, bar);
            }
            return count;
        }

        private static void AlignPlayerListScrollbar(GameObject root, bool undo)
        {
            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (scroll.content == null || scroll.content.name != "PlayerListContainer" ||
                    scroll.GetComponentInParent<PlayerSetupPanelUI>(true) == null ||
                    scroll.viewport == null || scroll.verticalScrollbar == null ||
                    scroll.horizontal || !scroll.vertical) continue;

                var bar = (RectTransform)scroll.verticalScrollbar.transform;
                if (bar.parent != scroll.transform || scroll.viewport.parent != scroll.transform)
                    continue;

                if (undo) Undo.RegisterFullObjectHierarchyUndo(scroll.gameObject, "Align player list scrollbar");
                // AutoHideAndExpandViewport drives the bar with a bottom reservation
                // for the unused horizontal scrollbar. Use a fixed, symmetric gutter.
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                scroll.viewport.anchorMin = Vector2.zero;
                scroll.viewport.anchorMax = Vector2.one;
                scroll.viewport.offsetMin = Vector2.zero;
                scroll.viewport.offsetMax = new Vector2(-23f, 0f);

                bar.localScale = Vector3.one;
                bar.localRotation = Quaternion.identity;
                bar.anchorMin = new Vector2(1f, 0f);
                bar.anchorMax = Vector2.one;
                bar.pivot = new Vector2(1f, .5f);
                bar.offsetMin = new Vector2(-20f, 4f);
                bar.offsetMax = new Vector2(0f, -4f);
            }
        }
    }
}
