using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Header("Okraje mapy (kamera neukaze nic mimo)")]
    [SerializeField] private bool clampToBounds = false;
    [SerializeField] private Vector2 boundsMin;
    [SerializeField] private Vector2 boundsMax;

    private Camera cam;
    private static CameraFollow active;
    private float shakeStrength;
    private float shakeDuration;
    private float shakeLeft;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void OnEnable() => active = this;

    void OnDisable()
    {
        if (active == this) active = null;
    }

    /// <summary>Short camera shake that fades out (explosions). A weaker shake doesn't cut a stronger one short.</summary>
    public static void Shake(float strength, float duration)
    {
        if (active == null || duration <= 0f) return;
        if (active.shakeLeft > 0f && active.shakeStrength * active.shakeLeft / active.shakeDuration > strength) return;
        active.shakeStrength = strength;
        active.shakeDuration = duration;
        active.shakeLeft = duration;
    }

    /// <summary>Nove hranice (napr. pri presune do inej lokacie). Kamera na ne skoci v najblizsom LateUpdate.</summary>
    public void SetBounds(Vector2 min, Vector2 max)
    {
        clampToBounds = true;
        boundsMin = min;
        boundsMax = max;
    }

    public void SetTarget(Transform newTarget) => target = newTarget;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 pos = new Vector3(target.position.x, target.position.y, transform.position.z);

        if (clampToBounds && cam != null && cam.orthographic)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            pos.x = Clamp(pos.x, boundsMin.x, boundsMax.x, halfWidth);
            pos.y = Clamp(pos.y, boundsMin.y, boundsMax.y, halfHeight);
        }

        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeStrength * Mathf.Max(0f, shakeLeft / shakeDuration);
            pos += (Vector3)offset;
        }

        transform.position = pos;
    }

    // Ak je mapa mensia ako obrazovka, kamera ostane v strede mapy.
    static float Clamp(float value, float min, float max, float half)
    {
        if (max - min < half * 2f) return (min + max) * 0.5f;
        return Mathf.Clamp(value, min + half, max - half);
    }
}
