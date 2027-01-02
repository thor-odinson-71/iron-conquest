using System;
using IsleOfByte.Localization;
using IsleOfByte.Localization.Unity;
using UnityEngine;

namespace IronConquest.Localization
{
    // Application preferences are independent of saved games and of the active player.
    public sealed class GameLocalization : MonoBehaviour
    {
        private static GameLocalization instance;
        private LocalizationContext context;
        private bool dirty;

        public static LocalizationContext Context => Ensure().context;
        public static AppLocalization Service => Context.Service;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            try { Ensure(); }
            catch (Exception ex) { Debug.LogError("Localization initialization failed: " + ex.Message); }
        }

        private static GameLocalization Ensure()
        {
            if (instance != null) return instance;
            // Validate catalogue and settings before creating persistent scene objects.
            var catalogue = UnityJsonCatalogueLoader.Load(Resources.LoadAll<TextAsset>("Localization"));
            var service = new AppLocalization(catalogue, LocalizationPreferenceStore.DefaultLanguage,
                LocalizationPreferenceStore.Load(catalogue));
            var host = new GameObject("IronConquest.Localization");
            var owner = host.AddComponent<GameLocalization>();
            owner.context = host.AddComponent<LocalizationContext>();
            owner.context.Initialize(service);
            service.SettingsChanged += owner.OnSettingsChanged;
            DontDestroyOnLoad(host);
            instance = owner;
            return owner;
        }

        private void OnSettingsChanged(object sender, EventArgs args)
        {
            dirty = true;
            Flush();
        }

        public static void FlushSettings()
        {
            if (instance != null) instance.Flush();
        }

        private void Flush()
        {
            if (!dirty || context == null) return;
            try
            {
                LocalizationPreferenceStore.Save(context.Service.Preferences);
                dirty = false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Localization preferences could not be saved: " + ex.Message, this);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        private void OnApplicationQuit() => Flush();

        private void OnDestroy()
        {
            Flush();
            if (context != null) context.Service.SettingsChanged -= OnSettingsChanged;
            if (instance == this) instance = null;
        }
    }
}
