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

    private float currentEnergy;
    private float peakValue;
    private float currentEmission;
    private Material runtimeMaterial;
    private MaterialPropertyBlock propertyBlock;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }

        propertyBlock = new MaterialPropertyBlock();
        EnsureEmissionMaterial();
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
        peakValue = Mathf.Max(peakValue, peakBoost);
    }

    private void Update()
    {
        if (targetRenderer == null)
        {
            return;
        }

        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);

        float targetEmission = baseEmission + currentEnergy * energyMultiplier + peakValue;
        targetEmission = Mathf.Clamp(targetEmission, 0f, Mathf.Max(baseEmission, maxEmission));
        currentEmission = Mathf.Lerp(currentEmission, targetEmission, Time.deltaTime * smoothSpeed);

        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(EmissionColorId, emissionColor * currentEmission);
        targetRenderer.SetPropertyBlock(propertyBlock);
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
