using UnityEngine;

/// <summary>
/// Petir: menambah kecepatan lari player untuk sementara. Turunan dari Consumable.
/// </summary>
public class SpeedBoost : Consumable
{
    [SerializeField] float speedMultiplier = 1.6f;
    [SerializeField] float duration = 5f;

    protected override void OnConsumed(Player player)
    {
        player.ApplySpeedBoost(speedMultiplier, duration);
    }
}
