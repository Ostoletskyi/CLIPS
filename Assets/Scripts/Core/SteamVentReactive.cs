using UnityEngine;

public class SteamVentReactive : MonoBehaviour
{
    public ParticleSystem targetParticleSystem;
    public float baseRate = 8f;
    public float energyBoost = 14f;
    public float peakBoost = 10f;
    public float beatBoost = 4f;
    public float baseLifetime = 1.8f;
    public float baseStartSize = 0.4f;
    public float smoothSpeed = 4f;

    private float currentEnergy;
    private float smoothedEnergy;
    private float peakPulse;
    private float beatPulse;

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakPulse = Mathf.Max(peakPulse, 1f);
    }

    public void OnBeat()
    {
        beatPulse = Mathf.Max(beatPulse, 1f);
    }

    private void Update()
    {
        if (targetParticleSystem == null)
        {
            return;
        }

        smoothedEnergy = Mathf.Lerp(smoothedEnergy, currentEnergy, Time.deltaTime * smoothSpeed);
        peakPulse = Mathf.Lerp(peakPulse, 0f, Time.deltaTime * 2.6f);
        beatPulse = Mathf.Lerp(beatPulse, 0f, Time.deltaTime * 4.8f);

        float pulse = smoothedEnergy * energyBoost + peakPulse * peakBoost + beatPulse * beatBoost;

        var emission = targetParticleSystem.emission;
        emission.rateOverTime = baseRate + pulse;

        var main = targetParticleSystem.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(baseLifetime * 0.75f, baseLifetime * (1.1f + smoothedEnergy * 0.15f));
        main.startSize = new ParticleSystem.MinMaxCurve(baseStartSize * 0.7f, baseStartSize * (1.25f + peakPulse * 0.2f));
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.9f + pulse * 0.02f);
    }
}
