using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpeakerMembraneReactive))]
public class SpeakerMembraneReactiveEditor : Editor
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

        AddPreset(menu, "Minimum", SpeakerMembraneReactive.Preset.Minimum);
        AddPreset(menu, "Gentle", SpeakerMembraneReactive.Preset.Gentle);
        AddPreset(menu, "Balanced", SpeakerMembraneReactive.Preset.Balanced);
        AddPreset(menu, "Punchy", SpeakerMembraneReactive.Preset.Punchy);
        AddPreset(menu, "Maximum", SpeakerMembraneReactive.Preset.Maximum);

        menu.DropDown(buttonRect);
    }

    private void AddPreset(GenericMenu menu, string label, SpeakerMembraneReactive.Preset preset)
    {
        menu.AddItem(new GUIContent(label), false, () => ApplyPreset(preset));
    }

    private void ApplyPreset(SpeakerMembraneReactive.Preset preset)
    {
        foreach (Object targetObject in targets)
        {
            var reactive = (SpeakerMembraneReactive)targetObject;
            Undo.RecordObject(reactive, $"Apply {preset} Speaker Membrane Preset");
            reactive.ApplyPreset(preset);
            EditorUtility.SetDirty(reactive);
        }
    }
}
