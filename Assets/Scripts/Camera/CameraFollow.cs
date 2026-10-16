using UnityEngine;

/// <summary>
/// [KRITERIA: Camera Moving]
/// Kamera mengikuti player dengan smoothing, look-ahead ke arah lari,
/// dan dibatasi (clamp) agar tidak keluar dari batas world.
/// </summary>
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector2 offset = new Vector2(0f, 1.5f);
    [SerializeField] float smoothTime = 0.15f;

    [Header("Look Ahead")]
    [SerializeField] float lookAheadDistance = 2f;
    [SerializeField] float lookAheadSmoothing = 3f;

    [Header("World Bounds")]
    [SerializeField] bool clampToBounds = true;
    [SerializeField] Vector2 minBounds = new Vector2(-14f, -5f);
    [SerializeField] Vector2 maxBounds = new Vector2(124f, 20f);

    Camera cam;
    Rigidbody2D targetBody;
    Vector3 velocity;
    float currentLookAhead;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (target == null) return;
        targetBody = target.GetComponent<Rigidbody2D>();
        transform.position = ClampToBounds(DesiredPosition());
    }

    void LateUpdate()
    {
        if (target == null) return;

        float vx = targetBody != null ? targetBody.linearVelocity.x : 0f;
        float targetLookAhead = Mathf.Abs(vx) > 0.1f ? Mathf.Sign(vx) * lookAheadDistance : currentLookAhead;
        currentLookAhead = Mathf.Lerp(currentLookAhead, targetLookAhead, lookAheadSmoothing * Time.deltaTime);

        Vector3 smoothed = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, smoothTime);
        transform.position = ClampToBounds(smoothed);
    }

    Vector3 DesiredPosition()
    {
        return new Vector3(
            target.position.x + offset.x + currentLookAhead,
            target.position.y + offset.y,
            transform.position.z);
    }

    Vector3 ClampToBounds(Vector3 position)
    {
        if (!clampToBounds || cam == null) return position;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = minBounds.x + halfWidth, maxX = maxBounds.x - halfWidth;
        float minY = minBounds.y + halfHeight, maxY = maxBounds.y - halfHeight;

        position.x = minX > maxX ? (minBounds.x + maxBounds.x) * 0.5f : Mathf.Clamp(position.x, minX, maxX);
        position.y = minY > maxY ? (minBounds.y + maxBounds.y) * 0.5f : Mathf.Clamp(position.y, minY, maxY);
        return position;
    }

    void OnDrawGizmosSelected()
    {
        if (!clampToBounds) return;
        Gizmos.color = Color.cyan;
        Vector3 center = (minBounds + maxBounds) * 0.5f;
        Vector3 size = maxBounds - minBounds;
        Gizmos.DrawWireCube(center, size);
    }
}
