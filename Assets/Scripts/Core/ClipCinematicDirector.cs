using UnityEngine;

public class ClipCinematicDirector : MonoBehaviour
{
    [Header("References")]
    public AudioSource audioSource;
    public CorridorFlyCamera flyCamera;
    public InfiniteTunnelController tunnel;
    public OrbFieldController orbField;
    public FlightSpeedRuntimeUI runtimeUi;

    [Header("Caption")]
    public string trackTitle = "Lex Nox";
    public string composerAuthor = "Ostoletskyi";
    public bool hideRuntimeUi = true;
    public bool showCaption = true;
    public Vector2 captionMargin = new Vector2(122f, 38f);
    public float captionTitleSize = 28f;
    public float captionAuthorSize = 18f;
    public Color captionTitleColor = new Color(0.82f, 0.94f, 1f, 1f);
    public Color captionAuthorColor = new Color(0.5f, 0.86f, 1f, 0.9f);
    public Color captionGlowColor = new Color(0.15f, 0.7f, 1f, 0.45f);
    public float captionGlowOffset = 1f;

    [Header("Flight Direction")]
    public float introDuration = 4.5f;
    public float introSpeedMultiplier = 0.58f;
    public float finaleDuration = 5f;
    public float finaleSlowdown = 0.8f;

    [Header("Flight Framing")]
    public float lateralFrameDrift = 0.32f;
    public float verticalFrameDrift = 0.1f;
    public float depthFrameDrift = 0.04f;
    public float cinematicBlend = 0.22f;
    public float yawDriftMultiplier = 2.8f;
    public float pitchDriftMultiplier = 3.5f;
    public float rollDriftMultiplier = 4.2f;
    public float driftFrequency = 0.22f;
    public float accentFrequency = 0.43f;

    private GUIStyle titleStyle;
    private GUIStyle authorStyle;
    private GUIStyle glowTitleStyle;
    private GUIStyle glowAuthorStyle;
    private Font captionFont;
    private float clipLength = 1f;

    private void Awake()
    {
        ResolveReferences();
        EnsureStyles();
    }

    private void OnEnable()
    {
        ResolveReferences();
        EnsureStyles();
    }

    private void Update()
    {
        ResolveReferences();
        UpdateRuntimeUi();

        if (flyCamera == null)
        {
            return;
        }

        if (audioSource != null && audioSource.clip != null)
        {
            clipLength = Mathf.Max(1f, audioSource.clip.length);
        }

        float time = audioSource != null ? audioSource.time : Time.timeSinceLevelLoad;
        float introTime = Mathf.Min(introDuration, clipLength * 0.14f);
        float finaleTime = Mathf.Min(finaleDuration, clipLength * 0.14f);
        float finaleStart = Mathf.Max(introTime + 4f, clipLength - finaleTime);

        if (time < introTime)
        {
            UpdateIntroPhase(time, introTime);
        }
        else if (time >= finaleStart)
        {
            UpdateFinalePhase(time - finaleStart, Mathf.Max(0.5f, clipLength - finaleStart));
        }
        else
        {
            UpdateMainPhase();
        }
    }

    private void OnGUI()
    {
        if (!showCaption)
        {
            return;
        }

        EnsureStyles();
        string title = string.IsNullOrWhiteSpace(trackTitle) ? "Untitled Track" : trackTitle;
        string author = string.IsNullOrWhiteSpace(composerAuthor) ? string.Empty : composerAuthor;

        float width = Mathf.Min(620f, Screen.width * 0.58f);
        float x = Screen.width - width - captionMargin.x;
        float y = Screen.height - 122f - captionMargin.y;
        Rect titleRect = new Rect(x, y, width, 44f);
        Rect authorRect = new Rect(x, y + 40f, width, 32f);

        DrawGlowLabel(titleRect, title, glowTitleStyle, titleStyle);
        if (!string.IsNullOrWhiteSpace(author))
        {
            DrawGlowLabel(authorRect, author, glowAuthorStyle, authorStyle);
        }
    }

    private void UpdateRuntimeUi()
    {
        if (hideRuntimeUi && runtimeUi != null)
        {
            runtimeUi.visible = false;
        }
    }

