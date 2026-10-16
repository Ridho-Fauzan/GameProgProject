using UnityEngine;

/// <summary>
/// [KRITERIA: Class Inheritance]
/// Base class abstrak untuk semua makhluk hidup di game (Player, Enemy).
/// Menyimpan logika bersama: health, damage, heal, mati, dan arah hadap sprite.
/// Class turunan wajib mengimplementasikan Die() dan boleh override method virtual lainnya.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public abstract class Entity : MonoBehaviour
{
    [Header("Entity Stats")]
    [SerializeField] protected int maxHealth = 3;
    [SerializeField] protected float moveSpeed = 5f;

    protected Rigidbody2D rb;
    protected SpriteRenderer spriteRenderer;
    protected Animator animator;

    public int MaxHealth => maxHealth;
    public int CurrentHealth { get; protected set; }
    public bool IsDead { get; protected set; }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        CurrentHealth = maxHealth;
    }

    /// <summary>Kurangi health. Memanggil Die() saat health habis.</summary>
    public virtual void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        OnDamaged();

        if (CurrentHealth == 0)
        {
            IsDead = true;
            Die();
        }
    }

    /// <summary>Tambah health, tidak melebihi maxHealth.</summary>
    public virtual void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    /// <summary>Hook opsional saat entity terkena damage (tapi belum mati).</summary>
    protected virtual void OnDamaged() { }

    /// <summary>Setiap turunan punya cara mati sendiri.</summary>
    protected abstract void Die();

    /// <summary>Balik sprite sesuai arah gerak. Sprite default menghadap kanan.</summary>
    protected void FaceDirection(float direction)
    {
        if (direction > 0.01f) spriteRenderer.flipX = false;
        else if (direction < -0.01f) spriteRenderer.flipX = true;
    }
}
