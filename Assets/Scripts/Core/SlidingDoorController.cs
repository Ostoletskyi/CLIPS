using UnityEngine;

public class SlidingDoorController : MonoBehaviour
{
    public float width = 8f;
    public float height = 5f;
    public float depth = 0.5f;
    public float frameThickness = 0.22f;
    public float openOffset = 2.3f;
    public float openCloseSmooth = 2.6f;
    public Color frameColor = new Color(0.05f, 0.06f, 0.07f, 1f);
    public Color panelColor = new Color(0.09f, 0.1f, 0.11f, 1f);
    public Color accentColor = new Color(1f, 0.68f, 0.16f, 1f);

    private Transform leftPanel;
    private Transform rightPanel;
    private Transform leftAccent;
    private Transform rightAccent;
    private float openness;
    private float targetOpenness;

    private void Awake()
    {
        Build();
    }

    public void SetOpen(bool open)
    {
        targetOpenness = open ? 1f : 0f;
    }

    private void Update()
    {
        openness = Mathf.Lerp(openness, targetOpenness, Time.deltaTime * openCloseSmooth);
        float slide = Mathf.Lerp(0f, openOffset, openness);

        if (leftPanel != null) leftPanel.localPosition = new Vector3(-width * 0.25f - slide, 0f, 0f);
        if (rightPanel != null) rightPanel.localPosition = new Vector3(width * 0.25f + slide, 0f, 0f);
        if (leftAccent != null) leftAccent.localPosition = new Vector3(0f, 0f, depth * 0.52f);
        if (rightAccent != null) rightAccent.localPosition = new Vector3(0f, 0f, depth * 0.52f);
    }

    private void Build()
    {
        CreateBox("FrameTop", new Vector3(0f, height * 0.5f - frameThickness * 0.5f, 0f), new Vector3(width, frameThickness, depth), frameColor);
        CreateBox("FrameBottom", new Vector3(0f, -height * 0.5f + frameThickness * 0.5f, 0f), new Vector3(width * 0.8f, frameThickness, depth), frameColor);
        CreateBox("FrameLeft", new Vector3(-width * 0.5f + frameThickness * 0.5f, 0f, 0f), new Vector3(frameThickness, height, depth), frameColor);
        CreateBox("FrameRight", new Vector3(width * 0.5f - frameThickness * 0.5f, 0f, 0f), new Vector3(frameThickness, height, depth), frameColor);

        leftPanel = CreateBox("LeftPanel", new Vector3(-width * 0.25f, 0f, 0f), new Vector3(width * 0.5f - frameThickness * 1.5f, height * 0.78f, depth * 0.72f), panelColor).transform;
        rightPanel = CreateBox("RightPanel", new Vector3(width * 0.25f, 0f, 0f), new Vector3(width * 0.5f - frameThickness * 1.5f, height * 0.78f, depth * 0.72f), panelColor).transform;
        leftAccent = CreateBox("LeftAccent", Vector3.zero, new Vector3(0.08f, height * 0.56f, 0.03f), accentColor).transform;
        rightAccent = CreateBox("RightAccent", Vector3.zero, new Vector3(0.08f, height * 0.56f, 0.03f), accentColor).transform;
        leftAccent.SetParent(leftPanel, false);
        rightAccent.SetParent(rightPanel, false);
    }

    private GameObject CreateBox(string objectName, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = objectName;
        box.transform.SetParent(transform, false);
        box.transform.localPosition = localPosition;
        box.transform.localRotation = Quaternion.identity;
        box.transform.localScale = localScale;

        Collider collider = box.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        Renderer renderer = box.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = CreateMaterial(color, color == accentColor);
        }

        return box;
    }

    private Material CreateMaterial(Color color, bool emissive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        else if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", emissive ? 0.38f : 0.18f);
        }

        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.8f);
        }

        return material;
    }
}
