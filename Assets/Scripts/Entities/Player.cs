using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [KRITERIA: Moving Character + Class Inheritance]
/// Karakter yang dikendalikan pemain. Turunan dari Entity.
/// Fitur: jalan kiri/kanan, lompat (coyote time + jump buffer + tinggi lompatan variabel),
/// knockback saat kena musuh, invincibility sementara, speed boost, dan respawn saat jatuh.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Player : Entity
{
    [Header("Jump")]
    [SerializeField] float jumpForce = 14f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBufferTime = 0.12f;
    [SerializeField, Range(0f, 1f)] float jumpCutMultiplier = 0.5f;

    [Header("Ground Check")]
    [SerializeField] Vector2 groundCheckOffset = new Vector2(0f, -0.5f);
    [SerializeField] Vector2 groundCheckSize = new Vector2(0.5f, 0.12f);

    [Header("Damage")]
    [SerializeField] float invincibleDuration = 1.2f;
    [SerializeField] Vector2 knockbackForce = new Vector2(6f, 7f);
    [SerializeField] float knockbackControlLock = 0.25f;
    [SerializeField] float fallDeathY = -12f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VelocityYHash = Animator.StringToHash("VelocityY");

    readonly List<Collider2D> groundHits = new List<Collider2D>();
    ContactFilter2D groundFilter;
    Collider2D bodyCollider;
    Vector3 spawnPoint;

    float inputX;
    bool isGrounded;
    bool isJumping;
    bool isFrozen;
    float coyoteCounter;
    float jumpBufferCounter;
    float invincibleTimer;
    float controlLockTimer;
    float speedMultiplier = 1f;
    float speedBoostTimer;

    public bool IsInvincible => invincibleTimer > 0f;
    public float SpeedBoostRemaining => speedBoostTimer;
    float CurrentMoveSpeed => moveSpeed * speedMultiplier;

    protected override void Awake()
    {
        base.Awake();
        bodyCollider = GetComponent<Collider2D>();
        spawnPoint = transform.position;
        groundFilter = new ContactFilter2D { useTriggers = false };
    }

    void Update()
    {
        if (IsDead) return;

        if (isFrozen)
        {
            inputX = 0f;
            CheckGround();
            UpdateAnimator();
            return;
        }

        inputX = InputReader.Horizontal;
        CheckGround();

        // Coyote time: masih boleh lompat sesaat setelah meninggalkan pijakan.
        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;
        // Jump buffer: tombol lompat yang ditekan sedikit sebelum mendarat tetap dihitung.
        jumpBufferCounter = InputReader.JumpPressed ? jumpBufferTime : jumpBufferCounter - Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f && controlLockTimer <= 0f)
        {
            Jump(jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }

        // Lepas tombol lompat lebih awal = lompatan lebih pendek.
        if (isJumping && !InputReader.JumpHeld && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            isJumping = false;
        }
        if (rb.linearVelocity.y <= 0f) isJumping = false;

        TickTimers();
        FaceDirection(inputX);
        UpdateVisuals();
        UpdateAnimator();

        if (transform.position.y < fallDeathY) FallOutOfWorld();
    }

    void FixedUpdate()
    {
        if (IsDead) return;

        if (isFrozen)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Selama knockback, kontrol horizontal dikunci sebentar.
        if (controlLockTimer > 0f) return;

        rb.linearVelocity = new Vector2(inputX * CurrentMoveSpeed, rb.linearVelocity.y);
    }

    void CheckGround()
    {
        Vector2 center = (Vector2)transform.position + groundCheckOffset;
        Physics2D.OverlapBox(center, groundCheckSize, 0f, groundFilter, groundHits);

        bool touching = false;
        foreach (var hit in groundHits)
        {
            if (hit != bodyCollider) { touching = true; break; }
        }
        // Tidak dianggap menapak saat sedang naik (misal menembus one-way platform).
        isGrounded = touching && rb.linearVelocity.y <= 0.1f;
    }

    void Jump(float force)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        isJumping = true;
    }

    void TickTimers()
    {
        float dt = Time.deltaTime;
        if (invincibleTimer > 0f) invincibleTimer -= dt;
        if (controlLockTimer > 0f) controlLockTimer -= dt;
        if (speedBoostTimer > 0f)
        {
            speedBoostTimer -= dt;
            if (speedBoostTimer <= 0f)
            {
                speedBoostTimer = 0f;
                speedMultiplier = 1f;
            }
        }
    }

    void UpdateVisuals()
    {
        // Warna kebiruan saat speed boost, berkedip saat invincible.
        Color color = speedBoostTimer > 0f ? new Color(0.7f, 0.95f, 1f) : Color.white;
        if (IsInvincible && Mathf.Repeat(Time.time * 12f, 1f) > 0.5f) color.a = 0.3f;
        spriteRenderer.color = color;
    }

    /// <summary>[KRITERIA: Animation] Mengirim parameter ke Animator Controller.</summary>
    void UpdateAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        animator.SetFloat(SpeedHash, Mathf.Abs(inputX));
        animator.SetBool(GroundedHash, isGrounded);
        animator.SetFloat(VelocityYHash, rb.linearVelocity.y);
    }

    public override void TakeDamage(int amount)
    {
        if (IsInvincible || isFrozen) return;
        base.TakeDamage(amount);
        if (!IsDead) invincibleTimer = invincibleDuration;
    }

    /// <summary>Damage dengan knockback menjauh dari sumber damage.</summary>
    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (IsInvincible || IsDead || isFrozen) return;
        TakeDamage(amount);
        if (IsDead) return;

        float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
        if (dir == 0f) dir = 1f;
        rb.linearVelocity = new Vector2(dir * knockbackForce.x, knockbackForce.y);
        controlLockTimer = knockbackControlLock;
        isJumping = false;
    }

    /// <summary>Dipanggil Enemy saat diinjak: player memantul ke atas.</summary>
    public void Bounce()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.75f);
        isJumping = false;
        coyoteCounter = 0f;
    }

    /// <summary>Efek consumable SpeedBoost.</summary>
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        speedMultiplier = Mathf.Max(1f, multiplier);
        speedBoostTimer = Mathf.Max(speedBoostTimer, duration);
    }

    /// <summary>Hentikan kontrol (dipakai saat menang).</summary>
    public void Freeze()
    {
        isFrozen = true;
        inputX = 0f;
    }

    void FallOutOfWorld()
    {
        // Jatuh ke jurang selalu mengurangi 1 HP, lalu respawn di titik awal.
        invincibleTimer = 0f;
        TakeDamage(1);
        if (IsDead) return;

        transform.position = spawnPoint;
        rb.linearVelocity = Vector2.zero;
    }

    protected override void Die()
    {
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        spriteRenderer.color = new Color(0.45f, 0.45f, 0.45f, 1f);
        if (animator != null) animator.speed = 0f;
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
}
