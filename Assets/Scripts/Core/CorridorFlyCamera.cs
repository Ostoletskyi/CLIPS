using UnityEngine;

public class CorridorFlyCamera : MonoBehaviour
{
    public enum Preset
    {
        Minimum,
        Gentle,
        Balanced,
        Punchy,
        Maximum
    }

    [Header("Movement")]
    public float speed = 2.4f;
    public Vector3 travelDirection = Vector3.forward;
    public bool useLocalSpace = false;
    public float energySpeedBoost = 0.8f;
    public float peakSpeedBoost = 1.6f;
    public float peakDecay = 5f;

    [Header("Sway")]
    public Vector2 swayAmplitude = new Vector2(0.08f, 0.05f);
    public Vector2 swayFrequency = new Vector2(0.22f, 0.37f);
    public float rollAmplitude = 0.8f;
    public float rollFrequency = 0.18f;
    public float yawAmplitude = 0.6f;
    public float yawFrequency = 0.12f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private float travelDistance;
    private float elapsedTime;
    private float currentEnergy;
    private float peakSpeed;

    private void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        travelDistance = 0f;
        elapsedTime = 0f;
        currentEnergy = 0f;
        peakSpeed = 0f;
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakSpeed = Mathf.Max(peakSpeed, peakSpeedBoost);
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                speed = 2.6f;
                energySpeedBoost = 0.35f;
                peakSpeedBoost = 0.6f;
                peakDecay = 6.8f;
                swayAmplitude = new Vector2(0.025f, 0.015f);
                swayFrequency = new Vector2(0.14f, 0.24f);
                rollAmplitude = 0.18f;
                rollFrequency = 0.14f;
                yawAmplitude = 0.18f;
                yawFrequency = 0.1f;
                break;

            case Preset.Gentle:
                speed = 3.1f;
                energySpeedBoost = 0.5f;
                peakSpeedBoost = 0.85f;
                peakDecay = 6.2f;
                swayAmplitude = new Vector2(0.04f, 0.022f);
                swayFrequency = new Vector2(0.16f, 0.28f);
                rollAmplitude = 0.32f;
                rollFrequency = 0.16f;
                yawAmplitude = 0.28f;
                yawFrequency = 0.11f;
                break;

            case Preset.Balanced:
                speed = 3.8f;
                energySpeedBoost = 0.8f;
                peakSpeedBoost = 1.4f;
                peakDecay = 5.5f;
                swayAmplitude = new Vector2(0.06f, 0.035f);
                swayFrequency = new Vector2(0.18f, 0.32f);
                rollAmplitude = 0.55f;
                rollFrequency = 0.18f;
                yawAmplitude = 0.45f;
                yawFrequency = 0.12f;
                break;

            case Preset.Punchy:
                speed = 4.5f;
                energySpeedBoost = 1.05f;
                peakSpeedBoost = 1.9f;
                peakDecay = 5f;
                swayAmplitude = new Vector2(0.085f, 0.05f);
                swayFrequency = new Vector2(0.22f, 0.36f);
                rollAmplitude = 0.8f;
                rollFrequency = 0.2f;
                yawAmplitude = 0.65f;
                yawFrequency = 0.13f;
                break;

            case Preset.Maximum:
                speed = 5.3f;
                energySpeedBoost = 1.35f;
                peakSpeedBoost = 2.5f;
                peakDecay = 4.6f;
                swayAmplitude = new Vector2(0.12f, 0.07f);
                swayFrequency = new Vector2(0.26f, 0.42f);
                rollAmplitude = 1.15f;
                rollFrequency = 0.23f;
                yawAmplitude = 0.9f;
                yawFrequency = 0.15f;
                break;
        }
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        peakSpeed = Mathf.Lerp(peakSpeed, 0f, Time.deltaTime * peakDecay);

        float currentSpeed = speed + currentEnergy * energySpeedBoost + peakSpeed;
        travelDistance += currentSpeed * Time.deltaTime;

        Vector3 normalizedDirection = travelDirection.sqrMagnitude > 0f ? travelDirection.normalized : Vector3.forward;
        Vector3 travelOffset = normalizedDirection * travelDistance;
        Vector3 swayOffset = new Vector3(
            Mathf.Sin(elapsedTime * swayFrequency.x * Mathf.PI * 2f) * swayAmplitude.x,
            Mathf.Sin(elapsedTime * swayFrequency.y * Mathf.PI * 2f) * swayAmplitude.y,
            0f);

        if (useLocalSpace)
        {
            transform.localPosition = basePosition + travelOffset + swayOffset;
        }
        else
        {
            transform.position = basePosition + travelOffset + swayOffset;
        }

        float yaw = Mathf.Sin(elapsedTime * yawFrequency * Mathf.PI * 2f) * yawAmplitude;
        float roll = Mathf.Sin(elapsedTime * rollFrequency * Mathf.PI * 2f) * rollAmplitude;
        Quaternion swayRotation = Quaternion.Euler(0f, yaw, roll);

        if (useLocalSpace)
        {
            transform.localRotation = baseRotation * swayRotation;
        }
        else
        {
            transform.rotation = baseRotation * swayRotation;
        }
    }
}
