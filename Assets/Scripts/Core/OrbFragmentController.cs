using UnityEngine;

public class OrbFragmentController : MonoBehaviour
{
    public float gravity = 8.5f;
    public float drag = 1.8f;
    public float spinSpeed = 220f;

    private Material runtimeMaterial;
    private Renderer targetRenderer;
    private Vector3 velocity;
    private Vector3 spinAxis;
    private float lifetime;
    private float remainingLife;
    private Color baseColor;

    public void Initialize(Material material, Renderer renderer, Vector3 initialVelocity, float life, Color color)
    {
        runtimeMaterial = material;
        targetRenderer = renderer;
        velocity = initialVelocity;
        lifetime = Mathf.Max(0.1f, life);
        remainingLife = lifetime;
        baseColor = color;
        spinAxis = Random.onUnitSphere;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        remainingLife -= dt;
        velocity += Vector3.down * gravity * dt;
        velocity = Vector3.Lerp(velocity, Vector3.zero, 1f - Mathf.Exp(-drag * dt));
        transform.position += velocity * dt;
        transform.Rotate(spinAxis, spinSpeed * dt, Space.Self);

        float normalizedLife = Mathf.Clamp01(remainingLife / lifetime);
        if (runtimeMaterial != null)
        {
            Color emission = baseColor * Mathf.Lerp(0f, 2.2f, normalizedLife);
            runtimeMaterial.SetColor("_EmissionColor", emission);
            if (runtimeMaterial.HasProperty("_BaseColor"))
            {
                runtimeMaterial.SetColor("_BaseColor", Color.Lerp(Color.black, baseColor * 0.1f, normalizedLife));
            }
            else if (runtimeMaterial.HasProperty("_Color"))
            {
                runtimeMaterial.SetColor("_Color", Color.Lerp(Color.black, baseColor * 0.1f, normalizedLife));
            }
        }

        if (remainingLife <= 0f)
        {
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeMaterial);
                else DestroyImmediate(runtimeMaterial);
            }

            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
