using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaWallet : MonoBehaviour
{
    [SerializeField, Min(0)] private int startingBalance;
    [SerializeField] private TextMesh balanceLabel;

    public int Balance { get; private set; }

    private void Awake()
    {
        Balance = Mathf.Max(0, startingBalance);
        UpdateLabel();
    }

    public void Credit(int amount)
    {
        if (amount <= 0)
            return;

        Balance += Mathf.Min(amount, int.MaxValue - Balance);
        UpdateLabel();
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Balance)
            return false;

        Balance -= amount;
        UpdateLabel();
        return true;
    }

    private void UpdateLabel()
    {
        if (balanceLabel != null)
            balanceLabel.text = $"COINS  {Balance}";
    }
}
