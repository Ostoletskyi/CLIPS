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

    [Header("Beat")]
    public float beatBoost = 0.7f;
    public float beatDecay = 7f;

    [Header("Pulse")]
    public float pulseWaveSpeed = 2.2f;
    public float pulseAmount = 0.35f;

    private float currentEnergy;
    private float peakValue;
    private float beatValue;
    private float pulseSeed;

    private void Awake()
    {
        if (targetLight == null)
        {
            targetLight = GetComponent<Light>();
        }

        pulseSeed = Random.Range(0f, 10f);
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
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
        if (targetLight == null)
        {
            return;
        }

        float target = baseIntensity + currentEnergy * energyMultiplier;
        peakValue = Mathf.Lerp(peakValue, 0f, Time.deltaTime * peakDecay);
        beatValue = Mathf.Lerp(beatValue, 0f, Time.deltaTime * beatDecay);
        target += peakValue + beatValue;
        float pulsePhase = Mathf.Sin(Time.time * pulseWaveSpeed + pulseSeed);
        float pulse01 = Mathf.InverseLerp(-1f, 1f, pulsePhase);
        target *= Mathf.Lerp(1f, pulse01, pulseAmount);
        target = Mathf.Clamp(target, 0f, Mathf.Max(baseIntensity, maxIntensity));

        targetLight.intensity = Mathf.Lerp(targetLight.intensity, target, Time.deltaTime * smoothSpeed);
    }
}
