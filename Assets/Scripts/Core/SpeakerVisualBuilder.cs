using System.Collections.Generic;
using UnityEngine;

public class SpeakerVisualBuilder : MonoBehaviour
{
    [Header("Build")]
    public bool rebuildOnAwake = true;
    public bool hideSourceRenderer = true;
    public bool removePrimitiveColliders = true;

    [Header("Links")]
    public SpeakerMembraneReactive membraneReactive;
    public Transform speakerRoot;
    public Transform speakerBody;
    public Transform speakerCone;
    public Transform speakerRing;
    public Transform speakerCap;

    [Header("Dimensions")]
    public Vector3 bodyLocalPosition = new Vector3(0f, 0f, -0.18f);
    public Vector3 bodyLocalScale = new Vector3(1.5f, 1.5f, 0.6f);
    public Vector3 coneLocalPosition = new Vector3(0f, 0f, 0.08f);
    public Vector3 coneLocalScale = new Vector3(0.95f, 0.16f, 0.95f);
    public Vector3 ringLocalPosition = new Vector3(0f, 0f, 0.04f);
    public Vector3 ringLocalScale = new Vector3(1.14f, 0.08f, 1.14f);
    public Vector3 capLocalPosition = new Vector3(0f, 0f, 0.16f);
    public Vector3 capLocalScale = new Vector3(0.26f, 0.04f, 0.26f);

    [Header("Look")]
    public Color bodyColor = new Color(0.06f, 0.065f, 0.075f, 1f);
    public Color coneColor = new Color(0.11f, 0.12f, 0.13f, 1f);
    public Color ringColor = new Color(0.22f, 0.24f, 0.25f, 1f);
    public Color capColor = new Color(0.03f, 0.03f, 0.035f, 1f);
    public float smoothness = 0.28f;

    private readonly List<Material> runtimeMaterials = new List<Material>();

    private void Awake()
    {
        if (rebuildOnAwake)
        {
            BuildOrRefresh();
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                SafeDestroy(runtimeMaterials[i]);
            }
        }

        runtimeMaterials.Clear();
    }

    public void BuildOrRefresh()
    {
        speakerRoot = EnsureChild(transform, "SpeakerRoot");
        speakerBody = EnsurePrimitive(speakerRoot, "SpeakerBody", PrimitiveType.Cube);
        speakerCone = EnsurePrimitive(speakerRoot, "SpeakerCone", PrimitiveType.Cylinder);
        speakerRing = EnsurePrimitive(speakerRoot, "SpeakerRing", PrimitiveType.Cylinder);
        speakerCap = EnsurePrimitive(speakerRoot, "SpeakerCap", PrimitiveType.Cylinder);

        speakerRoot.localPosition = Vector3.zero;
        speakerRoot.localRotation = Quaternion.identity;
        speakerRoot.localScale = Vector3.one;

        ConfigurePart(speakerBody, bodyLocalPosition, Quaternion.identity, bodyLocalScale);
        ConfigurePart(speakerCone, coneLocalPosition, Quaternion.Euler(90f, 0f, 0f), coneLocalScale);
        ConfigurePart(speakerRing, ringLocalPosition, Quaternion.Euler(90f, 0f, 0f), ringLocalScale);
        ConfigurePart(speakerCap, capLocalPosition, Quaternion.Euler(90f, 0f, 0f), capLocalScale);

        ApplyMaterial(speakerBody, bodyColor);
        ApplyMaterial(speakerCone, coneColor);
        ApplyMaterial(speakerRing, ringColor);
        ApplyMaterial(speakerCap, capColor);

        if (hideSourceRenderer)
        {
            MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();
            if (sourceRenderer != null)
            {
                sourceRenderer.enabled = false;
            }
        }

        if (membraneReactive == null)
        {
            membraneReactive = GetComponent<SpeakerMembraneReactive>();
        }

        if (membraneReactive != null)
        {
            membraneReactive.SetTargetTransform(speakerCone, true);
        }
    }

    private Transform EnsureChild(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            return child;
        }

        GameObject childObject = new GameObject(childName);
        childObject.transform.SetParent(parent, false);
        return childObject.transform;
    }

    private Transform EnsurePrimitive(Transform parent, string childName, PrimitiveType primitiveType)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            GameObject primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = childName;
            primitive.transform.SetParent(parent, false);
            child = primitive.transform;
        }

        if (removePrimitiveColliders)
        {
            Collider collider = child.GetComponent<Collider>();
            if (collider != null)
            {
                SafeDestroy(collider);
            }
        }

        return child;
    }

    private void SafeDestroy(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private void ConfigurePart(Transform part, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
    {
        part.localPosition = localPosition;
        part.localRotation = localRotation;
        part.localScale = localScale;
    }

    private void ApplyMaterial(Transform part, Color color)
    {
        if (part == null)
        {
            return;
        }

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Material material = CreateMaterial(color);
        renderer.sharedMaterial = material;
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader)
        {
            name = $"Speaker_{color.r:F2}_{color.g:F2}_{color.b:F2}"
        };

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
            material.SetFloat("_Smoothness", smoothness);
        }

        runtimeMaterials.Add(material);
        return material;
    }
}
