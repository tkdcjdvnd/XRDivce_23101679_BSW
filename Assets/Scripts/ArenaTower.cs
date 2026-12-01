using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaTower : MonoBehaviour
{
    private readonly List<EnemyHealth> targets = new();
    private readonly Vector3[] aimPoints = new Vector3[4];
    private ArenaTowerCatalog.Stats stats;
    private ArenaTowerType towerType;
    private Material effectMaterial;
    private Vector3 originOffset;
    private float nextAttack;

    public void Initialize(ArenaTowerType type, Material tracerMaterial)
    {
        towerType = type;
        stats = ArenaTowerCatalog.Get(type);
        effectMaterial = tracerMaterial;
        originOffset = transform.Find("Shot Origin")?.localPosition ?? Vector3.up;
    }

    private void Update()
    {
        if (Time.time < nextAttack)
            return;

        if (TryAttack())
            nextAttack = Time.time + stats.Interval;
        else
            nextAttack = Time.time + .12f;
    }

    private bool TryAttack()
    {
        targets.Clear();
        float rangeSquared = stats.Range * stats.Range;
        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
        {
            if (!enemy.IsDead && DistanceSquared(enemy) <= rangeSquared)
                targets.Add(enemy);
        }
        if (targets.Count == 0)
            return false;

        if (towerType == ArenaTowerType.EMP)
        {
            foreach (EnemyHealth enemy in targets)
                enemy.Freeze(stats.Freeze);
            DrawPulse();
            return true;
        }

        targets.Sort(CompareTargets);
        Vector3 origin = transform.TransformPoint(originOffset);
        if (towerType == ArenaTowerType.Laser)
        {
            Pierce(origin, targets[0].AimPoint);
            return true;
        }

        int count = Mathf.Min(stats.Targets, targets.Count);
        for (int index = 0; index < count; index++)
            aimPoints[index] = targets[index].AimPoint;

        for (int index = 0; index < count; index++)
        {
            DrawShot(origin, aimPoints[index]);
            if (stats.Splash > 0)
                Splash(aimPoints[index]);
            else
                targets[index].TakeDamage(stats.Damage);
        }
        return true;
    }

    private float DistanceSquared(EnemyHealth enemy)
        => (enemy.transform.position - transform.position).sqrMagnitude;

    private int CompareTargets(EnemyHealth left, EnemyHealth right)
    {
        int priority = towerType switch
        {
            ArenaTowerType.MachineGun => left.DistanceRemaining.CompareTo(right.DistanceRemaining),
            ArenaTowerType.Rocket or ArenaTowerType.SuperTower => right.CurrentHealth.CompareTo(left.CurrentHealth),
            _ => 0
        };
        return priority != 0 ? priority : DistanceSquared(left).CompareTo(DistanceSquared(right));
    }

    private void Pierce(Vector3 origin, Vector3 aimPoint)
    {
        Vector3 direction = (aimPoint - origin).normalized;
        float rayLength = Mathf.Max(stats.Range, Vector3.Distance(origin, aimPoint));
        Vector3 end = origin + direction * rayLength;
        Physics.SyncTransforms();
        var ray = new Ray(origin, direction);
        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
        {
            if (!enemy.IsDead && DistanceSquared(enemy) <= stats.Range * stats.Range &&
                enemy.TryGetComponent(out Collider hitbox) &&
                hitbox.Raycast(ray, out _, rayLength))
                enemy.TakeDamage(stats.Damage);
        }
        DrawShot(origin, end);
    }

    private void Splash(Vector3 impact)
    {
        float radiusSquared = stats.Splash * stats.Splash;
        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
        {
            if (!enemy.IsDead && (enemy.AimPoint - impact).sqrMagnitude <= radiusSquared)
                enemy.TakeDamage(stats.Damage);
        }
    }

    private void DrawShot(Vector3 start, Vector3 end)
    {
        if (effectMaterial == null)
            return;

        var line = CreateEffect("Tower Shot", 2, .028f, .12f);
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }

    private void DrawPulse()
    {
        if (effectMaterial == null)
            return;

        const int segments = 64;
        var line = CreateEffect("EMP Pulse", segments, .045f, .3f);
        line.loop = true;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * 2 * Mathf.PI / segments;
            line.SetPosition(i, transform.position +
                new Vector3(Mathf.Cos(angle) * stats.Range, .18f, Mathf.Sin(angle) * stats.Range));
        }
    }

    private LineRenderer CreateEffect(string effectName, int count, float width, float duration)
    {
        var effect = new GameObject(effectName);
        var line = effect.AddComponent<LineRenderer>();
        line.sharedMaterial = effectMaterial;
        line.positionCount = count;
        line.widthMultiplier = width;
        line.useWorldSpace = true;
        Destroy(effect, duration);
        return line;
    }
}

