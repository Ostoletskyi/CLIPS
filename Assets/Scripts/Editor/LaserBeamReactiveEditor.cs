using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LaserBeamReactive))]
public class LaserBeamReactiveEditor : Editor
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
        AddPreset(menu, "Minimum", LaserBeamReactive.Preset.Minimum);
        AddPreset(menu, "Gentle", LaserBeamReactive.Preset.Gentle);
        AddPreset(menu, "Balanced", LaserBeamReactive.Preset.Balanced);
        AddPreset(menu, "Punchy", LaserBeamReactive.Preset.Punchy);
        AddPreset(menu, "Maximum", LaserBeamReactive.Preset.Maximum);
        menu.DropDown(buttonRect);
    }

    private void AddPreset(GenericMenu menu, string label, LaserBeamReactive.Preset preset)
    {
        menu.AddItem(new GUIContent(label), false, () => ApplyPreset(preset));
    }

    private void ApplyPreset(LaserBeamReactive.Preset preset)
    {
        foreach (Object targetObject in targets)
        {
            var component = (LaserBeamReactive)targetObject;
            Undo.RecordObject(component, $"Apply {preset} Laser Beam Preset");
            component.ApplyPreset(preset);
            EditorUtility.SetDirty(component);
        }
    }
}
