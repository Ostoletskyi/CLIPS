using UnityEngine;

public class LightReactive : MonoBehaviour
{
    public Light targetLight;

    [Header("Energy")]
    public float baseIntensity = 1f;
    public float energyMultiplier = 4f;
    public float smoothSpeed = 5f;

    [Header("Peak")]
    public float peakBoost = 3f;
    public float peakDecay = 5f;

    private float currentEnergy;
    private float peakValue;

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
        if (targetLight == null)
            return;

        // плавная энергия
        float target = baseIntensity + currentEnergy * energyMultiplier;

        // пики
        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);

        target += peakValue;

        targetLight.intensity = Mathf.Lerp(targetLight.intensity, target, Time.deltaTime * smoothSpeed);
    }
}