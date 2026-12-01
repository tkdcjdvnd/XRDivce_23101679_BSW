using System;
using UnityEngine;

public enum ArenaTowerType { MachineGun, Laser, Rocket, EMP, EnergyPylon, SuperTower }

public static class ArenaTowerCatalog
{
    public readonly struct Stats
    {
        public readonly string Name;
        public readonly int Price, Damage, Targets;
        public readonly float Interval, Range, Splash, Freeze;

        public Stats(string name, int price, int damage, float interval, float range,
            int targets = 1, float splash = 0, float freeze = 0)
        {
            Name = name;
            Price = price;
            Damage = damage;
            Interval = interval;
            Range = range;
            Targets = targets;
            Splash = splash;
            Freeze = freeze;
        }
    }

    public static Stats Get(ArenaTowerType type) => type switch
    {
        ArenaTowerType.MachineGun => new Stats("Machine Gun", 15, 8, 1f / 3f, 10),
        ArenaTowerType.Laser => new Stats("Laser", 20, 25, 5, 12),
        ArenaTowerType.Rocket => new Stats("Rocket", 50, 75, 7, 20, splash: 1.5f),
        ArenaTowerType.EMP => new Stats("EMP", 45, 0, 15, 25, freeze: 3),
        ArenaTowerType.EnergyPylon => new Stats("Energy Pylon", 50, 10, 1, 17, targets: 3),
        ArenaTowerType.SuperTower => new Stats("Super Tower", 80, 50, 2, 25, targets: 4, splash: 1.25f),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
