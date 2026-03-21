using System.Collections;
using UnityEngine;

/// <summary>
/// Briefly scales an object up, then returns it to normal size.
/// </summary>
public class BeatPulse : MonoBehaviour
{
    public Vector3 normalScale = Vector3.one;
    public Vector3 beatScale = new Vector3(1.2f, 1.2f, 1.2f);
    public float pulseDuration = 0.15f;

    private Coroutine pulseCoroutine;

    public void Pulse()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (pulseCoroutine != null)
        {
            StopCoroutine(pulseCoroutine);
        }

        pulseCoroutine = StartCoroutine(PulseRoutine());
    }

    private IEnumerator PulseRoutine()
    {
        if (pulseDuration <= 0f)
        {
            transform.localScale = normalScale;
            pulseCoroutine = null;
            yield break;
        }

        transform.localScale = beatScale;

        float elapsed = 0f;
        while (elapsed < pulseDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / pulseDuration);
            transform.localScale = Vector3.Lerp(beatScale, normalScale, t);
            yield return null;
        }

        transform.localScale = normalScale;
        pulseCoroutine = null;
    }
}
