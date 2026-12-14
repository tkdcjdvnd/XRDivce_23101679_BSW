using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaTower : MonoBehaviour
{
    private readonly List<EnemyHealth> targets = new();
    private readonly List<Vector3> aimPoints = new();
    private readonly HashSet<EnemyHealth> struck = new();
    private int[] levels;
    private int damage, targetCount, chainHops;
    private float range, interval, freeze;

    public ArenaTowerUpgrades.Option[] Options => ArenaTowerUpgrades.For(towerType);
    public int Level(int index) => levels[index];
    public long UpgradeSpend { get; private set; }

    public string Value(TowerUpgradeKind kind) => kind switch
    {
        TowerUpgradeKind.Damage => $"{damage} damage",
        TowerUpgradeKind.Range => $"{range:0.#} m",
        TowerUpgradeKind.Rate => $"{interval:0.##} s/shot",
        TowerUpgradeKind.Freeze => $"{freeze:0.#} sec",
        TowerUpgradeKind.Targets => $"{targetCount} targets",
        _ => $"{chainHops} hops"
    };

    public bool TryUpgrade(int index, ArenaWallet wallet)
    {
        if (index < 0 || index >= Options.Length)
            return false;
        var option = Options[index];
        int level = levels[index];
        long price = option.Price(level);
        if (level >= option.Limit || price > int.MaxValue || !wallet.TrySpend((int)price))
            return false;

        levels[index]++;
        UpgradeSpend += price;
        switch (option.Kind)
        {
            case TowerUpgradeKind.Damage: damage += (int)option.Increment; break;
            case TowerUpgradeKind.Range: range += option.Increment; break;
            case TowerUpgradeKind.Rate:
                interval = ArenaTowerUpgrades.AttackInterval(towerType, levels[index], interval);
                nextAttack = Mathf.Min(nextAttack, Time.time + interval);
                break;
            case TowerUpgradeKind.Freeze: freeze += option.Increment; break;
            case TowerUpgradeKind.Targets: targetCount += (int)option.Increment; break;
            case TowerUpgradeKind.Chain: chainHops += (int)option.Increment; break;
        }
        return true;
    }
    private ArenaTowerCatalog.Stats stats;
    private ArenaTowerType towerType;
    private Material effectMaterial;
    private Transform muzzle;
    private Transform turret;
    private EnemyHealth trackedTarget;
    private Vector3 originOffset;
    private static readonly Vector3[] SuperTowerMuzzles =
    {
        new(-.41f, 1.05f, .03f),
        new(.42f, 1.05f, .03f),
        new(-.492f, .629f, .348f),
        new(.473f, .629f, .274f),
    };
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private float nextAttack;

    public void Initialize(ArenaTowerType type, Material tracerMaterial)
    {
        towerType = type;
        stats = ArenaTowerCatalog.Get(type);
        damage = stats.Damage;
        targetCount = stats.Targets;
        range = stats.Range;
        interval = stats.Interval;
        freeze = stats.Freeze;
        levels = new int[Options.Length];
        effectMaterial = tracerMaterial;
        originOffset = transform.Find("Shot Origin")?.localPosition ?? Vector3.up;

        // The offsets are the launcher points in each imported turret mesh's local space.
        (string turretName, Vector3 muzzlePosition) = type switch
        {
            ArenaTowerType.MachineGun => ("Turret_MachineGun_L01", new Vector3(0f, .1538f, 1.1192f)),
            ArenaTowerType.Laser => ("LaserTower_TURRET_L01", new Vector3(.03853759f, -.041f, 1.052f)),
            ArenaTowerType.Rocket => ("Turret_RocketTower_L01", new Vector3(-.032f, .3f, .408f)),
            ArenaTowerType.SuperTower => ("SuperTower_Turret", new Vector3(.007f, .629f, .377f)),
            _ => (null, Vector3.zero),
        };
        if (turretName != null && (turret = transform.Find(turretName)) != null)
        {
            muzzle = transform.Find("Shot Origin");
            if (muzzle != null)
            {
                muzzle.SetParent(turret, false);
                muzzle.localPosition = muzzlePosition;
            }
        }
    }

    private void Update()
    {
        if (trackedTarget != null && !trackedTarget.IsDead && DistanceSquared(trackedTarget) <= range * range)
            AimAt(trackedTarget.AimPoint);

        if (Time.time < nextAttack)
            return;

        if (TryAttack())
            nextAttack = Time.time + interval;
        else
            nextAttack = Time.time + .12f;
    }

    private bool TryAttack()
    {
        targets.Clear();
        float rangeSquared = range * range;
        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
        {
            if (!enemy.IsDead && DistanceSquared(enemy) <= rangeSquared)
                targets.Add(enemy);
        }
        if (targets.Count == 0)
        {
            trackedTarget = null;
            return false;
        }

        if (towerType == ArenaTowerType.EMP)
        {
            foreach (EnemyHealth enemy in targets)
                enemy.Freeze(freeze);
            DrawPulse();
            return true;
        }

        targets.Sort(CompareTargets);
        trackedTarget = targets[0];
        AimAt(trackedTarget.AimPoint);
        Vector3 origin = muzzle != null ? muzzle.position : transform.TransformPoint(originOffset);
        if (towerType == ArenaTowerType.Laser)
        {
            Pierce(origin, targets[0].AimPoint);
            return true;
        }

        int count = Mathf.Min(targetCount, targets.Count);
        aimPoints.Clear();
        struck.Clear();
        for (int index = 0; index < count; index++)
        {
            aimPoints.Add(targets[index].AimPoint);
            struck.Add(targets[index]);
        }

        for (int index = 0; index < count; index++)
        {
            if (stats.Splash > 0)
            {
                Vector3 launch = towerType == ArenaTowerType.SuperTower && turret != null
                    ? turret.TransformPoint(SuperTowerMuzzles[index % SuperTowerMuzzles.Length])
                    : origin;
                ArenaTowerMissile.Launch(launch, targets[index], aimPoints[index], damage, stats.Splash, effectMaterial);
            }
            else
            {
                DrawShot(origin, aimPoints[index]);
                targets[index].TakeDamage(damage);
                ChainFrom(aimPoints[index]);
            }
        }
        return true;
    }

    private void AimAt(Vector3 target)
    {
        if (turret == null)
            return;

        Vector3 direction = target - turret.position;
        if (direction.sqrMagnitude > .001f)
            turret.rotation = Quaternion.LookRotation(direction);
    }

    private void ChainFrom(Vector3 origin)
    {
        for (int hop = 0; hop < chainHops; hop++)
        {
            EnemyHealth nearest = null;
            float closest = 25f;
            foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
            {
                float distance = (enemy.AimPoint - origin).sqrMagnitude;
                if (!enemy.IsDead && distance <= closest && !struck.Contains(enemy))
                {
                    nearest = enemy;
                    closest = distance;
                }
            }
            if (nearest == null)
                break;
            struck.Add(nearest);
            Vector3 end = nearest.AimPoint;
            DrawShot(origin, end);
            nearest.TakeDamage(damage);
            origin = end;
        }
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
        float rayLength = Mathf.Max(range, Vector3.Distance(origin, aimPoint));
        Vector3 end = origin + direction * rayLength;
        Physics.SyncTransforms();
        var ray = new Ray(origin, direction);
        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
        {
            if (!enemy.IsDead && DistanceSquared(enemy) <= range * range &&
                enemy.TryGetComponent(out Collider hitbox) &&
                hitbox.Raycast(ray, out _, rayLength))
                enemy.TakeDamage(damage);
        }
        DrawShot(origin, end);
    }

    private void DrawShot(Vector3 start, Vector3 end)
    {
        if (effectMaterial == null)
            return;

        bool laser = towerType == ArenaTowerType.Laser || towerType == ArenaTowerType.EnergyPylon;
        var line = CreateEffect(laser ? "Tower Laser" : "Tower Shot", 2, laser ? .06f : .028f, laser ? .22f : .12f);
        if (laser)
        {
            Color color = towerType == ArenaTowerType.Laser
                ? new Color(1f, .08f, .12f, .52f)
                : new Color(.24f, .76f, 1f, .52f);
            var properties = new MaterialPropertyBlock();
            properties.SetColor(ColorProperty, Color.white);
            line.SetPropertyBlock(properties);
            line.startColor = line.endColor = color;
        }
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
                new Vector3(Mathf.Cos(angle) * range, .18f, Mathf.Sin(angle) * range));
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

