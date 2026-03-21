using System;
using System.Reflection;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class ClipPostProcessController : MonoBehaviour
{
    [Header("References")]
    public Camera targetCamera;
    public Component volumeComponent;

    [Header("Rounded Corners")]
    public bool enableRoundedCorners = true;
    [Range(0f, 1f)] public float vignetteIntensity = 0.34f;
    [Range(0.01f, 1f)] public float vignetteSmoothness = 0.78f;
    public Color vignetteColor = new Color(0f, 0f, 0f, 1f);

    [Header("Bloom")]
    public bool enableBloom = true;
    [Range(0f, 5f)] public float bloomIntensity = 0.8f;
    [Range(0f, 10f)] public float bloomThreshold = 1.1f;
    [Range(0f, 1f)] public float bloomScatter = 0.74f;

    [Header("Depth Of Field")]
    public bool enableBokeh = true;
    [Range(0.1f, 30f)] public float focusDistance = 8f;
    [Range(1f, 32f)] public float aperture = 18f;
    [Range(10f, 300f)] public float focalLength = 62f;
    [Range(3, 9)] public int bladeCount = 6;
    [Range(0f, 1f)] public float bladeCurvature = 0.7f;
    [Range(-180f, 180f)] public float bladeRotation = 18f;

    private ScriptableObject runtimeProfile;
    private Type volumeType;
    private Type volumeProfileType;
    private Type cameraDataType;
    private Type vignetteType;
    private Type bloomType;
    private Type depthOfFieldType;
    private Type depthOfFieldModeType;

    private void Awake()
    {
        ResolveReferences();
        Apply();
    }

    private void OnEnable()
    {
        ResolveReferences();
        Apply();
    }

    public void Apply()
    {
        ResolveReferences();
        CacheTypes();
        if (targetCamera == null || volumeType == null || volumeProfileType == null)
        {
            return;
        }

        EnableUrpPostProcessing();
        EnsureVolume();
        if (volumeComponent == null)
        {
            return;
        }

        if (runtimeProfile == null)
        {
            runtimeProfile = ScriptableObject.CreateInstance(volumeProfileType);
            runtimeProfile.name = "Clip Runtime PostFX";
        }

        SetProperty(volumeComponent, "isGlobal", true);
        SetProperty(volumeComponent, "priority", 100f);
        SetProperty(volumeComponent, "weight", 1f);
        SetProperty(volumeComponent, "sharedProfile", runtimeProfile);

        ConfigureVignette();
        ConfigureBloom();
        ConfigureDepthOfField();
    }

    private void ResolveReferences()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }
    }

    private void CacheTypes()
    {
        if (volumeType != null)
        {
            return;
        }

        volumeType = FindType("UnityEngine.Rendering.Volume");
        volumeProfileType = FindType("UnityEngine.Rendering.VolumeProfile");
        cameraDataType = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
        vignetteType = FindType("UnityEngine.Rendering.Universal.Vignette");
        bloomType = FindType("UnityEngine.Rendering.Universal.Bloom");
        depthOfFieldType = FindType("UnityEngine.Rendering.Universal.DepthOfField");
        depthOfFieldModeType = FindType("UnityEngine.Rendering.Universal.DepthOfFieldMode");
    }

    private void EnableUrpPostProcessing()
    {
        if (cameraDataType == null || targetCamera == null)
        {
            return;
        }

        Component cameraData = targetCamera.GetComponent(cameraDataType);
        if (cameraData == null)
        {
            cameraData = targetCamera.gameObject.AddComponent(cameraDataType);
        }

        SetProperty(cameraData, "renderPostProcessing", true);
    }

    private void EnsureVolume()
    {
        if (targetCamera == null || volumeType == null)
        {
            return;
        }

        if (volumeComponent == null || volumeComponent.GetType() != volumeType)
        {
            volumeComponent = targetCamera.GetComponent(volumeType);
            if (volumeComponent == null)
            {
                volumeComponent = targetCamera.gameObject.AddComponent(volumeType);
            }
        }
    }

    private void ConfigureVignette()
    {
        object vignette = GetOrCreateComponent(vignetteType);
        if (vignette == null)
        {
            return;
        }

        SetProperty(vignette, "active", enableRoundedCorners);
        OverrideParameter(vignette, "color", vignetteColor);
        OverrideParameter(vignette, "center", new Vector2(0.5f, 0.5f));
        OverrideParameter(vignette, "intensity", enableRoundedCorners ? vignetteIntensity : 0f);
        OverrideParameter(vignette, "smoothness", vignetteSmoothness);
        OverrideParameter(vignette, "rounded", true);
    }

    private void ConfigureBloom()
    {
        object bloom = GetOrCreateComponent(bloomType);
        if (bloom == null)
        {
            return;
        }

        SetProperty(bloom, "active", enableBloom);
        OverrideParameter(bloom, "intensity", enableBloom ? bloomIntensity : 0f);
        OverrideParameter(bloom, "threshold", bloomThreshold);
        OverrideParameter(bloom, "scatter", bloomScatter);
        OverrideParameter(bloom, "tint", Color.white);
    }

    private void ConfigureDepthOfField()
    {
        object depthOfField = GetOrCreateComponent(depthOfFieldType);
        if (depthOfField == null)
        {
            return;
        }

        SetProperty(depthOfField, "active", enableBokeh);
        if (depthOfFieldModeType != null)
        {
            Array values = Enum.GetValues(depthOfFieldModeType);
            if (values.Length > 1)
            {
                OverrideParameter(depthOfField, "mode", values.GetValue(1));
            }
        }

        OverrideParameter(depthOfField, "focusDistance", focusDistance);
        OverrideParameter(depthOfField, "aperture", aperture);
        OverrideParameter(depthOfField, "focalLength", focalLength);
        OverrideParameter(depthOfField, "bladeCount", bladeCount);
        OverrideParameter(depthOfField, "bladeCurvature", bladeCurvature);
        OverrideParameter(depthOfField, "bladeRotation", bladeRotation);
    }

    private object GetOrCreateComponent(Type componentType)
    {
        if (runtimeProfile == null || volumeProfileType == null || componentType == null)
        {
            return null;
        }

        MethodInfo tryGetMethod = volumeProfileType.GetMethod("TryGet", BindingFlags.Instance | BindingFlags.Public);
        if (tryGetMethod != null)
        {
            MethodInfo genericTryGet = tryGetMethod.MakeGenericMethod(componentType);
            object[] args = { null };
            bool exists = (bool)genericTryGet.Invoke(runtimeProfile, args);
            if (exists && args[0] != null)
            {
                return args[0];
            }
        }

        MethodInfo addMethod = volumeProfileType.GetMethod("Add", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(bool) }, null);
        if (addMethod != null)
        {
            MethodInfo genericAdd = addMethod.MakeGenericMethod(componentType);
            return genericAdd.Invoke(runtimeProfile, new object[] { true });
        }

        return null;
    }

    private static void OverrideParameter(object owner, string fieldName, object value)
    {
        if (owner == null)
        {
            return;
        }

        FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
        if (field == null)
        {
            return;
        }

        object parameter = field.GetValue(owner);
        if (parameter == null)
        {
            return;
        }

        MethodInfo overrideMethod = parameter.GetType().GetMethod("Override", BindingFlags.Instance | BindingFlags.Public);
        if (overrideMethod != null)
        {
            overrideMethod.Invoke(parameter, new[] { value });
        }
    }

    private static void SetProperty(object owner, string propertyName, object value)
    {
        if (owner == null)
        {
            return;
        }

        PropertyInfo property = owner.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (property != null && property.CanWrite)
        {
            property.SetValue(owner, value);
            return;
        }

        FieldInfo field = owner.GetType().GetField(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (field != null)
        {
            field.SetValue(owner, value);
        }
    }

    private static Type FindType(string fullName)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(fullName, false);
            if (type != null)
            {
                return type;
            }
        }

        return null;
    }
}
