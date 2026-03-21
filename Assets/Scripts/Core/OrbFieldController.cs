using System.Collections.Generic;
using UnityEngine;

public class OrbFieldController : MonoBehaviour
{
    private sealed class OrbRuntime
    {
        public Transform transform;
        public Renderer renderer;
        public Material material;
        public Light light;
        public Collider collider;
        public OrbReactiveTarget reactiveTarget;
        public Vector3 velocity;
        public float baseRadius;
        public float noiseOffset;
        public Color color;
        public float fractureCooldown;
    }

    [Header("References")]
    public Transform followTarget;

    [Header("Population")]
    public int orbCount = 28;
    public float spawnRadius = 12f;
    public float forwardSpread = 42f;
    public float recycleDistance = 28f;

    [Header("Motion")]
    public Vector2 sizeRange = new Vector2(0.22f, 0.85f);
    public Vector2 speedRange = new Vector2(2.2f, 7.2f);
    public float lateralDrift = 1.4f;
    public float verticalDrift = 0.9f;
    public float directionBias = 0.5f;
    public float motionSmoothing = 2.5f;
    public float bounceIntensity = 1f;
    public float bounceRandomness = 0.25f;

    [Header("Look")]
    public Gradient colorPalette;
    public float baseEmission = 0.7f;
    public float energyEmissionBoost = 1.3f;
    public float peakEmissionBoost = 1.5f;
    public bool enableLights = true;
    public int litOrbStride = 4;
    public int shadowedLightStride = 10;
    public float lightIntensity = 1.8f;
    public float lightRange = 4.5f;

    [Header("Corridor Bounds")]
    public bool clampToCorridor = true;
    public Vector2 corridorHalfExtents = new Vector2(3.6f, 2f);
    public float corridorPadding = 0.25f;

    [Header("Fracture")]
    public bool fractureEnabled = true;
    public float fragmentFallSpeed = 2.6f;
    public float fragmentLifetime = 1.8f;
    public float fragmentImpulse = 1.5f;
    public float fragmentSpread = 0.45f;

    private readonly List<OrbRuntime> orbs = new List<OrbRuntime>();
    private float currentEnergy;
    private float peakFlash;

