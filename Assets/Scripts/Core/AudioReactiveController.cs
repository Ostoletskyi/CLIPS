using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Reads pre-generated track analysis JSON and exposes simple runtime events.
/// </summary>
public class AudioReactiveController : MonoBehaviour
{
    [Serializable]
    public class FloatEvent : UnityEvent<float>
    {
    }

    [Serializable]
    private class AnalysisData
    {
        public TrackPeak[] peaks;
        public TrackEnergyFrame[] energyFrames;
        public float[] beatTimes;
    }

    [Serializable]
    private class TrackPeak
    {
        public float time;
        public float strength;
    }

    [Serializable]
    private class TrackEnergyFrame
    {
        public float time;
        public float value;
    }

    public AudioSource audioSource;
    public TextAsset analysisJson;
    public UnityEvent onPeak;
    public UnityEvent onBeat;
    public FloatEvent onEnergy;

    private AnalysisData analysisData;
    private int peakIndex;
    private int beatIndex;
    private int energyIndex;
    private float lastTime = -1f;

    private void Awake()
    {
        LoadAnalysis();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            LoadAnalysis();
        }
    }

    private void Update()
    {
        if (audioSource == null)
        {
            return;
        }

        if (!audioSource.isPlaying)
        {
            return;
        }

        if (analysisData == null)
        {
            return;
        }

        float currentTime = audioSource.time;
        if (currentTime < lastTime)
        {
            ResetPlaybackState();
        }

        float energyValue = EvaluateEnergy(currentTime);
        onEnergy?.Invoke(Mathf.Clamp01(energyValue));

        TriggerPendingPeaks(currentTime);
        TriggerPendingBeats(currentTime);
        lastTime = currentTime;
    }

    public void LoadAnalysis()
    {
        analysisData = null;
        ResetPlaybackState();

        if (analysisJson == null || string.IsNullOrWhiteSpace(analysisJson.text))
        {
            return;
        }

        try
        {
            analysisData = JsonUtility.FromJson<AnalysisData>(analysisJson.text);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"AudioReactiveController failed to parse JSON: {exception.Message}", this);
            analysisData = null;
        }
    }

    private void TriggerPendingPeaks(float currentTime)
    {
        if (analysisData.peaks == null || analysisData.peaks.Length == 0)
        {
            return;
        }

        while (peakIndex < analysisData.peaks.Length && analysisData.peaks[peakIndex].time <= currentTime)
        {
            onPeak?.Invoke();
            peakIndex++;
        }
    }

    private void TriggerPendingBeats(float currentTime)
    {
        if (analysisData.beatTimes == null || analysisData.beatTimes.Length == 0)
        {
            return;
        }

        while (beatIndex < analysisData.beatTimes.Length && analysisData.beatTimes[beatIndex] <= currentTime)
        {
            onBeat?.Invoke();
            beatIndex++;
        }
    }

    private float EvaluateEnergy(float currentTime)
    {
        if (analysisData.energyFrames == null || analysisData.energyFrames.Length == 0)
        {
            return 0f;
        }

        if (analysisData.energyFrames.Length == 1)
        {
            return analysisData.energyFrames[0].value;
        }

        while (energyIndex < analysisData.energyFrames.Length - 2 && analysisData.energyFrames[energyIndex + 1].time < currentTime)
        {
            energyIndex++;
        }

        TrackEnergyFrame currentFrame = analysisData.energyFrames[energyIndex];
        TrackEnergyFrame nextFrame = analysisData.energyFrames[Mathf.Min(energyIndex + 1, analysisData.energyFrames.Length - 1)];

        if (nextFrame.time <= currentFrame.time)
        {
            return currentFrame.value;
        }

        float t = Mathf.InverseLerp(currentFrame.time, nextFrame.time, currentTime);
        return Mathf.Lerp(currentFrame.value, nextFrame.value, t);
    }

    private void ResetPlaybackState()
    {
        peakIndex = 0;
        beatIndex = 0;
        energyIndex = 0;
        lastTime = -1f;
    }
}
