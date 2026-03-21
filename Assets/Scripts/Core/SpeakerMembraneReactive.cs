using UnityEngine;

public class SpeakerMembraneReactive : MonoBehaviour
{
    public enum Preset
    {
        Minimum,
        Gentle,
        Balanced,
        Punchy,
        Maximum
    }

    [Header("Target")]
    public Transform targetTransform;

    [Header("Base Motion")]
    public bool recacheBaseScaleOnEnable = true;
    public float energyAmplitude = 0.07f;
    public float energySmoothSpeed = 8f;

    [Header("Peak Kick")]
    public float peakKick = 0.22f;
    public float peakRandomness = 0.06f;
    public float impactCompression = 0.18f;
    public float impactDecay = 15f;

    [Header("Vibration")]
    public float vibrationFrequency = 17f;
    public float vibrationDamping = 8.5f;
    public float vibrationAmount = 0.18f;
    public float secondaryVibrationAmount = 0.035f;

    [Header("Shape")]
    public Vector3 axisBias = new Vector3(-0.22f, -0.22f, 1f);
    public bool affectX = true;
    public bool affectY = true;
    public bool affectZ = true;
    public float minScale = 0.02f;

    private Vector3 baseScale = Vector3.one;
    private float currentEnergy;
    private float smoothedEnergy;
    private float peakTime;
    private float peakAmplitude;

    private void Awake()
    {
        if (targetTransform == null)
        {
            targetTransform = transform;
        }

        CacheBaseScale();
    }

    private void OnEnable()
    {
        if (targetTransform == null)
        {
            targetTransform = transform;
        }

        if (recacheBaseScaleOnEnable)
        {
            CacheBaseScale();
        }

        smoothedEnergy = 0f;
        peakTime = 0f;
        peakAmplitude = 0f;
        ApplyScale(Vector3.zero);
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        float randomFactor = 1f + Random.Range(-peakRandomness, peakRandomness);
        peakAmplitude = Mathf.Clamp(peakAmplitude + peakKick * randomFactor, 0f, 1.5f);
        peakTime = 0f;
    }

    public void SetTargetTransform(Transform newTarget, bool recacheBase = true)
    {
        targetTransform = newTarget != null ? newTarget : transform;

        if (recacheBase)
        {
            CacheBaseScale();
            ApplyScale(Vector3.zero);
        }
    }

    private void Update()
    {
        if (targetTransform == null)
        {
            return;
        }

        smoothedEnergy = Mathf.Lerp(smoothedEnergy, currentEnergy, Time.deltaTime * energySmoothSpeed);

        float energyOffset = smoothedEnergy * energyAmplitude;
        float peakOffset = EvaluatePeakOffset();
        float totalOffset = energyOffset + peakOffset;

        Vector3 offset = new Vector3(
            affectX ? totalOffset * axisBias.x : 0f,
            affectY ? totalOffset * axisBias.y : 0f,
            affectZ ? totalOffset * axisBias.z : 0f);

        ApplyScale(offset);
    }

    private float EvaluatePeakOffset()
    {
        if (peakAmplitude <= 0.0001f)
        {
            return 0f;
        }

        peakTime += Time.deltaTime;

        float impact = -Mathf.Exp(-impactDecay * peakTime) * peakAmplitude * impactCompression;
        float ringEnvelope = Mathf.Exp(-vibrationDamping * peakTime) * peakAmplitude;
        float ring = Mathf.Sin(peakTime * vibrationFrequency * Mathf.PI * 2f) * ringEnvelope * vibrationAmount;
        float secondaryRing = Mathf.Sin(peakTime * vibrationFrequency * 2.15f * Mathf.PI * 2f + 0.45f) * ringEnvelope * secondaryVibrationAmount;

        if (ringEnvelope < 0.001f && Mathf.Abs(impact) < 0.001f)
        {
            peakAmplitude = 0f;
            peakTime = 0f;
            return 0f;
        }

        return impact + ring + secondaryRing;
    }

    private void CacheBaseScale()
    {
        if (targetTransform != null)
        {
            baseScale = targetTransform.localScale;
        }
    }

    private void ApplyScale(Vector3 offset)
    {
        Vector3 scale = baseScale + offset;
        scale.x = Mathf.Max(minScale, scale.x);
        scale.y = Mathf.Max(minScale, scale.y);
        scale.z = Mathf.Max(minScale, scale.z);
        targetTransform.localScale = scale;
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                energyAmplitude = 0.04f;
                energySmoothSpeed = 6.5f;
                peakKick = 0.12f;
                peakRandomness = 0.02f;
                impactCompression = 0.08f;
                impactDecay = 12f;
                vibrationFrequency = 11.5f;
                vibrationDamping = 10.5f;
                vibrationAmount = 0.07f;
                secondaryVibrationAmount = 0.01f;
                axisBias = new Vector3(-0.08f, -0.08f, 0.55f);
                minScale = 0.1f;
                break;

            case Preset.Gentle:
                energyAmplitude = 0.055f;
                energySmoothSpeed = 7f;
                peakKick = 0.16f;
                peakRandomness = 0.03f;
                impactCompression = 0.12f;
                impactDecay = 13f;
                vibrationFrequency = 13.5f;
                vibrationDamping = 9.5f;
                vibrationAmount = 0.11f;
                secondaryVibrationAmount = 0.02f;
                axisBias = new Vector3(-0.15f, -0.15f, 0.85f);
                minScale = 0.1f;
                break;

            case Preset.Balanced:
                energyAmplitude = 0.07f;
                energySmoothSpeed = 8f;
                peakKick = 0.2f;
                peakRandomness = 0.04f;
                impactCompression = 0.15f;
                impactDecay = 14f;
                vibrationFrequency = 15.5f;
                vibrationDamping = 9f;
                vibrationAmount = 0.15f;
                secondaryVibrationAmount = 0.03f;
                axisBias = new Vector3(-0.2f, -0.2f, 0.95f);
                minScale = 0.1f;
                break;

            case Preset.Punchy:
                energyAmplitude = 0.085f;
                energySmoothSpeed = 8.5f;
                peakKick = 0.23f;
                peakRandomness = 0.05f;
                impactCompression = 0.17f;
                impactDecay = 15f;
                vibrationFrequency = 17.5f;
                vibrationDamping = 8.8f;
                vibrationAmount = 0.2f;
                secondaryVibrationAmount = 0.04f;
                axisBias = new Vector3(-0.18f, -0.18f, 1f);
                minScale = 0.1f;
                break;

            case Preset.Maximum:
                energyAmplitude = 0.11f;
                energySmoothSpeed = 9.5f;
                peakKick = 0.28f;
                peakRandomness = 0.06f;
                impactCompression = 0.22f;
                impactDecay = 16.5f;
                vibrationFrequency = 20f;
                vibrationDamping = 8.2f;
                vibrationAmount = 0.26f;
                secondaryVibrationAmount = 0.05f;
                axisBias = new Vector3(-0.24f, -0.24f, 1.15f);
                minScale = 0.1f;
                break;
        }
    }
}