    private void Reset()
    {
        colorPalette = new Gradient
        {
            colorKeys = new[]
            {
                new GradientColorKey(new Color(0.18f, 0.7f, 1f), 0f),
                new GradientColorKey(new Color(0.7f, 0.3f, 1f), 0.45f),
                new GradientColorKey(new Color(1f, 0.62f, 0.16f), 1f)
            },
            alphaKeys = new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            }
        };
    }

    private void Awake()
    {
        ResolveFollowTarget();

        if (colorPalette == null || colorPalette.colorKeys == null || colorPalette.colorKeys.Length == 0)
        {
            Reset();
        }

        BuildField();
    }

    public void ForceRebuild()
    {
        ResolveFollowTarget();
        BuildField();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < orbs.Count; i++)
        {
            if (orbs[i].material != null)
            {
                SafeDestroy(orbs[i].material);
            }
        }
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakFlash = Mathf.Max(peakFlash, 1f);
    }

    private void Update()
    {
        ResolveFollowTarget();
        if (followTarget == null)
        {
            return;
        }

        peakFlash = Mathf.Lerp(peakFlash, 0f, Time.deltaTime * 3.8f);

        for (int i = 0; i < orbs.Count; i++)
        {
            UpdateOrb(orbs[i], i);
        }
    }

    private void BuildField()
    {
        ResolveFollowTarget();
        if (followTarget == null)
        {
            return;
        }

        for (int i = 0; i < orbs.Count; i++)
        {
            if (orbs[i].transform != null)
            {
                SafeDestroy(orbs[i].transform.gameObject);
            }

            if (orbs[i].material != null)
            {
                SafeDestroy(orbs[i].material);
            }
        }

        orbs.Clear();

        for (int i = 0; i < Mathf.Max(1, orbCount); i++)
        {
            GameObject orbObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbObject.name = $"Orb_{i:000}";
            orbObject.transform.SetParent(transform, false);

            Renderer renderer = orbObject.GetComponent<Renderer>();
            Material material = CreateOrbMaterial();
            renderer.sharedMaterial = material;

            var orb = new OrbRuntime
            {
                transform = orbObject.transform,
                renderer = renderer,
                material = material,
                collider = orbObject.GetComponent<Collider>()
            };

            if (orb.collider != null)
            {
                orb.collider.isTrigger = false;
            }

            OrbReactiveTarget reactiveTarget = orbObject.AddComponent<OrbReactiveTarget>();
            reactiveTarget.Configure(this, i);
            orb.reactiveTarget = reactiveTarget;

            if (enableLights && litOrbStride > 0 && i % litOrbStride == 0)
            {
                Light light = orbObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = lightRange;
                light.intensity = lightIntensity;
                light.shadows = shadowedLightStride > 0 && i % shadowedLightStride == 0 ? LightShadows.Soft : LightShadows.None;
                orb.light = light;
            }

            RespawnOrb(orb, true, i);
            orbs.Add(orb);
        }
    }

    private void UpdateOrb(OrbRuntime orb, int index)
    {
        Vector3 noise = new Vector3(
            Mathf.Sin(Time.time * 0.7f + orb.noiseOffset) * lateralDrift,
            Mathf.Sin(Time.time * 0.9f + orb.noiseOffset * 1.7f) * verticalDrift,
            0f);

        orb.fractureCooldown = Mathf.Max(0f, orb.fractureCooldown - Time.deltaTime);
        orb.transform.position += (orb.velocity + noise * 0.06f) * Time.deltaTime;

        if (clampToCorridor)
        {
            Vector3 relativeToCamera = orb.transform.position - followTarget.position;
            float maxX = Mathf.Max(0.2f, corridorHalfExtents.x - corridorPadding - orb.baseRadius * 0.5f);
            float maxY = Mathf.Max(0.2f, corridorHalfExtents.y - corridorPadding - orb.baseRadius * 0.5f);
            if (relativeToCamera.x < -maxX || relativeToCamera.x > maxX)
            {
                relativeToCamera.x = Mathf.Clamp(relativeToCamera.x, -maxX, maxX);
                float bounce = Mathf.Max(0.2f, Mathf.Abs(orb.velocity.x) * Mathf.Max(0.1f, bounceIntensity));
                orb.velocity.x = -Mathf.Sign(orb.velocity.x == 0f ? relativeToCamera.x : orb.velocity.x) * bounce;
                orb.velocity.y = Mathf.Clamp(orb.velocity.y + Random.Range(-bounceRandomness, bounceRandomness), -Mathf.Max(0.2f, verticalDrift), Mathf.Max(0.2f, verticalDrift));
            }

            if (relativeToCamera.y < -maxY || relativeToCamera.y > maxY)
            {
                relativeToCamera.y = Mathf.Clamp(relativeToCamera.y, -maxY, maxY);
                float bounce = Mathf.Max(0.18f, Mathf.Abs(orb.velocity.y) * Mathf.Max(0.1f, bounceIntensity));
                orb.velocity.y = -Mathf.Sign(orb.velocity.y == 0f ? relativeToCamera.y : orb.velocity.y) * bounce;
                orb.velocity.x = Mathf.Clamp(orb.velocity.x + Random.Range(-bounceRandomness, bounceRandomness), -Mathf.Max(0.2f, lateralDrift), Mathf.Max(0.2f, lateralDrift));
            }

            orb.transform.position = followTarget.position + relativeToCamera;
        }

        Vector3 relative = orb.transform.position - followTarget.position;
        if (Mathf.Abs(relative.z) > forwardSpread + recycleDistance || Mathf.Abs(relative.x) > spawnRadius * 1.8f || Mathf.Abs(relative.y) > spawnRadius * 1.4f)
        {
            RespawnOrb(orb, false, index);
        }

        float emission = baseEmission + currentEnergy * energyEmissionBoost + peakFlash * peakEmissionBoost;
        float pulse = 0.8f + Mathf.Sin(Time.time * (1.2f + orb.noiseOffset) + orb.noiseOffset) * 0.16f;
        Color finalColor = orb.color * emission * pulse;
        orb.material.SetColor("_EmissionColor", finalColor);

        float scaleBoost = 1f + currentEnergy * 0.08f + peakFlash * 0.15f;
        orb.transform.localScale = Vector3.one * orb.baseRadius * scaleBoost;

        if (orb.light != null)
        {
            orb.light.color = orb.color;
            orb.light.range = lightRange + orb.baseRadius * 2.2f;
            orb.light.intensity = (lightIntensity + currentEnergy * 1.2f + peakFlash * 1.8f) * pulse;
        }
    }

    private void RespawnOrb(OrbRuntime orb, bool initialSpawn, int index)
    {
        ResolveFollowTarget();
        if (followTarget == null)
        {
            return;
        }

        float zSign = Random.value > directionBias ? 1f : -1f;
        float zOffset = Random.Range(8f, forwardSpread) * zSign;
        float maxX = clampToCorridor ? Mathf.Min(spawnRadius, corridorHalfExtents.x - corridorPadding) : spawnRadius;
        float maxY = clampToCorridor ? Mathf.Min(spawnRadius * 0.45f, corridorHalfExtents.y - corridorPadding) : spawnRadius * 0.45f;
        float xOffset = Random.Range(-maxX, maxX);
        float yOffset = Random.Range(-maxY, maxY);
        orb.transform.position = followTarget.position + new Vector3(xOffset, yOffset, zOffset);

        float radius = Random.Range(sizeRange.x, sizeRange.y);
        orb.baseRadius = radius;
        orb.transform.localScale = Vector3.one * radius;
        orb.noiseOffset = Random.Range(0f, 100f);
        orb.color = colorPalette.Evaluate(Random.value);
        orb.fractureCooldown = 0.2f;
        if (orb.reactiveTarget != null)
        {
            orb.reactiveTarget.Configure(this, index);
        }

        float forwardSpeed = Random.Range(speedRange.x, speedRange.y) * -Mathf.Sign(zOffset);
        float sideSpeed = Random.Range(-lateralDrift, lateralDrift);
        float upSpeed = Random.Range(-verticalDrift, verticalDrift) * 0.35f;
        Vector3 targetVelocity = new Vector3(sideSpeed, upSpeed, forwardSpeed);
        orb.velocity = initialSpawn ? targetVelocity : Vector3.Lerp(orb.velocity, targetVelocity, 1f / Mathf.Max(1f, motionSmoothing));
    }

    public void TryCutOrb(int index, Vector3 hitPoint, Vector3 hitNormal, Color cutColor)
    {
        if (!fractureEnabled || index < 0 || index >= orbs.Count)
        {
            return;
        }

        OrbRuntime orb = orbs[index];
        if (orb == null || orb.transform == null || orb.fractureCooldown > 0f)
        {
            return;
        }

        SpawnFragments(orb, hitPoint, hitNormal, cutColor);
        peakFlash = Mathf.Max(peakFlash, 0.7f);
        RespawnOrb(orb, false, index);
    }

    private void SpawnFragments(OrbRuntime orb, Vector3 hitPoint, Vector3 hitNormal, Color cutColor)
    {
        Vector3 cutAxis = Vector3.Cross(hitNormal, Vector3.up);
        if (cutAxis.sqrMagnitude < 0.001f)
        {
            cutAxis = Vector3.Cross(hitNormal, Vector3.right);
        }

        cutAxis.Normalize();
        Vector3 baseScale = Vector3.one * orb.baseRadius;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            GameObject fragment = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fragment.name = $"OrbFragment_{i}";
            fragment.transform.SetParent(transform, true);
            fragment.transform.position = hitPoint + cutAxis * side * orb.baseRadius * 0.24f;
            fragment.transform.localScale = new Vector3(baseScale.x * 0.62f, baseScale.y * 0.92f, baseScale.z * 0.92f);
            Collider collider = fragment.GetComponent<Collider>();
            if (collider != null)
            {
                SafeDestroy(collider);
            }

            Renderer renderer = fragment.GetComponent<Renderer>();
            Material fragmentMaterial = CreateOrbMaterial();
            Color fragmentColor = Color.Lerp(orb.color, cutColor, 0.25f);
            if (fragmentMaterial.HasProperty("_BaseColor"))
            {
                fragmentMaterial.SetColor("_BaseColor", fragmentColor * 0.12f);
            }
            else if (fragmentMaterial.HasProperty("_Color"))
            {
                fragmentMaterial.SetColor("_Color", fragmentColor * 0.12f);
            }

            fragmentMaterial.SetColor("_EmissionColor", fragmentColor * (baseEmission + peakEmissionBoost * 0.9f));
            renderer.sharedMaterial = fragmentMaterial;

            OrbFragmentController fragmentController = fragment.AddComponent<OrbFragmentController>();
            Vector3 launchVelocity =
                cutAxis * side * (fragmentImpulse + Random.Range(0f, fragmentSpread)) +
                Vector3.down * fragmentFallSpeed +
                orb.velocity * 0.18f;
            fragmentController.Initialize(fragmentMaterial, renderer, launchVelocity, fragmentLifetime, fragmentColor);
        }
    }

    private void ResolveFollowTarget()
    {
        if (followTarget == null && Camera.main != null)
        {
            followTarget = Camera.main.transform;
        }
    }

    private Material CreateOrbMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.EnableKeyword("_EMISSION");
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", Color.black);
        }
        else if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", Color.black);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.55f);
        }

        return material;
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
}
