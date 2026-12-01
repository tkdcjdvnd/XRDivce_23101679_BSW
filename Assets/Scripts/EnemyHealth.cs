using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximumHealth = 100;

    [SerializeField, Min(0)] private int killReward = 25;
    private static readonly List<EnemyHealth> activeEnemies = new();
    private ArenaWallet wallet;
    private float frozenUntil;

    public static IReadOnlyList<EnemyHealth> ActiveEnemies => activeEnemies;
    public bool IsFrozen => Time.time < frozenUntil;
    public Vector3 AimPoint => transform.position + Vector3.up * .86f;
    public float DistanceRemaining => TryGetComponent(out MummyRouteMovement movement)
        ? movement.DistanceRemaining : float.PositiveInfinity;

    public float Fraction => CurrentHealth / (float)Mathf.Max(1, maximumHealth);
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth == 0;

    private void Awake()
    {
        CurrentHealth = Mathf.Max(1, maximumHealth);
    }

    private void OnEnable() => activeEnemies.Add(this);

    private void OnDisable() => activeEnemies.Remove(this);

    public void Freeze(float duration)
    {
        if (!IsDead)
            frozenUntil = Mathf.Max(frozenUntil, Time.time + duration);
    }

    public void SetRewardWallet(ArenaWallet rewardWallet)
    {
        wallet = rewardWallet;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (!IsDead)
            return;

        if (wallet != null)
            wallet.Credit(killReward);

        foreach (var hitbox in GetComponentsInChildren<Collider>())
            hitbox.enabled = false;

        var animator = GetComponentInChildren<Animator>();
        if (animator != null)
            animator.speed = 0;

        transform.rotation *= Quaternion.Euler(0, 0, 90);
    }
}


