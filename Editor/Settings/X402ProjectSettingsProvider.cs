using UnityEditor;
using UnityEngine;

[ProjectSettingsProvider]
public class X402ProjectSettingsProvider : SettingsProvider
{
    private const string SettingsPath = "Project/X402 Settings";

    public X402ProjectSettingsProvider(string path, SettingsScope scope = SettingsScope.Project) : base(path, scope)
    {
    }

    public override void OnGUI(string searchContext)
    {
        EditorGUILayout.LabelField("X402 Payment Protocol Settings", EditorStyles.boldLabel);
        // Add GUI elements for project settings here
    }

    [SettingsProvider]
    public static SettingsProvider CreateX402SettingsProvider()
    {
        return new X402ProjectSettingsProvider(SettingsPath);
    }
}