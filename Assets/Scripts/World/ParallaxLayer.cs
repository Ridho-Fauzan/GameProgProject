using UnityEngine;

/// <summary>
/// [KRITERIA: World Design]
/// Background berlapis (parallax). Layer jauh bergerak lebih lambat dari kamera
/// sehingga world terasa punya kedalaman.
/// parallaxFactor 0 = diam di world, 1 = ikut kamera sepenuhnya (terlihat paling jauh).
/// </summary>
[DefaultExecutionOrder(60)]
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] float parallaxFactor = 0.5f;
    [SerializeField, Range(0f, 1f)] float verticalFactor = 0.5f;

    Transform cam;
    Vector3 startPosition;
    Vector3 cameraStartPosition;

    void Start()
    {
        if (Camera.main == null) return;
        cam = Camera.main.transform;
        startPosition = transform.position;
        cameraStartPosition = cam.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 delta = cam.position - cameraStartPosition;
        transform.position = startPosition + new Vector3(delta.x * parallaxFactor, delta.y * parallaxFactor * verticalFactor, 0f);
    }
}
