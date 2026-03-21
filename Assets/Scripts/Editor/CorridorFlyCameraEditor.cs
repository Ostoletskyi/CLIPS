using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CorridorFlyCamera))]
public class CorridorFlyCameraEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Presets", EditorStyles.boldLabel);

        Rect buttonRect = GUILayoutUtility.GetRect(0f, 24f, GUILayout.ExpandWidth(true));
        if (GUI.Button(buttonRect, "Apply Preset"))
        {
            ShowPresetMenu(buttonRect);
        }
    }

    private void ShowPresetMenu(Rect buttonRect)
    {
        var menu = new GenericMenu();
        AddPreset(menu, "Minimum", CorridorFlyCamera.Preset.Minimum);
        AddPreset(menu, "Gentle", CorridorFlyCamera.Preset.Gentle);
        AddPreset(menu, "Balanced", CorridorFlyCamera.Preset.Balanced);
        AddPreset(menu, "Punchy", CorridorFlyCamera.Preset.Punchy);
        AddPreset(menu, "Maximum", CorridorFlyCamera.Preset.Maximum);
        menu.DropDown(buttonRect);
    }

    private void AddPreset(GenericMenu menu, string label, CorridorFlyCamera.Preset preset)
    {
        menu.AddItem(new GUIContent(label), false, () => ApplyPreset(preset));
    }

    private void ApplyPreset(CorridorFlyCamera.Preset preset)
    {
        foreach (Object targetObject in targets)
        {
            var component = (CorridorFlyCamera)targetObject;
            Undo.RecordObject(component, $"Apply {preset} Corridor Fly Camera Preset");
            component.ApplyPreset(preset);
            EditorUtility.SetDirty(component);
        }
    }
}
