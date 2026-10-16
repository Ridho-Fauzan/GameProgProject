using UnityEngine;

/// <summary>
/// Bendera finish. Player yang menyentuhnya menyelesaikan level.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out Player player) || player.IsDead) return;
        if (GameManager.Instance != null) GameManager.Instance.Win();
    }
}
