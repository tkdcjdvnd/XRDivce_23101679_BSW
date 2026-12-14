using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour
{
    private const float DespawnDelay = .75f;

    [SerializeField, Min(1)] private int maximumHealth = 20;

    [SerializeField, Min(0)] private int killReward = 2;
    private static readonly List<EnemyHealth> activeEnemies = new();
    private ArenaWallet wallet;
    private float frozenUntil;
    private long healthFifths;
    private Collider hitbox;

    public bool HasShellArmor { get; set; }

    public static IReadOnlyList<EnemyHealth> ActiveEnemies => activeEnemies;
    public bool IsFrozen => Time.time < frozenUntil;
    public Vector3 AimPoint => hitbox != null ? hitbox.bounds.center : transform.position + Vector3.up * (.86f * transform.lossyScale.y);
    public float DistanceRemaining => TryGetComponent(out MummyRouteMovement movement)
        ? movement.DistanceRemaining : float.PositiveInfinity;

    public float Fraction => healthFifths / (5f * Mathf.Max(1, maximumHealth));
    public int CurrentHealth => (int)((healthFifths + 4) / 5);
    public event System.Action Defeated;
    public bool IsDead => CurrentHealth == 0;

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        SetSpawnHealth(maximumHealth);
    }

    private void OnEnable() => activeEnemies.Add(this);

    private void OnDisable() => activeEnemies.Remove(this);

    public void Freeze(float duration)
    {
        if (!IsDead)
            frozenUntil = Mathf.Max(frozenUntil, Time.time + duration);
    }

    public void SetSpawnHealth(int health)
    {
        maximumHealth = Mathf.Max(1, health);
        healthFifths = maximumHealth * 5L;
    }

    public void SetKillReward(int reward) => killReward = Mathf.Max(0, reward);

    public void SetRewardWallet(ArenaWallet rewardWallet)
    {
        wallet = rewardWallet;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        healthFifths = System.Math.Max(0, healthFifths - damage * (HasShellArmor ? 4L : 5L));
        if (!IsDead)
            return;

        Defeated?.Invoke();
        if (wallet != null)
            wallet.Credit(killReward);

        foreach (var hitbox in GetComponentsInChildren<Collider>())
            hitbox.enabled = false;

        var animator = GetComponentInChildren<Animator>();
        int die = Animator.StringToHash("Base Layer.Die");
        if (animator != null && animator.HasState(0, die))
        {
            animator.speed = 1;
            animator.Play(die, 0, 0);
        }
        else
        {
            if (animator != null)
                animator.speed = 0;
            transform.rotation *= Quaternion.Euler(0, 0, 90);
        }

        Destroy(gameObject, DespawnDelay);
    }
}
