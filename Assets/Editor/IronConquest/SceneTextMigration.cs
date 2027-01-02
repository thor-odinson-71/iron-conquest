using System.Collections.Generic;
using IronConquest.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronConquest.EditorTools
{
    internal static class SceneTextMigration
    {
        private const string Menu = "Tools/Iron Conquest/Bind Static Text Keys";
        // Only authored, exact static captions. Dynamic result fields are intentionally excluded.
        private static readonly Dictionary<string, string> Keys = new()
        {
            ["Neues Spiel"] = "Menu.New",
            ["Spiel laden"] = "Menu.Load",
            ["Spiel speichern"] = "Menu.Save",
            ["Einstellungen"] = "Settings.Title",
            ["Zurück"] = "Menu.Back",
            ["Beenden"] = "Menu.Quit",
            ["Spielersetup"] = "Setup.Title",
            ["Siegesbedingung"] = "Settings.Victory",
            ["Schwierigkeit"] = "Settings.Difficulty",
            ["Jetzt am Zug"] = "Sidebar.CurrentPlayer",
            ["Bonuskarte"] = "Panel.BonusCard",
            ["Der Sieg stärkt Eure Position. Ihr erhaltet eine Bonuskarte."] = "Panel.CardReward",
            ["Missionsziel"] = "Panel.Mission",
            ["Runde beginnen"] = "Panel.StartTurn",
            ["Folgende Armeen wurden Dir zuerkannt:"] = "Panel.ReinforcementIntro",
            ["Armeen stationieren"] = "Panel.MoveArmies",
            ["Angriff"] = "Phase.Attack",
        };

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") return;
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!Keys.TryGetValue(label.text.Trim(), out var key)) continue;
                // Settings already use reactive bindings; dropdown templates are populated separately.
                if (label.GetComponentInParent<SettiongsUI>(true) != null ||
                    label.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
                var binding = label.GetComponent<GameLocalizedLabel>();
                if (binding == null) binding = Undo.AddComponent<GameLocalizedLabel>(label.gameObject);
                Undo.RecordObject(binding, "Bind text key");
                binding.Configure(key);
                Undo.RecordObject(label, "Fit localized caption");
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Min(12, label.fontSize);
                label.enableAutoSizing = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                EditorUtility.SetDirty(binding);
                count++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtility.DisplayDialog("Static text keys", $"Bound {count} captions. Save SampleScene.", "OK");
        }
    }
}
