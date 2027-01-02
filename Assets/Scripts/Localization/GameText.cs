using UnityEngine;
using TMPro;

namespace IronConquest.Localization
{
    // Presentation lookups only: never translate IDs or mutate persisted domain data.
    public static class GameText
    {
        public static string Get(string key, params object[] args) => GameLocalization.Service.Get(key, args);

        public static string Territory(string id, string fallback)
        {
            if (string.IsNullOrEmpty(id)) return fallback;
            string key = "Territory." + id;
            string text = Get(key);
            return string.IsNullOrWhiteSpace(text) || text == key ? fallback : text;
        }

        public static string Territory(TerritoryData territory) =>
            territory == null ? "–" : Territory(territory.id, territory.displayName);

        public static string ContinentName(Continent continent) => Get("Continent." + continent);

        public static string Mission(VictoryCondition condition)
        {
            if (condition == null) return Get("Mission.World");
            if (condition is DestroyPlayerVictoryCondition destroy && destroy.targetPlayer != null)
                return Get("Mission.Destroy", destroy.targetPlayer.displayName);
            string key = "Mission." + condition.id;
            string text = Get(key);
            return text == key ? condition.description : text;
        }

        public static void Bind(TMP_Text text, string key)
        {
            if (text == null) return;
            var binding = text.GetComponent<GameLocalizedLabel>();
            if (binding == null) binding = text.gameObject.AddComponent<GameLocalizedLabel>();
            binding.Configure(key);
        }

        public static void Options(TMP_Dropdown dropdown, params string[] keys)
        {
            if (dropdown == null || dropdown.options.Count != keys.Length) return;
            for (int i = 0; i < keys.Length; i++) dropdown.options[i].text = Get(keys[i]);
            dropdown.RefreshShownValue();
        }
    }
}
