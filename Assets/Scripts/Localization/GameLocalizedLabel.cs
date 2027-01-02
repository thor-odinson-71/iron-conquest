using System;
using TMPro;
using UnityEngine;
using IsleOfByte.Localization;

namespace IronConquest.Localization
{
    [DisallowMultipleComponent]
    public sealed class GameLocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string key;
        private IAppLocalization subscription;

        public void Configure(string value)
        {
            key = value;
            if (Application.isPlaying && isActiveAndEnabled) Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            Unsubscribe();
            if (string.IsNullOrEmpty(key)) return;
            subscription = GameLocalization.Service;
            subscription.SettingsChanged += Refresh;
            Refresh(this, EventArgs.Empty);
        }

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (subscription != null) subscription.SettingsChanged -= Refresh;
            subscription = null;
        }

        private void Refresh(object sender, EventArgs args)
        {
            GetComponent<TMP_Text>().text = subscription.Get(key);
        }
    }
}
