using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [KRITERIA: Class Inheritance]
/// Musuh slime yang patroli kiri-kanan. Turunan dari Entity.
/// - Berbalik arah di ujung jarak patroli, di tepi pijakan, atau saat menabrak dinding.
/// - Menyentuh player dari samping = player kena damage.
/// - Diinjak dari atas = slime mati dan player memantul.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Enemy : Entity
{
    [Header("Patrol")]
    [SerializeField] float patrolDistance = 3f;
    [SerializeField] bool startMovingRight;

    [Header("Combat")]
    [SerializeField] int contactDamage = 1;
    [SerializeField] int stompScore = 50;
    [SerializeField] float stompThreshold = 0.35f;

    readonly List<RaycastHit2D> rayHits = new List<RaycastHit2D>();
    readonly List<Collider2D> overlapHits = new List<Collider2D>();
    ContactFilter2D solidFilter;
    Collider2D bodyCollider;
    float startX;
    int direction;

    protected override void Awake()
    {
        base.Awake();
        bodyCollider = GetComponent<Collider2D>();
        solidFilter = new ContactFilter2D { useTriggers = false };
        startX = transform.position.x;
        direction = startMovingRight ? 1 : -1;
    }

    void FixedUpdate()
    {
        if (IsDead) return;

        float offset = transform.position.x - startX;
        bool reachedPatrolEnd = (direction > 0 && offset >= patrolDistance) || (direction < 0 && offset <= -patrolDistance);
        bool onGround = Mathf.Abs(rb.linearVelocity.y) < 0.1f;

        if (reachedPatrolEnd || (onGround && (!HasGroundAhead() || HasWallAhead())))
            direction = -direction;

        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
        FaceDirection(direction);
    }

    bool HasGroundAhead()
    {
        // Overlap kecil di depan-bawah kaki. Dipakai OverlapBox (bukan raycast)
        // supaya one-way platform (PlatformEffector2D) ikut terdeteksi.
        Bounds b = bodyCollider.bounds;
        Vector2 probe = new Vector2(b.center.x + direction * (b.extents.x + 0.1f), b.min.y - 0.1f);
        Physics2D.OverlapBox(probe, new Vector2(0.1f, 0.12f), 0f, solidFilter, overlapHits);
        foreach (var hit in overlapHits)
            if (hit != bodyCollider) return true;
        return false;
    }

    bool HasWallAhead()
    {
        Bounds b = bodyCollider.bounds;
        Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + 0.02f), b.center.y);
        Physics2D.Raycast(origin, Vector2.right * direction, solidFilter, rayHits, 0.1f);
        foreach (var hit in rayHits)
        {
            if (hit.collider == bodyCollider) continue;
            if (hit.collider.GetComponent<Player>() != null) continue;
            return true;
        }
        return false;
    }

    void OnCollisionEnter2D(Collision2D collision) => HandlePlayerContact(collision);
    void OnCollisionStay2D(Collision2D collision) => HandlePlayerContact(collision);

    void HandlePlayerContact(Collision2D collision)
    {
        if (IsDead) return;
        if (!collision.collider.TryGetComponent(out Player player) || player.IsDead) return;

        bool stompedFromAbove = player.transform.position.y > transform.position.y + stompThreshold;
        if (stompedFromAbove)
        {
            player.Bounce();
            TakeDamage(1);
        }
        else
        {
            player.TakeDamage(contactDamage, transform.position);
        }
    }

    protected override void Die()
    {
        if (GameManager.Instance != null) GameManager.Instance.AddScore(stompScore);
        bodyCollider.enabled = false;
        rb.simulated = false;
        if (animator != null) animator.speed = 0f;
        StartCoroutine(SquashAndDestroy());
    }

    IEnumerator SquashAndDestroy()
    {
        Vector3 startScale = transform.localScale;
        Vector3 startPos = transform.position;
        Color startColor = spriteRenderer.color;
        const float duration = 0.35f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            transform.localScale = new Vector3(startScale.x * (1f + 0.4f * k), startScale.y * (1f - 0.7f * k), startScale.z);
            transform.position = startPos + Vector3.down * (0.3f * k);
            spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, 1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        float x = Application.isPlaying ? startX : transform.position.x;
        Gizmos.color = Color.red;
        Vector3 y = Vector3.up * transform.position.y;
        Gizmos.DrawLine(new Vector3(x - patrolDistance, 0f) + y, new Vector3(x + patrolDistance, 0f) + y);
    }
}