    private void UpdateIntroPhase(float elapsed, float duration)
    {
        float t = EaseInOut(Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
        flyCamera.runtimeSpeedMultiplier = Mathf.Lerp(introSpeedMultiplier, 1f, t);

        Vector3 offset = new Vector3(
            Mathf.Lerp(0.18f, 0.06f, t),
            Mathf.Lerp(0.06f, 0.02f, t),
            0f);

        Vector3 euler = new Vector3(
            Mathf.Lerp(1.5f, 0.2f, t),
            Mathf.Lerp(3.5f, 0.4f, t),
            Mathf.Lerp(-1.4f, -0.2f, t));

        flyCamera.ClearCinematicWorldPose();
        flyCamera.SetCinematicOffsetPose(offset, euler, Mathf.Lerp(cinematicBlend * 1.2f, cinematicBlend, t));
    }

    private void UpdateMainPhase()
    {
        flyCamera.runtimeSpeedMultiplier = 1f;
        flyCamera.ClearCinematicWorldPose();

        float t = Time.time;
        float localX = Mathf.Sin(t * driftFrequency) * lateralFrameDrift + Mathf.Sin(t * accentFrequency + 1.1f) * lateralFrameDrift * 0.28f;
        float localY = Mathf.Sin(t * (driftFrequency * 0.73f) + 0.8f) * verticalFrameDrift + Mathf.Cos(t * (accentFrequency * 0.85f) + 0.3f) * verticalFrameDrift * 0.22f;
        float localZ = Mathf.Sin(t * (driftFrequency * 0.55f) + 0.5f) * depthFrameDrift;

        float yaw = localX * yawDriftMultiplier;
        float pitch = -localY * pitchDriftMultiplier;
        float roll = -localX * rollDriftMultiplier;

        flyCamera.SetCinematicOffsetPose(new Vector3(localX, localY, localZ), new Vector3(pitch, yaw, roll), cinematicBlend);
    }

    private void UpdateFinalePhase(float elapsed, float duration)
    {
        float t = EaseInOut(Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
        flyCamera.runtimeSpeedMultiplier = Mathf.Lerp(1f, finaleSlowdown, t);
        flyCamera.ClearCinematicWorldPose();

        Vector3 offset = new Vector3(
            Mathf.Lerp(0.04f, -0.1f, t),
            Mathf.Lerp(0.02f, 0.16f, t),
            0f);

        Vector3 euler = new Vector3(
            Mathf.Lerp(0.2f, 1.8f, t),
            Mathf.Lerp(0.6f, 4f, t),
            Mathf.Lerp(-0.2f, -2.4f, t));

        flyCamera.SetCinematicOffsetPose(offset, euler, Mathf.Lerp(cinematicBlend, cinematicBlend * 1.1f, t));
    }

    private void ResolveReferences()
    {
        if (audioSource == null)
        {
            AudioReactiveController reactive = FindObjectOfType<AudioReactiveController>();
            if (reactive != null)
            {
                audioSource = reactive.audioSource;
            }
        }

        if (flyCamera == null && Camera.main != null)
        {
            flyCamera = Camera.main.GetComponent<CorridorFlyCamera>();
        }

        if (tunnel == null)
        {
            tunnel = FindObjectOfType<InfiniteTunnelController>();
        }

        if (orbField == null)
        {
            orbField = FindObjectOfType<OrbFieldController>();
        }

        if (runtimeUi == null && Camera.main != null)
        {
            runtimeUi = Camera.main.GetComponent<FlightSpeedRuntimeUI>();
        }
    }

    private void EnsureStyles()
    {
        if (captionFont == null)
        {
            captionFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 16);
        }

        if (titleStyle == null)
        {
            titleStyle = CreateStyle(TextAnchor.LowerRight, Mathf.RoundToInt(captionTitleSize), captionTitleColor);
            authorStyle = CreateStyle(TextAnchor.LowerRight, Mathf.RoundToInt(captionAuthorSize), captionAuthorColor);
            glowTitleStyle = CreateStyle(TextAnchor.LowerRight, Mathf.RoundToInt(captionTitleSize), captionGlowColor);
            glowAuthorStyle = CreateStyle(TextAnchor.LowerRight, Mathf.RoundToInt(captionAuthorSize), captionGlowColor * 0.82f);
        }
        else
        {
            titleStyle.fontSize = Mathf.RoundToInt(captionTitleSize);
            titleStyle.normal.textColor = captionTitleColor;
            authorStyle.fontSize = Mathf.RoundToInt(captionAuthorSize);
            authorStyle.normal.textColor = captionAuthorColor;
            glowTitleStyle.fontSize = Mathf.RoundToInt(captionTitleSize);
            glowTitleStyle.normal.textColor = captionGlowColor;
            glowAuthorStyle.fontSize = Mathf.RoundToInt(captionAuthorSize);
            glowAuthorStyle.normal.textColor = captionGlowColor * 0.82f;
        }
    }

    private GUIStyle CreateStyle(TextAnchor anchor, int fontSize, Color color)
    {
        GUIStyle style = new GUIStyle();
        style.alignment = anchor;
        style.font = captionFont;
        style.fontSize = fontSize;
        style.richText = false;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = color;
        style.clipping = TextClipping.Overflow;
        style.wordWrap = false;
        return style;
    }

    private void DrawGlowLabel(Rect rect, string text, GUIStyle glowStyle, GUIStyle mainStyle)
    {
        GUI.Label(new Rect(rect.x - captionGlowOffset, rect.y, rect.width, rect.height), text, glowStyle);
        GUI.Label(new Rect(rect.x + captionGlowOffset, rect.y, rect.width, rect.height), text, glowStyle);
        GUI.Label(new Rect(rect.x, rect.y + captionGlowOffset, rect.width, rect.height), text, glowStyle);
        GUI.Label(rect, text, mainStyle);
    }

    private static float EaseInOut(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }
}
