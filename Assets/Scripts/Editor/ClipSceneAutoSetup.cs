using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public static class ClipSceneAutoSetup
{
    [MenuItem("Tools/Clip Scene/Apply Playable Setup")]
    public static void ApplyPlayableSetup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogWarning("Apply Playable Setup skipped: no active scene.");
            return;
        }

        GameObject musicPlayer = GameObject.Find("MusicPlayer");
        GameObject beatCube = GameObject.Find("BeatCube");
        GameObject clipRoot = GameObject.Find("ClipRoot");
        Camera mainCamera = Camera.main != null ? Camera.main : UnityEngine.Object.FindObjectOfType<Camera>();

        if (musicPlayer == null || beatCube == null || mainCamera == null || clipRoot == null)
        {
            Debug.LogWarning("Apply Playable Setup skipped: MusicPlayer, BeatCube, ClipRoot or Main Camera is missing.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        beatCube.SetActive(true);
        Undo.RegisterFullObjectHierarchyUndo(beatCube, "Configure BeatCube");
        Undo.RegisterFullObjectHierarchyUndo(clipRoot, "Configure ClipRoot Runtime Tunnel");

        AudioReactiveController audioReactive = EnsureComponent<AudioReactiveController>(musicPlayer);
        BeatManager beatManager = EnsureComponent<BeatManager>(musicPlayer);
        BeatPulse beatPulse = beatCube.GetComponent<BeatPulse>();
        SpeakerMembraneReactive membrane = EnsureComponent<SpeakerMembraneReactive>(beatCube);
        SpeakerVisualBuilder speakerBuilder = EnsureComponent<SpeakerVisualBuilder>(beatCube);
        CorridorFlyCamera flyCamera = EnsureComponent<CorridorFlyCamera>(mainCamera.gameObject);
        InfiniteTunnelController tunnel = EnsureComponent<InfiniteTunnelController>(clipRoot);

        if (audioReactive.onPeak == null)
        {
            audioReactive.onPeak = new UnityEvent();
        }

        if (audioReactive.onEnergy == null)
        {
            audioReactive.onEnergy = new AudioReactiveController.FloatEvent();
        }

        membrane.ApplyPreset(SpeakerMembraneReactive.Preset.Punchy);
        speakerBuilder.membraneReactive = membrane;
        speakerBuilder.rebuildOnAwake = true;
        speakerBuilder.hideSourceRenderer = true;
        speakerBuilder.removePrimitiveColliders = true;
        speakerBuilder.BuildOrRefresh();

        if (beatPulse != null)
        {
            beatPulse.enabled = false;
        }

        RemovePersistentCalls(beatManager, "onBeat", beatPulse, nameof(BeatPulse.Pulse));

        EnsurePeakListener(audioReactive, membrane, membrane.OnPeak);
        EnsureEnergyListener(audioReactive, membrane, membrane.OnEnergy);

        ConfigureCamera(mainCamera, flyCamera);
        ConfigureTunnel(clipRoot.transform, mainCamera.transform, tunnel);
        ConfigureFog();

        EnsurePeakListener(audioReactive, flyCamera, flyCamera.OnPeak);
        EnsureEnergyListener(audioReactive, flyCamera, flyCamera.OnEnergy);
        EnsurePeakListener(audioReactive, tunnel, tunnel.OnPeak);
        EnsureEnergyListener(audioReactive, tunnel, tunnel.OnEnergy);

        EditorUtility.SetDirty(audioReactive);
        EditorUtility.SetDirty(beatManager);
        EditorUtility.SetDirty(flyCamera);
        EditorUtility.SetDirty(tunnel);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("Playable setup applied: speaker, runtime tunnel, fly camera, fog, and audio-reactive links are configured.");
    }

    private static T EnsureComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component != null)
        {
            return component;
        }

        return Undo.AddComponent<T>(gameObject);
    }

    private static void ConfigureCamera(Camera cameraComponent, CorridorFlyCamera flyCamera)
    {
        Undo.RecordObject(cameraComponent.transform, "Configure Camera");
        Undo.RecordObject(flyCamera, "Configure Fly Camera");

        cameraComponent.transform.position = new Vector3(0f, 1.2f, -12f);
        cameraComponent.transform.rotation = Quaternion.identity;

        flyCamera.speed = 3.8f;
        flyCamera.travelDirection = Vector3.forward;
        flyCamera.useLocalSpace = false;
        flyCamera.energySpeedBoost = 0.8f;
        flyCamera.peakSpeedBoost = 1.4f;
        flyCamera.peakDecay = 5.5f;
        flyCamera.swayAmplitude = new Vector2(0.06f, 0.035f);
        flyCamera.swayFrequency = new Vector2(0.18f, 0.32f);
        flyCamera.rollAmplitude = 0.55f;
        flyCamera.rollFrequency = 0.18f;
        flyCamera.yawAmplitude = 0.45f;
        flyCamera.yawFrequency = 0.12f;
    }

    private static void ConfigureTunnel(Transform clipRoot, Transform cameraTransform, InfiniteTunnelController tunnel)
    {
        Undo.RecordObject(tunnel, "Configure Infinite Tunnel");
        tunnel.cameraTransform = cameraTransform;
        tunnel.visibleSegmentCount = 8;
        tunnel.keepBehindCount = 2;
        tunnel.segmentLength = 18f;
        tunnel.tunnelWidth = 10f;
        tunnel.tunnelHeight = 6f;
        tunnel.wallThickness = 0.25f;
        tunnel.disableLegacyTunnelOnStart = true;
        tunnel.maxLateralOffset = 2.4f;
        tunnel.lateralStep = 1.15f;
        tunnel.turnNoiseScale = 0.27f;
        tunnel.maxYaw = 8f;
        tunnel.ribsPerSegment = 3;
        tunnel.wallPanelsPerSide = 3;
        tunnel.ceilingPanels = 2;
        tunnel.panelDepth = 0.18f;
        tunnel.createLasers = true;
        tunnel.laserEveryNthSegment = 4;
        tunnel.laserColor = new Color(1f, 0.85f, 0.18f, 1f);
        tunnel.enableFog = true;
        tunnel.fogColor = new Color(0.05f, 0.08f, 0.07f, 1f);
        tunnel.fogDensity = 0.014f;
    }

    private static void ConfigureFog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.07f, 1f);
    }

    private static void EnsurePeakListener(AudioReactiveController controller, Component target, UnityAction callback)
    {
        if (target == null)
        {
            return;
        }

        RemovePersistentCalls(controller, "onPeak", target, callback.Method.Name);
        UnityEventTools.AddPersistentListener(controller.onPeak, callback);
    }

    private static void EnsureEnergyListener(AudioReactiveController controller, Component target, UnityAction<float> callback)
    {
        if (target == null)
        {
            return;
        }

        RemovePersistentCalls(controller, "onEnergy", target, callback.Method.Name);
        UnityEventTools.AddPersistentListener(controller.onEnergy, callback);
    }

    private static void RemovePersistentCalls(UnityEngine.Object owner, string eventPropertyPath, UnityEngine.Object target, string methodName)
    {
        if (owner == null || target == null)
        {
            return;
        }

        SerializedObject serializedObject = new SerializedObject(owner);
        SerializedProperty calls = serializedObject.FindProperty($"{eventPropertyPath}.m_PersistentCalls.m_Calls");
        if (calls == null || !calls.isArray)
        {
            return;
        }

        for (int i = calls.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty call = calls.GetArrayElementAtIndex(i);
            SerializedProperty targetProperty = call.FindPropertyRelative("m_Target");
            SerializedProperty methodProperty = call.FindPropertyRelative("m_MethodName");

            if (targetProperty.objectReferenceValue == target && string.Equals(methodProperty.stringValue, methodName, StringComparison.Ordinal))
            {
                calls.DeleteArrayElementAtIndex(i);
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
