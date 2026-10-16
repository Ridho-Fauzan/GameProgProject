using UnityEngine;

public class HealthPotion : Consumable
{
    [SerializeField] int healAmount = 1;

    protected override void OnConsumed(Player player)
    {
        player.Heal(healAmount);
    }
}
