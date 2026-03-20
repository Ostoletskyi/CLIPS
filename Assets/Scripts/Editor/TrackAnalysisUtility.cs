using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class TrackAnalysisUtility
{
    public const string DefaultAnalysisFolder = "Assets/Analysis";

    public static TrackAnalysisResult AnalyzeClip(
        AudioClip clip,
        bool useManualBpm,
        float manualBpm,
        float peakThreshold,
        int analysisStep,
        int smoothingWindow,
        float minimumPeakInterval)
    {
        if (clip == null)
        {
            return null;
        }

        analysisStep = Mathf.Max(64, analysisStep);
        smoothingWindow = Mathf.Max(1, smoothingWindow);
        minimumPeakInterval = Mathf.Max(0f, minimumPeakInterval);
        peakThreshold = Mathf.Clamp01(peakThreshold);

        string assetPath = AssetDatabase.GetAssetPath(clip);
        int totalSamples = clip.samples * clip.channels;
        float[] sampleData = new float[totalSamples];
        clip.GetData(sampleData, 0);

        float[] emphasizedSamples = ApplyLowFrequencyEmphasis(sampleData);

        var result = new TrackAnalysisResult
        {
            trackName = clip.name,
            assetPath = assetPath,
            duration = clip.length,
            sampleRate = clip.frequency,
            channels = clip.channels,
            bpm = useManualBpm ? manualBpm : 0f,
            usedManualBpm = useManualBpm,
            peakThreshold = peakThreshold,
            analysisStep = analysisStep,
            smoothingWindow = smoothingWindow,
            minimumPeakInterval = minimumPeakInterval,
            generatedAt = DateTime.UtcNow.ToString("o"),
            notes = useManualBpm
                ? "Manual BPM was used for beat time generation. Onsets are detected from positive energy delta with light low-frequency emphasis."
                : "Auto BPM detection is not implemented in this MVP. Onsets are detected from positive energy delta with light low-frequency emphasis."
        };

        BuildEnergyFrames(emphasizedSamples, clip, analysisStep, smoothingWindow, result.energyFrames);
        BuildDeltaEnergyFrames(result.energyFrames, result.deltaEnergyFrames);
        BuildOnsetPeaks(result.deltaEnergyFrames, peakThreshold, minimumPeakInterval, result.peaks, result.onsetTimes);

        if (useManualBpm && manualBpm > 0f)
        {
            BuildBeatTimes(result.duration, manualBpm, result.beatTimes);
        }

        return result;
    }

    public static string SaveAnalysisJson(TrackAnalysisResult result)
    {
        if (result == null)
        {
            return string.Empty;
        }

        EnsureAnalysisFolderExists();

        string jsonPath = $"{DefaultAnalysisFolder}/{result.trackName}.analysis.json";
        string json = JsonUtility.ToJson(result, true);
        File.WriteAllText(jsonPath, json);
        AssetDatabase.Refresh();
        return jsonPath;
    }

    private static void BuildEnergyFrames(
        float[] sampleData,
        AudioClip clip,
        int analysisStep,
        int smoothingWindow,
        List<TrackEnergyFrame> energyFrames)
    {
        int frameCount = Mathf.CeilToInt((float)sampleData.Length / analysisStep);
        var rawValues = new float[frameCount];

        for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            int start = frameIndex * analysisStep;
            int end = Mathf.Min(start + analysisStep, sampleData.Length);

            float sum = 0f;
            for (int i = start; i < end; i++)
            {
                sum += Mathf.Abs(sampleData[i]);
            }

            int count = Mathf.Max(1, end - start);
            rawValues[frameIndex] = sum / count;
        }

        for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            int start = Mathf.Max(0, frameIndex - smoothingWindow + 1);
            float smoothedSum = 0f;
            int count = 0;

            for (int i = start; i <= frameIndex; i++)
            {
                smoothedSum += rawValues[i];
                count++;
            }

            float time = GetFrameTime(frameIndex, analysisStep, clip);
            energyFrames.Add(new TrackEnergyFrame
            {
                time = time,
                value = smoothedSum / Mathf.Max(1, count)
            });
        }
    }

    private static void BuildDeltaEnergyFrames(
        List<TrackEnergyFrame> energyFrames,
        List<TrackEnergyFrame> deltaEnergyFrames)
    {
        if (energyFrames.Count == 0)
        {
            return;
        }

        deltaEnergyFrames.Add(new TrackEnergyFrame
        {
            time = energyFrames[0].time,
            value = 0f
        });

        for (int i = 1; i < energyFrames.Count; i++)
        {
            float delta = energyFrames[i].value - energyFrames[i - 1].value;
            deltaEnergyFrames.Add(new TrackEnergyFrame
            {
                time = energyFrames[i].time,
                value = Mathf.Max(0f, delta)
            });
        }
    }

    private static void BuildOnsetPeaks(
        List<TrackEnergyFrame> deltaEnergyFrames,
        float onsetThreshold,
        float minimumPeakInterval,
        List<TrackPeakEvent> peaks,
        List<float> onsetTimes)
    {
        if (deltaEnergyFrames.Count < 3)
        {
            return;
        }

        float lastPeakTime = -minimumPeakInterval;

        for (int i = 1; i < deltaEnergyFrames.Count - 1; i++)
        {
            float previous = deltaEnergyFrames[i - 1].value;
            float current = deltaEnergyFrames[i].value;
            float next = deltaEnergyFrames[i + 1].value;

            bool isOnset = current > 0f && current >= onsetThreshold && current >= previous && current > next;
            if (!isOnset)
            {
                continue;
            }

            float time = deltaEnergyFrames[i].time;
            if (time - lastPeakTime < minimumPeakInterval)
            {
                continue;
            }

            peaks.Add(new TrackPeakEvent
            {
                time = time,
                strength = current
            });

            onsetTimes.Add(time);
            lastPeakTime = time;
        }
    }

    private static void BuildBeatTimes(float duration, float bpm, List<float> beatTimes)
    {
        float beatInterval = 60f / bpm;
        for (float time = 0f; time <= duration; time += beatInterval)
        {
            beatTimes.Add(time);
        }
    }

    private static float[] ApplyLowFrequencyEmphasis(float[] sampleData)
    {
        if (sampleData == null || sampleData.Length == 0)
        {
            return Array.Empty<float>();
        }

        var emphasized = new float[sampleData.Length];

        if (sampleData.Length == 1)
        {
            emphasized[0] = Mathf.Abs(sampleData[0]);
            return emphasized;
        }

        emphasized[0] = Mathf.Abs((sampleData[0] + sampleData[1]) * 0.5f);

        for (int i = 1; i < sampleData.Length - 1; i++)
        {
            float averaged = (sampleData[i - 1] + sampleData[i] + sampleData[i + 1]) / 3f;
            emphasized[i] = Mathf.Abs(averaged);
        }

        int lastIndex = sampleData.Length - 1;
        emphasized[lastIndex] = Mathf.Abs((sampleData[lastIndex - 1] + sampleData[lastIndex]) * 0.5f);
        return emphasized;
    }

    private static float GetFrameTime(int frameIndex, int analysisStep, AudioClip clip)
    {
        float sampleIndex = frameIndex * analysisStep;
        float samplesPerSecond = clip.frequency * clip.channels;
        return sampleIndex / samplesPerSecond;
    }

    private static void EnsureAnalysisFolderExists()
    {
        if (AssetDatabase.IsValidFolder(DefaultAnalysisFolder))
        {
            return;
        }

        AssetDatabase.CreateFolder("Assets", "Analysis");
    }
}
