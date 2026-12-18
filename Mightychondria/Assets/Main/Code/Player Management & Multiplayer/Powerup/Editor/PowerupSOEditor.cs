using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.Collections.Generic;

[CustomEditor(typeof(PowerupSO))]
public class PowerupSOEditor : Editor
{
    private List<Type> powerupTypes;
    private string[] powerupNames;

    private SerializedProperty powerupScriptName;

    private void OnEnable()
    {
        powerupScriptName = serializedObject.FindProperty("powerupScriptName");

        powerupTypes = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => a.GetTypes())
            .Where(t =>
                t.IsClass &&
                !t.IsAbstract &&
                typeof(MonoBehaviour).IsAssignableFrom(t))
            .OrderBy(t => t.Name)
            .ToList();

        powerupNames = powerupTypes
            .Select(t => t.FullName)
            .ToArray();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        int selectedIndex = powerupTypes.FindIndex(
            t => t.AssemblyQualifiedName == powerupScriptName.stringValue
        );

        selectedIndex = EditorGUILayout.Popup(
            "Powerup Script",
            selectedIndex,
            powerupNames
        );

        if (selectedIndex >= 0)
        {
            powerupScriptName.stringValue =
                powerupTypes[selectedIndex].AssemblyQualifiedName;
        }

        DrawPropertiesExcluding(serializedObject, "m_Script", "powerupScriptName");

        serializedObject.ApplyModifiedProperties();
    }
}