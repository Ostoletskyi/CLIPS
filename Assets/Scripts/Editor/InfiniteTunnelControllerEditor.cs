using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(InfiniteTunnelController))]
public class InfiniteTunnelControllerEditor : Editor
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
        AddPreset(menu, "Minimum", InfiniteTunnelController.Preset.Minimum);
        AddPreset(menu, "Gentle", InfiniteTunnelController.Preset.Gentle);
        AddPreset(menu, "Balanced", InfiniteTunnelController.Preset.Balanced);
        AddPreset(menu, "Punchy", InfiniteTunnelController.Preset.Punchy);
        AddPreset(menu, "Maximum", InfiniteTunnelController.Preset.Maximum);
        menu.DropDown(buttonRect);
    }

    private void AddPreset(GenericMenu menu, string label, InfiniteTunnelController.Preset preset)
    {
        menu.AddItem(new GUIContent(label), false, () => ApplyPreset(preset));
    }

    private void ApplyPreset(InfiniteTunnelController.Preset preset)
    {
        foreach (Object targetObject in targets)
        {
            var component = (InfiniteTunnelController)targetObject;
            Undo.RecordObject(component, $"Apply {preset} Infinite Tunnel Preset");
            component.ApplyPreset(preset);
            EditorUtility.SetDirty(component);
        }
    }
}
