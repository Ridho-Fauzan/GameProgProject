using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public abstract class Entity : MonoBehaviour
{
    [Header("Entity Stats")]
    [SerializeField] protected int maxHealth = 3;
    [SerializeField] protected float moveSpeed = 5f;
    [Tooltip("Centang kalau gambar sprite aslinya menghadap ke kanan. Sprite Kenney menghadap ke kiri.")]
    [SerializeField] protected bool spriteFacesRight = true;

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

    public virtual void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    protected virtual void OnDamaged() { }

    protected abstract void Die();

    protected void FaceDirection(float direction)
    {
        // flipX = true membalik gambar dari arah aslinya, jadi hasilnya tergantung arah hadap sprite.
        if (direction > 0.01f) spriteRenderer.flipX = !spriteFacesRight;
        else if (direction < -0.01f) spriteRenderer.flipX = spriteFacesRight;
    }
}
