using UnityEngine;

public class SpeedBoost : Consumable
{
    [SerializeField] float speedMultiplier = 1.6f;
    [SerializeField] float duration = 5f;

    protected override void OnConsumed(Player player)
    {
        player.ApplySpeedBoost(speedMultiplier, duration);
    }
}
