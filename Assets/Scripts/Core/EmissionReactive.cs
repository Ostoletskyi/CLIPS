using UnityEngine;

public class EmissionReactive : MonoBehaviour
{
    public Renderer targetRenderer;

    [Header("Emission")]
    public Color emissionColor = new Color(0.08f, 0.9f, 1f, 1f);
    public float baseEmission = 0.3f;
    public float energyMultiplier = 1.8f;
    public float peakBoost = 0.7f;
    public float peakDecay = 6f;
    public float smoothSpeed = 8f;
    public float maxEmission = 2.8f;

    [Header("Pulse")]
    public float pulseWaveSpeed = 1.4f;
    public float pulseAmount = 0.18f;

    [Header("Beat")]
    public float beatBoost = 0.9f;
    public float beatDecay = 8f;

    [Header("Color Shift")]
    public bool allowRainbow = false;
    public float hueShiftSpeed = 0.08f;
    public float hueRange = 0.12f;
    [Range(0f, 1f)] public float saturation = 0.9f;
    [Range(0f, 1f)] public float value = 1f;

    private float currentEnergy;
    private float peakValue;
    private float beatValue;
    private float currentEmission;
    private Material runtimeMaterial;
    private MaterialPropertyBlock propertyBlock;
    private float hueSeed;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }

        propertyBlock = new MaterialPropertyBlock();
        hueSeed = Random.Range(0f, 1f);
        EnsureEmissionMaterial();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }

    public void OnEnergy(float valueIn)
    {
        currentEnergy = Mathf.Clamp01(valueIn);
    }

    public void OnPeak()
    {
        peakValue = Mathf.Max(peakValue, peakBoost);
    }

    public void OnBeat()
    {
        beatValue = Mathf.Max(beatValue, beatBoost);
    }

    private void Update()
    {
        if (targetRenderer == null)
        {
            return;
        }

        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);
        beatValue = Mathf.Lerp(beatValue, 0f, Time.deltaTime * beatDecay);

        float pulsePhase = Mathf.Sin(Time.time * pulseWaveSpeed + hueSeed * Mathf.PI * 2f);
        float pulse01 = Mathf.InverseLerp(-1f, 1f, pulsePhase);
        float wave = Mathf.Lerp(1f, pulse01, pulseAmount);
        float reactiveEnergy = currentEnergy * energyMultiplier + peakValue + beatValue;
        float targetEmission = (baseEmission + reactiveEnergy) * wave;
        targetEmission = Mathf.Clamp(targetEmission, 0f, Mathf.Max(baseEmission, maxEmission));
        currentEmission = Mathf.Lerp(currentEmission, targetEmission, Time.deltaTime * smoothSpeed);

        Color color = allowRainbow ? EvaluateRainbowColor() : emissionColor;
        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(EmissionColorId, color * currentEmission);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    private Color EvaluateRainbowColor()
    {
        Color.RGBToHSV(emissionColor, out float baseHue, out _, out _);
        float hue = baseHue + Mathf.Sin(Time.time * hueShiftSpeed + hueSeed * Mathf.PI * 2f) * hueRange;
        hue = Mathf.Repeat(hue, 1f);
        return Color.HSVToRGB(hue, saturation, value);
    }

    private void EnsureEmissionMaterial()
    {
        if (targetRenderer == null)
        {
            return;
        }

        Material sharedMaterial = targetRenderer.sharedMaterial;
        if (sharedMaterial != null && sharedMaterial.HasProperty(EmissionColorId))
        {
            if (!sharedMaterial.IsKeywordEnabled("_EMISSION"))
            {
                sharedMaterial.EnableKeyword("_EMISSION");
            }

            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            return;
        }

        runtimeMaterial = new Material(shader)
        {
            name = $"{targetRenderer.gameObject.name}_RuntimeEmission"
        };

        if (runtimeMaterial.HasProperty("_BaseColor"))
        {
            runtimeMaterial.SetColor("_BaseColor", Color.black);
        }

        runtimeMaterial.EnableKeyword("_EMISSION");
        runtimeMaterial.SetColor(EmissionColorId, emissionColor * baseEmission);
        targetRenderer.material = runtimeMaterial;
    }
}
