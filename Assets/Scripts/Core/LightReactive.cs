using UnityEngine;

public class LightReactive : MonoBehaviour
{
    public Light targetLight;

    [Header("Energy")]
    public float baseIntensity = 0.4f;
    public float energyMultiplier = 1.6f;
    public float smoothSpeed = 5f;
    public float maxIntensity = 2.5f;

    [Header("Peak")]
    public float peakBoost = 0.9f;
    public float peakDecay = 6f;

    private float currentEnergy;
    private float peakValue;

    private void Awake()
    {
        if (targetLight == null)
        {
            targetLight = GetComponent<Light>();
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
        if (targetLight == null)
        {
            return;
        }

        float target = baseIntensity + currentEnergy * energyMultiplier;
        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);
        target += peakValue;
        target = Mathf.Clamp(target, 0f, Mathf.Max(baseIntensity, maxIntensity));

        targetLight.intensity = Mathf.Lerp(targetLight.intensity, target, Time.deltaTime * smoothSpeed);
    }
}
