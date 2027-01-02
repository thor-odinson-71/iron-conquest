using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace IronConquest.EditorTools
{
    internal static class AdaptiveMapContrastMigration
    {
        private const string Menu = "Tools/Iron Conquest/Apply Adaptive Map Contrast";
        private const string NamePrefab = "Assets/Prefabs/Lables/NameLabelPrefab.prefab";
        private const string ArmyPrefab = "Assets/Prefabs/Lables/ArmyBadgePrefab.prefab";
        private const string MaterialFolder = "Assets/fonts/MapContrast";
        private const string NameLightPreset = MaterialFolder + "/Adaptive Territory Name - Ivory Outline.mat";
        private const string NameDarkPreset = MaterialFolder + "/Adaptive Territory Name - Dark Outline.mat";
        private const string LightPreset = MaterialFolder + "/Adaptive Army Count - Ivory Outline.mat";
        private const string DarkPreset = MaterialFolder + "/Adaptive Army Count - Dark Outline.mat";

        private static readonly Color Ivory = MapContrastService.Ivory;
        private static readonly Color Dark = MapContrastService.Dark;

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            if (!EditorUtility.DisplayDialog("Adaptive map contrast",
                "Create or refresh four map-only TMP material presets and update the two map label prefabs. Existing RS-04.2b presets and shared font materials are unchanged. The two prefabs will switch to the new adaptive presets.",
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

                var nameLightProperty = Property(name, "lightOutlineMaterial");
                var nameDarkProperty = Property(name, "darkOutlineMaterial");
                var lightProperty = Property(army, "lightOutlineMaterial");
                var darkProperty = Property(army, "darkOutlineMaterial");
                var iconProperty = Property(army, "armyIconOutline");
                Material nameSource = SourceMaterial(nameText);
                Material armySource = SourceMaterial(armyText);
                CheckDestination(NameLightPreset);
                CheckDestination(NameDarkPreset);
                CheckDestination(LightPreset);
                CheckDestination(DarkPreset);
                if (!AssetDatabase.IsValidFolder(MaterialFolder))
                {
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/fonts", "MapContrast")))
                        throw new InvalidOperationException("Could not create " + MaterialFolder);
                }

                // Separate presets keep the original atlas, shader, and font unchanged.
                Material nameLight = WritePreset(NameLightPreset, nameSource, Ivory, .10f, .25f);
                Material nameDark = WritePreset(NameDarkPreset, nameSource, Dark, .10f, .25f);
                Material light = WritePreset(LightPreset, armySource, Ivory, .14f, .20f);
                Material dark = WritePreset(DarkPreset, armySource, Dark, .14f, .20f);

                ApplyTextMaterial(nameText, nameLight);
                nameLightProperty.objectReferenceValue = nameLight;
                nameDarkProperty.objectReferenceValue = nameDark;
                name.ApplyModifiedPropertiesWithoutUndo();
                ApplyTextMaterial(armyText, dark);

                var iconOutline = armyIcon.GetComponent<Outline>();
                if (iconOutline == null) iconOutline = armyIcon.gameObject.AddComponent<Outline>();
                iconOutline.effectColor = Dark;
                iconOutline.effectDistance = new Vector2(1.2f, 1.2f);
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
                EditorUtility.DisplayDialog("Adaptive map contrast",
                    "Both prefabs and four material presets saved. Enter Play Mode to test all player colors, zoom and language changes.", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Adaptive map contrast",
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
            preset.SetFloat("_OutlineSoftness", 0f);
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
