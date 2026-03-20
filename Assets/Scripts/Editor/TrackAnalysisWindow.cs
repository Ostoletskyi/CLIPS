using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class TrackAnalysisWindow : EditorWindow
{
    private const int PreviewCount = 8;
    private const float GraphHeight = 220f;
    private static readonly Color EnergyColor = new Color(0.25f, 0.85f, 1f, 1f);
    private static readonly Color GridColor = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color PeakColor = new Color(1f, 0.75f, 0.2f, 1f);
    private static readonly Color StrongPeakColor = new Color(1f, 0.35f, 0.2f, 1f);
    private static readonly Color PlayheadColor = new Color(0.35f, 1f, 0.45f, 1f);

    private AudioClip selectedClip;
    private bool useManualBpm = true;
    private float manualBpm = 174f;
    private float peakThreshold = 0.18f;
    private int analysisStep = 2048;
    private int smoothingWindow = 4;
    private float minimumPeakInterval = 0.08f;

    private TrackAnalysisResult lastResult;
    private string lastJsonPath = string.Empty;
    private Vector2 scrollPosition;
    private bool analysisDirty;

    [MenuItem("Tools/Track Analysis Tool")]
    public static void OpenWindow()
    {
        TrackAnalysisWindow window = GetWindow<TrackAnalysisWindow>("Track Analysis Tool");
        window.minSize = new Vector2(640f, 760f);
    }

    private void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        AudioPreviewUtility.Stop();
    }

    private void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        DrawTrackSelectionBlock();
        EditorGUILayout.Space(8f);
        DrawTrackInfoBlock();
        EditorGUILayout.Space(8f);
        DrawAnalysisParametersBlock();
        EditorGUILayout.Space(8f);
        DrawActionButtonsBlock();
        EditorGUILayout.Space(8f);
        DrawPlaybackBlock();
        EditorGUILayout.Space(8f);
        DrawGraphBlock();
        EditorGUILayout.Space(8f);
        DrawResultBlock();

        EditorGUILayout.EndScrollView();
    }

    private void OnEditorUpdate()
    {
        if (AudioPreviewUtility.IsPlaying())
        {
            Repaint();
            return;
        }

        if (selectedClip != null && AudioPreviewUtility.GetPlaybackTime() > 0f)
        {
            Repaint();
        }
    }

    private void DrawTrackSelectionBlock()
    {
        EditorGUILayout.LabelField("Track Selection", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        AudioClip newClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", selectedClip, typeof(AudioClip), false);
        if (EditorGUI.EndChangeCheck())
        {
            if (selectedClip != newClip)
            {
                AudioPreviewUtility.Stop(selectedClip);
            }

            selectedClip = newClip;
            lastResult = null;
            lastJsonPath = string.Empty;
            analysisDirty = false;
        }

        using (new EditorGUI.DisabledScope(selectedClip == null))
        {
            EditorGUILayout.TextField("Selected File", selectedClip != null ? selectedClip.name : string.Empty);
            if (GUILayout.Button("Clear Selected Track"))
            {
                AudioPreviewUtility.Stop(selectedClip);
                selectedClip = null;
                lastResult = null;
                lastJsonPath = string.Empty;
                analysisDirty = false;
            }
        }
    }

    private void DrawTrackInfoBlock()
    {
        EditorGUILayout.LabelField("Track Info", EditorStyles.boldLabel);

        if (selectedClip == null)
        {
            EditorGUILayout.HelpBox("Select an AudioClip to see its details.", MessageType.Info);
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(selectedClip);

        EditorGUILayout.LabelField("Name", selectedClip.name);
        EditorGUILayout.LabelField("Duration", $"{selectedClip.length:F2} sec");
        EditorGUILayout.LabelField("Sample Rate", $"{selectedClip.frequency} Hz");
        EditorGUILayout.LabelField("Channels", selectedClip.channels.ToString());
        EditorGUILayout.LabelField("Analysis Step", analysisStep.ToString());
        EditorGUILayout.LabelField("Asset Path", assetPath);
    }

    private void DrawAnalysisParametersBlock()
    {
        EditorGUILayout.LabelField("Analysis Parameters", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        useManualBpm = EditorGUILayout.Toggle("Use Manual BPM", useManualBpm);
        using (new EditorGUI.DisabledScope(!useManualBpm))
        {
            manualBpm = EditorGUILayout.FloatField("Manual BPM", manualBpm);
        }

        peakThreshold = EditorGUILayout.Slider("Onset Threshold", peakThreshold, 0.01f, 1f);
        analysisStep = EditorGUILayout.IntField("Analysis Step", analysisStep);
        smoothingWindow = EditorGUILayout.IntField("Smoothing Window", smoothingWindow);
        minimumPeakInterval = EditorGUILayout.FloatField("Min Peak Interval", minimumPeakInterval);

        if (EditorGUI.EndChangeCheck() && lastResult != null)
        {
            analysisDirty = true;
        }

        if (analysisDirty)
        {
            EditorGUILayout.HelpBox("Parameters changed. Re-analyze the track to update graph and results.", MessageType.Warning);
        }
    }

    private void DrawActionButtonsBlock()
    {
        EditorGUILayout.LabelField("Actions", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(selectedClip == null))
        {
            if (GUILayout.Button("Analyze Track", GUILayout.Height(30f)))
            {
                RunAnalysis();
            }

            if (GUILayout.Button("Generate JSON", GUILayout.Height(30f)))
            {
                if (lastResult == null || analysisDirty)
                {
                    RunAnalysis();
                }

                GenerateJson();
            }

            if (GUILayout.Button("Analyze + Generate JSON", GUILayout.Height(30f)))
            {
                RunAnalysis();
                GenerateJson();
            }
        }
    }

    private void DrawPlaybackBlock()
    {
        EditorGUILayout.LabelField("Playback", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(selectedClip == null))
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Play", GUILayout.Height(26f)))
            {
                AudioPreviewUtility.Play(selectedClip);
                Repaint();
            }

            if (GUILayout.Button("Stop", GUILayout.Height(26f)))
            {
                AudioPreviewUtility.Stop(selectedClip);
                Repaint();
            }

            EditorGUILayout.EndHorizontal();
        }

        float playbackTime = GetCurrentPlaybackTime();
        string playbackText = selectedClip == null
            ? "No clip selected"
            : $"{playbackTime:F2}s / {selectedClip.length:F2}s";
        EditorGUILayout.LabelField("Playback Time", playbackText);
    }

    private void DrawGraphBlock()
    {
        EditorGUILayout.LabelField("Graph", EditorStyles.boldLabel);

        Rect rect = GUILayoutUtility.GetRect(10f, GraphHeight, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, new Color(0.11f, 0.12f, 0.14f, 1f));

        if (lastResult == null || lastResult.energyFrames.Count == 0)
        {
            DrawCenteredLabel(rect, "Run analysis to see the energy graph.");
            return;
        }

        DrawGrid(rect);
        DrawEnergyGraph(rect, lastResult.energyFrames);
        DrawPeakMarkers(rect, lastResult.peaks, GetMaxValue(lastResult.energyFrames));
        DrawPlayhead(rect, GetCurrentPlaybackTime());
        DrawGraphLegend();
    }

    private void DrawResultBlock()
    {
        EditorGUILayout.LabelField("Result", EditorStyles.boldLabel);

        if (lastResult == null)
        {
            EditorGUILayout.HelpBox("No analysis has been run yet.", MessageType.None);
            return;
        }

        EditorGUILayout.LabelField("Peaks Found", lastResult.peaks.Count.ToString());
        EditorGUILayout.LabelField("BPM Used", lastResult.usedManualBpm ? lastResult.bpm.ToString("F2") : "Not set");
        EditorGUILayout.LabelField("Energy Samples", lastResult.energyFrames.Count.ToString());
        EditorGUILayout.LabelField("Delta Samples", lastResult.deltaEnergyFrames.Count.ToString());
        EditorGUILayout.LabelField("JSON Path", string.IsNullOrEmpty(lastJsonPath) ? "Not generated yet" : lastJsonPath);

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Peak Preview", EditorStyles.boldLabel);
        DrawPeakPreview();

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Energy Preview", EditorStyles.boldLabel);
        DrawEnergyPreview();
    }

    private void DrawPeakPreview()
    {
        if (lastResult.peaks.Count == 0)
        {
            EditorGUILayout.LabelField("No peaks detected.");
            return;
        }

        int count = Mathf.Min(PreviewCount, lastResult.peaks.Count);
        for (int i = 0; i < count; i++)
        {
            TrackPeakEvent peak = lastResult.peaks[i];
            EditorGUILayout.LabelField($"{i + 1}. {peak.time:F3}s | strength {peak.strength:F3}");
        }
    }

    private void DrawEnergyPreview()
    {
        if (lastResult.energyFrames.Count == 0)
        {
            EditorGUILayout.LabelField("No energy frames calculated.");
            return;
        }

        int count = Mathf.Min(PreviewCount, lastResult.energyFrames.Count);
        for (int i = 0; i < count; i++)
        {
            TrackEnergyFrame frame = lastResult.energyFrames[i];
            EditorGUILayout.LabelField($"{i + 1}. {frame.time:F3}s | value {frame.value:F3}");
        }
    }

    private void DrawGrid(Rect rect)
    {
        Handles.BeginGUI();
        Handles.color = GridColor;

        const int verticalLines = 8;
        const int horizontalLines = 4;

        for (int i = 0; i <= verticalLines; i++)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax, i / (float)verticalLines);
            Handles.DrawLine(new Vector3(x, rect.yMin), new Vector3(x, rect.yMax));
        }

        for (int i = 0; i <= horizontalLines; i++)
        {
            float y = Mathf.Lerp(rect.yMin, rect.yMax, i / (float)horizontalLines);
            Handles.DrawLine(new Vector3(rect.xMin, y), new Vector3(rect.xMax, y));
        }

        Handles.EndGUI();
    }

    private void DrawEnergyGraph(Rect rect, List<TrackEnergyFrame> frames)
    {
        int targetPointCount = Mathf.Max(2, Mathf.RoundToInt(rect.width));
        Vector3[] points = BuildGraphPoints(rect, frames, targetPointCount);
        if (points.Length < 2)
        {
            return;
        }

        Handles.BeginGUI();
        Handles.color = EnergyColor;
        Handles.DrawAAPolyLine(2f, points);
        Handles.EndGUI();
    }

    private void DrawPeakMarkers(Rect rect, List<TrackPeakEvent> peaks, float maxEnergy)
    {
        if (peaks == null || peaks.Count == 0 || selectedClip == null)
        {
            return;
        }

        float strongPeakThreshold = GetStrongPeakThreshold(peaks);
        Handles.BeginGUI();

        int drawStep = Mathf.Max(1, peaks.Count / Mathf.Max(1, Mathf.RoundToInt(rect.width / 6f)));
        for (int i = 0; i < peaks.Count; i += drawStep)
        {
            TrackPeakEvent peak = peaks[i];
            float normalizedTime = Mathf.Clamp01(peak.time / Mathf.Max(0.0001f, selectedClip.length));
            float normalizedValue = Mathf.Clamp01(peak.strength / Mathf.Max(0.0001f, maxEnergy));

            float x = Mathf.Lerp(rect.xMin, rect.xMax, normalizedTime);
            float y = Mathf.Lerp(rect.yMax - 4f, rect.yMin + 4f, normalizedValue);
            float size = peak.strength >= strongPeakThreshold ? 6f : 4f;

            Handles.color = peak.strength >= strongPeakThreshold ? StrongPeakColor : PeakColor;
            Handles.DrawSolidDisc(new Vector3(x, y), Vector3.forward, size * 0.5f);
        }

        Handles.EndGUI();
    }

    private void DrawPlayhead(Rect rect, float playbackTime)
    {
        if (selectedClip == null || playbackTime <= 0f)
        {
            return;
        }

        float normalizedTime = Mathf.Clamp01(playbackTime / Mathf.Max(0.0001f, selectedClip.length));
        float x = Mathf.Lerp(rect.xMin, rect.xMax, normalizedTime);

        Handles.BeginGUI();
        Handles.color = PlayheadColor;
        Handles.DrawAAPolyLine(2f, new Vector3(x, rect.yMin), new Vector3(x, rect.yMax));
        Handles.EndGUI();
    }

    private void DrawGraphLegend()
    {
        EditorGUILayout.BeginHorizontal();
        DrawLegendItem(EnergyColor, "Energy");
        DrawLegendItem(PeakColor, "Peaks");
        DrawLegendItem(StrongPeakColor, "Strong Peaks");
        DrawLegendItem(PlayheadColor, "Playhead");
        EditorGUILayout.EndHorizontal();
    }

    private void DrawLegendItem(Color color, string label)
    {
        Rect rect = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f));
        EditorGUI.DrawRect(rect, color);
        GUILayout.Label(label, GUILayout.Width(90f));
    }

    private void DrawCenteredLabel(Rect rect, string text)
    {
        GUIStyle style = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.8f, 0.82f, 0.86f, 1f) }
        };

        GUI.Label(rect, text, style);
    }

    private Vector3[] BuildGraphPoints(Rect rect, List<TrackEnergyFrame> frames, int targetPointCount)
    {
        if (frames == null || frames.Count == 0 || selectedClip == null)
        {
            return new Vector3[0];
        }

        float duration = Mathf.Max(0.0001f, selectedClip.length);
        float maxValue = GetMaxValue(frames);
        int step = Mathf.Max(1, Mathf.CeilToInt(frames.Count / (float)targetPointCount));
        var points = new List<Vector3>(targetPointCount + 1);

        for (int i = 0; i < frames.Count; i += step)
        {
            TrackEnergyFrame frame = frames[i];
            float normalizedTime = Mathf.Clamp01(frame.time / duration);
            float normalizedValue = Mathf.Clamp01(frame.value / Mathf.Max(0.0001f, maxValue));

            float x = Mathf.Lerp(rect.xMin, rect.xMax, normalizedTime);
            float y = Mathf.Lerp(rect.yMax - 2f, rect.yMin + 2f, normalizedValue);
            points.Add(new Vector3(x, y, 0f));
        }

        TrackEnergyFrame lastFrame = frames[frames.Count - 1];
        float lastX = Mathf.Lerp(rect.xMin, rect.xMax, Mathf.Clamp01(lastFrame.time / duration));
        float lastY = Mathf.Lerp(rect.yMax - 2f, rect.yMin + 2f, Mathf.Clamp01(lastFrame.value / Mathf.Max(0.0001f, maxValue)));
        points.Add(new Vector3(lastX, lastY, 0f));

        return points.ToArray();
    }

    private float GetMaxValue(List<TrackEnergyFrame> frames)
    {
        float maxValue = 0.0001f;
        for (int i = 0; i < frames.Count; i++)
        {
            if (frames[i].value > maxValue)
            {
                maxValue = frames[i].value;
            }
        }

        return maxValue;
    }

    private float GetStrongPeakThreshold(List<TrackPeakEvent> peaks)
    {
        float maxStrength = 0f;
        for (int i = 0; i < peaks.Count; i++)
        {
            if (peaks[i].strength > maxStrength)
            {
                maxStrength = peaks[i].strength;
            }
        }

        return maxStrength * 0.7f;
    }

    private float GetCurrentPlaybackTime()
    {
        if (selectedClip == null)
        {
            return 0f;
        }

        float playbackTime = AudioPreviewUtility.GetPlaybackTime();
        return Mathf.Clamp(playbackTime, 0f, selectedClip.length);
    }

    private void RunAnalysis()
    {
        lastResult = TrackAnalysisUtility.AnalyzeClip(
            selectedClip,
            useManualBpm,
            manualBpm,
            peakThreshold,
            analysisStep,
            smoothingWindow,
            minimumPeakInterval);

        lastJsonPath = string.Empty;
        analysisDirty = false;
        Repaint();
    }

    private void GenerateJson()
    {
        if (lastResult == null)
        {
            return;
        }

        lastJsonPath = TrackAnalysisUtility.SaveAnalysisJson(lastResult);
    }
}
