using System.Collections.Generic;
using UnityEngine;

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
        public LaserBeamReactive laser;
    }

    [Header("References")]
    public Transform cameraTransform;

    [Header("Generation")]
    public int visibleSegmentCount = 8;
    public int keepBehindCount = 2;
    public float segmentLength = 18f;
    public float tunnelWidth = 10f;
    public float tunnelHeight = 6f;
    public float wallThickness = 0.25f;
    public bool disableLegacyTunnelOnStart = true;

    [Header("Path")]
    public float maxLateralOffset = 2.4f;
    public float lateralStep = 1.15f;
    public float turnNoiseScale = 0.27f;
    public float maxYaw = 8f;

    [Header("Decor")]
    public int ribsPerSegment = 3;
    public int wallPanelsPerSide = 3;
    public int ceilingPanels = 2;
    public float panelDepth = 0.18f;

    [Header("Laser")]
    public bool createLasers = true;
    public int laserEveryNthSegment = 4;
    public Color laserColor = new Color(1f, 0.85f, 0.18f, 1f);

    [Header("Atmosphere")]
    public bool enableFog = true;
    public Color fogColor = new Color(0.05f, 0.08f, 0.07f, 1f);
    public float fogDensity = 0.014f;

    private readonly Queue<SegmentData> activeSegments = new Queue<SegmentData>();
    private readonly List<Material> runtimeMaterials = new List<Material>();

    private Transform runtimeRoot;
    private int nextSegmentIndex;
    private float nextSegmentCenterZ;
    private float currentOffset;
    private float previousOffset;
    private float currentEnergy;

    private Material structureMaterial;
    private Material panelMaterial;
    private Material braceMaterial;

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

        if (enableFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = fogColor;
        }

        CreateSharedMaterials();
        RebuildInitialSegments();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                Destroy(runtimeMaterials[i]);
            }
        }

        runtimeMaterials.Clear();
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);

        foreach (SegmentData segment in activeSegments)
        {
            if (segment.laser != null)
            {
                segment.laser.OnEnergy(currentEnergy);
            }
        }
    }

    public void OnPeak()
    {
        foreach (SegmentData segment in activeSegments)
        {
            if (segment.laser != null)
            {
                segment.laser.OnPeak();
            }
        }
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                visibleSegmentCount = 6;
                keepBehindCount = 2;
                segmentLength = 16f;
                tunnelWidth = 8.5f;
                tunnelHeight = 5f;
                wallThickness = 0.22f;
                maxLateralOffset = 1.1f;
                lateralStep = 0.55f;
                turnNoiseScale = 0.18f;
                maxYaw = 3.5f;
                ribsPerSegment = 2;
                wallPanelsPerSide = 2;
                ceilingPanels = 1;
                panelDepth = 0.12f;
                createLasers = true;
                laserEveryNthSegment = 6;
                laserColor = new Color(1f, 0.82f, 0.26f, 1f);
                enableFog = true;
                fogColor = new Color(0.045f, 0.06f, 0.06f, 1f);
                fogDensity = 0.01f;
                break;

            case Preset.Gentle:
                visibleSegmentCount = 7;
                keepBehindCount = 2;
                segmentLength = 17f;
                tunnelWidth = 9.2f;
                tunnelHeight = 5.6f;
                wallThickness = 0.24f;
                maxLateralOffset = 1.6f;
                lateralStep = 0.8f;
                turnNoiseScale = 0.22f;
                maxYaw = 5f;
                ribsPerSegment = 3;
                wallPanelsPerSide = 2;
                ceilingPanels = 2;
                panelDepth = 0.15f;
                createLasers = true;
                laserEveryNthSegment = 5;
                laserColor = new Color(1f, 0.84f, 0.2f, 1f);
                enableFog = true;
                fogColor = new Color(0.048f, 0.07f, 0.065f, 1f);
                fogDensity = 0.012f;
                break;

            case Preset.Balanced:
                visibleSegmentCount = 8;
                keepBehindCount = 2;
                segmentLength = 18f;
                tunnelWidth = 10f;
                tunnelHeight = 6f;
                wallThickness = 0.25f;
                maxLateralOffset = 2.4f;
                lateralStep = 1.15f;
                turnNoiseScale = 0.27f;
                maxYaw = 8f;
                ribsPerSegment = 3;
                wallPanelsPerSide = 3;
                ceilingPanels = 2;
                panelDepth = 0.18f;
                createLasers = true;
                laserEveryNthSegment = 4;
                laserColor = new Color(1f, 0.85f, 0.18f, 1f);
                enableFog = true;
                fogColor = new Color(0.05f, 0.08f, 0.07f, 1f);
                fogDensity = 0.014f;
                break;

            case Preset.Punchy:
                visibleSegmentCount = 9;
                keepBehindCount = 3;
                segmentLength = 19f;
                tunnelWidth = 10.8f;
                tunnelHeight = 6.4f;
                wallThickness = 0.27f;
                maxLateralOffset = 3.1f;
                lateralStep = 1.45f;
                turnNoiseScale = 0.31f;
                maxYaw = 10f;
                ribsPerSegment = 4;
                wallPanelsPerSide = 3;
                ceilingPanels = 3;
                panelDepth = 0.2f;
                createLasers = true;
                laserEveryNthSegment = 3;
                laserColor = new Color(1f, 0.88f, 0.16f, 1f);
                enableFog = true;
                fogColor = new Color(0.055f, 0.085f, 0.075f, 1f);
                fogDensity = 0.016f;
                break;

            case Preset.Maximum:
                visibleSegmentCount = 10;
                keepBehindCount = 3;
                segmentLength = 20f;
                tunnelWidth = 11.6f;
                tunnelHeight = 6.8f;
                wallThickness = 0.3f;
                maxLateralOffset = 4f;
                lateralStep = 1.8f;
                turnNoiseScale = 0.36f;
                maxYaw = 12f;
                ribsPerSegment = 4;
                wallPanelsPerSide = 4;
                ceilingPanels = 3;
                panelDepth = 0.24f;
                createLasers = true;
                laserEveryNthSegment = 2;
                laserColor = new Color(1f, 0.92f, 0.12f, 1f);
                enableFog = true;
                fogColor = new Color(0.06f, 0.09f, 0.08f, 1f);
                fogDensity = 0.018f;
                break;
        }
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            return;
        }

        while (cameraTransform.position.z + segmentLength * visibleSegmentCount > nextSegmentCenterZ)
        {
            SpawnNextSegment();
        }

        while (activeSegments.Count > 0 && activeSegments.Peek().endZ < cameraTransform.position.z - segmentLength * keepBehindCount)
        {
            SegmentData segment = activeSegments.Dequeue();
            if (segment.root != null)
            {
                Destroy(segment.root);
            }
        }
    }

    private void RebuildInitialSegments()
    {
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

        float yaw = Mathf.Clamp((currentOffset - previousOffset) * 2.8f, -maxYaw, maxYaw);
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
            endZ = nextSegmentCenterZ + segmentLength * 0.5f,
            laser = segmentRoot.GetComponentInChildren<LaserBeamReactive>()
        };

        if (data.laser != null)
        {
            data.laser.OnEnergy(currentEnergy);
        }

        activeSegments.Enqueue(data);
        previousOffset = currentOffset;
        nextSegmentIndex++;
        nextSegmentCenterZ += segmentLength;
    }

    private void BuildSegment(Transform segmentRoot, int segmentIndex)
    {
        float halfWidth = tunnelWidth * 0.5f;
        float halfHeight = tunnelHeight * 0.5f;

        CreateBox(segmentRoot, "Floor", new Vector3(0f, -halfHeight, 0f), new Vector3(tunnelWidth, wallThickness, segmentLength), structureMaterial);
        CreateBox(segmentRoot, "Ceiling", new Vector3(0f, halfHeight, 0f), new Vector3(tunnelWidth, wallThickness, segmentLength), structureMaterial);
        CreateBox(segmentRoot, "Wall_Left", new Vector3(-halfWidth, 0f, 0f), new Vector3(wallThickness, tunnelHeight, segmentLength), structureMaterial);
        CreateBox(segmentRoot, "Wall_Right", new Vector3(halfWidth, 0f, 0f), new Vector3(wallThickness, tunnelHeight, segmentLength), structureMaterial);

        for (int i = 0; i < ribsPerSegment; i++)
        {
            float t = ribsPerSegment == 1 ? 0.5f : i / (float)(ribsPerSegment - 1);
            float z = Mathf.Lerp(-segmentLength * 0.42f, segmentLength * 0.42f, t);
            CreateBox(segmentRoot, $"Rib_Top_{i}", new Vector3(0f, halfHeight - 0.1f, z), new Vector3(tunnelWidth * 0.92f, 0.12f, 0.18f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Bottom_{i}", new Vector3(0f, -halfHeight + 0.1f, z), new Vector3(tunnelWidth * 0.92f, 0.12f, 0.18f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Left_{i}", new Vector3(-halfWidth + 0.1f, 0f, z), new Vector3(0.12f, tunnelHeight * 0.88f, 0.18f), braceMaterial);
            CreateBox(segmentRoot, $"Rib_Right_{i}", new Vector3(halfWidth - 0.1f, 0f, z), new Vector3(0.12f, tunnelHeight * 0.88f, 0.18f), braceMaterial);
        }

        for (int i = 0; i < wallPanelsPerSide; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.36f, segmentLength * 0.36f, (i + 0.5f) / wallPanelsPerSide);
            CreateBox(segmentRoot, $"Panel_Left_{i}", new Vector3(-halfWidth + 0.12f, 0.1f, z), new Vector3(panelDepth, 1.1f, 1.8f), panelMaterial);
            CreateBox(segmentRoot, $"Panel_Right_{i}", new Vector3(halfWidth - 0.12f, -0.15f, z), new Vector3(panelDepth, 1.3f, 1.6f), panelMaterial);
        }

        for (int i = 0; i < ceilingPanels; i++)
        {
            float z = Mathf.Lerp(-segmentLength * 0.3f, segmentLength * 0.3f, ceilingPanels == 1 ? 0.5f : i / (float)(ceilingPanels - 1));
            CreateBox(segmentRoot, $"CeilingPanel_{i}", new Vector3(0f, halfHeight - 0.16f, z), new Vector3(tunnelWidth * 0.36f, panelDepth, 1.25f), panelMaterial);
        }

        if (createLasers && laserEveryNthSegment > 0 && segmentIndex % laserEveryNthSegment == 1)
        {
            bool fromLeft = ((segmentIndex / laserEveryNthSegment) % 2) == 0;
            CreateLaser(segmentRoot, fromLeft ? "Laser_Left" : "Laser_Right", fromLeft, halfWidth);
        }
    }

    private void CreateLaser(Transform segmentRoot, string laserName, bool fromLeft, float halfWidth)
    {
        GameObject laserObject = new GameObject(laserName);
        laserObject.transform.SetParent(segmentRoot, false);
        laserObject.transform.localPosition = new Vector3(fromLeft ? -halfWidth + 0.16f : halfWidth - 0.16f, 0.85f, 0f);
        laserObject.transform.localRotation = Quaternion.LookRotation(fromLeft ? new Vector3(1f, 0f, 0.08f) : new Vector3(-1f, 0f, 0.08f));

        LineRenderer lineRenderer = laserObject.AddComponent<LineRenderer>();
        LaserBeamReactive laser = laserObject.AddComponent<LaserBeamReactive>();
        laser.targetLineRenderer = lineRenderer;
        laser.beamOrigin = laserObject.transform;
        laser.useRaycast = true;
        laser.maxDistance = tunnelWidth * 1.3f;
        laser.baseColor = laserColor;
        laser.baseWidth = 0.03f;
        laser.energyWidthBoost = 0.02f;
        laser.peakWidthBoost = 0.035f;
        laser.brightnessMultiplier = 2.3f;
        laser.flickerAmount = 0.05f;
        laser.energySmoothSpeed = 8f;
        laser.peakFlash = 0.4f;
        laser.peakDecay = 7f;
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
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.55f, 1f), new Color(1f, 0.72f, 0.18f, 0.8f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 18;

        var emission = sparks.emission;
        emission.enabled = true;
        emission.rateOverTime = 8f;

        var shape = sparks.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 16f;
        shape.radius = 0.015f;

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

    private void CreateSharedMaterials()
    {
        structureMaterial = CreateMaterial(new Color(0.07f, 0.08f, 0.09f, 1f), 0.22f);
        panelMaterial = CreateMaterial(new Color(0.11f, 0.12f, 0.13f, 1f), 0.14f);
        braceMaterial = CreateMaterial(new Color(0.18f, 0.19f, 0.2f, 1f), 0.3f);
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

    private void CreateBox(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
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
        }
    }
}

