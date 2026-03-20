using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Tracks beats from an AudioSource using a simple BPM timer.
/// </summary>
public class BeatManager : MonoBehaviour
{
    public AudioSource audioSource;
    public float bpm = 174f;
    public float startOffset = 0f;
    public UnityEvent onBeat;
    public UnityEvent onBar;
    public UnityEvent onPhrase;

    private int lastBeat = -1;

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

        if (bpm <= 0f)
        {
            return;
        }

        float currentTime = audioSource.time;
        if (currentTime < startOffset)
        {
            return;
        }

        float beatInterval = 60f / bpm;
        int currentBeat = Mathf.FloorToInt((currentTime - startOffset) / beatInterval);

        if (currentBeat == lastBeat)
        {
            return;
        }

        lastBeat = currentBeat;

        onBeat?.Invoke();

        if (currentBeat % 4 == 0)
        {
            onBar?.Invoke();
        }

        if (currentBeat % 8 == 0)
        {
            onPhrase?.Invoke();
        }
    }
}
