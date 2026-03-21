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
    public float speed = 4.2f;
    public Vector3 travelDirection = Vector3.forward;
    public bool useLocalSpace = false;
    public float runtimeSpeedMultiplier = 1f;
    public float sequenceSpeedMultiplier = 1f;
    public float sequenceSpeedSmooth = 2.8f;
    public float energySpeedBoost = 0.95f;
    public float peakSpeedBoost = 1.5f;
    public float peakDecay = 5.4f;

    [Header("Sway")]
    public Vector2 swayAmplitude = new Vector2(0.12f, 0.045f);
    public Vector2 swayFrequency = new Vector2(0.11f, 0.21f);
    public float energySwayBoost = 0.045f;
    public float lateralDriftSmoothing = 3.2f;

    [Header("Look")]
    public float rollAmplitude = 1.8f;
    public float rollFrequency = 0.11f;
    public float yawAmplitude = 1.2f;
    public float yawFrequency = 0.09f;
    public float pitchAmplitude = 0.65f;
    public float pitchFrequency = 0.14f;

    [Header("Smoothing")]
    public float positionSmoothTime = 0.18f;
    public float rotationSmoothSpeed = 7f;

    [Header("Corridor Bounds")]
    public bool clampToCorridor = true;
    public Vector2 corridorHalfExtents = new Vector2(3.1f, 1.85f);
    public float corridorPadding = 0.35f;

    private Vector3 cinematicLocalOffset;
    private Vector3 cinematicEulerOffset;
    private float cinematicOffsetBlend;
    private Vector3 cinematicWorldPosition;
    private Quaternion cinematicWorldRotation = Quaternion.identity;
    private float cinematicWorldBlend;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 smoothedPosition;
    private Vector3 positionVelocity;
    private float travelDistance;
    private float elapsedTime;
    private float currentEnergy;
    private float peakSpeed;
    private float smoothedSequenceSpeed = 1f;
    private float currentForwardSpeed;

    public float BaseSpeed
    {
        get => speed;
        set => speed = Mathf.Max(0.1f, value);
    }

    public float CurrentForwardSpeed => currentForwardSpeed;

    private void Awake()
    {
        CacheBaseTransform();
    }

    private void OnEnable()
    {
        CacheBaseTransform();
        travelDistance = 0f;
        elapsedTime = 0f;
        currentEnergy = 0f;
        peakSpeed = 0f;
        smoothedSequenceSpeed = Mathf.Max(0.05f, sequenceSpeedMultiplier);
        smoothedPosition = GetCurrentPosition();
        positionVelocity = Vector3.zero;
    }

    public void OnEnergy(float value)
    {
        currentEnergy = Mathf.Clamp01(value);
    }

    public void OnPeak()
    {
        peakSpeed = Mathf.Max(peakSpeed, peakSpeedBoost);
    }

    public void SetSequenceSpeedMultiplier(float value)
    {
        sequenceSpeedMultiplier = Mathf.Max(0f, value);
    }

    public void SetCinematicOffsetPose(Vector3 localOffset, Vector3 eulerOffset, float blend)
    {
        cinematicLocalOffset = localOffset;
        cinematicEulerOffset = eulerOffset;
        cinematicOffsetBlend = Mathf.Clamp01(blend);
    }

    public void ClearCinematicOffsetPose()
    {
        cinematicLocalOffset = Vector3.zero;
        cinematicEulerOffset = Vector3.zero;
        cinematicOffsetBlend = 0f;
    }

    public void SetCinematicWorldPose(Vector3 worldPosition, Quaternion worldRotation, float blend)
    {
        cinematicWorldPosition = worldPosition;
        cinematicWorldRotation = worldRotation;
        cinematicWorldBlend = Mathf.Clamp01(blend);
    }

    public void ClearCinematicWorldPose()
    {
        cinematicWorldBlend = 0f;
    }

    public void ApplyPreset(Preset preset)
    {
        switch (preset)
        {
            case Preset.Minimum:
                speed = 3f;
                runtimeSpeedMultiplier = 1f;
                sequenceSpeedMultiplier = 1f;
                sequenceSpeedSmooth = 2f;
                energySpeedBoost = 0.35f;
                peakSpeedBoost = 0.55f;
                peakDecay = 6.4f;
                swayAmplitude = Vector2.zero;
                swayFrequency = new Vector2(0.08f, 0.15f);
                energySwayBoost = 0f;
                rollAmplitude = 0f;
                rollFrequency = 0.09f;
                yawAmplitude = 0f;
                yawFrequency = 0.08f;
                pitchAmplitude = 0f;
                pitchFrequency = 0.11f;
                positionSmoothTime = 0.22f;
                rotationSmoothSpeed = 5f;
                break;

            case Preset.Gentle:
                speed = 3.5f;
                runtimeSpeedMultiplier = 1f;
                sequenceSpeedMultiplier = 1f;
                sequenceSpeedSmooth = 2.2f;
                energySpeedBoost = 0.55f;
                peakSpeedBoost = 0.9f;
                peakDecay = 5.9f;
                swayAmplitude = Vector2.zero;
                swayFrequency = new Vector2(0.09f, 0.17f);
                energySwayBoost = 0f;
                rollAmplitude = 0f;
                rollFrequency = 0.1f;
                yawAmplitude = 0f;
                yawFrequency = 0.085f;
                pitchAmplitude = 0f;
                pitchFrequency = 0.12f;
                positionSmoothTime = 0.2f;
                rotationSmoothSpeed = 5.8f;
                break;

            case Preset.Balanced:
                speed = 4.2f;
                runtimeSpeedMultiplier = 1f;
                sequenceSpeedMultiplier = 1f;
                sequenceSpeedSmooth = 2.8f;
                energySpeedBoost = 0.95f;
                peakSpeedBoost = 1.5f;
                peakDecay = 5.4f;
                swayAmplitude = Vector2.zero;
                swayFrequency = new Vector2(0.11f, 0.21f);
                energySwayBoost = 0f;
                rollAmplitude = 0f;
                rollFrequency = 0.11f;
                yawAmplitude = 0f;
                yawFrequency = 0.09f;
                pitchAmplitude = 0f;
                pitchFrequency = 0.14f;
                positionSmoothTime = 0.18f;
                rotationSmoothSpeed = 7f;
                break;

            case Preset.Punchy:
                speed = 5f;
                runtimeSpeedMultiplier = 1f;
                sequenceSpeedMultiplier = 1f;
                sequenceSpeedSmooth = 3.4f;
                energySpeedBoost = 1.2f;
                peakSpeedBoost = 1.95f;
                peakDecay = 5f;
                swayAmplitude = Vector2.zero;
                swayFrequency = new Vector2(0.13f, 0.24f);
                energySwayBoost = 0f;
                rollAmplitude = 0f;
                rollFrequency = 0.12f;
                yawAmplitude = 0f;
                yawFrequency = 0.1f;
                pitchAmplitude = 0f;
                pitchFrequency = 0.16f;
                positionSmoothTime = 0.16f;
                rotationSmoothSpeed = 8.2f;
                break;

            case Preset.Maximum:
                speed = 5.8f;
                runtimeSpeedMultiplier = 1f;
                sequenceSpeedMultiplier = 1f;
                sequenceSpeedSmooth = 4f;
                energySpeedBoost = 1.45f;
                peakSpeedBoost = 2.35f;
                peakDecay = 4.6f;
                swayAmplitude = Vector2.zero;
                swayFrequency = new Vector2(0.15f, 0.27f);
                energySwayBoost = 0f;
                rollAmplitude = 0f;
                rollFrequency = 0.14f;
                yawAmplitude = 0f;
                yawFrequency = 0.11f;
                pitchAmplitude = 0f;
                pitchFrequency = 0.18f;
                positionSmoothTime = 0.14f;
                rotationSmoothSpeed = 9.4f;
                break;
        }
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        peakSpeed = Mathf.Lerp(peakSpeed, 0f, Time.deltaTime * peakDecay);
        smoothedSequenceSpeed = Mathf.Lerp(smoothedSequenceSpeed, Mathf.Max(0f, sequenceSpeedMultiplier), Time.deltaTime * sequenceSpeedSmooth);

        currentForwardSpeed = speed * Mathf.Max(0.05f, runtimeSpeedMultiplier) * Mathf.Max(0f, smoothedSequenceSpeed) + currentEnergy * energySpeedBoost + peakSpeed;
        travelDistance += currentForwardSpeed * Time.deltaTime;

        Vector3 normalizedDirection = travelDirection.sqrMagnitude > 0f ? travelDirection.normalized : Vector3.forward;
        float swayEnergy = 1f + currentEnergy * energySwayBoost;
        Vector3 swayOffset = new Vector3(
            Mathf.Sin(elapsedTime * swayFrequency.x * Mathf.PI * 2f) * swayAmplitude.x * swayEnergy,
            Mathf.Sin(elapsedTime * swayFrequency.y * Mathf.PI * 2f + 1.1f) * swayAmplitude.y * swayEnergy,
            0f);

        Vector3 corridorCenter = basePosition + normalizedDirection * travelDistance;
        Vector3 targetPosition = corridorCenter + swayOffset;
        smoothedPosition = Vector3.SmoothDamp(smoothedPosition, targetPosition, ref positionVelocity, Mathf.Max(0.01f, positionSmoothTime));

        Quaternion targetRotation = baseRotation;
        Quaternion smoothedRotation = Quaternion.Slerp(GetCurrentRotation(), targetRotation, Time.deltaTime * rotationSmoothSpeed);

        if (cinematicOffsetBlend > 0.001f)
        {
            smoothedPosition += smoothedRotation * cinematicLocalOffset * cinematicOffsetBlend;
            smoothedRotation = smoothedRotation * Quaternion.Euler(cinematicEulerOffset * cinematicOffsetBlend);
        }

        if (cinematicWorldBlend > 0.001f)
        {
            smoothedPosition = Vector3.Lerp(smoothedPosition, cinematicWorldPosition, cinematicWorldBlend);
            smoothedRotation = Quaternion.Slerp(smoothedRotation, cinematicWorldRotation, cinematicWorldBlend);
        }

        if (clampToCorridor)
        {
            Vector3 relative = smoothedPosition - corridorCenter;
            float maxX = Mathf.Max(0.1f, corridorHalfExtents.x - corridorPadding);
            float maxY = Mathf.Max(0.1f, corridorHalfExtents.y - corridorPadding);
            relative.x = Mathf.Clamp(relative.x, -maxX, maxX);
            relative.y = Mathf.Clamp(relative.y, -maxY, maxY);
            smoothedPosition = corridorCenter + relative;
        }

        SetCurrentPosition(smoothedPosition);
        SetCurrentRotation(smoothedRotation);
    }

    private void CacheBaseTransform()
    {
        basePosition = GetCurrentPosition();
        baseRotation = GetCurrentRotation();
    }

    private Vector3 GetCurrentPosition()
    {
        return useLocalSpace ? transform.localPosition : transform.position;
    }

    private void SetCurrentPosition(Vector3 value)
    {
        if (useLocalSpace) transform.localPosition = value;
        else transform.position = value;
    }

    private Quaternion GetCurrentRotation()
    {
        return useLocalSpace ? transform.localRotation : transform.rotation;
    }

    private void SetCurrentRotation(Quaternion value)
    {
        if (useLocalSpace) transform.localRotation = value;
        else transform.rotation = value;
    }
}
