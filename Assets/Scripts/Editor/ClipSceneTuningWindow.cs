using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class ClipSceneTuningWindow : EditorWindow
{
    private static readonly string[] PresetNames =
    {
        "01 Minimum",
        "02 Soft",
        "03 Light",
        "04 Balanced-",
        "05 Balanced",
        "06 Rich",
        "07 Punchy",
        "08 Heavy",
        "09 Extreme",
        "10 Maximum"
    };

    private CorridorFlyCamera flyCamera;
    private InfiniteTunnelController tunnel;
    private OrbFieldController orbField;
    private FlightSequenceController sequence;
    private ClipCinematicDirector director;
    private ClipPostProcessController postProcess;
    private Vector2 scroll;
    private int selectedPresetIndex = 4;

    [MenuItem("Tools/Clip Scene Tuning")]
    public static void Open()
    {
        GetWindow<ClipSceneTuningWindow>("Clip Scene Tuning");
    }

    private void OnFocus()
    {
        AutoFind();
    }

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        try
        {
            EditorGUILayout.LabelField("Scene Links", EditorStyles.boldLabel);
            flyCamera = (CorridorFlyCamera)EditorGUILayout.ObjectField("Fly Camera", flyCamera, typeof(CorridorFlyCamera), true);
            tunnel = (InfiniteTunnelController)EditorGUILayout.ObjectField("Tunnel", tunnel, typeof(InfiniteTunnelController), true);
            orbField = (OrbFieldController)EditorGUILayout.ObjectField("Orb Field", orbField, typeof(OrbFieldController), true);
            sequence = (FlightSequenceController)EditorGUILayout.ObjectField("Sequence", sequence, typeof(FlightSequenceController), true);
            director = (ClipCinematicDirector)EditorGUILayout.ObjectField("Director", director, typeof(ClipCinematicDirector), true);
            postProcess = (ClipPostProcessController)EditorGUILayout.ObjectField("Post FX", postProcess, typeof(ClipPostProcessController), true);

            if (GUILayout.Button("Find Scene Components"))
            {
                AutoFind();
            }

            DrawPresetBlock();
            DrawCameraBlock();
            DrawOrbBlock();
            DrawStripBlock();
            DrawSequenceBlock();
            DrawDirectorBlock();
            DrawPostProcessBlock();
        }
        finally
        {
            EditorGUILayout.EndScrollView();
        }
    }

    private void DrawPresetBlock()
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Intensity Presets", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("10 gradations from conservative to aggressive. Presets retune camera, tunnel, orb field, sequence and director together.", MessageType.None);

        EditorGUI.BeginChangeCheck();
        selectedPresetIndex = EditorGUILayout.IntSlider("Preset Level", selectedPresetIndex + 1, 1, 10) - 1;
        if (EditorGUI.EndChangeCheck())
        {
            ApplyPreset(selectedPresetIndex);
        }

        EditorGUILayout.LabelField("Current", PresetNames[Mathf.Clamp(selectedPresetIndex, 0, PresetNames.Length - 1)]);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply Selected Preset"))
        {
            ApplyPreset(selectedPresetIndex);
        }

        if (GUILayout.Button("Balanced"))
        {
            selectedPresetIndex = 4;
            ApplyPreset(selectedPresetIndex);
        }

        if (GUILayout.Button("Maximum"))
        {
            selectedPresetIndex = 9;
            ApplyPreset(selectedPresetIndex);
        }

        if (GUILayout.Button("Rebuild Scene"))
        {
            RefreshSceneObjects();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawCameraBlock()
    {
        if (flyCamera == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
        Undo.RecordObject(flyCamera, "Tune Fly Camera");
        flyCamera.speed = EditorGUILayout.Slider("Base Speed", flyCamera.speed, 0.5f, 14f);
        flyCamera.positionSmoothTime = EditorGUILayout.Slider("Pos Smooth", flyCamera.positionSmoothTime, 0.03f, 0.45f);
        flyCamera.rotationSmoothSpeed = EditorGUILayout.Slider("Rot Smooth", flyCamera.rotationSmoothSpeed, 1f, 18f);
        flyCamera.sequenceSpeedSmooth = EditorGUILayout.Slider("Seq Smooth", flyCamera.sequenceSpeedSmooth, 0.5f, 12f);
        flyCamera.enableManualInput = EditorGUILayout.Toggle("Manual Input", flyCamera.enableManualInput);
        flyCamera.inputSensitivity = EditorGUILayout.Slider("Input Sensitivity", flyCamera.inputSensitivity, 0.1f, 3f);
        flyCamera.moveAcceleration = EditorGUILayout.Slider("Move Accel", flyCamera.moveAcceleration, 0.5f, 24f);
        flyCamera.moveDamping = EditorGUILayout.Slider("Move Damping", flyCamera.moveDamping, 0.5f, 18f);
        flyCamera.maxMoveSpeed = EditorGUILayout.Slider("Max Move Speed", flyCamera.maxMoveSpeed, 0.1f, 12f);
        flyCamera.rollAcceleration = EditorGUILayout.Slider("Roll Accel", flyCamera.rollAcceleration, 2f, 180f);
        flyCamera.rollDamping = EditorGUILayout.Slider("Roll Damping", flyCamera.rollDamping, 0.5f, 20f);
        flyCamera.maxRollSpeed = EditorGUILayout.Slider("Max Roll Speed", flyCamera.maxRollSpeed, 1f, 180f);
        flyCamera.corridorHalfExtents = EditorGUILayout.Vector2Field("Corridor Half Extents", flyCamera.corridorHalfExtents);
        flyCamera.corridorPadding = EditorGUILayout.Slider("Corridor Padding", flyCamera.corridorPadding, 0.1f, 0.8f);
        EditorUtility.SetDirty(flyCamera);
    }

    private void DrawOrbBlock()
    {
        if (orbField == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Orb Field", EditorStyles.boldLabel);
        Undo.RecordObject(orbField, "Tune Orb Field");
        orbField.orbCount = EditorGUILayout.IntSlider("Orb Count", orbField.orbCount, 4, 120);
        orbField.speedRange = EditorGUILayout.Vector2Field("Orb Speed", orbField.speedRange);
        orbField.lightIntensity = EditorGUILayout.Slider("Orb Light", orbField.lightIntensity, 0f, 8f);
        orbField.spawnRadius = EditorGUILayout.Slider("Spawn Radius", orbField.spawnRadius, 4f, 36f);
        orbField.forwardSpread = EditorGUILayout.Slider("Depth Spread", orbField.forwardSpread, 12f, 120f);
        orbField.bounceIntensity = EditorGUILayout.Slider("Bounce Intensity", orbField.bounceIntensity, 0.2f, 2.5f);
        orbField.bounceRandomness = EditorGUILayout.Slider("Bounce Random", orbField.bounceRandomness, 0f, 1.5f);
        orbField.fractureEnabled = EditorGUILayout.Toggle("Fracture Enabled", orbField.fractureEnabled);
        orbField.fragmentFallSpeed = EditorGUILayout.Slider("Fragment Fall Speed", orbField.fragmentFallSpeed, 0.2f, 8f);
        orbField.fragmentLifetime = EditorGUILayout.Slider("Fragment Lifetime", orbField.fragmentLifetime, 0.2f, 6f);
        orbField.fragmentImpulse = EditorGUILayout.Slider("Fragment Impulse", orbField.fragmentImpulse, 0.1f, 6f);
        EditorUtility.SetDirty(orbField);
    }

    private void DrawStripBlock()
    {
        if (tunnel == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Wall Strips", EditorStyles.boldLabel);
        Undo.RecordObject(tunnel, "Tune Tunnel Strips");
        tunnel.stripAllowRainbow = EditorGUILayout.Toggle("Rainbow", tunnel.stripAllowRainbow);
        tunnel.stripBaseEmission = EditorGUILayout.Slider("Base Emission", tunnel.stripBaseEmission, 0f, 2f);
        tunnel.stripEnergyEmission = EditorGUILayout.Slider("Energy Boost", tunnel.stripEnergyEmission, 0f, 6f);
        tunnel.stripPeakEmission = EditorGUILayout.Slider("Peak Boost", tunnel.stripPeakEmission, 0f, 6f);
        tunnel.lightStripsPerSide = EditorGUILayout.IntSlider("Strips Per Side", tunnel.lightStripsPerSide, 1, 6);
        tunnel.stripHueShiftSpeed = EditorGUILayout.Slider("Hue Speed", tunnel.stripHueShiftSpeed, 0f, 1f);
        tunnel.stripPulseAmount = EditorGUILayout.Slider("Pulse Amount", tunnel.stripPulseAmount, 0f, 1f);
        tunnel.fogDensity = EditorGUILayout.Slider("Fog Density", tunnel.fogDensity, 0f, 0.06f);
        tunnel.fogStartDistance = EditorGUILayout.Slider("Fog Start", tunnel.fogStartDistance, 0f, 30f);
        tunnel.fogEndDistance = EditorGUILayout.Slider("Fog End", tunnel.fogEndDistance, 8f, 90f);
        tunnel.fogPulseAmount = EditorGUILayout.Slider("Fog Pulse Amount", tunnel.fogPulseAmount, 0f, 1.5f);
        tunnel.fogPulseSpeed = EditorGUILayout.Slider("Fog Pulse Speed", tunnel.fogPulseSpeed, 0f, 2f);
        tunnel.laserEveryNthSegment = EditorGUILayout.IntSlider("Laser Every N", tunnel.laserEveryNthSegment, 1, 10);
        tunnel.lasersPerSegment = EditorGUILayout.IntSlider("Lasers Per Segment", tunnel.lasersPerSegment, 1, 4);
        tunnel.laserCoreWidth = EditorGUILayout.Slider("Laser Core Width", tunnel.laserCoreWidth, 0.002f, 0.04f);
        tunnel.laserGlowWidthMultiplier = EditorGUILayout.Slider("Laser Glow Width", tunnel.laserGlowWidthMultiplier, 1f, 8f);
        tunnel.laserScorchScale = EditorGUILayout.Slider("Laser Trail Scale", tunnel.laserScorchScale, 0.03f, 0.6f);
        tunnel.laserScorchLifetime = EditorGUILayout.Slider("Laser Trail Life", tunnel.laserScorchLifetime, 0.2f, 4f);
        tunnel.wallLightPairsPerSegment = EditorGUILayout.IntSlider("Wall Lights", tunnel.wallLightPairsPerSegment, 0, 6);
        tunnel.supportStructuresPerSegment = EditorGUILayout.IntSlider("Support Structures", tunnel.supportStructuresPerSegment, 0, 5);
        tunnel.cableRunsPerSegment = EditorGUILayout.IntSlider("Cable Runs", tunnel.cableRunsPerSegment, 0, 5);
        tunnel.pipeRunsPerSegment = EditorGUILayout.IntSlider("Pipe Runs", tunnel.pipeRunsPerSegment, 0, 5);
        tunnel.hazeCardsPerSegment = EditorGUILayout.IntSlider("Haze Cards", tunnel.hazeCardsPerSegment, 0, 6);
        tunnel.hazeCardAlpha = EditorGUILayout.Slider("Haze Alpha", tunnel.hazeCardAlpha, 0f, 0.25f);
        tunnel.steamVentsPerSegment = EditorGUILayout.IntSlider("Steam Vents", tunnel.steamVentsPerSegment, 0, 6);
        tunnel.steamBaseRate = EditorGUILayout.Slider("Steam Amount", tunnel.steamBaseRate, 0f, 40f);
        tunnel.steamEnergyBoost = EditorGUILayout.Slider("Steam Density", tunnel.steamEnergyBoost, 0f, 40f);
        tunnel.steamPeakBoost = EditorGUILayout.Slider("Steam Peak Boost", tunnel.steamPeakBoost, 0f, 30f);
        tunnel.maxLateralOffset = EditorGUILayout.Slider("Path Lateral", tunnel.maxLateralOffset, 0f, 2.2f);
        tunnel.maxYaw = EditorGUILayout.Slider("Path Yaw", tunnel.maxYaw, 0f, 5f);
        tunnel.pathCenterSafetyMargin = EditorGUILayout.Slider("Path Safety Margin", tunnel.pathCenterSafetyMargin, 2.2f, 4f);
        EditorUtility.SetDirty(tunnel);
    }

    private void DrawSequenceBlock()
    {
        if (sequence == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Sequence", EditorStyles.boldLabel);
        Undo.RecordObject(sequence, "Tune Flight Sequence");
        sequence.enableDoors = EditorGUILayout.Toggle("Enable Doors", sequence.enableDoors);
        sequence.autoDoorCount = EditorGUILayout.IntSlider("Door Count", sequence.autoDoorCount, 1, 4);
        sequence.autoGenerateCues = EditorGUILayout.Toggle("Auto Cues", sequence.autoGenerateCues);
        EditorUtility.SetDirty(sequence);
    }

    private void DrawDirectorBlock()
    {
        if (director == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Director", EditorStyles.boldLabel);
        Undo.RecordObject(director, "Tune Clip Director");
        director.trackTitle = EditorGUILayout.TextField("Track Title", director.trackTitle);
        director.composerAuthor = EditorGUILayout.TextField("Composer / Author", director.composerAuthor);
        director.showCaption = EditorGUILayout.Toggle("Show Caption", director.showCaption);
        director.hideRuntimeUi = EditorGUILayout.Toggle("Hide Runtime UI", director.hideRuntimeUi);
        director.captionTitleSize = EditorGUILayout.Slider("Caption Title Size", director.captionTitleSize, 18f, 40f);
        director.captionAuthorSize = EditorGUILayout.Slider("Caption Author Size", director.captionAuthorSize, 12f, 26f);
        director.captionMargin = EditorGUILayout.Vector2Field("Caption Margin", director.captionMargin);
        director.captionShowStartTime = EditorGUILayout.Slider("Text Show Start", director.captionShowStartTime, 0f, 60f);
        director.captionShowEndTime = EditorGUILayout.Slider("Text Show End", director.captionShowEndTime, 0f, 120f);
        director.captionFadeInTime = EditorGUILayout.Slider("Fade In", director.captionFadeInTime, 0f, 8f);
        director.captionFadeOutTime = EditorGUILayout.Slider("Fade Out", director.captionFadeOutTime, 0f, 8f);
        director.introDuration = EditorGUILayout.Slider("Intro Duration", director.introDuration, 1f, 10f);
        director.cinematicBlend = EditorGUILayout.Slider("Main Blend", director.cinematicBlend, 0f, 0.7f);
        director.lateralFrameDrift = EditorGUILayout.Slider("Frame Drift X", director.lateralFrameDrift, 0f, 1.2f);
        director.verticalFrameDrift = EditorGUILayout.Slider("Frame Drift Y", director.verticalFrameDrift, 0f, 0.5f);
        director.depthFrameDrift = EditorGUILayout.Slider("Frame Drift Z", director.depthFrameDrift, 0f, 0.2f);
        director.yawDriftMultiplier = EditorGUILayout.Slider("Yaw Drift", director.yawDriftMultiplier, 0f, 8f);
        director.pitchDriftMultiplier = EditorGUILayout.Slider("Pitch Drift", director.pitchDriftMultiplier, 0f, 8f);
        director.rollDriftMultiplier = EditorGUILayout.Slider("Roll Drift", director.rollDriftMultiplier, 0f, 8f);
        director.finaleDuration = EditorGUILayout.Slider("Finale Duration", director.finaleDuration, 2f, 14f);
        director.finaleSlowdown = EditorGUILayout.Slider("Finale Slowdown", director.finaleSlowdown, 0.5f, 1f);
        EditorUtility.SetDirty(director);
    }

    private void DrawPostProcessBlock()
    {
        if (postProcess == null) return;
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Post FX", EditorStyles.boldLabel);
        Undo.RecordObject(postProcess, "Tune Clip Post FX");
        postProcess.enableRoundedCorners = EditorGUILayout.Toggle("Rounded Corners", postProcess.enableRoundedCorners);
        postProcess.vignetteIntensity = EditorGUILayout.Slider("Corner Intensity", postProcess.vignetteIntensity, 0f, 0.7f);
        postProcess.vignetteSmoothness = EditorGUILayout.Slider("Corner Smoothness", postProcess.vignetteSmoothness, 0.05f, 1f);
        postProcess.enableBloom = EditorGUILayout.Toggle("Bloom", postProcess.enableBloom);
        postProcess.bloomIntensity = EditorGUILayout.Slider("Bloom Intensity", postProcess.bloomIntensity, 0f, 3f);
        postProcess.bloomThreshold = EditorGUILayout.Slider("Bloom Threshold", postProcess.bloomThreshold, 0f, 3f);
        postProcess.enableBokeh = EditorGUILayout.Toggle("Bokeh DOF", postProcess.enableBokeh);
        postProcess.focusDistance = EditorGUILayout.Slider("Focus Distance", postProcess.focusDistance, 0.1f, 25f);
        postProcess.aperture = EditorGUILayout.Slider("Aperture", postProcess.aperture, 1f, 32f);
        postProcess.focalLength = EditorGUILayout.Slider("Focal Length", postProcess.focalLength, 10f, 120f);
        if (GUILayout.Button("Apply Post FX"))
        {
            postProcess.Apply();
        }
        EditorUtility.SetDirty(postProcess);
    }

    private void AutoFind()
    {
        if (flyCamera == null && Camera.main != null) flyCamera = Camera.main.GetComponent<CorridorFlyCamera>();
        if (tunnel == null) tunnel = FindObjectOfType<InfiniteTunnelController>();
        if (orbField == null) orbField = FindObjectOfType<OrbFieldController>();
        if (sequence == null) sequence = FindObjectOfType<FlightSequenceController>();
        if (director == null) director = FindObjectOfType<ClipCinematicDirector>();
        if (postProcess == null && Camera.main != null) postProcess = Camera.main.GetComponent<ClipPostProcessController>();
        if (orbField != null && orbField.followTarget == null && Camera.main != null) orbField.followTarget = Camera.main.transform;
        Repaint();
    }

    private void ApplyPreset(int presetIndex)
    {
        AutoFind();
        if (flyCamera == null && tunnel == null && orbField == null && sequence == null && director == null && postProcess == null)
        {
            return;
        }

        float t = Mathf.Clamp01(presetIndex / 9f);

        if (flyCamera != null)
        {
            Undo.RecordObject(flyCamera, "Apply Clip Scene Preset");
            flyCamera.speed = Mathf.Lerp(4.2f, 6.8f, t);
            flyCamera.positionSmoothTime = Mathf.Lerp(0.24f, 0.16f, t);
            flyCamera.rotationSmoothSpeed = Mathf.Lerp(5.4f, 7.2f, t);
            flyCamera.sequenceSpeedSmooth = Mathf.Lerp(1.9f, 3f, t);
            flyCamera.energySpeedBoost = Mathf.Lerp(0.15f, 0.45f, t);
            flyCamera.peakSpeedBoost = Mathf.Lerp(0.2f, 0.6f, t);
            flyCamera.enableManualInput = true;
            flyCamera.inputSensitivity = Mathf.Lerp(0.85f, 1.2f, t);
            flyCamera.moveAcceleration = Mathf.Lerp(5f, 14f, t);
            flyCamera.moveDamping = Mathf.Lerp(4.5f, 9f, t);
            flyCamera.maxMoveSpeed = Mathf.Lerp(1.8f, 4.2f, t);
            flyCamera.rollAcceleration = Mathf.Lerp(26f, 70f, t);
            flyCamera.rollDamping = Mathf.Lerp(4.6f, 9.5f, t);
            flyCamera.maxRollSpeed = Mathf.Lerp(18f, 52f, t);
            flyCamera.swayAmplitude = Vector2.zero;
            flyCamera.swayFrequency = Vector2.Lerp(new Vector2(0.08f, 0.14f), new Vector2(0.11f, 0.19f), t);
            flyCamera.energySwayBoost = 0f;
            flyCamera.rollAmplitude = 0f;
            flyCamera.yawAmplitude = 0f;
            flyCamera.pitchAmplitude = 0f;
            flyCamera.clampToCorridor = true;
            flyCamera.corridorHalfExtents = Vector2.Lerp(new Vector2(3f, 1.75f), new Vector2(3.25f, 1.9f), t);
            flyCamera.corridorPadding = Mathf.Lerp(0.46f, 0.36f, t);
            EditorUtility.SetDirty(flyCamera);
        }

        if (orbField != null)
        {
            Undo.RecordObject(orbField, "Apply Clip Scene Preset");
            orbField.orbCount = Mathf.RoundToInt(Mathf.Lerp(10f, 58f, t));
            orbField.speedRange = new Vector2(Mathf.Lerp(1.1f, 2.8f, t), Mathf.Lerp(3.8f, 8.4f, t));
            orbField.lightIntensity = Mathf.Lerp(0.6f, 2.7f, t);
            orbField.spawnRadius = Mathf.Lerp(6f, 14f, t);
            orbField.forwardSpread = Mathf.Lerp(22f, 70f, t);
            orbField.lateralDrift = Mathf.Lerp(0.35f, 1.2f, t);
            orbField.verticalDrift = Mathf.Lerp(0.18f, 0.85f, t);
            orbField.motionSmoothing = Mathf.Lerp(1.8f, 3.4f, t);
            orbField.bounceIntensity = Mathf.Lerp(0.75f, 1.25f, t);
            orbField.bounceRandomness = Mathf.Lerp(0.08f, 0.32f, t);
            orbField.baseEmission = Mathf.Lerp(0.24f, 0.95f, t);
            orbField.energyEmissionBoost = Mathf.Lerp(0.55f, 1.45f, t);
            orbField.peakEmissionBoost = Mathf.Lerp(0.65f, 1.9f, t);
            orbField.fractureEnabled = presetIndex >= 2;
            orbField.fragmentFallSpeed = Mathf.Lerp(1.4f, 3.6f, t);
            orbField.fragmentLifetime = Mathf.Lerp(0.8f, 2.2f, t);
            orbField.fragmentImpulse = Mathf.Lerp(0.8f, 2.2f, t);
            orbField.litOrbStride = Mathf.RoundToInt(Mathf.Lerp(8f, 3f, t));
            orbField.shadowedLightStride = Mathf.RoundToInt(Mathf.Lerp(22f, 10f, t));
            orbField.lightRange = Mathf.Lerp(2.8f, 6.6f, t);
            orbField.clampToCorridor = true;
            orbField.corridorHalfExtents = Vector2.Lerp(new Vector2(3.02f, 1.76f), new Vector2(3.3f, 1.92f), t);
            orbField.corridorPadding = Mathf.Lerp(0.38f, 0.28f, t);
            EditorUtility.SetDirty(orbField);
        }

        if (tunnel != null)
        {
            Undo.RecordObject(tunnel, "Apply Clip Scene Preset");
            tunnel.stripAllowRainbow = presetIndex >= 3;
            tunnel.lightStripsPerSide = Mathf.RoundToInt(Mathf.Lerp(2f, 4f, t));
            tunnel.stripBaseEmission = Mathf.Lerp(0.12f, 0.42f, t);
            tunnel.stripEnergyEmission = Mathf.Lerp(0.6f, 2.2f, t);
            tunnel.stripPeakEmission = Mathf.Lerp(0.9f, 2.8f, t);
            tunnel.stripHueShiftSpeed = Mathf.Lerp(0f, 0.32f, t);
            tunnel.stripPulseAmount = Mathf.Lerp(0.1f, 0.36f, t);
            tunnel.fogDensity = Mathf.Lerp(0.012f, 0.03f, t);
            tunnel.fogStartDistance = Mathf.Lerp(13f, 5f, t);
            tunnel.fogEndDistance = Mathf.Lerp(48f, 28f, t);
            tunnel.fogPulseAmount = Mathf.Lerp(0.18f, 0.9f, t);
            tunnel.fogPulseSpeed = Mathf.Lerp(0.12f, 0.5f, t);
            tunnel.laserEveryNthSegment = Mathf.RoundToInt(Mathf.Lerp(6f, 1f, t));
            tunnel.lasersPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 3f, t));
            tunnel.laserCoreWidth = Mathf.Lerp(0.018f, 0.008f, t);
            tunnel.laserGlowWidthMultiplier = Mathf.Lerp(2f, 4.8f, t);
            tunnel.laserScorchScale = Mathf.Lerp(0.08f, 0.28f, t);
            tunnel.laserScorchLifetime = Mathf.Lerp(0.55f, 2.2f, t);
            tunnel.wallLightPairsPerSegment = Mathf.RoundToInt(Mathf.Lerp(2f, 6f, t));
            tunnel.supportStructuresPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 3f, t));
            tunnel.cableRunsPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 3f, t));
            tunnel.pipeRunsPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 3f, t));
            tunnel.hazeCardsPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 4f, t));
            tunnel.hazeCardAlpha = Mathf.Lerp(0.04f, 0.12f, t);
            tunnel.steamVentsPerSegment = Mathf.RoundToInt(Mathf.Lerp(1f, 4f, t));
            tunnel.steamBaseRate = Mathf.Lerp(4f, 16f, t);
            tunnel.steamEnergyBoost = Mathf.Lerp(8f, 24f, t);
            tunnel.steamPeakBoost = Mathf.Lerp(4f, 16f, t);
            tunnel.maxLateralOffset = Mathf.Lerp(0.35f, 0.95f, t);
            tunnel.maxYaw = Mathf.Lerp(0.8f, 2.2f, t);
            tunnel.clampPathToCenter = true;
            tunnel.pathCenterSafetyMargin = Mathf.Lerp(3.55f, 3.05f, t);
            EditorUtility.SetDirty(tunnel);
        }

        if (sequence != null)
        {
            Undo.RecordObject(sequence, "Apply Clip Scene Preset");
            sequence.enableDoors = true;
            sequence.autoGenerateCues = true;
            sequence.autoDoorCount = Mathf.RoundToInt(Mathf.Lerp(1f, 3f, t));
            EditorUtility.SetDirty(sequence);
        }

        if (director != null)
        {
            Undo.RecordObject(director, "Apply Clip Scene Preset");
            director.hideRuntimeUi = true;
            director.showCaption = true;
            director.captionMargin = Vector2.Lerp(new Vector2(138f, 42f), new Vector2(110f, 34f), t);
            director.captionTitleSize = Mathf.Lerp(24f, 30f, t);
            director.captionAuthorSize = Mathf.Lerp(15f, 19f, t);
            director.captionShowStartTime = 0.25f;
            director.captionShowEndTime = Mathf.Lerp(9f, 16f, t);
            director.captionFadeInTime = Mathf.Lerp(0.4f, 1f, t);
            director.captionFadeOutTime = Mathf.Lerp(0.7f, 1.6f, t);
            director.introDuration = Mathf.Lerp(2.2f, 5.5f, t);
            director.introSpeedMultiplier = Mathf.Lerp(0.8f, 0.55f, t);
            director.cinematicBlend = Mathf.Lerp(0f, 0.04f, t);
            director.lateralFrameDrift = Mathf.Lerp(0f, 0.025f, t);
            director.verticalFrameDrift = Mathf.Lerp(0f, 0.012f, t);
            director.depthFrameDrift = Mathf.Lerp(0f, 0.006f, t);
            director.yawDriftMultiplier = Mathf.Lerp(0f, 0.2f, t);
            director.pitchDriftMultiplier = Mathf.Lerp(0f, 0.25f, t);
            director.rollDriftMultiplier = Mathf.Lerp(0f, 0.3f, t);
            director.driftFrequency = Mathf.Lerp(0.11f, 0.22f, t);
            director.accentFrequency = Mathf.Lerp(0.18f, 0.3f, t);
            director.finaleDuration = Mathf.Lerp(3.5f, 6.4f, t);
            director.finaleSlowdown = Mathf.Lerp(0.94f, 0.8f, t);
            EditorUtility.SetDirty(director);
        }

        if (postProcess != null)
        {
            Undo.RecordObject(postProcess, "Apply Clip Scene Preset");
            postProcess.enableRoundedCorners = true;
            postProcess.vignetteIntensity = Mathf.Lerp(0.26f, 0.4f, t);
            postProcess.vignetteSmoothness = Mathf.Lerp(0.72f, 0.84f, t);
            postProcess.enableBloom = true;
            postProcess.bloomIntensity = Mathf.Lerp(0.55f, 1.15f, t);
            postProcess.bloomThreshold = Mathf.Lerp(1.2f, 0.95f, t);
            postProcess.enableBokeh = presetIndex >= 3;
            postProcess.focusDistance = Mathf.Lerp(10f, 7f, t);
            postProcess.aperture = Mathf.Lerp(14f, 22f, t);
            postProcess.focalLength = Mathf.Lerp(50f, 72f, t);
            postProcess.Apply();
            EditorUtility.SetDirty(postProcess);
        }

        RefreshSceneObjects();
        Repaint();
    }

    private void RefreshSceneObjects()
    {
        if (tunnel != null)
        {
            tunnel.ForceRebuild();
            EditorUtility.SetDirty(tunnel);
        }

        if (orbField != null)
        {
            orbField.ForceRebuild();
            EditorUtility.SetDirty(orbField);
        }

        if (sequence != null)
        {
            sequence.ForceRefresh();
            EditorUtility.SetDirty(sequence);
        }

        if (flyCamera != null)
        {
            EditorUtility.SetDirty(flyCamera);
        }

        if (director != null)
        {
            EditorUtility.SetDirty(director);
        }

        if (postProcess != null)
        {
            postProcess.Apply();
            EditorUtility.SetDirty(postProcess);
        }

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().IsValid())
        {
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
