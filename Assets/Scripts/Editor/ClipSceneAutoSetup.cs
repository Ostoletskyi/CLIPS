using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ClipSceneAutoSetup
{
    [MenuItem("Tools/Clip Scene/Apply Playable Setup")]
    public static void ApplyPlayableSetup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        GameObject musicPlayer = GameObject.Find("MusicPlayer");
        GameObject beatCube = GameObject.Find("BeatCube");
        GameObject clipRoot = GameObject.Find("ClipRoot");
        Camera mainCamera = Camera.main != null ? Camera.main : UnityEngine.Object.FindObjectOfType<Camera>();
        if (musicPlayer == null || beatCube == null || mainCamera == null || clipRoot == null) return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        beatCube.SetActive(true);
        Undo.RegisterFullObjectHierarchyUndo(beatCube, "Configure BeatCube");
        Undo.RegisterFullObjectHierarchyUndo(clipRoot, "Configure ClipRoot Runtime Tunnel");

        AudioReactiveController audioReactive = EnsureComponent<AudioReactiveController>(musicPlayer);
        BeatManager beatManager = EnsureComponent<BeatManager>(musicPlayer);
        SpeakerMembraneReactive membrane = EnsureComponent<SpeakerMembraneReactive>(beatCube);
        SpeakerVisualBuilder speakerBuilder = EnsureComponent<SpeakerVisualBuilder>(beatCube);
        CorridorFlyCamera flyCamera = EnsureComponent<CorridorFlyCamera>(mainCamera.gameObject);
        FlightSpeedRuntimeUI speedUi = EnsureComponent<FlightSpeedRuntimeUI>(mainCamera.gameObject);
        ClipPostProcessController postProcess = EnsureComponent<ClipPostProcessController>(mainCamera.gameObject);
        InfiniteTunnelController tunnel = EnsureComponent<InfiniteTunnelController>(clipRoot);
        OrbFieldController orbField = EnsureComponent<OrbFieldController>(clipRoot);
        FlightSequenceController sequence = EnsureComponent<FlightSequenceController>(clipRoot);
        ClipCinematicDirector cinematicDirector = EnsureComponent<ClipCinematicDirector>(clipRoot);
        BeatPulse beatPulse = beatCube.GetComponent<BeatPulse>();

        if (audioReactive.onPeak == null) audioReactive.onPeak = new UnityEvent();
        if (audioReactive.onBeat == null) audioReactive.onBeat = new UnityEvent();
        if (audioReactive.onEnergy == null) audioReactive.onEnergy = new AudioReactiveController.FloatEvent();

        membrane.ApplyPreset(SpeakerMembraneReactive.Preset.Punchy);
        speakerBuilder.membraneReactive = membrane;
        speakerBuilder.rebuildOnAwake = true;
        speakerBuilder.hideSourceRenderer = true;
        speakerBuilder.removePrimitiveColliders = true;
        speakerBuilder.BuildOrRefresh();

        if (beatPulse != null) beatPulse.enabled = false;
        RemovePersistentCalls(beatManager, "onBeat", beatPulse, nameof(BeatPulse.Pulse));

        ConfigureCamera(mainCamera, flyCamera, speedUi, postProcess);
        ConfigureTunnel(mainCamera.transform, tunnel);
        ConfigureOrbField(mainCamera.transform, orbField);
        ConfigureSequence(audioReactive.audioSource, flyCamera, tunnel, clipRoot.transform, sequence);
        ConfigureDirector(audioReactive.audioSource, flyCamera, tunnel, orbField, speedUi, cinematicDirector);
        ConfigureLighting(mainCamera);

        EnsurePeakListener(audioReactive, membrane, membrane.OnPeak);
        EnsureEnergyListener(audioReactive, membrane, membrane.OnEnergy);
        EnsurePeakListener(audioReactive, flyCamera, flyCamera.OnPeak);
        EnsureEnergyListener(audioReactive, flyCamera, flyCamera.OnEnergy);
        EnsurePeakListener(audioReactive, tunnel, tunnel.OnPeak);
        EnsureBeatListener(audioReactive, tunnel, tunnel.OnBeat);
        EnsureEnergyListener(audioReactive, tunnel, tunnel.OnEnergy);
        EnsurePeakListener(audioReactive, orbField, orbField.OnPeak);
        EnsureEnergyListener(audioReactive, orbField, orbField.OnEnergy);

        EditorUtility.SetDirty(audioReactive);
        EditorUtility.SetDirty(beatManager);
        EditorUtility.SetDirty(flyCamera);
        EditorUtility.SetDirty(speedUi);
        EditorUtility.SetDirty(postProcess);
        EditorUtility.SetDirty(tunnel);
        EditorUtility.SetDirty(orbField);
        EditorUtility.SetDirty(sequence);
        EditorUtility.SetDirty(cinematicDirector);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log("Playable setup applied: cinematic intro, darker tunnel, scanner lasers, musical strips, denser orb field, sequence doors, hidden runtime UI.");
    }

    private static T EnsureComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(gameObject);
    }

    private static void ConfigureCamera(Camera cameraComponent, CorridorFlyCamera flyCamera, FlightSpeedRuntimeUI speedUi, ClipPostProcessController postProcess)
    {
        Undo.RecordObject(cameraComponent, "Configure Camera");
        Undo.RecordObject(cameraComponent.transform, "Configure Camera Transform");
        Undo.RecordObject(flyCamera, "Configure Fly Camera");
        Undo.RecordObject(speedUi, "Configure Runtime Speed UI");

        cameraComponent.transform.position = new Vector3(0f, 1.1f, -12f);
        cameraComponent.transform.rotation = Quaternion.identity;
        cameraComponent.clearFlags = CameraClearFlags.SolidColor;
        cameraComponent.backgroundColor = new Color(0.004f, 0.006f, 0.012f, 1f);

        flyCamera.ApplyPreset(CorridorFlyCamera.Preset.Punchy);
        flyCamera.speed = 4.5f;
        flyCamera.travelDirection = Vector3.forward;
        flyCamera.useLocalSpace = false;
        flyCamera.positionSmoothTime = 0.16f;
        flyCamera.rotationSmoothSpeed = 7.2f;
        flyCamera.sequenceSpeedSmooth = 3f;
        flyCamera.energySpeedBoost = 0.35f;
        flyCamera.peakSpeedBoost = 0.45f;
        flyCamera.enableManualInput = true;
        flyCamera.inputSensitivity = 1f;
        flyCamera.moveAcceleration = 10f;
        flyCamera.moveDamping = 7f;
        flyCamera.maxMoveSpeed = 3.2f;
        flyCamera.rollAcceleration = 56f;
        flyCamera.rollDamping = 8f;
        flyCamera.maxRollSpeed = 40f;
        flyCamera.swayAmplitude = Vector2.zero;
        flyCamera.energySwayBoost = 0f;
        flyCamera.rollAmplitude = 0f;
        flyCamera.yawAmplitude = 0f;
        flyCamera.pitchAmplitude = 0f;
        flyCamera.clampToCorridor = true;
        flyCamera.corridorHalfExtents = new Vector2(3.15f, 1.84f);
        flyCamera.corridorPadding = 0.42f;

        speedUi.targetCamera = flyCamera;
        speedUi.visible = false;
        speedUi.toggleKey = KeyCode.H;
        speedUi.speedRange = new Vector2(1.5f, 12f);
        speedUi.panelRect = new Rect(18f, 18f, 320f, 82f);

        Undo.RecordObject(postProcess, "Configure Camera Post FX");
        postProcess.targetCamera = cameraComponent;
        postProcess.enableRoundedCorners = true;
        postProcess.vignetteIntensity = 0.34f;
        postProcess.vignetteSmoothness = 0.78f;
        postProcess.enableBloom = true;
        postProcess.bloomIntensity = 0.78f;
        postProcess.bloomThreshold = 1.05f;
        postProcess.bloomScatter = 0.76f;
        postProcess.enableBokeh = true;
        postProcess.focusDistance = 8f;
        postProcess.aperture = 18f;
        postProcess.focalLength = 62f;
        postProcess.bladeCount = 6;
        postProcess.bladeCurvature = 0.72f;
        postProcess.bladeRotation = 18f;
        postProcess.Apply();
    }

    private static void ConfigureTunnel(Transform cameraTransform, InfiniteTunnelController tunnel)
    {
        Undo.RecordObject(tunnel, "Configure Infinite Tunnel");
        tunnel.ApplyPreset(InfiniteTunnelController.Preset.Balanced);
        tunnel.cameraTransform = cameraTransform;
        tunnel.visibleSegmentCount = 9;
        tunnel.keepBehindCount = 3;
        tunnel.segmentLength = 16f;
        tunnel.seamOverlap = 0.65f;
        tunnel.tunnelWidth = 8.8f;
        tunnel.tunnelHeight = 5.6f;
        tunnel.wallThickness = 0.34f;
        tunnel.maxLateralOffset = 0.75f;
        tunnel.lateralStep = 0.6f;
        tunnel.turnNoiseScale = 0.21f;
        tunnel.maxYaw = 1.8f;
        tunnel.clampPathToCenter = true;
        tunnel.pathCenterSafetyMargin = 3.3f;
        tunnel.ribsPerSegment = 4;
        tunnel.wallPanelsPerSide = 3;
        tunnel.ceilingPanels = 2;
        tunnel.serviceBlocksPerSide = 2;
        tunnel.cableRunsPerSegment = 3;
        tunnel.pipeRunsPerSegment = 3;
        tunnel.supportStructuresPerSegment = 3;
        tunnel.wallLightPairsPerSegment = 6;
        tunnel.hazeCardsPerSegment = 4;
        tunnel.panelDepth = 0.22f;
        tunnel.frameThickness = 0.22f;
        tunnel.trimThickness = 0.12f;
        tunnel.lightStripsPerSide = 4;
        tunnel.lightStripColor = new Color(0.24f, 1f, 0.38f, 1f);
        tunnel.stripBaseEmission = 0.12f;
        tunnel.stripEnergyEmission = 4.4f;
        tunnel.stripPeakEmission = 5.4f;
        tunnel.stripAllowRainbow = false;
        tunnel.stripHueShiftSpeed = 0.08f;
        tunnel.stripHueRange = 0.04f;
        tunnel.stripPulseWaveSpeed = 3.4f;
        tunnel.stripPulseAmount = 0.32f;
        tunnel.createLasers = true;
        tunnel.laserEveryNthSegment = 1;
        tunnel.lasersPerSegment = 3;
        tunnel.laserColor = new Color(0.28f, 1f, 0.16f, 1f);
        tunnel.laserCoreWidth = 0.012f;
        tunnel.laserGlowWidthMultiplier = 4.4f;
        tunnel.laserScorchScale = 0.28f;
        tunnel.laserScorchLifetime = 2f;
        tunnel.enableFog = true;
        tunnel.fogMode = FogMode.Linear;
        tunnel.fogColor = new Color(0.015f, 0.025f, 0.045f, 1f);
        tunnel.fogDensity = 0.03f;
        tunnel.fogStartDistance = 4.5f;
        tunnel.fogEndDistance = 28f;
        tunnel.animateFog = true;
        tunnel.fogPulseDistance = 3f;
        tunnel.fogPulseSpeed = 0.22f;
        tunnel.fogEnergyCompression = 5f;
        tunnel.fogPulseAmount = 0.55f;
        tunnel.hazeCardAlpha = 0.12f;
        tunnel.steamVentsPerSegment = 3;
        tunnel.steamBaseRate = 10f;
        tunnel.steamEnergyBoost = 18f;
        tunnel.steamPeakBoost = 12f;
        tunnel.steamStartSize = 0.44f;
        tunnel.steamLifetime = 1.9f;
        tunnel.darkenSceneLighting = true;
        tunnel.ambientLightColor = new Color(0.018f, 0.028f, 0.02f, 1f);
        tunnel.ambientIntensity = 0.28f;
        tunnel.reflectionIntensity = 0.08f;
        tunnel.maxDirectionalIntensity = 0.03f;
    }

    private static void ConfigureOrbField(Transform cameraTransform, OrbFieldController orbField)
    {
        Undo.RecordObject(orbField, "Configure Orb Field");
        orbField.followTarget = cameraTransform;
        orbField.orbCount = 54;
        orbField.spawnRadius = 14f;
        orbField.forwardSpread = 74f;
        orbField.recycleDistance = 34f;
        orbField.sizeRange = new Vector2(0.22f, 0.85f);
        orbField.speedRange = new Vector2(2.4f, 9.5f);
        orbField.lateralDrift = 1.9f;
        orbField.verticalDrift = 1.2f;
        orbField.directionBias = 0.5f;
        orbField.motionSmoothing = 3.4f;
        orbField.bounceIntensity = 1.05f;
        orbField.bounceRandomness = 0.22f;
        orbField.baseEmission = 0.9f;
        orbField.energyEmissionBoost = 1.6f;
        orbField.peakEmissionBoost = 1.85f;
        orbField.fractureEnabled = true;
        orbField.fragmentFallSpeed = 2.8f;
        orbField.fragmentLifetime = 1.8f;
        orbField.fragmentImpulse = 1.6f;
        orbField.fragmentSpread = 0.45f;
        orbField.enableLights = true;
        orbField.litOrbStride = 3;
        orbField.shadowedLightStride = 9;
        orbField.lightIntensity = 2.9f;
        orbField.lightRange = 6.8f;
        orbField.clampToCorridor = true;
        orbField.corridorHalfExtents = new Vector2(3.18f, 1.86f);
        orbField.corridorPadding = 0.3f;
    }

    private static void ConfigureSequence(AudioSource audioSource, CorridorFlyCamera flyCamera, InfiniteTunnelController tunnel, Transform clipRoot, FlightSequenceController sequence)
    {
        Undo.RecordObject(sequence, "Configure Flight Sequence");
        sequence.audioSource = audioSource;
        sequence.flyCamera = flyCamera;
        sequence.tunnel = tunnel;
        sequence.sequenceRoot = clipRoot;
        sequence.enableDoors = true;
        sequence.autoGenerateCues = true;
        sequence.autoDoorCount = 3;
    }

    private static void ConfigureDirector(AudioSource audioSource, CorridorFlyCamera flyCamera, InfiniteTunnelController tunnel, OrbFieldController orbField, FlightSpeedRuntimeUI speedUi, ClipCinematicDirector cinematicDirector)
    {
        Undo.RecordObject(cinematicDirector, "Configure Cinematic Director");
        cinematicDirector.audioSource = audioSource;
        cinematicDirector.flyCamera = flyCamera;
        cinematicDirector.tunnel = tunnel;
        cinematicDirector.orbField = orbField;
        cinematicDirector.runtimeUi = speedUi;
        cinematicDirector.trackTitle = "Lex Nox";
        cinematicDirector.composerAuthor = "Ostoletskyi";
        cinematicDirector.hideRuntimeUi = true;
        cinematicDirector.showCaption = true;
        cinematicDirector.captionMargin = new Vector2(122f, 38f);
        cinematicDirector.captionTitleSize = 28f;
        cinematicDirector.captionAuthorSize = 18f;
        cinematicDirector.captionShowStartTime = 0.35f;
        cinematicDirector.captionShowEndTime = 12f;
        cinematicDirector.captionFadeInTime = 0.8f;
        cinematicDirector.captionFadeOutTime = 1.1f;
        cinematicDirector.introDuration = 3.8f;
        cinematicDirector.introSpeedMultiplier = 0.62f;
        cinematicDirector.lateralFrameDrift = 0.01f;
        cinematicDirector.verticalFrameDrift = 0.004f;
        cinematicDirector.depthFrameDrift = 0.002f;
        cinematicDirector.cinematicBlend = 0.02f;
        cinematicDirector.yawDriftMultiplier = 0.1f;
        cinematicDirector.pitchDriftMultiplier = 0.1f;
        cinematicDirector.rollDriftMultiplier = 0.12f;
        cinematicDirector.driftFrequency = 0.18f;
        cinematicDirector.accentFrequency = 0.28f;
        cinematicDirector.finaleDuration = 5f;
        cinematicDirector.finaleSlowdown = 0.82f;
    }

    private static void ConfigureLighting(Camera mainCamera)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 8f;
        RenderSettings.fogEndDistance = 40f;
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.fogColor = new Color(0.015f, 0.025f, 0.045f, 1f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.012f, 0.016f, 0.025f, 1f);
        RenderSettings.ambientIntensity = 0.16f;
        RenderSettings.reflectionIntensity = 0.05f;

        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.004f, 0.006f, 0.012f, 1f);
        }

        Light[] lights = UnityEngine.Object.FindObjectsOfType<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                Undo.RecordObject(lights[i], "Dim Directional Light");
                lights[i].intensity = Mathf.Min(lights[i].intensity, 0.03f);
                lights[i].shadows = LightShadows.None;
            }
        }
    }

    private static void EnsurePeakListener(AudioReactiveController controller, Component target, UnityAction callback)
    {
        if (target == null) return;
        RemovePersistentCalls(controller, "onPeak", target, callback.Method.Name);
        UnityEventTools.AddPersistentListener(controller.onPeak, callback);
    }

    private static void EnsureEnergyListener(AudioReactiveController controller, Component target, UnityAction<float> callback)
    {
        if (target == null) return;
        RemovePersistentCalls(controller, "onEnergy", target, callback.Method.Name);
        UnityEventTools.AddPersistentListener(controller.onEnergy, callback);
    }

    private static void EnsureBeatListener(AudioReactiveController controller, Component target, UnityAction callback)
    {
        if (target == null) return;
        RemovePersistentCalls(controller, "onBeat", target, callback.Method.Name);
        UnityEventTools.AddPersistentListener(controller.onBeat, callback);
    }

    private static void RemovePersistentCalls(UnityEngine.Object owner, string eventPropertyPath, UnityEngine.Object target, string methodName)
    {
        if (owner == null || target == null) return;
        SerializedObject serializedObject = new SerializedObject(owner);
        SerializedProperty calls = serializedObject.FindProperty($"{eventPropertyPath}.m_PersistentCalls.m_Calls");
        if (calls == null || !calls.isArray) return;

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
