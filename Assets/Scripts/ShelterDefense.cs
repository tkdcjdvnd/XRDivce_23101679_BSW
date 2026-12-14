using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShelterDefense : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(1)] private int damagePerBreach = 20;
    [SerializeField] private TextMesh healthLabel;
    [SerializeField] private TextMesh failureLabel;
    [SerializeField] private Behaviour[] disableOnFailure;

    [SerializeField] private UnityEngine.UI.Button leaveButton;
    private float previousTimeScale;
    public int MaxHealth => maxHealth;
    public int RoundRecovery { get; private set; }
    public int Health { get; private set; }
    public bool IsDefeated => Health == 0;
    public bool IsRunEnded { get; private set; }

    private void Awake()
    {
        Health = maxHealth;
        if (leaveButton != null)
            leaveButton.onClick.AddListener(LeaveRun);
        failureLabel.gameObject.SetActive(false);
        UpdateLabel();
    }

    public void IncreaseMaxHealth(int amount)
    {
        maxHealth += amount;
        Health += amount;
        UpdateLabel();
    }

    public void IncreaseRoundRecovery(int amount) => RoundRecovery += amount;

    public void RecoverAfterRound()
    {
        if (IsRunEnded)
            return;
        Health += Mathf.Min(RoundRecovery, maxHealth - Health);
        UpdateLabel();
    }

    public void RegisterBreach(int damage = 0)
    {
        if (IsRunEnded)
            return;

        Health = Mathf.Max(0, Health - (damage > 0 ? damage : damagePerBreach));
        UpdateLabel();
        if (IsDefeated)
            EndRun("SHELTER LOST");
    }

    public void LeaveRun() => EndRun("RUN ENDED");

    private void EndRun(string message)
    {
        if (IsRunEnded)
            return;

        IsRunEnded = true;
        failureLabel.text = message;
        if (leaveButton != null)
            leaveButton.GetComponentInParent<Canvas>(true).gameObject.SetActive(false);
        failureLabel.gameObject.SetActive(true);
        foreach (var feature in disableOnFailure)
            if (feature != null)
                feature.enabled = false;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
    }

    private void OnDestroy()
    {
        if (IsRunEnded)
            Time.timeScale = previousTimeScale;
    }

    private void UpdateLabel()
    {
        healthLabel.text = $"SHELTER  {Health}/{maxHealth}";
        healthLabel.color = Health <= damagePerBreach
            ? new Color(1f, .34f, .24f) : new Color(.56f, .86f, 1f);
    }
}
