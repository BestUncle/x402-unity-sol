using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Sol402
{
    /// <summary>
    /// Scriptable object storing project-wide configuration values for the Sol402 package.
    /// </summary>
    public sealed class X402Settings : ScriptableObject
    {
        private const string AssetPath = "Assets/Resources/Sol402/X402Settings.asset";

        [SerializeField]
        private X402Options options = new();

        /// <summary>
        /// Gets the active configuration options.
        /// </summary>
        public X402Options Options => options;

        /// <summary>
        /// Ensures the settings asset exists and loads it from the Resources folder.
        /// </summary>
        public static X402Settings LoadOrCreate()
        {
            var settings = Resources.Load<X402Settings>("Sol402/X402Settings");
            if (settings != null)
            {
                return settings;
            }

            settings = CreateInstance<X402Settings>();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AssetPath)!);
#if UNITY_EDITOR
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
#endif
            return settings;
        }
    }
}
