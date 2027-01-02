using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace IronConquest.EditorTools
{
    internal static class MapLabelContrastMigration
    {
        private const string Menu = "Tools/Iron Conquest/Apply Map Label Contrast";
        private const string NamePrefab = "Assets/Prefabs/Lables/NameLabelPrefab.prefab";
        private const string ArmyPrefab = "Assets/Prefabs/Lables/ArmyBadgePrefab.prefab";
        private const string MaterialFolder = "Assets/fonts/MapContrast";
        private const string NamePreset = MaterialFolder + "/Territory Name - Ivory Outline.mat";
        private const string LightPreset = MaterialFolder + "/Army Count - Ivory Outline.mat";
        private const string DarkPreset = MaterialFolder + "/Army Count - Dark Outline.mat";

        private static readonly Color Ivory = new Color(.99f, .94f, .80f, 1f);
        private static readonly Color Dark = new Color(.055f, .035f, .02f, 1f);

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            if (!EditorUtility.DisplayDialog("Map label contrast",
                "Create or refresh three map-only TMP material presets and update the two map label prefabs. Existing shared font materials, player colors and scenes are unchanged.",
                "Apply", "Cancel")) return;

            GameObject nameRoot = null;
            GameObject armyRoot = null;
            try
            {
                nameRoot = PrefabUtility.LoadPrefabContents(NamePrefab);
                armyRoot = PrefabUtility.LoadPrefabContents(ArmyPrefab);

                var name = new SerializedObject(Require(nameRoot.GetComponent<TerritoryNameLabelUI>(), "Name label component"));
                var army = new SerializedObject(Require(armyRoot.GetComponent<TerritoryArmyBadgeUI>(), "Army badge component"));
                var nameText = Reference<TextMeshProUGUI>(name, "nameText");
                var armyText = Reference<TextMeshProUGUI>(army, "armyText");
                var armyIcon = Reference<Image>(army, "armyIcon");

                var lightProperty = Property(army, "lightOutlineMaterial");
                var darkProperty = Property(army, "darkOutlineMaterial");
                var iconProperty = Property(army, "armyIconOutline");
                Material nameSource = SourceMaterial(nameText);
                Material armySource = SourceMaterial(armyText);
                CheckDestination(NamePreset);
                CheckDestination(LightPreset);
                CheckDestination(DarkPreset);
                if (!AssetDatabase.IsValidFolder(MaterialFolder))
                {
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/fonts", "MapContrast")))
                        throw new InvalidOperationException("Could not create " + MaterialFolder);
                }

                // Separate presets keep the original atlas, shader, and font unchanged.
                Material names = WritePreset(NamePreset, nameSource, Ivory, .38f, .32f);
                Material light = WritePreset(LightPreset, armySource, Ivory, .40f, .30f);
                Material dark = WritePreset(DarkPreset, armySource, Dark, .40f, .30f);

                ApplyTextMaterial(nameText, names);
                ApplyTextMaterial(armyText, dark);

                var iconOutline = armyIcon.GetComponent<Outline>();
                if (iconOutline == null) iconOutline = armyIcon.gameObject.AddComponent<Outline>();
                iconOutline.effectColor = Dark;
                iconOutline.effectDistance = new Vector2(1.5f, 1.5f);
                iconOutline.useGraphicAlpha = true;
                iconOutline.enabled = true;

                lightProperty.objectReferenceValue = light;
                darkProperty.objectReferenceValue = dark;
                iconProperty.objectReferenceValue = iconOutline;
                army.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(nameRoot, NamePrefab, out bool nameOk);
                if (!nameOk) throw new InvalidOperationException("Could not save " + NamePrefab);
                PrefabUtility.SaveAsPrefabAsset(armyRoot, ArmyPrefab, out bool armyOk);
                if (!armyOk) throw new InvalidOperationException("Could not save " + ArmyPrefab);
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Map label contrast",
                    "Both prefabs and three material presets saved. Enter Play Mode to test all player colors, zoom and language changes.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Map label contrast",
                    "Migration stopped: " + ex.Message + "\nReview any changes in Git before retrying.", "OK");
            }
            finally
            {
                if (armyRoot != null) PrefabUtility.UnloadPrefabContents(armyRoot);
                if (nameRoot != null) PrefabUtility.UnloadPrefabContents(nameRoot);
            }
        }

        private static T Require<T>(T value, string description) where T : UnityEngine.Object
        {
            if (value == null) throw new InvalidOperationException("Missing " + description);
            return value;
        }

        private static SerializedProperty Property(SerializedObject obj, string name)
        {
            return obj.FindProperty(name) ??
                throw new InvalidOperationException("Missing serialized field: " + name);
        }

        private static T Reference<T>(SerializedObject obj, string name) where T : UnityEngine.Object
        {
            return Require(Property(obj, name).objectReferenceValue as T, name);
        }

        private static Material SourceMaterial(TMP_Text text)
        {
            var font = Require(text.font, "font asset for " + text.name);
            // Use the actual font's default material, not the last generated preset.
            var source = Require(font.material, "font material for " + text.name);
            foreach (string field in new[] { "_MainTex", "_GradientScale", "_FaceColor", "_FaceDilate",
                "_OutlineColor", "_OutlineWidth", "_OutlineSoftness" })
                if (!source.HasProperty(field))
                    throw new InvalidOperationException("The font shader has no " + field + ": " + font.name);
            return source;
        }

        private static void CheckDestination(string path)
        {
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && !(existing is Material))
                throw new InvalidOperationException("Destination is not a material: " + path);
        }

        private static Material WritePreset(string path, Material source, Color outline, float width, float dilate)
        {
            var preset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (preset == null)
            {
                preset = new Material(source);
                AssetDatabase.CreateAsset(preset, path);
            }
            else
            {
                preset.shader = source.shader;
                preset.CopyPropertiesFromMaterial(source);
            }
            preset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            preset.DisableKeyword("UNDERLAY_ON");
            preset.DisableKeyword("UNDERLAY_INNER");
            preset.DisableKeyword("GLOW_ON");
            preset.DisableKeyword("BEVEL_ON");
            preset.SetColor("_FaceColor", Color.white);
            preset.SetColor("_OutlineColor", outline);
            preset.SetFloat("_OutlineWidth", width);
            preset.SetFloat("_FaceDilate", dilate);
            preset.SetFloat("_OutlineSoftness", .02f);
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static void ApplyTextMaterial(TMP_Text text, Material material)
        {
            text.fontSharedMaterial = material;
            text.extraPadding = true;
            text.UpdateMeshPadding();
            EditorUtility.SetDirty(text);
        }
    }
}
