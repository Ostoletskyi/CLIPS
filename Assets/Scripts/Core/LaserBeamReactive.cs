using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserBeamReactive : MonoBehaviour
{
    public enum Preset
    {
        Minimum,
        Gentle,
        Balanced,
        Punchy,
        Maximum
    }

    [Header("Beam")]
    public LineRenderer targetLineRenderer;
    public Transform beamOrigin;
    public Transform fixedTarget;
    public bool useRaycast = true;
    public float maxDistance = 40f;
    public LayerMask hitMask = ~0;

    [Header("Look")]
    public Color baseColor = new Color(0.45f, 1f, 0.12f, 1f);
    public float baseWidth = 0.025f;
    public float energyWidthBoost = 0.025f;
    public float peakWidthBoost = 0.04f;
    public float brightnessMultiplier = 2.2f;
    public float flickerAmount = 0.08f;

    [Header("Dynamics")]
    public float energySmoothSpeed = 8f;
    public float peakFlash = 0.4f;
    public float peakDecay = 7f;

    [Header("Impact")]
    public ParticleSystem impactSparks;
    public Vector3 impactNormalOffset = new Vector3(0f, 0f, -0.02f);

    private float currentEnergy;
    private float smoothedEnergy;
    private float peakValue;
    private Material runtimeMaterial;

    private void Awake()
    {
        if (targetLineRenderer == null)
        {
            targetLineRenderer = GetComponent<LineRenderer>();
        }

        if (beamOrigin == null)
        {
            beamOrigin = transform;
        }

        EnsureLineRenderer();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakValue = Mathf.Max(peakValue, peakFlash);
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                baseColor = new Color(1f, 0.82f, 0.28f, 1f);
                baseWidth = 0.015f;
                energyWidthBoost = 0.01f;
                peakWidthBoost = 0.018f;
                brightnessMultiplier = 1.3f;
                flickerAmount = 0.025f;
                energySmoothSpeed = 6f;
                peakFlash = 0.18f;
                peakDecay = 8.4f;
                break;

            case Preset.Gentle:
                baseColor = new Color(1f, 0.84f, 0.22f, 1f);
                baseWidth = 0.02f;
                energyWidthBoost = 0.015f;
                peakWidthBoost = 0.026f;
                brightnessMultiplier = 1.7f;
                flickerAmount = 0.04f;
                energySmoothSpeed = 7f;
                peakFlash = 0.28f;
                peakDecay = 7.8f;
                break;

            case Preset.Balanced:
                baseColor = new Color(1f, 0.85f, 0.18f, 1f);
                baseWidth = 0.03f;
                energyWidthBoost = 0.02f;
                peakWidthBoost = 0.035f;
                brightnessMultiplier = 2.3f;
                flickerAmount = 0.05f;
                energySmoothSpeed = 8f;
                peakFlash = 0.4f;
                peakDecay = 7f;
                break;

            case Preset.Punchy:
                baseColor = new Color(1f, 0.88f, 0.12f, 1f);
                baseWidth = 0.038f;
                energyWidthBoost = 0.026f;
                peakWidthBoost = 0.048f;
                brightnessMultiplier = 2.8f;
                flickerAmount = 0.07f;
                energySmoothSpeed = 9f;
                peakFlash = 0.55f;
                peakDecay = 6.4f;
                break;

            case Preset.Maximum:
                baseColor = new Color(1f, 0.92f, 0.08f, 1f);
                baseWidth = 0.048f;
                energyWidthBoost = 0.034f;
                peakWidthBoost = 0.065f;
                brightnessMultiplier = 3.3f;
                flickerAmount = 0.09f;
                energySmoothSpeed = 10.5f;
                peakFlash = 0.75f;
                peakDecay = 5.8f;
                break;
        }
    }

    private void Update()
    {
        if (targetLineRenderer == null || beamOrigin == null)
        {
            return;
        }

        smoothedEnergy = Mathf.Lerp(smoothedEnergy, currentEnergy, Time.deltaTime * energySmoothSpeed);
        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);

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
        }

        targetLineRenderer.SetPosition(0, start);
        targetLineRenderer.SetPosition(1, end);

        float flicker = 1f + Mathf.Sin(Time.time * 36f) * flickerAmount;
        float width = (baseWidth + smoothedEnergy * energyWidthBoost + peakValue * peakWidthBoost) * flicker;
        targetLineRenderer.startWidth = width;
        targetLineRenderer.endWidth = width * 0.72f;

        Color beamColor = baseColor * (brightnessMultiplier + smoothedEnergy + peakValue);
        beamColor.a = Mathf.Clamp01(0.65f + smoothedEnergy * 0.2f + peakValue * 0.35f);
        targetLineRenderer.startColor = beamColor;
        targetLineRenderer.endColor = beamColor;

        if (impactSparks != null)
        {
            if (hasHit)
            {
                impactSparks.transform.position = end + Vector3.Scale(hitNormal, impactNormalOffset);
                impactSparks.transform.rotation = Quaternion.LookRotation(hitNormal);
                if (!impactSparks.isPlaying)
                {
                    impactSparks.Play();
                }
            }
            else if (impactSparks.isPlaying)
            {
                impactSparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void EnsureLineRenderer()
    {
        targetLineRenderer.positionCount = 2;
        targetLineRenderer.useWorldSpace = true;
        targetLineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        targetLineRenderer.receiveShadows = false;
        targetLineRenderer.textureMode = LineTextureMode.Stretch;
        targetLineRenderer.alignment = LineAlignment.View;

        if (targetLineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            runtimeMaterial = new Material(shader)
            {
                name = "LaserBeamReactive_Runtime"
            };

            if (runtimeMaterial.HasProperty("_BaseColor"))
            {
                runtimeMaterial.SetColor("_BaseColor", Color.white);
            }
            else if (runtimeMaterial.HasProperty("_Color"))
            {
                runtimeMaterial.SetColor("_Color", Color.white);
            }

            targetLineRenderer.sharedMaterial = runtimeMaterial;
        }
    }
}
