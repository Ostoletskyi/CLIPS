using UnityEngine;

public class FlightSpeedRuntimeUI : MonoBehaviour
{
    public CorridorFlyCamera targetCamera;
    public bool visible = false;
    public KeyCode toggleKey = KeyCode.H;
    public Vector2 speedRange = new Vector2(2.5f, 8.5f);
    public Rect panelRect = new Rect(18f, 18f, 320f, 82f);

    private float sliderValue;

    private void Awake()
    {
        ResolveTarget();
        SyncFromTarget();
    }

    private void OnEnable()
    {
        ResolveTarget();
        SyncFromTarget();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            visible = !visible;
        }

        if (targetCamera == null)
        {
            ResolveTarget();
        }
    }

    private void OnGUI()
    {
        if (!visible || targetCamera == null)
        {
            return;
        }

        GUI.color = new Color(0.08f, 0.09f, 0.11f, 0.9f);
        GUI.Box(panelRect, GUIContent.none);
        GUI.color = Color.white;

        Rect titleRect = new Rect(panelRect.x + 12f, panelRect.y + 10f, panelRect.width - 24f, 18f);
        Rect sliderRect = new Rect(panelRect.x + 12f, panelRect.y + 34f, panelRect.width - 24f, 18f);
        Rect labelRect = new Rect(panelRect.x + 12f, panelRect.y + 56f, panelRect.width - 24f, 18f);

        GUI.Label(titleRect, "Flight Speed");
        sliderValue = GUI.HorizontalSlider(sliderRect, targetCamera.BaseSpeed, speedRange.x, speedRange.y);
        targetCamera.BaseSpeed = sliderValue;
        GUI.Label(labelRect, $"Base: {targetCamera.BaseSpeed:F2} | H hide/show");
    }

    private void ResolveTarget()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<CorridorFlyCamera>();
        }

        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.GetComponent<CorridorFlyCamera>();
        }
    }

    private void SyncFromTarget()
    {
        if (targetCamera != null)
        {
            sliderValue = targetCamera.BaseSpeed;
        }
    }
}
