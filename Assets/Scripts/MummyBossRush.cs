using UnityEngine;

[RequireComponent(typeof(EnemyHealth))]
public sealed class MummyBossRush : MonoBehaviour
{
    private EnemyHealth health;

    private void Awake() => health = GetComponent<EnemyHealth>();

    public float SpeedMultiplier => health.Fraction <= .5f ? 1.5f : 1f;
}
