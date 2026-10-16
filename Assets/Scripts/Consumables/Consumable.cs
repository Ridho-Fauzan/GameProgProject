using System.Collections;
using UnityEngine;

/// <summary>
/// [KRITERIA: Consumable Object + Class Inheritance]
/// Base class abstrak untuk semua item yang bisa diambil/dikonsumsi player.
/// Mengurus: animasi melayang (bob), deteksi trigger, skor, dan animasi pickup lalu hancur.
/// Turunan cukup override OnConsumed() untuk efek spesifik (Coin, HealthPotion, SpeedBoost).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class Consumable : MonoBehaviour
{
    [SerializeField] protected int scoreValue = 10;
    [SerializeField] float bobAmplitude = 0.12f;
    [SerializeField] float bobSpeed = 3f;

    SpriteRenderer spriteRenderer;
    Vector3 startPosition;
    float bobPhase;
    bool consumed;

    protected virtual void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        GetComponent<Collider2D>().isTrigger = true;
    }

    protected virtual void Start()
    {
        startPosition = transform.position;
        // Fase acak berdasar posisi supaya item tidak naik-turun serempak.
        bobPhase = startPosition.x * 0.7f;
    }

    protected virtual void Update()
    {
        if (consumed) return;
        float offset = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
        transform.position = startPosition + Vector3.up * offset;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed) return;
        if (!other.TryGetComponent(out Player player) || player.IsDead) return;
        if (!CanBeConsumedBy(player)) return;

        consumed = true;
        OnConsumed(player);
        if (scoreValue > 0 && GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);
        StartCoroutine(PickupAnimation());
    }

    /// <summary>Override kalau item punya syarat tertentu untuk diambil.</summary>
    protected virtual bool CanBeConsumedBy(Player player) => true;

    /// <summary>Efek item ke player. Wajib diimplementasikan turunan.</summary>
    protected abstract void OnConsumed(Player player);

    IEnumerator PickupAnimation()
    {
        GetComponent<Collider2D>().enabled = false;
        Vector3 from = transform.position;
        Vector3 baseScale = transform.localScale;
        const float duration = 0.3f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            transform.position = from + Vector3.up * (0.8f * k);
            transform.localScale = baseScale * (1f + 0.5f * k);
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f - k;
                spriteRenderer.color = c;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
