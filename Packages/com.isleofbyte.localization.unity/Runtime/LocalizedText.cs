using System;
using TMPro;
using UnityEngine;

namespace IsleOfByte.Localization.Unity
{
    [DisallowMultipleComponent]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private LocalizationContext context;
        [SerializeField] private TMP_Text target;
        [SerializeField] private string key = "";

        private object[] arguments = Array.Empty<object>();
        private IAppLocalization subscription;

        private void OnEnable()
        {
            if (target == null) target = GetComponent<TMP_Text>();
            if (context == null) context = GetComponentInParent<LocalizationContext>(true);
            if (context == null || target == null)
            {
                Debug.LogError("LocalizedText needs a context and a TMP_Text target.", this);
                return;
            }

            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        // For runtime-created controls, call on an inactive object before enabling it.
        public void Bind(LocalizationContext localization, TMP_Text text, string translationKey,
            params object[] values)
        {
            if (localization == null) throw new ArgumentNullException(nameof(localization));
            if (text == null) throw new ArgumentNullException(nameof(text));
            ValidateMessage(translationKey, values);
            Unsubscribe();
            context = localization;
            target = text;
            key = translationKey;
            arguments = (object[])values.Clone();
            if (isActiveAndEnabled)
            {
                Subscribe();
                Refresh();
            }
        }

        public void SetMessage(string translationKey, params object[] values)
        {
            ValidateMessage(translationKey, values);
            key = translationKey;
            arguments = (object[])values.Clone();
            if (isActiveAndEnabled) Refresh();
        }

        public void SetArguments(params object[] values)
        {
            SetMessage(key, values);
        }

        private static void ValidateMessage(string translationKey, object[] values)
        {
            if (string.IsNullOrWhiteSpace(translationKey))
                throw new ArgumentException("A translation key is required.", nameof(translationKey));
            if (values == null) throw new ArgumentNullException(nameof(values));
        }

        private void Subscribe()
        {
            Unsubscribe();
            subscription = context.Service;
            subscription.SettingsChanged += OnSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (subscription == null) return;
            subscription.SettingsChanged -= OnSettingsChanged;
            subscription = null;
        }

        private void OnSettingsChanged(object sender, EventArgs args)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (subscription != null && target != null && !string.IsNullOrWhiteSpace(key))
                target.text = subscription.Get(key, arguments);
        }
    }
}
