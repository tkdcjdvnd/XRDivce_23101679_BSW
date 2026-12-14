using System;
using UnityEngine;

public enum TowerUpgradeKind { Damage, Range, Rate, Freeze, Targets, Chain }

public static class ArenaTowerUpgrades
{
    public readonly struct Option
    {
        public readonly TowerUpgradeKind Kind;
        public readonly int BasePrice, PriceStep, Limit;
        public readonly float Increment;

        public Option(TowerUpgradeKind kind, int price, int step, float increment, int limit = int.MaxValue)
        {
            Kind = kind;
            BasePrice = price;
            PriceStep = step;
            Increment = increment;
            Limit = limit;
        }

        public long Price(int level) => BasePrice + (long)PriceStep * level;
    }

    private static readonly Option[][] Catalog =
    {
        new[] { new Option(TowerUpgradeKind.Damage, 5, 5, 2), new Option(TowerUpgradeKind.Range, 4, 4, 5, 8), new Option(TowerUpgradeKind.Rate, 10, 10, 0, 2) },
        new[] { new Option(TowerUpgradeKind.Damage, 15, 12, 5), new Option(TowerUpgradeKind.Range, 30, 10, 15, 3), new Option(TowerUpgradeKind.Rate, 30, 15, 0, 2) },
        new[] { new Option(TowerUpgradeKind.Damage, 45, 15, 15), new Option(TowerUpgradeKind.Range, 30, 10, 10, 3), new Option(TowerUpgradeKind.Rate, 50, 15, -2, 3) },
        new[] { new Option(TowerUpgradeKind.Freeze, 30, 15, 2), new Option(TowerUpgradeKind.Range, 25, 10, 5, 5) },
        new[] { new Option(TowerUpgradeKind.Damage, 20, 10, 5), new Option(TowerUpgradeKind.Range, 25, 10, 10, 6), new Option(TowerUpgradeKind.Targets, 30, 30, 2, 2), new Option(TowerUpgradeKind.Chain, 45, 30, 1, 2) },
        new[] { new Option(TowerUpgradeKind.Damage, 40, 15, 25), new Option(TowerUpgradeKind.Range, 30, 25, 25, 3), new Option(TowerUpgradeKind.Targets, 50, 20, 4, 3) },
    };

    public static Option[] For(ArenaTowerType type) => Catalog[(int)type];

    public static float AttackInterval(ArenaTowerType type, int level, float current)
    {
        if (type == ArenaTowerType.MachineGun) return 1f / (level == 1 ? 5 : 7);
        if (type == ArenaTowerType.Laser) return level == 1 ? 3 : 1;
        return Mathf.Max(1, current - 2);
    }
}
