using System.Collections.Generic;
using UnityEngine;

public class FlightSequenceController : MonoBehaviour
{
    [System.Serializable]
    public sealed class SequenceCue
    {
        [Range(0f, 1f)] public float normalizedTime = 0.25f;
        [Range(0f, 1f)] public float slowdownMultiplier = 0.12f;
        public float holdDuration = 1.2f;
        public float openDuration = 1.6f;
        public float spawnAheadDistance = 18f;
    }

    public AudioSource audioSource;
    public CorridorFlyCamera flyCamera;
    public InfiniteTunnelController tunnel;
    public Transform sequenceRoot;
    public bool enableDoors = true;
    public bool autoGenerateCues = true;
    [Range(1, 4)] public int autoDoorCount = 3;
    public List<SequenceCue> cues = new List<SequenceCue>();

    private readonly List<SlidingDoorController> spawnedDoors = new List<SlidingDoorController>();
    private readonly Queue<SequenceCue> pendingCues = new Queue<SequenceCue>();
    private SlidingDoorController activeDoor;
    private float holdTimer;
    private float openTimer;
    private SequenceCue currentCue;
    private State state;

    private enum State
    {
        Cruising,
        Slowing,
        Holding,
        Opening,
        Releasing
    }

    private void Awake()
    {
        if (flyCamera == null && Camera.main != null)
        {
            flyCamera = Camera.main.GetComponent<CorridorFlyCamera>();
        }

        if (sequenceRoot == null)
        {
            sequenceRoot = transform;
        }

        BuildCueQueue();
    }

    public void ForceRefresh()
    {
        for (int i = spawnedDoors.Count - 1; i >= 0; i--)
        {
            if (spawnedDoors[i] != null)
            {
                SafeDestroy(spawnedDoors[i].gameObject);
            }
        }

        spawnedDoors.Clear();
        activeDoor = null;
        currentCue = null;
        holdTimer = 0f;
        openTimer = 0f;
        state = State.Cruising;
        BuildCueQueue();
    }

    private void Update()
    {
        if (audioSource == null || flyCamera == null || !audioSource.isPlaying)
        {
            return;
        }

        ProcessCues();
        CleanupDoors();
    }

    private void ProcessCues()
    {
        float normalizedTime = Mathf.Clamp01(audioSource.clip != null && audioSource.clip.length > 0f ? audioSource.time / audioSource.clip.length : 0f);

        if (state == State.Cruising && pendingCues.Count > 0 && normalizedTime >= pendingCues.Peek().normalizedTime)
        {
            currentCue = pendingCues.Dequeue();
            activeDoor = enableDoors ? SpawnDoor(currentCue.spawnAheadDistance) : null;
            if (activeDoor != null)
            {
                activeDoor.SetOpen(false);
            }

            flyCamera.SetSequenceSpeedMultiplier(Mathf.Max(0f, currentCue.slowdownMultiplier));
            holdTimer = currentCue.holdDuration;
            openTimer = currentCue.openDuration;
            state = State.Slowing;
        }

        switch (state)
        {
            case State.Slowing:
                if (flyCamera.sequenceSpeedMultiplier <= currentCue.slowdownMultiplier + 0.02f)
                {
                    state = State.Holding;
                }
                break;

            case State.Holding:
                holdTimer -= Time.deltaTime;
                if (holdTimer <= 0f)
                {
                    if (activeDoor != null)
                    {
                        activeDoor.SetOpen(true);
                    }

                    state = State.Opening;
                }
                break;

            case State.Opening:
                openTimer -= Time.deltaTime;
                if (openTimer <= 0f)
                {
                    flyCamera.SetSequenceSpeedMultiplier(1f);
                    state = State.Releasing;
                }
                break;

            case State.Releasing:
                if (flyCamera.sequenceSpeedMultiplier >= 0.98f)
                {
                    state = State.Cruising;
                    currentCue = null;
                    activeDoor = null;
                }
                break;
        }
    }

    private SlidingDoorController SpawnDoor(float spawnAheadDistance)
    {
        GameObject doorObject = new GameObject($"SequenceDoor_{spawnedDoors.Count:00}");
        doorObject.transform.SetParent(sequenceRoot, false);
        doorObject.transform.position = new Vector3(flyCamera.transform.position.x, 0f, flyCamera.transform.position.z + spawnAheadDistance);
        doorObject.transform.rotation = Quaternion.identity;

        SlidingDoorController door = doorObject.AddComponent<SlidingDoorController>();
        if (tunnel != null)
        {
            door.width = tunnel.tunnelWidth * 0.92f;
            door.height = tunnel.tunnelHeight * 0.92f;
            door.openOffset = tunnel.tunnelWidth * 0.24f;
        }

        spawnedDoors.Add(door);
        return door;
    }

    private void CleanupDoors()
    {
        for (int i = spawnedDoors.Count - 1; i >= 0; i--)
        {
            SlidingDoorController door = spawnedDoors[i];
            if (door == null)
            {
                spawnedDoors.RemoveAt(i);
                continue;
            }

            if (flyCamera.transform.position.z - door.transform.position.z > 14f)
            {
                SafeDestroy(door.gameObject);
                spawnedDoors.RemoveAt(i);
            }
        }
    }

    private void BuildCueQueue()
    {
        pendingCues.Clear();

        if (autoGenerateCues && cues.Count == 0)
        {
            for (int i = 0; i < autoDoorCount; i++)
            {
                float t = (i + 1f) / (autoDoorCount + 1f);
                cues.Add(new SequenceCue
                {
                    normalizedTime = Mathf.Lerp(0.18f, 0.82f, t),
                    slowdownMultiplier = 0.08f,
                    holdDuration = 1.05f + i * 0.12f,
                    openDuration = 1.35f,
                    spawnAheadDistance = 18f + i * 2f
                });
            }
        }

        cues.Sort((a, b) => a.normalizedTime.CompareTo(b.normalizedTime));
        for (int i = 0; i < cues.Count; i++)
        {
            pendingCues.Enqueue(cues[i]);
        }
    }

    private static void SafeDestroy(Object obj)
    {
        if (obj == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }
}
