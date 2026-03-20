using System;
using System.Collections.Generic;

[Serializable]
public class TrackAnalysisResult
{
    public string trackName;
    public string assetPath;
    public float duration;
    public int sampleRate;
    public int channels;
    public float bpm;
    public bool usedManualBpm;
    public float peakThreshold;
    public int analysisStep;
    public int smoothingWindow;
    public float minimumPeakInterval;
    public string generatedAt;
    public string notes;
    public List<TrackPeakEvent> peaks = new List<TrackPeakEvent>();
    public List<TrackEnergyFrame> energyFrames = new List<TrackEnergyFrame>();
    public List<TrackEnergyFrame> deltaEnergyFrames = new List<TrackEnergyFrame>();
    public List<float> beatTimes = new List<float>();
    public List<float> onsetTimes = new List<float>();
}

[Serializable]
public class TrackPeakEvent
{
    public float time;
    public float strength;
}

[Serializable]
public class TrackEnergyFrame
{
    public float time;
    public float value;
}
