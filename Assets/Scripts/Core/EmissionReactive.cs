using UnityEngine;

public class EmissionReactive : MonoBehaviour
{
    public Renderer targetRenderer;

    public float baseEmission = 0.2f;
    public float energyMultiplier = 3f;
    public float peakBoost = 2f;

    private float currentEnergy;
    private float peakValue;

    private Material mat;

    void Start()
    {
        mat = targetRenderer.material;
    }

    public void OnEnergy(float value)
    {
        currentEnergy = value;
    }

    public void OnPeak()
    {
        peakValue = peakBoost;
    }

    void Update()
    {
        if (mat == null) return;

        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * 6f);

        float emission = baseEmission + currentEnergy * energyMultiplier + peakValue;

        mat.SetColor("_EmissionColor", Color.yellow * emission);
    }
}