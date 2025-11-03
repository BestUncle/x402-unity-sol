using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sol402.Editor
{
    /// <summary>
    /// Integrates Sol402 configuration into the Unity Project Settings window.
    /// </summary>
    public sealed class X402SettingsProvider : SettingsProvider
    {
        private const string SettingsPath = "Project/Sol402";
        private SerializedObject? _serializedSettings;

        private X402SettingsProvider() : base(SettingsPath, SettingsScope.Project)
        {
        }

        /// <inheritdoc />
        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            var settings = X402Settings.LoadOrCreate();
            _serializedSettings = new SerializedObject(settings);
        }

        /// <inheritdoc />
        public override void OnGUI(string searchContext)
        {
            if (_serializedSettings == null)
            {
                EditorGUILayout.HelpBox("Sol402 settings asset could not be located.", MessageType.Error);
                return;
            }

            _serializedSettings.Update();

            EditorGUILayout.LabelField("Network", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.RpcUrl"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.SplMintAddress"));

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("HTTP", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.MaxHttpRetries"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.WalletHeaderKey"));

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Confirmation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.PaymentConfirmationTimeoutSeconds"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.ConfirmationPollIntervalSeconds"));

            EditorGUILayout.Space(6f);
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.ProviderName"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.Commitment"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.PreflightCommitment"));
            EditorGUILayout.PropertyField(_serializedSettings.FindProperty("options.SkipPreflight"));

            if (_serializedSettings.ApplyModifiedProperties())
            {
                AssetDatabase.SaveAssets();
            }
        }

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new X402SettingsProvider();
        }
    }
}
