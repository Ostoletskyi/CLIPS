using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class AudioPreviewUtility
{
    private static readonly Type AudioUtilType = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
    private static readonly MethodInfo PlayPreviewClipMethod = GetMethod(
        "PlayPreviewClip",
        typeof(AudioClip),
        typeof(int),
        typeof(bool));
    private static readonly MethodInfo StopAllPreviewClipsMethod = GetMethod("StopAllPreviewClips");
    private static readonly MethodInfo IsPreviewClipPlayingMethod = GetMethod("IsPreviewClipPlaying");
    private static readonly MethodInfo GetPreviewClipPositionMethod = GetMethod("GetPreviewClipPosition");
    private static readonly MethodInfo StopPreviewClipMethod = GetMethod("StopPreviewClip", typeof(AudioClip));

    public static void Play(AudioClip clip)
    {
        if (clip == null || PlayPreviewClipMethod == null)
        {
            return;
        }

        Stop();
        PlayPreviewClipMethod.Invoke(null, new object[] { clip, 0, false });
    }

    public static void Stop()
    {
        if (StopAllPreviewClipsMethod != null)
        {
            StopAllPreviewClipsMethod.Invoke(null, null);
        }
    }

    public static void Stop(AudioClip clip)
    {
        if (clip == null)
        {
            Stop();
            return;
        }

        if (StopPreviewClipMethod != null)
        {
            StopPreviewClipMethod.Invoke(null, new object[] { clip });
            return;
        }

        Stop();
    }

    public static bool IsPlaying()
    {
        if (IsPreviewClipPlayingMethod == null)
        {
            return false;
        }

        return (bool)IsPreviewClipPlayingMethod.Invoke(null, null);
    }

    public static float GetPlaybackTime()
    {
        if (GetPreviewClipPositionMethod == null)
        {
            return 0f;
        }

        object value = GetPreviewClipPositionMethod.Invoke(null, null);
        return value is float time ? time : 0f;
    }

    private static MethodInfo GetMethod(string name, params Type[] parameterTypes)
    {
        if (AudioUtilType == null)
        {
            return null;
        }

        return AudioUtilType.GetMethod(
            name,
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            parameterTypes,
            null);
    }
}
