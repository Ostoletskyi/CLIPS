using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class LaserBeamReactive : MonoBehaviour
{
    public enum Preset { Minimum, Gentle, Balanced, Punchy, Maximum }

    [Header("Beam")]
    public LineRenderer targetLineRenderer;
    public Transform beamOrigin;
    public Transform fixedTarget;
    public bool useRaycast = true;
    public float maxDistance = 40f;
    public LayerMask hitMask = ~0;

    [Header("Core")]
    public Color baseColor = new Color(1f, 0.84f, 0.16f, 1f);
    public float baseWidth = 0.01f;
    public float energyWidthBoost = 0.005f;
    public float peakWidthBoost = 0.012f;
    public float brightnessMultiplier = 3.2f;
    public float flickerAmount = 0.05f;

    [Header("Glow")]
    public bool createGlowBeam = true;
    public float glowWidthMultiplier = 3.8f;
    public float glowAlpha = 0.22f;
    public float glowBrightnessMultiplier = 1.35f;
    public LineRenderer glowLineRenderer;

    [Header("Sweep")]
    public Vector2 sweepAngles = new Vector2(22f, 8f);
    public Vector2 sweepFrequencies = new Vector2(0.22f, 0.13f);
    public float sweepEnergyBoost = 0.35f;
    public float sweepPhaseOffset = 0f;
    public float jitterAmount = 0.6f;
    public float jitterFrequency = 14f;

    [Header("Dynamics")]
    public float energySmoothSpeed = 8f;
    public float peakFlash = 0.4f;
    public float peakDecay = 7f;

    [Header("Scanner Light")]
    public bool createScannerLight = true;
    public Light scannerLight;
    public float scannerLightBaseIntensity = 0.25f;
    public float scannerLightEnergyBoost = 1f;
    public float scannerLightPeakBoost = 1.2f;
    public float scannerLightRange = 8f;
    public float scannerLightSpotAngle = 34f;

    [Header("Impact")]
    public ParticleSystem impactSparks;
    public Light impactFlashLight;
    public Transform impactFlashQuad;
    public Vector3 impactNormalOffset = new Vector3(0f, 0f, -0.02f);
    public float impactFlashBaseIntensity = 0.5f;
    public float impactFlashPeakBoost = 2.8f;
    public float impactFlashRange = 2.5f;

    [Header("Scorch Trail")]
    public bool createScorchTrail = true;
    public int scorchPoolSize = 18;
    public float scorchScale = 0.2f;
    public float scorchLifetime = 1.4f;
    public float scorchSpawnDistance = 0.2f;

    private float currentEnergy;
    private float smoothedEnergy;
    private float peakValue;
    private Material runtimeMaterial;
    private Material glowRuntimeMaterial;
    private Quaternion baseLocalRotation;
    private bool burstPending;
    private readonly List<ScorchMark> scorchMarks = new List<ScorchMark>();
    private Material scorchMaterial;
    private Vector3 lastScorchPosition;
    private bool hadScorchLastFrame;
    private float orbCutCooldown;

    private sealed class ScorchMark
    {
        public Transform transform;
        public Renderer renderer;
        public float life;
    }

    private void Awake()
    {
        if (targetLineRenderer == null) targetLineRenderer = GetComponent<LineRenderer>();
        if (beamOrigin == null) beamOrigin = transform;
        baseLocalRotation = transform.localRotation;
        EnsureLineRenderer(targetLineRenderer, false);
        EnsureGlowBeam();
        EnsureScannerLight();
        EnsureImpactFlash();
        EnsureScorchPool();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
        if (glowRuntimeMaterial != null) Destroy(glowRuntimeMaterial);
        if (scorchMaterial != null) Destroy(scorchMaterial);
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakValue = Mathf.Max(peakValue, peakFlash);
        burstPending = true;
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                baseColor = new Color(1f, 0.8f, 0.22f, 1f); baseWidth = 0.006f; energyWidthBoost = 0.003f; peakWidthBoost = 0.006f; brightnessMultiplier = 2f; flickerAmount = 0.03f; glowWidthMultiplier = 2.8f; glowAlpha = 0.14f; jitterAmount = 0.2f; jitterFrequency = 9f; break;
            case Preset.Gentle:
                baseColor = new Color(1f, 0.84f, 0.2f, 1f); baseWidth = 0.008f; energyWidthBoost = 0.004f; peakWidthBoost = 0.009f; brightnessMultiplier = 2.5f; flickerAmount = 0.035f; glowWidthMultiplier = 3.1f; glowAlpha = 0.16f; jitterAmount = 0.32f; jitterFrequency = 10.5f; break;
            case Preset.Balanced:
                baseColor = new Color(1f, 0.86f, 0.16f, 1f); baseWidth = 0.01f; energyWidthBoost = 0.005f; peakWidthBoost = 0.012f; brightnessMultiplier = 3.2f; flickerAmount = 0.05f; glowWidthMultiplier = 3.8f; glowAlpha = 0.22f; jitterAmount = 0.6f; jitterFrequency = 14f; break;
            case Preset.Punchy:
                baseColor = new Color(1f, 0.88f, 0.12f, 1f); baseWidth = 0.012f; energyWidthBoost = 0.006f; peakWidthBoost = 0.015f; brightnessMultiplier = 3.8f; flickerAmount = 0.06f; glowWidthMultiplier = 4.1f; glowAlpha = 0.24f; jitterAmount = 0.8f; jitterFrequency = 16f; break;
            case Preset.Maximum:
                baseColor = new Color(1f, 0.9f, 0.08f, 1f); baseWidth = 0.014f; energyWidthBoost = 0.007f; peakWidthBoost = 0.018f; brightnessMultiplier = 4.2f; flickerAmount = 0.075f; glowWidthMultiplier = 4.6f; glowAlpha = 0.28f; jitterAmount = 1f; jitterFrequency = 18f; break;
        }
    }

    private void Update()
    {
        if (targetLineRenderer == null || beamOrigin == null) return;

        smoothedEnergy = Mathf.Lerp(smoothedEnergy, currentEnergy, Time.deltaTime * energySmoothSpeed);
        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);
        orbCutCooldown = Mathf.Max(0f, orbCutCooldown - Time.deltaTime);

        float sweepTime = Time.time + sweepPhaseOffset;
        float yaw = Mathf.Sin(sweepTime * sweepFrequencies.x * Mathf.PI * 2f) * sweepAngles.x * (1f + smoothedEnergy * sweepEnergyBoost);
        float pitch = Mathf.Sin(sweepTime * sweepFrequencies.y * Mathf.PI * 2f + 0.7f) * sweepAngles.y * (1f + smoothedEnergy * sweepEnergyBoost * 0.5f);
        float jitterYaw = Mathf.PerlinNoise(jitterFrequency * sweepTime, 0.1f) * 2f - 1f;
        float jitterPitch = Mathf.PerlinNoise(0.1f, jitterFrequency * sweepTime) * 2f - 1f;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(pitch + jitterPitch * jitterAmount, yaw + jitterYaw * jitterAmount, 0f);

        Vector3 start = beamOrigin.position;
        Vector3 end = start + beamOrigin.forward * maxDistance;
        Vector3 hitNormal = -beamOrigin.forward;
        bool hasHit = false;

        if (fixedTarget != null)
        {
            end = fixedTarget.position;
            hitNormal = -fixedTarget.forward;
            hasHit = true;
        }
        else if (useRaycast && Physics.Raycast(start, beamOrigin.forward, out RaycastHit hit, maxDistance, hitMask, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
            hitNormal = hit.normal;
            hasHit = true;
            TryCutOrb(hit);
        }

        float flicker = 1f + Mathf.Sin(Time.time * 31f + sweepPhaseOffset * 2.8f) * flickerAmount;
        float width = (baseWidth + smoothedEnergy * energyWidthBoost + peakValue * peakWidthBoost) * flicker;
        Color coreColor = baseColor * (brightnessMultiplier + smoothedEnergy * 1.25f + peakValue * 1.7f);
        coreColor.a = Mathf.Clamp01(0.78f + smoothedEnergy * 0.12f + peakValue * 0.18f);
        UpdateBeamRenderer(targetLineRenderer, start, end, width, width * 0.55f, coreColor, coreColor);

        if (glowLineRenderer != null)
        {
            Color glowColor = baseColor * (glowBrightnessMultiplier + smoothedEnergy * 0.85f + peakValue * 1.15f);
            glowColor.a = Mathf.Clamp01(glowAlpha + smoothedEnergy * 0.08f + peakValue * 0.12f);
            float glowWidth = width * glowWidthMultiplier;
            UpdateBeamRenderer(glowLineRenderer, start, end, glowWidth, glowWidth * 0.8f, glowColor, glowColor);
        }

        UpdateScannerLight(coreColor);
        UpdateImpact(hasHit, end, hitNormal);
        UpdateScorchMarks();
    }

    private void TryCutOrb(RaycastHit hit)
    {
        if (orbCutCooldown > 0f)
        {
            return;
        }

        OrbReactiveTarget orb = hit.collider != null ? hit.collider.GetComponent<OrbReactiveTarget>() : null;
        if (orb == null)
        {
            return;
        }

        orb.TryCut(hit.point, hit.normal, baseColor);
        orbCutCooldown = 0.06f;
    }

    private void UpdateBeamRenderer(LineRenderer line, Vector3 start, Vector3 end, float startWidth, float endWidth, Color startColor, Color endColor)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.startWidth = startWidth;
        line.endWidth = endWidth;
        line.startColor = startColor;
        line.endColor = endColor;
    }

    private void UpdateScannerLight(Color beamColor)
    {
        if (scannerLight == null) return;
        float intensity = scannerLightBaseIntensity + smoothedEnergy * scannerLightEnergyBoost + peakValue * scannerLightPeakBoost;
        scannerLight.intensity = intensity;
        scannerLight.range = scannerLightRange + smoothedEnergy * 1.5f + peakValue * 0.8f;
        scannerLight.color = Color.Lerp(baseColor * 0.9f, beamColor, 0.6f);
    }

    private void UpdateImpact(bool hasHit, Vector3 end, Vector3 hitNormal)
    {
        if (impactSparks != null)
        {
            var emission = impactSparks.emission;
            emission.rateOverTime = hasHit ? Mathf.Lerp(8f, 22f, smoothedEnergy + peakValue) : 0f;

            if (hasHit)
            {
                impactSparks.transform.position = end + Vector3.Scale(hitNormal, impactNormalOffset);
                impactSparks.transform.rotation = Quaternion.LookRotation(hitNormal);
                if (!impactSparks.isPlaying) impactSparks.Play();
                if (burstPending)
                {
                    impactSparks.Emit(Mathf.RoundToInt(Mathf.Lerp(6f, 14f, Mathf.Clamp01(smoothedEnergy + peakValue))));
                    burstPending = false;
                }

                TrySpawnScorch(end, hitNormal);
            }
            else if (impactSparks.isPlaying)
            {
                impactSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        if (impactFlashLight != null)
        {
            impactFlashLight.enabled = hasHit;
            if (hasHit)
            {
                impactFlashLight.transform.position = end + hitNormal * 0.03f;
                impactFlashLight.color = Color.Lerp(Color.white, baseColor, 0.55f);
                impactFlashLight.range = impactFlashRange + peakValue * 0.8f;
                impactFlashLight.intensity = impactFlashBaseIntensity + smoothedEnergy * 0.9f + peakValue * impactFlashPeakBoost;
            }
        }

        if (impactFlashQuad != null)
        {
            impactFlashQuad.gameObject.SetActive(hasHit);
            if (hasHit)
            {
                impactFlashQuad.position = end + hitNormal * 0.02f;
                impactFlashQuad.rotation = Quaternion.LookRotation(hitNormal);
                float scale = 0.08f + smoothedEnergy * 0.05f + peakValue * 0.08f;
                impactFlashQuad.localScale = new Vector3(scale, scale, scale);
                Renderer r = impactFlashQuad.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    Color quadColor = Color.Lerp(Color.white, baseColor, 0.45f) * (1.4f + smoothedEnergy + peakValue * 1.8f);
                    quadColor.a = Mathf.Clamp01(0.4f + peakValue * 0.4f);
                    if (r.sharedMaterial.HasProperty("_BaseColor")) r.sharedMaterial.SetColor("_BaseColor", quadColor);
                    if (r.sharedMaterial.HasProperty("_Color")) r.sharedMaterial.SetColor("_Color", quadColor);
                }
            }
        }

        if (!hasHit)
        {
            hadScorchLastFrame = false;
        }
    }

    private void TrySpawnScorch(Vector3 end, Vector3 hitNormal)
    {
        if (!createScorchTrail || scorchMarks.Count == 0)
        {
            return;
        }

        if (hadScorchLastFrame && Vector3.Distance(lastScorchPosition, end) < scorchSpawnDistance)
        {
            return;
        }

        ScorchMark chosen = null;
        for (int i = 0; i < scorchMarks.Count; i++)
        {
            if (scorchMarks[i].life <= 0f)
            {
                chosen = scorchMarks[i];
                break;
            }
        }

        if (chosen == null)
        {
            chosen = scorchMarks[0];
            for (int i = 1; i < scorchMarks.Count; i++)
            {
                if (scorchMarks[i].life < chosen.life)
                {
                    chosen = scorchMarks[i];
                }
            }
        }

        chosen.transform.position = end + hitNormal * 0.01f;
        chosen.transform.rotation = Quaternion.LookRotation(hitNormal);
        float scale = scorchScale + smoothedEnergy * 0.08f + peakValue * 0.12f;
        chosen.transform.localScale = new Vector3(scale, scale * 0.55f, scale);
        chosen.life = scorchLifetime;
        chosen.transform.gameObject.SetActive(true);
        lastScorchPosition = end;
        hadScorchLastFrame = true;
    }

    private void UpdateScorchMarks()
    {
        if (scorchMarks.Count == 0)
        {
            return;
        }

        for (int i = 0; i < scorchMarks.Count; i++)
        {
            ScorchMark mark = scorchMarks[i];
            if (mark.life <= 0f)
            {
                if (mark.transform.gameObject.activeSelf)
                {
                    mark.transform.gameObject.SetActive(false);
                }

                continue;
            }

            mark.life -= Time.deltaTime;
            float t = Mathf.Clamp01(mark.life / scorchLifetime);
            Color color = Color.Lerp(new Color(1f, 0.28f, 0.02f, 0f), new Color(1f, 0.92f, 0.72f, 0.9f), t);
            if (mark.renderer != null && mark.renderer.sharedMaterial != null)
            {
                if (mark.renderer.sharedMaterial.HasProperty("_BaseColor")) mark.renderer.sharedMaterial.SetColor("_BaseColor", color);
                if (mark.renderer.sharedMaterial.HasProperty("_Color")) mark.renderer.sharedMaterial.SetColor("_Color", color);
            }
        }
    }

    private void EnsureLineRenderer(LineRenderer line, bool isGlow)
    {
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;

        if (line.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader) { name = isGlow ? "LaserGlow_Runtime" : "LaserCore_Runtime" };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            line.sharedMaterial = material;
            if (isGlow) glowRuntimeMaterial = material;
            else runtimeMaterial = material;
        }
    }

    private void EnsureGlowBeam()
    {
        if (!createGlowBeam) return;
        if (glowLineRenderer == null)
        {
            Transform existing = transform.Find("GlowBeam");
            if (existing != null) glowLineRenderer = existing.GetComponent<LineRenderer>();
        }

        if (glowLineRenderer == null)
        {
            GameObject glowObject = new GameObject("GlowBeam");
            glowObject.transform.SetParent(transform, false);
            glowLineRenderer = glowObject.AddComponent<LineRenderer>();
        }

        EnsureLineRenderer(glowLineRenderer, true);
        glowLineRenderer.sortingOrder = targetLineRenderer.sortingOrder - 1;
    }

    private void EnsureScannerLight()
    {
        if (!createScannerLight) return;
        if (scannerLight == null)
        {
            Transform existing = transform.Find("ScannerLight");
            if (existing != null) scannerLight = existing.GetComponent<Light>();
        }

        if (scannerLight == null)
        {
            GameObject lightObject = new GameObject("ScannerLight");
            lightObject.transform.SetParent(transform, false);
            scannerLight = lightObject.AddComponent<Light>();
        }

        scannerLight.enabled = true;
        scannerLight.type = LightType.Spot;
        scannerLight.range = scannerLightRange;
        scannerLight.spotAngle = scannerLightSpotAngle;
        scannerLight.intensity = scannerLightBaseIntensity;
        scannerLight.color = baseColor;
        scannerLight.shadows = LightShadows.None;
    }

    private void EnsureImpactFlash()
    {
        if (impactFlashLight == null)
        {
            Transform existing = transform.Find("ImpactFlashLight");
            if (existing != null) impactFlashLight = existing.GetComponent<Light>();
        }

        if (impactFlashLight == null)
        {
            GameObject lightObject = new GameObject("ImpactFlashLight");
            lightObject.transform.SetParent(transform, false);
            impactFlashLight = lightObject.AddComponent<Light>();
        }

        impactFlashLight.type = LightType.Point;
        impactFlashLight.range = impactFlashRange;
        impactFlashLight.intensity = 0f;
        impactFlashLight.shadows = LightShadows.None;
        impactFlashLight.enabled = false;

        if (impactFlashQuad == null)
        {
            Transform existingQuad = transform.Find("ImpactFlashQuad");
            if (existingQuad != null) impactFlashQuad = existingQuad;
        }

        if (impactFlashQuad == null)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ImpactFlashQuad";
            quad.transform.SetParent(transform, false);
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
            impactFlashQuad = quad.transform;
        }

        impactFlashQuad.gameObject.SetActive(false);
    }

    private void EnsureScorchPool()
    {
        if (!createScorchTrail)
        {
            return;
        }

        if (scorchMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            scorchMaterial = new Material(shader);
            if (scorchMaterial.HasProperty("_BaseColor")) scorchMaterial.SetColor("_BaseColor", new Color(1f, 0.8f, 0.6f, 0f));
            if (scorchMaterial.HasProperty("_Color")) scorchMaterial.SetColor("_Color", new Color(1f, 0.8f, 0.6f, 0f));
            scorchMaterial.SetFloat("_Surface", 1f);
            scorchMaterial.renderQueue = 3000;
        }

        Transform root = transform.Find("ScorchMarks");
        if (root == null)
        {
            GameObject rootObject = new GameObject("ScorchMarks");
            rootObject.transform.SetParent(transform, false);
            root = rootObject.transform;
        }

        for (int i = 0; i < scorchPoolSize; i++)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"Scorch_{i:00}";
            quad.transform.SetParent(root, false);
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = new Material(scorchMaterial);
            quad.SetActive(false);
            scorchMarks.Add(new ScorchMark { transform = quad.transform, renderer = renderer, life = 0f });
        }
    }
}
