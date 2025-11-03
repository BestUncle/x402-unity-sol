using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(X402PaymentConfig))]
public class X402PaymentConfigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        X402PaymentConfig config = (X402PaymentConfig)target;

        // Draw default inspector
        DrawDefaultInspector();

        // Custom GUI elements for X402PaymentConfig
        EditorGUILayout.LabelField("X402 Payment Configuration", EditorStyles.boldLabel);
        
        // Example of a custom field
        config.apiKey = EditorGUILayout.TextField("API Key", config.apiKey);
        config.endpointUrl = EditorGUILayout.TextField("Endpoint URL", config.endpointUrl);

        // Save changes if any
        if (GUI.changed)
        {
            EditorUtility.SetDirty(config);
        }
    }
}