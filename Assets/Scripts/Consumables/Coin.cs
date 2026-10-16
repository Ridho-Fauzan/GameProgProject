public class Coin : Consumable
{
    protected override void Start()
    {
        base.Start();
        if (GameManager.Instance != null) GameManager.Instance.RegisterCoin();
    }

    protected override void OnConsumed(Player player)
    {
        if (GameManager.Instance != null) GameManager.Instance.CollectCoin();
    }
}
