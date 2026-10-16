using UnityEngine;

/// <summary>
/// Hati/potion: memulihkan health player. Turunan dari Consumable.
/// </summary>
public class HealthPotion : Consumable
{
    [SerializeField] int healAmount = 1;

    protected override void OnConsumed(Player player)
    {
        player.Heal(healAmount);
    }
}
