using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class InfiniteTunnelController : MonoBehaviour
{
    public enum Preset
    {
        Minimum,
        Gentle,
        Balanced,
        Punchy,
        Maximum
    }

    [System.Serializable]
    private sealed class SegmentData
    {
        public GameObject root;
        public float endZ;
        public LaserBeamReactive[] lasers;
        public EmissionReactive[] emissives;
        public LightReactive[] lights;
        public SteamVentReactive[] steamVents;
    }

    [Header("References")]
    public Transform cameraTransform;

    [Header("Generation")]
    public int visibleSegmentCount = 9;
    public int keepBehindCount = 3;
    public float segmentLength = 16f;
    public float seamOverlap = 0.65f;
    public float tunnelWidth = 8.8f;
    public float tunnelHeight = 5.6f;
    public float wallThickness = 0.34f;
    public bool disableLegacyTunnelOnStart = true;

    [Header("Path")]
    public float maxLateralOffset = 1.6f;
    public float lateralStep = 0.9f;
    public float turnNoiseScale = 0.21f;
    public float maxYaw = 5.5f;
    public bool clampPathToCenter = true;
    public float pathCenterSafetyMargin = 3.25f;

    [Header("Decor")]
    public int ribsPerSegment = 4;
    public int wallPanelsPerSide = 3;
    public int ceilingPanels = 2;
    public int serviceBlocksPerSide = 2;
    public float panelDepth = 0.22f;
    public float frameThickness = 0.22f;
    public float trimThickness = 0.12f;
    public int cableRunsPerSegment = 2;
    public int pipeRunsPerSegment = 2;
    public int supportStructuresPerSegment = 2;
    public int wallLightPairsPerSegment = 2;
    public int hazeCardsPerSegment = 2;

    [Header("Light Strips")]
    public int lightStripsPerSide = 2;
    public Color lightStripColor = new Color(0.18f, 0.62f, 1f, 1f);
    public float stripBaseEmission = 0.18f;
    public float stripEnergyEmission = 1.1f;
    public float stripPeakEmission = 1.35f;
    public bool stripAllowRainbow = true;
    public float stripHueShiftSpeed = 0.12f;
    public float stripHueRange = 0.08f;
    public float stripPulseWaveSpeed = 2.2f;
    public float stripPulseAmount = 0.22f;

    [Header("Laser")]
    public bool createLasers = true;
    public int laserEveryNthSegment = 5;
    [Range(1, 4)] public int lasersPerSegment = 1;
    public Color laserColor = new Color(1f, 0.84f, 0.16f, 1f);
    public float laserCoreWidth = 0.01f;
    public float laserGlowWidthMultiplier = 3.8f;
    public float laserScorchScale = 0.2f;
    public float laserScorchLifetime = 1.4f;

    [Header("Atmosphere")]
    public bool enableFog = true;
    public FogMode fogMode = FogMode.Linear;
    public Color fogColor = new Color(0.015f, 0.025f, 0.045f, 1f);
    public float fogDensity = 0.018f;
    public float fogStartDistance = 8f;
    public float fogEndDistance = 40f;
    public bool animateFog = true;
    public float fogPulseDistance = 3f;
    public float fogPulseSpeed = 0.22f;
    public float fogEnergyCompression = 5f;
    public float fogPulseAmount = 0.45f;
    public float hazeCardAlpha = 0.08f;
    public bool darkenSceneLighting = true;
    public Color ambientLightColor = new Color(0.012f, 0.016f, 0.025f, 1f);
    public float ambientIntensity = 0.16f;
    public float reflectionIntensity = 0.05f;
    public float maxDirectionalIntensity = 0.03f;

    [Header("Steam")]
    public int steamVentsPerSegment = 2;
    public float steamBaseRate = 8f;
    public float steamEnergyBoost = 16f;
    public float steamPeakBoost = 10f;
    public float steamStartSize = 0.4f;
    public float steamLifetime = 1.8f;

    private readonly Queue<SegmentData> activeSegments = new Queue<SegmentData>();
    private readonly List<Material> runtimeMaterials = new List<Material>();

    private Transform runtimeRoot;
    private int nextSegmentIndex;
    private float nextSegmentCenterZ;
    private float currentOffset;
    private float previousOffset;
    private float currentEnergy;
    private float peakFogPulse;
    private float beatFogPulse;

    private Material structureMaterial;
    private Material panelMaterial;
    private Material braceMaterial;
    private Material trimMaterial;
    private Material hazeMaterial;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        runtimeRoot = EnsureChild(transform, "RuntimeTunnelRoot");

        if (disableLegacyTunnelOnStart)
        {
            DisableLegacyTunnel();
        }

        ApplyAtmosphere();
        CreateSharedMaterials();
        RebuildInitialSegments();
    }

    public void ForceRebuild()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        runtimeRoot = EnsureChild(transform, "RuntimeTunnelRoot");
        ApplyAtmosphere();
        ReleaseRuntimeMaterials();
        CreateSharedMaterials();
        RebuildInitialSegments();
    }

    private void OnDestroy()
    {
        ReleaseRuntimeMaterials();
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);

        foreach (SegmentData segment in activeSegments)
        {
            PropagateEnergy(segment, currentEnergy);
        }
    }

    public void OnPeak()
    {
        foreach (SegmentData segment in activeSegments)
        {
            PropagatePeak(segment);
        }

        peakFogPulse = Mathf.Max(peakFogPulse, 1f);
    }

    public void OnBeat()
    {
        foreach (SegmentData segment in activeSegments)
        {
            PropagateBeat(segment);
        }

        beatFogPulse = Mathf.Max(beatFogPulse, 1f);
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                visibleSegmentCount = 7;
                keepBehindCount = 2;
                segmentLength = 14f;
                seamOverlap = 0.35f;
                tunnelWidth = 7.8f;
                tunnelHeight = 4.8f;
                wallThickness = 0.28f;
                maxLateralOffset = 0.8f;
                lateralStep = 0.45f;
                turnNoiseScale = 0.15f;
                maxYaw = 2.5f;
                clampPathToCenter = true;
                pathCenterSafetyMargin = 3.2f;
                ribsPerSegment = 3;
                wallPanelsPerSide = 2;
                ceilingPanels = 1;
                serviceBlocksPerSide = 1;
                panelDepth = 0.16f;
                frameThickness = 0.18f;
                trimThickness = 0.08f;
                lightStripsPerSide = 1;
                lightStripColor = new Color(0.16f, 0.5f, 0.92f, 1f);
                stripBaseEmission = 0.1f;
                stripEnergyEmission = 0.7f;
                stripPeakEmission = 0.95f;
                createLasers = true;
                laserEveryNthSegment = 7;
                laserColor = new Color(1f, 0.82f, 0.22f, 1f);
                enableFog = true;
                fogMode = FogMode.Linear;
                fogColor = new Color(0.018f, 0.024f, 0.036f, 1f);
                fogStartDistance = 14f;
                fogEndDistance = 52f;
                fogPulseAmount = 0.2f;
                steamVentsPerSegment = 1;
                break;

            case Preset.Gentle:
                visibleSegmentCount = 8;
                keepBehindCount = 2;
                segmentLength = 15f;
                seamOverlap = 0.45f;
                tunnelWidth = 8.2f;
                tunnelHeight = 5.1f;
                wallThickness = 0.3f;
                maxLateralOffset = 1.1f;
                lateralStep = 0.65f;
                turnNoiseScale = 0.17f;
                maxYaw = 3.5f;
                clampPathToCenter = true;
                pathCenterSafetyMargin = 3.2f;
                ribsPerSegment = 3;
                wallPanelsPerSide = 2;
                ceilingPanels = 2;
                serviceBlocksPerSide = 1;
                panelDepth = 0.18f;
                frameThickness = 0.2f;
                trimThickness = 0.1f;
                lightStripsPerSide = 2;
                lightStripColor = new Color(0.18f, 0.56f, 0.95f, 1f);
                stripBaseEmission = 0.14f;
                stripEnergyEmission = 0.85f;
                stripPeakEmission = 1.15f;
                createLasers = true;
                laserEveryNthSegment = 6;
                laserColor = new Color(1f, 0.84f, 0.18f, 1f);
                enableFog = true;
                fogMode = FogMode.Linear;
                fogColor = new Color(0.017f, 0.025f, 0.042f, 1f);
                fogStartDistance = 11f;
                fogEndDistance = 46f;
                fogPulseAmount = 0.28f;
                steamVentsPerSegment = 1;
                break;

            case Preset.Balanced:
                visibleSegmentCount = 9;
                keepBehindCount = 3;
                segmentLength = 16f;
                seamOverlap = 0.65f;
                tunnelWidth = 8.8f;
                tunnelHeight = 5.6f;
                wallThickness = 0.34f;
                maxLateralOffset = 1.6f;
                lateralStep = 0.9f;
                turnNoiseScale = 0.21f;
                maxYaw = 5.5f;
                clampPathToCenter = true;
                pathCenterSafetyMargin = 3.15f;
                ribsPerSegment = 4;
                wallPanelsPerSide = 3;
                ceilingPanels = 2;
                serviceBlocksPerSide = 2;
                panelDepth = 0.22f;
                frameThickness = 0.22f;
                trimThickness = 0.12f;
                lightStripsPerSide = 2;
                lightStripColor = new Color(0.18f, 0.62f, 1f, 1f);
                stripBaseEmission = 0.18f;
                stripEnergyEmission = 1.1f;
                stripPeakEmission = 1.35f;
                createLasers = true;
                laserEveryNthSegment = 5;
                laserColor = new Color(1f, 0.84f, 0.16f, 1f);
                enableFog = true;
                fogMode = FogMode.Linear;
                fogColor = new Color(0.015f, 0.025f, 0.045f, 1f);
                fogStartDistance = 8f;
                fogEndDistance = 40f;
                fogPulseAmount = 0.45f;
                steamVentsPerSegment = 2;
                break;

            case Preset.Punchy:
                visibleSegmentCount = 10;
                keepBehindCount = 3;
                segmentLength = 17f;
                seamOverlap = 0.72f;
                tunnelWidth = 9.4f;
                tunnelHeight = 5.9f;
                wallThickness = 0.36f;
                maxLateralOffset = 2.1f;
                lateralStep = 1.15f;
                turnNoiseScale = 0.24f;
                maxYaw = 6.8f;
                clampPathToCenter = true;
                pathCenterSafetyMargin = 3f;
                ribsPerSegment = 4;
                wallPanelsPerSide = 3;
                ceilingPanels = 3;
                serviceBlocksPerSide = 2;
                panelDepth = 0.24f;
                frameThickness = 0.24f;
                trimThickness = 0.14f;
                lightStripsPerSide = 2;
                lightStripColor = new Color(0.2f, 0.68f, 1f, 1f);
                stripBaseEmission = 0.24f;
                stripEnergyEmission = 1.35f;
                stripPeakEmission = 1.6f;
                createLasers = true;
                laserEveryNthSegment = 4;
                laserColor = new Color(1f, 0.87f, 0.13f, 1f);
                enableFog = true;
                fogMode = FogMode.Linear;
                fogColor = new Color(0.013f, 0.023f, 0.044f, 1f);
                fogStartDistance = 7f;
                fogEndDistance = 36f;
                fogPulseAmount = 0.58f;
                steamVentsPerSegment = 3;
                break;

            case Preset.Maximum:
                visibleSegmentCount = 11;
                keepBehindCount = 3;
                segmentLength = 18f;
                seamOverlap = 0.85f;
                tunnelWidth = 10f;
                tunnelHeight = 6.2f;
                wallThickness = 0.38f;
                maxLateralOffset = 2.6f;
                lateralStep = 1.4f;
                turnNoiseScale = 0.28f;
                maxYaw = 8.2f;
                clampPathToCenter = true;
                pathCenterSafetyMargin = 2.85f;
                ribsPerSegment = 5;
                wallPanelsPerSide = 4;
                ceilingPanels = 3;
                serviceBlocksPerSide = 3;
                panelDepth = 0.26f;
                frameThickness = 0.26f;
                trimThickness = 0.16f;
                lightStripsPerSide = 2;
                lightStripColor = new Color(0.24f, 0.74f, 1f, 1f);
                stripBaseEmission = 0.28f;
                stripEnergyEmission = 1.55f;
                stripPeakEmission = 1.9f;
                createLasers = true;
                laserEveryNthSegment = 4;
                laserColor = new Color(1f, 0.9f, 0.1f, 1f);
                enableFog = true;
                fogMode = FogMode.Linear;
                fogColor = new Color(0.012f, 0.022f, 0.042f, 1f);
                fogStartDistance = 6f;
                fogEndDistance = 32f;
                fogPulseAmount = 0.72f;
                steamVentsPerSegment = 4;
                break;
        }
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            return;
        }

        peakFogPulse = Mathf.Lerp(peakFogPulse, 0f, Time.deltaTime * 3.6f);
        beatFogPulse = Mathf.Lerp(beatFogPulse, 0f, Time.deltaTime * 5.4f);
        ApplyAnimatedFog();

        while (cameraTransform.position.z + segmentLength * visibleSegmentCount > nextSegmentCenterZ)
        {
            SpawnNextSegment();
        }

        while (activeSegments.Count > 0 && activeSegments.Peek().endZ < cameraTransform.position.z - segmentLength * keepBehindCount)
        {
            SegmentData segment = activeSegments.Dequeue();
            if (segment.root != null)
            {
                SafeDestroy(segment.root);
            }
        }
    }

    private void RebuildInitialSegments()
    {
        while (activeSegments.Count > 0)
        {
            SegmentData segment = activeSegments.Dequeue();
            if (segment.root != null)
            {
                SafeDestroy(segment.root);
            }
        }

        for (int i = runtimeRoot.childCount - 1; i >= 0; i--)
        {
            SafeDestroy(runtimeRoot.GetChild(i).gameObject);
        }

        nextSegmentIndex = 0;
        currentOffset = 0f;
        previousOffset = 0f;

        float startZ = cameraTransform != null ? cameraTransform.position.z - segmentLength * 2f : -segmentLength * 2f;
        nextSegmentCenterZ = startZ;

        for (int i = 0; i < visibleSegmentCount + keepBehindCount + 2; i++)
        {
            SpawnNextSegment();
        }
    }

    private void SpawnNextSegment()
    {
        float noise = Mathf.PerlinNoise(nextSegmentIndex * turnNoiseScale, 0f) * 2f - 1f;
        float targetOffset = noise * maxLateralOffset;
        currentOffset = Mathf.MoveTowards(currentOffset, targetOffset, lateralStep);
        if (clampPathToCenter)
        {
            currentOffset = Mathf.Clamp(currentOffset, -GetSafePathOffset(), GetSafePathOffset());
        }

        float yaw = Mathf.Clamp((currentOffset - previousOffset) * 2.5f, -maxYaw, maxYaw);
        Vector3 segmentPosition = new Vector3(currentOffset, 0f, nextSegmentCenterZ);
        Quaternion segmentRotation = Quaternion.Euler(0f, yaw, 0f);

        GameObject segmentRoot = new GameObject($"RuntimeTunnelSegment_{nextSegmentIndex:000}");
        segmentRoot.transform.SetParent(runtimeRoot, false);
        segmentRoot.transform.position = segmentPosition;
        segmentRoot.transform.rotation = segmentRotation;

        BuildSegment(segmentRoot.transform, nextSegmentIndex);

        var data = new SegmentData
        {
            root = segmentRoot,
            endZ = nextSegmentCenterZ + segmentLength * 0.5f + seamOverlap,
            lasers = segmentRoot.GetComponentsInChildren<LaserBeamReactive>(true),
            emissives = segmentRoot.GetComponentsInChildren<EmissionReactive>(true),
            lights = segmentRoot.GetComponentsInChildren<LightReactive>(true),
            steamVents = segmentRoot.GetComponentsInChildren<SteamVentReactive>(true)
        };

        PropagateEnergy(data, currentEnergy);

        activeSegments.Enqueue(data);
        previousOffset = currentOffset;
        nextSegmentIndex++;
        nextSegmentCenterZ += segmentLength;
    }

    private void BuildSegment(Transform segmentRoot, int segmentIndex)
    {
        float halfWidth = tunnelWidth * 0.5f;
        float halfHeight = tunnelHeight * 0.5f;
        float segmentSpan = segmentLength + seamOverlap * 2f;

        CreateBox(segmentRoot, "Floor", new Vector3(0f, -halfHeight, 0f), new Vector3(tunnelWidth, wallThickness, segmentSpan), structureMaterial);
        CreateBox(segmentRoot, "Ceiling", new Vector3(0f, halfHeight, 0f), new Vector3(tunnelWidth, wallThickness, segmentSpan), structureMaterial);
        CreateBox(segmentRoot, "Wall_Left", new Vector3(-halfWidth, 0f, 0f), new Vector3(wallThickness, tunnelHeight, segmentSpan), structureMaterial);
        CreateBox(segmentRoot, "Wall_Right", new Vector3(halfWidth, 0f, 0f), new Vector3(wallThickness, tunnelHeight, segmentSpan), structureMaterial);

        CreateBox(segmentRoot, "FloorSpine", new Vector3(0f, -halfHeight + 0.12f, 0f), new Vector3(tunnelWidth * 0.18f, trimThickness, segmentSpan * 0.96f), braceMaterial);
        CreateBox(segmentRoot, "CeilingSpine", new Vector3(0f, halfHeight - 0.12f, 0f), new Vector3(tunnelWidth * 0.26f, trimThickness, segmentSpan * 0.96f), trimMaterial);
        CreateBox(segmentRoot, "FloorRail_Left", new Vector3(-halfWidth * 0.36f, -halfHeight + 0.06f, 0f), new Vector3(trimThickness, trimThickness, segmentSpan * 0.94f), trimMaterial);
        CreateBox(segmentRoot, "FloorRail_Right", new Vector3(halfWidth * 0.36f, -halfHeight + 0.06f, 0f), new Vector3(trimThickness, trimThickness, segmentSpan * 0.94f), trimMaterial);

        CreateDoorFrame(segmentRoot, "Frame_Back", -segmentLength * 0.5f, halfWidth, halfHeight);
        CreateDoorFrame(segmentRoot, "Frame_Front", segmentLength * 0.5f, halfWidth, halfHeight);

        for (int i = 0; i < ribsPerSegment; i++)
        {
            float t = ribsPerSegment == 1 ? 0.5f : i / (float)(ribsPerSegment - 1);
            float z = Mathf.Lerp(-segmentLength * 0.35f, segmentLength * 0.35f, t);
            CreateBox(segmentRoot, $"Rib_Top_{i}", new Vector3(0f, halfHeight - 0.22f, z), new Vector3(tunnelWidth * 0.86f, trimThickness, 0.24f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Bottom_{i}", new Vector3(0f, -halfHeight + 0.22f, z), new Vector3(tunnelWidth * 0.8f, trimThickness, 0.24f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Left_{i}", new Vector3(-halfWidth + 0.22f, 0f, z), new Vector3(trimThickness, tunnelHeight * 0.82f, 0.24f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Right_{i}", new Vector3(halfWidth - 0.22f, 0f, z), new Vector3(trimThickness, tunnelHeight * 0.82f, 0.24f), braceMaterial);
        }

        for (int i = 0; i < wallPanelsPerSide; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.34f, segmentLength * 0.34f, (i + 0.5f) / wallPanelsPerSide);
            CreateBox(segmentRoot, $"Panel_Left_{i}", new Vector3(-halfWidth + 0.18f, 0.18f, z), new Vector3(panelDepth, 1.45f, 1.65f), panelMaterial);
            CreateBox(segmentRoot, $"Panel_Right_{i}", new Vector3(halfWidth - 0.18f, -0.18f, z), new Vector3(panelDepth, 1.3f, 1.55f), panelMaterial);
        }

        for (int i = 0; i < serviceBlocksPerSide; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.28f, segmentLength * 0.28f, serviceBlocksPerSide == 1 ? 0.5f : i / (float)(serviceBlocksPerSide - 1));
            CreateBox(segmentRoot, $"Service_Left_{i}", new Vector3(-halfWidth + 0.45f, -1.15f + i * 0.32f, z), new Vector3(0.55f, 0.6f, 0.8f), braceMaterial);
            CreateBox(segmentRoot, $"Service_Right_{i}", new Vector3(halfWidth - 0.45f, 1.1f - i * 0.28f, z), new Vector3(0.48f, 0.52f, 0.72f), braceMaterial);
        }

        for (int i = 0; i < ceilingPanels; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.24f, segmentLength * 0.24f, ceilingPanels == 1 ? 0.5f : i / (float)(ceilingPanels - 1));
            CreateBox(segmentRoot, $"CeilingPanel_{i}", new Vector3(0f, halfHeight - 0.18f, z), new Vector3(tunnelWidth * 0.44f, panelDepth, 1.45f), panelMaterial);
        }

        CreateIndustrialDressings(segmentRoot, halfWidth, halfHeight, segmentSpan, segmentIndex);
        CreateReactiveStrips(segmentRoot, halfWidth, halfHeight, segmentSpan, segmentIndex);
        CreateWallLights(segmentRoot, halfWidth, halfHeight, segmentIndex);
        CreateHazeCards(segmentRoot, halfWidth, halfHeight, segmentSpan, segmentIndex);
        CreateSteamVents(segmentRoot, halfWidth, halfHeight, segmentIndex);

        if (createLasers && laserEveryNthSegment > 0 && segmentIndex % laserEveryNthSegment == 1)
        {
            int laserCount = Mathf.Max(1, lasersPerSegment);
            for (int i = 0; i < laserCount; i++)
            {
                bool fromLeft = ((segmentIndex + i) % 2) == 0;
                CreateLaser(segmentRoot, $"{(fromLeft ? "Laser_Left" : "Laser_Right")}_{i}", fromLeft, halfWidth, segmentIndex, i, laserCount);
            }
        }
    }

    private void CreateReactiveStrips(Transform segmentRoot, float halfWidth, float halfHeight, float segmentSpan, int segmentIndex)
    {
        float zScale = segmentSpan * 0.92f;

        for (int i = 0; i < lightStripsPerSide; i++)
        {
            float y = Mathf.Lerp(-halfHeight * 0.36f, halfHeight * 0.36f, lightStripsPerSide == 1 ? 0.5f : i / (float)(lightStripsPerSide - 1));

            CreateReactiveStrip(segmentRoot, $"LightStrip_Left_{i}", new Vector3(-halfWidth + 0.11f, y, 0f), new Vector3(0.09f, 0.26f, zScale), segmentIndex * 0.37f + i * 0.21f);
            CreateReactiveStrip(segmentRoot, $"LightStrip_Right_{i}", new Vector3(halfWidth - 0.11f, y, 0f), new Vector3(0.09f, 0.26f, zScale), segmentIndex * 0.41f + i * 0.23f);
        }

        CreateReactiveStrip(segmentRoot, "GuideStrip_Top", new Vector3(0f, halfHeight - 0.09f, 0f), new Vector3(tunnelWidth * 0.3f, 0.06f, zScale * 0.94f), segmentIndex * 0.33f + 0.9f);
        CreateReactiveStrip(segmentRoot, "GuideStrip_Bottom", new Vector3(0f, -halfHeight + 0.09f, 0f), new Vector3(tunnelWidth * 0.24f, 0.05f, zScale * 0.9f), segmentIndex * 0.29f + 0.6f);
    }

    private void CreateReactiveStrip(Transform parent, string name, Vector3 localPosition, Vector3 localScale, float phase)
    {
        GameObject strip = CreateBox(parent, name, localPosition, localScale, trimMaterial);
        Renderer stripRenderer = strip.GetComponent<Renderer>();
        EmissionReactive emission = strip.AddComponent<EmissionReactive>();
        emission.targetRenderer = stripRenderer;
        emission.emissionColor = lightStripColor * (0.85f + Mathf.Repeat(phase, 0.35f));
        emission.baseEmission = stripBaseEmission * 0.12f;
        emission.energyMultiplier = stripEnergyEmission * 1.6f;
        emission.peakBoost = stripPeakEmission * 1.2f;
        emission.peakDecay = 7f;
        emission.beatBoost = stripPeakEmission * 1.45f;
        emission.beatDecay = 12f;
        emission.smoothSpeed = 9f;
        emission.maxEmission = stripBaseEmission + stripEnergyEmission * 1.8f + stripPeakEmission * 1.8f + emission.beatBoost + 2.2f;
        emission.allowRainbow = stripAllowRainbow;
        emission.hueShiftSpeed = stripHueShiftSpeed + Mathf.Repeat(phase, 0.06f);
        emission.hueRange = stripHueRange;
        emission.pulseWaveSpeed = stripPulseWaveSpeed + Mathf.Repeat(phase, 0.5f);
        emission.pulseAmount = Mathf.Clamp01(0.72f + stripPulseAmount * 0.35f);
    }

    private void CreateIndustrialDressings(Transform segmentRoot, float halfWidth, float halfHeight, float segmentSpan, int segmentIndex)
    {
        for (int i = 0; i < cableRunsPerSegment; i++)
        {
            float x = Mathf.Lerp(-halfWidth * 0.5f, halfWidth * 0.5f, cableRunsPerSegment == 1 ? 0.5f : i / (float)(cableRunsPerSegment - 1));
            float y = halfHeight - 0.48f - i * 0.12f;
            CreateCylinder(segmentRoot, $"Cable_{i}", new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.04f, segmentSpan * 0.5f, 0.04f), trimMaterial);
        }

        for (int i = 0; i < pipeRunsPerSegment; i++)
        {
            float x = Mathf.Lerp(-halfWidth * 0.3f, halfWidth * 0.3f, pipeRunsPerSegment == 1 ? 0.5f : i / (float)(pipeRunsPerSegment - 1));
            CreateCylinder(segmentRoot, $"Pipe_{i}", new Vector3(x, halfHeight - 0.42f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.14f + i * 0.03f, segmentSpan * 0.5f, 0.14f + i * 0.03f), braceMaterial);
        }

        for (int i = 0; i < supportStructuresPerSegment; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.25f, segmentLength * 0.25f, supportStructuresPerSegment == 1 ? 0.5f : i / (float)(supportStructuresPerSegment - 1));
            CreateBox(segmentRoot, $"SupportTop_{i}", new Vector3(0f, halfHeight - 0.45f, z), new Vector3(tunnelWidth * 0.64f, 0.08f, 0.22f), braceMaterial);
            CreateBox(segmentRoot, $"SupportLeft_{i}", new Vector3(-halfWidth * 0.56f, 0.9f, z), new Vector3(0.08f, 1.1f, 0.22f), braceMaterial);
            CreateBox(segmentRoot, $"SupportRight_{i}", new Vector3(halfWidth * 0.56f, 0.9f, z), new Vector3(0.08f, 1.1f, 0.22f), braceMaterial);
            GameObject leftBlock = CreateBox(segmentRoot, $"SupportBlock_Left_{i}", new Vector3(-halfWidth + 0.22f, 0.35f, z), new Vector3(0.26f, 0.52f, 0.34f), panelMaterial);
            GameObject rightBlock = CreateBox(segmentRoot, $"SupportBlock_Right_{i}", new Vector3(halfWidth - 0.22f, -0.3f, z), new Vector3(0.26f, 0.48f, 0.34f), panelMaterial);
            CreateAccentModule(leftBlock.transform, $"SupportAccent_Left_{i}", true, segmentIndex * 0.24f + i * 0.18f);
            CreateAccentModule(rightBlock.transform, $"SupportAccent_Right_{i}", false, segmentIndex * 0.29f + i * 0.16f);
        }
    }

    private void CreateWallLights(Transform segmentRoot, float halfWidth, float halfHeight, int segmentIndex)
    {
        for (int i = 0; i < wallLightPairsPerSegment; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.28f, segmentLength * 0.28f, wallLightPairsPerSegment == 1 ? 0.5f : i / (float)(wallLightPairsPerSegment - 1));
            CreateWallLight(segmentRoot, $"WallLight_Left_{i}", new Vector3(-halfWidth + 0.18f, halfHeight * 0.2f, z), true, segmentIndex * 0.31f + i * 0.17f);
            CreateWallLight(segmentRoot, $"WallLight_Right_{i}", new Vector3(halfWidth - 0.18f, -halfHeight * 0.08f, z), false, segmentIndex * 0.37f + i * 0.19f);
        }
    }

    private void CreateWallLight(Transform parent, string name, Vector3 localPosition, bool leftSide, float phase)
    {
        GameObject housing = CreateBox(parent, $"{name}_Housing", localPosition, new Vector3(0.18f, 0.28f, 0.42f), panelMaterial);
        CreateBox(housing.transform, $"{name}_Bracket", new Vector3(leftSide ? 0.08f : -0.08f, 0f, 0f), new Vector3(0.05f, 0.18f, 0.28f), braceMaterial);
        GameObject lightBar = CreateBox(housing.transform, $"{name}_Bar", new Vector3(0f, 0f, 0.12f), new Vector3(0.04f, 0.18f, 0.12f), trimMaterial);
        EmissionReactive emission = lightBar.AddComponent<EmissionReactive>();
        emission.targetRenderer = lightBar.GetComponent<Renderer>();
        emission.emissionColor = Color.Lerp(lightStripColor, new Color(1f, 0.8f, 0.3f, 1f), 0.12f + Mathf.Repeat(phase, 0.14f));
        emission.baseEmission = stripBaseEmission * 0.08f;
        emission.energyMultiplier = stripEnergyEmission * 1.25f;
        emission.peakBoost = stripPeakEmission * 1.2f;
        emission.beatBoost = stripPeakEmission * 1.5f;
        emission.beatDecay = 11f;
        emission.allowRainbow = stripAllowRainbow;
        emission.hueShiftSpeed = stripHueShiftSpeed * 0.75f;
        emission.hueRange = stripHueRange * 0.6f;
        emission.pulseWaveSpeed = stripPulseWaveSpeed * 0.8f;
        emission.pulseAmount = 0.82f;

        Light light = housing.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 5.6f;
        light.intensity = 0.12f;
        light.color = emission.emissionColor;
        light.shadows = LightShadows.None;
        LightReactive reactive = housing.AddComponent<LightReactive>();
        reactive.targetLight = light;
        reactive.baseIntensity = 0.04f;
        reactive.energyMultiplier = 2.8f;
        reactive.maxIntensity = 6.4f;
        reactive.peakBoost = 2.1f;
        reactive.beatBoost = 2.4f;
        reactive.peakDecay = 5.4f;
        reactive.smoothSpeed = 6.5f;
        reactive.pulseWaveSpeed = 3.2f;
        reactive.pulseAmount = 0.78f;
    }

    private void CreateAccentModule(Transform parent, string name, bool leftSide, float phase)
    {
        CreateBox(parent, $"{name}_Inset", new Vector3(leftSide ? 0.02f : -0.02f, 0f, 0.02f), new Vector3(0.03f, 0.3f, 0.22f), braceMaterial);
        GameObject bar = CreateBox(parent, $"{name}_Bar", new Vector3(0f, 0f, 0.2f), new Vector3(0.05f, 0.14f, 0.1f), trimMaterial);

        EmissionReactive emission = bar.AddComponent<EmissionReactive>();
        emission.targetRenderer = bar.GetComponent<Renderer>();
        emission.emissionColor = Color.Lerp(lightStripColor, Color.white, 0.18f + Mathf.Repeat(phase, 0.1f));
        emission.baseEmission = stripBaseEmission * 0.05f;
        emission.energyMultiplier = stripEnergyEmission * 0.85f;
        emission.peakBoost = stripPeakEmission * 0.9f;
        emission.beatBoost = stripPeakEmission * 1.1f;
        emission.maxEmission = stripBaseEmission + stripEnergyEmission * 1.2f + stripPeakEmission * 1.4f + 1.2f;
        emission.allowRainbow = false;
        emission.pulseWaveSpeed = stripPulseWaveSpeed * 0.7f;
        emission.pulseAmount = 0.8f;

        Light light = parent.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 4.2f;
        light.intensity = 0.06f;
        light.color = emission.emissionColor;
        light.shadows = LightShadows.None;

        LightReactive reactive = parent.gameObject.AddComponent<LightReactive>();
        reactive.targetLight = light;
        reactive.baseIntensity = 0.03f;
        reactive.energyMultiplier = 1.6f;
        reactive.maxIntensity = 3.2f;
        reactive.peakBoost = 1.15f;
        reactive.beatBoost = 1.5f;
        reactive.smoothSpeed = 6f;
        reactive.pulseWaveSpeed = 2.8f;
        reactive.pulseAmount = 0.72f;
    }

    private void CreateHazeCards(Transform segmentRoot, float halfWidth, float halfHeight, float segmentSpan, int segmentIndex)
    {
        if (hazeCardsPerSegment <= 0)
        {
            return;
        }

        for (int i = 0; i < hazeCardsPerSegment; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.2f, segmentLength * 0.2f, hazeCardsPerSegment == 1 ? 0.5f : i / (float)(hazeCardsPerSegment - 1));
            bool leftSide = (segmentIndex + i) % 2 == 0;
            float y = Mathf.Lerp(-halfHeight * 0.25f, halfHeight * 0.25f, Mathf.Repeat(segmentIndex * 0.23f + i * 0.37f, 1f));
            float sideSign = leftSide ? -1f : 1f;
            GameObject housing = CreateBox(segmentRoot, $"HazeModule_{i}", new Vector3(sideSign * (halfWidth - 0.16f), y, z), new Vector3(0.18f, 0.46f, 0.58f), panelMaterial);
            CreateBox(housing.transform, $"HazePlate_{i}", new Vector3(sideSign * -0.03f, 0f, 0.1f), new Vector3(0.04f, 0.32f, 0.24f), trimMaterial);
            GameObject glowBar = CreateBox(housing.transform, $"HazeGlow_{i}", new Vector3(0f, 0f, 0.18f), new Vector3(0.05f, 0.18f, 0.14f), trimMaterial);

            EmissionReactive emission = glowBar.AddComponent<EmissionReactive>();
            emission.targetRenderer = glowBar.GetComponent<Renderer>();
            emission.emissionColor = Color.Lerp(lightStripColor, new Color(0.85f, 0.95f, 1f, 1f), 0.28f);
            emission.baseEmission = stripBaseEmission * 0.04f;
            emission.energyMultiplier = stripEnergyEmission * 0.75f;
            emission.peakBoost = stripPeakEmission * 0.7f;
            emission.beatBoost = stripPeakEmission * 0.95f;
            emission.maxEmission = stripBaseEmission + stripEnergyEmission * 1.25f + stripPeakEmission * 1.25f + 1.6f;
            emission.allowRainbow = false;
            emission.pulseAmount = 0.76f;

            Light light = housing.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5.4f;
            light.intensity = 0.08f;
            light.color = emission.emissionColor;
            light.shadows = LightShadows.None;

            LightReactive reactive = housing.AddComponent<LightReactive>();
            reactive.targetLight = light;
            reactive.baseIntensity = 0.03f;
            reactive.energyMultiplier = 1.55f;
            reactive.maxIntensity = 3.8f;
            reactive.peakBoost = 1.1f;
            reactive.beatBoost = 1.35f;
            reactive.pulseWaveSpeed = 2.6f;
            reactive.pulseAmount = 0.74f;
        }
    }

    private void CreateSteamVents(Transform segmentRoot, float halfWidth, float halfHeight, int segmentIndex)
    {
        if (steamVentsPerSegment <= 0)
        {
            return;
        }

        for (int i = 0; i < steamVentsPerSegment; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.28f, segmentLength * 0.28f, steamVentsPerSegment == 1 ? 0.5f : i / (float)(steamVentsPerSegment - 1));
            float x = Mathf.Lerp(-halfWidth * 0.42f, halfWidth * 0.42f, Mathf.Repeat(segmentIndex * 0.31f + i * 0.5f, 1f));
            GameObject vent = CreateBox(segmentRoot, $"SteamVent_{i}", new Vector3(x, -halfHeight + 0.06f, z), new Vector3(0.42f, 0.08f, 0.52f), braceMaterial);
            CreateBox(vent.transform, $"SteamVentRim_{i}", new Vector3(0f, 0.03f, 0f), new Vector3(0.28f, 0.02f, 0.38f), trimMaterial);

            GameObject steamObject = new GameObject($"SteamEmitter_{i}");
            steamObject.transform.SetParent(vent.transform, false);
            steamObject.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ParticleSystem steam = steamObject.AddComponent<ParticleSystem>();
            ConfigureSteamParticles(steam);

            SteamVentReactive reactive = steamObject.AddComponent<SteamVentReactive>();
            reactive.targetParticleSystem = steam;
            reactive.baseRate = steamBaseRate;
            reactive.energyBoost = steamEnergyBoost;
            reactive.peakBoost = steamPeakBoost;
            reactive.beatBoost = steamPeakBoost * 0.45f;
            reactive.baseLifetime = steamLifetime;
            reactive.baseStartSize = steamStartSize;
        }
    }

    private void ConfigureSteamParticles(ParticleSystem steam)
    {
        var main = steam.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(steamLifetime * 0.7f, steamLifetime * 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(steamStartSize * 0.7f, steamStartSize * 1.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.9f, 1f, 0.12f), new Color(0.46f, 0.68f, 0.84f, 0.04f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 56;

        var emission = steam.emission;
        emission.enabled = true;
        emission.rateOverTime = steamBaseRate;

        var shape = steam.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.08f;

        var velocity = steam.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);

        var sizeOverLifetime = steam.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.4f, 0.75f),
            new Keyframe(1f, 1.25f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLifetime = steam.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.82f, 0.92f, 1f), 0f),
                new GradientColorKey(new Color(0.55f, 0.72f, 0.86f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.08f, 0f),
                new GradientAlphaKey(0.18f, 0.2f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private void CreateDoorFrame(Transform parent, string prefix, float z, float halfWidth, float halfHeight)
    {
        CreateBox(parent, $"{prefix}_Top", new Vector3(0f, halfHeight - 0.18f, z), new Vector3(tunnelWidth * 0.84f, frameThickness, frameThickness), braceMaterial);
        CreateBox(parent, $"{prefix}_Bottom", new Vector3(0f, -halfHeight + 0.18f, z), new Vector3(tunnelWidth * 0.74f, frameThickness, frameThickness), braceMaterial);
        CreateBox(parent, $"{prefix}_Left", new Vector3(-halfWidth + 0.18f, 0f, z), new Vector3(frameThickness, tunnelHeight * 0.82f, frameThickness), braceMaterial);
        CreateBox(parent, $"{prefix}_Right", new Vector3(halfWidth - 0.18f, 0f, z), new Vector3(frameThickness, tunnelHeight * 0.82f, frameThickness), braceMaterial);
    }

    private float GetSafePathOffset()
    {
        float halfWidth = tunnelWidth * 0.5f;
        float margin = Mathf.Clamp(pathCenterSafetyMargin, 0.5f, halfWidth - 0.1f);
        return Mathf.Max(0.2f, halfWidth - margin);
    }

    private void CreateLaser(Transform segmentRoot, string laserName, bool fromLeft, float halfWidth, int segmentIndex, int laserIndex, int laserCount)
    {
        float verticalT = laserCount == 1 ? 0.5f : laserIndex / (float)(laserCount - 1);
        float mountY = Mathf.Lerp(-1.1f, 1.15f, verticalT);
        float forwardBias = Mathf.Lerp(-0.24f, 0.26f, verticalT);
        GameObject mount = CreateBox(
            segmentRoot,
            $"{laserName}_Mount",
            new Vector3(fromLeft ? -halfWidth + 0.28f : halfWidth - 0.28f, mountY, forwardBias * segmentLength * 0.25f),
            new Vector3(0.46f, 0.3f, 0.46f),
            panelMaterial);

        GameObject laserObject = new GameObject(laserName);
        laserObject.transform.SetParent(mount.transform, false);
        laserObject.transform.localPosition = new Vector3(fromLeft ? 0.18f : -0.18f, 0f, 0f);
        laserObject.transform.localRotation = Quaternion.LookRotation(fromLeft ? new Vector3(1f, Mathf.Lerp(-0.22f, 0.14f, verticalT), 0.18f) : new Vector3(-1f, Mathf.Lerp(-0.22f, 0.14f, verticalT), 0.18f));

        LineRenderer lineRenderer = laserObject.AddComponent<LineRenderer>();
        LaserBeamReactive laser = laserObject.AddComponent<LaserBeamReactive>();
        laser.targetLineRenderer = lineRenderer;
        laser.beamOrigin = laserObject.transform;
        laser.useRaycast = true;
        laser.maxDistance = tunnelWidth * 1.45f;
        laser.baseColor = laserColor;
        laser.baseWidth = laserCoreWidth;
        laser.energyWidthBoost = 0.006f;
        laser.peakWidthBoost = 0.014f;
        laser.brightnessMultiplier = 4.2f;
        laser.flickerAmount = 0.05f;
        laser.glowWidthMultiplier = laserGlowWidthMultiplier;
        laser.glowAlpha = 0.3f;
        laser.glowBrightnessMultiplier = 1.7f;
        laser.sweepAngles = new Vector2(24f, 7f);
        laser.sweepFrequencies = new Vector2(0.24f, 0.14f);
        laser.sweepEnergyBoost = 0.32f;
        laser.sweepPhaseOffset = segmentIndex * 0.43f + laserIndex * 0.61f;
        laser.jitterAmount = 0.6f;
        laser.jitterFrequency = 14f;
        laser.energySmoothSpeed = 9f;
        laser.peakFlash = 0.48f;
        laser.peakDecay = 6.5f;
        laser.scannerLightBaseIntensity = 0.7f;
        laser.scannerLightEnergyBoost = 1.8f;
        laser.scannerLightPeakBoost = 2.2f;
        laser.scannerLightRange = 10.5f;
        laser.scannerLightSpotAngle = 30f;
        laser.impactFlashBaseIntensity = 1.1f;
        laser.impactFlashPeakBoost = 3.6f;
        laser.impactFlashRange = 3.4f;
        laser.scorchScale = laserScorchScale;
        laser.scorchLifetime = laserScorchLifetime;
        laser.impactSparks = CreateImpactSparks(laserObject.transform);
    }

    private ParticleSystem CreateImpactSparks(Transform parent)
    {
        GameObject sparkObject = new GameObject("ImpactSparks");
        sparkObject.transform.SetParent(parent, false);

        ParticleSystem sparks = sparkObject.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 0.35f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.96f, 1f), new Color(1f, 0.62f, 0.08f, 0.9f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 34;
        main.gravityModifier = 0.08f;

        var emission = sparks.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = sparks.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 28f;
        shape.radius = 0.03f;

        var colorOverLifetime = sparks.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f),
                new GradientColorKey(new Color(1f, 0.62f, 0.1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return sparks;
    }

    private void DisableLegacyTunnel()
    {
        string[] legacyNames =
        {
            "TunnelFloor",
            "TunnelCeiling",
            "TunnelWall_Left",
            "TunnelWall_Right",
            "TunnelBack",
            "LightStrip_Left_01",
            "LightStrip_Left_02",
            "LightStrip_Right_01",
            "LightStrip_Right_02"
        };

        for (int i = 0; i < legacyNames.Length; i++)
        {
            Transform child = transform.Find(legacyNames[i]);
            if (child != null)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void ApplyAtmosphere()
    {
        if (enableFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;
        }

        if (darkenSceneLighting)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientLightColor;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.reflectionIntensity = reflectionIntensity;

            Light[] sceneLights = FindObjectsOfType<Light>(true);
            for (int i = 0; i < sceneLights.Length; i++)
            {
                Light light = sceneLights[i];
                if (light != null && light.type == LightType.Directional)
                {
                    light.intensity = Mathf.Min(light.intensity, maxDirectionalIntensity);
                    light.shadows = LightShadows.None;
                }
            }
        }

        Camera activeCamera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : Camera.main;
        if (activeCamera != null)
        {
            activeCamera.clearFlags = CameraClearFlags.SolidColor;
            activeCamera.backgroundColor = new Color(0.004f, 0.006f, 0.012f, 1f);
        }
    }

    private void ApplyAnimatedFog()
    {
        if (!enableFog)
        {
            return;
        }

        if (!animateFog)
        {
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;
            return;
        }

        float pulseWave = Mathf.Sin(Time.time * fogPulseSpeed * Mathf.PI * 2f);
        float pulse = pulseWave * fogPulseDistance;
        float reactivePulse = currentEnergy * fogPulseAmount + peakFogPulse * 0.42f + beatFogPulse * 0.24f;
        RenderSettings.fogColor = Color.Lerp(fogColor * 0.84f, fogColor * 1.16f, Mathf.Clamp01(reactivePulse + 0.12f));
        RenderSettings.fogStartDistance = Mathf.Max(0f, fogStartDistance + pulse * 0.35f - peakFogPulse * 0.35f);
        RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogStartDistance + 1f, fogEndDistance + pulse - currentEnergy * fogEnergyCompression - reactivePulse * 2.2f);
        RenderSettings.fogDensity = fogDensity;
    }

    private void PropagateEnergy(SegmentData segment, float energy)
    {
        if (segment == null)
        {
            return;
        }

        if (segment.lasers != null)
        {
            for (int i = 0; i < segment.lasers.Length; i++)
            {
                if (segment.lasers[i] != null)
                {
                    segment.lasers[i].OnEnergy(energy);
                }
            }
        }

        if (segment.emissives != null)
        {
            for (int i = 0; i < segment.emissives.Length; i++)
            {
                if (segment.emissives[i] != null)
                {
                    segment.emissives[i].OnEnergy(energy);
                }
            }
        }

        if (segment.lights != null)
        {
            for (int i = 0; i < segment.lights.Length; i++)
            {
                if (segment.lights[i] != null)
                {
                    segment.lights[i].OnEnergy(energy);
                }
            }
        }

        if (segment.steamVents != null)
        {
            for (int i = 0; i < segment.steamVents.Length; i++)
            {
                if (segment.steamVents[i] != null)
                {
                    segment.steamVents[i].OnEnergy(energy);
                }
            }
        }
    }

    private void PropagatePeak(SegmentData segment)
    {
        if (segment == null)
        {
            return;
        }

        if (segment.lasers != null)
        {
            for (int i = 0; i < segment.lasers.Length; i++)
            {
                if (segment.lasers[i] != null)
                {
                    segment.lasers[i].OnPeak();
                }
            }
        }

        if (segment.emissives != null)
        {
            for (int i = 0; i < segment.emissives.Length; i++)
            {
                if (segment.emissives[i] != null)
                {
                    segment.emissives[i].OnPeak();
                }
            }
        }

        if (segment.lights != null)
        {
            for (int i = 0; i < segment.lights.Length; i++)
            {
                if (segment.lights[i] != null)
                {
                    segment.lights[i].OnPeak();
                }
            }
        }

        if (segment.steamVents != null)
        {
            for (int i = 0; i < segment.steamVents.Length; i++)
            {
                if (segment.steamVents[i] != null)
                {
                    segment.steamVents[i].OnPeak();
                }
            }
        }
    }

    private void PropagateBeat(SegmentData segment)
    {
        if (segment == null)
        {
            return;
        }

        if (segment.emissives != null)
        {
            for (int i = 0; i < segment.emissives.Length; i++)
            {
                if (segment.emissives[i] != null)
                {
                    segment.emissives[i].OnBeat();
                }
            }
        }

        if (segment.lights != null)
        {
            for (int i = 0; i < segment.lights.Length; i++)
            {
                if (segment.lights[i] != null)
                {
                    segment.lights[i].OnBeat();
                }
            }
        }

        if (segment.steamVents != null)
        {
            for (int i = 0; i < segment.steamVents.Length; i++)
            {
                if (segment.steamVents[i] != null)
                {
                    segment.steamVents[i].OnBeat();
                }
            }
        }
    }

    private void CreateSharedMaterials()
    {
        structureMaterial = CreateMaterial(new Color(0.028f, 0.032f, 0.038f, 1f), 0.08f);
        panelMaterial = CreateMaterial(new Color(0.05f, 0.055f, 0.062f, 1f), 0.12f);
        braceMaterial = CreateMaterial(new Color(0.095f, 0.1f, 0.11f, 1f), 0.16f);
        trimMaterial = CreateMaterial(new Color(0.018f, 0.022f, 0.026f, 1f), 0.18f);
        hazeMaterial = CreateTransparentMaterial(new Color(fogColor.r, fogColor.g, fogColor.b, hazeCardAlpha));
    }

    private Material CreateMaterial(Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }

        runtimeMaterials.Add(material);
        return material;
    }

    private Material CreateTransparentMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        material.SetFloat("_Surface", 1f);
        material.renderQueue = 3000;
        runtimeMaterials.Add(material);
        return material;
    }

    private void ReleaseRuntimeMaterials()
    {
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                SafeDestroy(runtimeMaterials[i]);
            }
        }

        runtimeMaterials.Clear();
    }

    private static void SafeDestroy(Object obj)
    {
        if (obj == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }

    private Transform EnsureChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            return child;
        }

        GameObject childObject = new GameObject(childName);
        childObject.transform.SetParent(parent, false);
        return childObject.transform;
    }

    private GameObject CreateBox(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localRotation = Quaternion.identity;
        box.transform.localScale = localScale;

        Renderer renderer = box.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        return box;
    }

    private GameObject CreateCylinder(Transform parent, string name, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = localPosition;
        cylinder.transform.localRotation = localRotation;
        cylinder.transform.localScale = localScale;

        Renderer renderer = cylinder.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        return cylinder;
    }
}
