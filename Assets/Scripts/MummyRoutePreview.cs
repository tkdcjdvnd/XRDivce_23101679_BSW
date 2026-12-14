using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MummyRoutePreview : MonoBehaviour
{
    private static readonly int[] RaidCounts = { 20, 35, 50 };
    private const int RaidSeconds = 180;
    private const int DeploymentSeconds = 150;
    private const int InitialPreparationSeconds = 8;
    private const int LargeHealth = 100;
    private const int BossHealthStep = 200;
    private const int BossBreachDamage = 45;
    private const int BossReward = 10;
    private const float BossScale = 1.8f;
    private const float SpawnSpread = 5f;

    [SerializeField] private GameObject mummyPrefab;
    [SerializeField] private GameObject slimePrefab;
    [SerializeField] private GameObject turtlePrefab;
    [SerializeField] private Transform routesRoot;
    [SerializeField] private GameObject[] bossPrefabs;
    [SerializeField] private ArenaWallet rewardWallet;
    [SerializeField] private ShelterDefense shelter;
    [SerializeField, Min(.1f)] private float walkingSpeed = 2.4f;
    [SerializeField] private float modelYawOffset;
    [SerializeField] private TextMesh roundLabel;
    [SerializeField] private Button nextRaidButton;

    private readonly List<RaidWave> activeWaves = new();
    private Transform[] northRoute;
    private Transform[] southRoute;
    private Transform[] eastRoute;
    private Transform[] westRoute;
    private readonly List<GameObject> availableBosses = new();
    private int bossesCleared;

    private enum Species { Mummy, Slime, Turtle }

    private readonly struct Split
    {
        public readonly Transform[] Route;
        public readonly Vector3 Position;
        public readonly int Health;
        public readonly int Generation;
        public readonly int WallDamage;
        public Split(Transform[] route, Vector3 position, int health, int generation, int wallDamage)
        {
            Route = route;
            Position = position;
            Health = health;
            Generation = generation;
            WallDamage = wallDamage;
        }
    }
    private sealed class RaidWave
    {
        public int Set;
        public int HealthMultiplier;
        public List<Species> Schedule;
        public int RegularTotal;
        public GameObject Boss;
        public float StartTime;
        public int Spawned;
        public int SlimeBossKills;
        public readonly List<EnemyHealth> Living = new();
        public readonly Queue<Split> PendingSplits = new();
        public int Remaining => Total - Spawned + Living.Count;
        public int Total => Boss != null ? 1 : Schedule.Count;
    }

    private bool canAdvance;
    private RaidWave latestWave;
    private int raidNumber;

    private void Awake()
    {
        if (nextRaidButton != null)
        {
            nextRaidButton.onClick.AddListener(AddNextRaid);
            SetAdvanceAvailable(false);
        }
    }

    private IEnumerator Start()
    {
        northRoute = ReadRoute("N");
        southRoute = ReadRoute("S");
        eastRoute = ReadRoute("E");
        westRoute = ReadRoute("W");
        if (northRoute == null || southRoute == null || eastRoute == null || westRoute == null ||
            mummyPrefab == null || mummyPrefab.GetComponent<EnemyHealth>() == null || shelter == null)
        {
            Debug.LogError("Assign the four cardinal routes, the shelter and a mummy prefab with health.", this);
            yield break;
        }

        if (bossPrefabs != null)
            foreach (GameObject prefab in bossPrefabs)
                if (prefab != null && prefab.GetComponent<EnemyHealth>() != null)
                    availableBosses.Add(prefab);
        if (availableBosses.Count == 0)
            availableBosses.Add(mummyPrefab);

        float start = Time.time + InitialPreparationSeconds;
        while (Time.time < start && !shelter.IsRunEnded)
        {
            Show($"ROUND 1  IN  {Clock(Mathf.CeilToInt(start - Time.time))}");
            yield return null;
        }

        if (!shelter.IsRunEnded)
            yield return RunRaid();
    }

    private RaidWave CreateWave(int number)
    {
        bool bossRound = number % 10 == 0;
        int withinCycle = (number - 1) % 10;
        int setNumber = ((number - 1) / 10) * 3 + withinCycle / 3 + 1;
        int roundInSet = withinCycle % 3;
        int regular = bossRound ? 0 : RaidCounts[roundInSet];
        int large = !bossRound && roundInSet == 2 ? setNumber : 0;
        int elapsedRegularRounds = ((number - 1) / 10) * 9 + withinCycle;
        int slimeCount = !bossRound && setNumber >= 2 && slimePrefab != null ? 10 + 2 * (elapsedRegularRounds - 3) : 0;
        int turtleCount = !bossRound && setNumber >= 4 && turtlePrefab != null ? 4 + 2 * (elapsedRegularRounds - 9) : 0;
        var schedule = new List<Species>();
        var elites = new List<Species> { Species.Mummy };
        if (slimeCount > 0)
            elites.Add(Species.Slime);
        if (turtleCount > 0)
            elites.Add(Species.Turtle);
        int maxCount = Mathf.Max(regular, Mathf.Max(slimeCount, turtleCount));
        for (int i = 0; i < maxCount; i++)
        {
            if (i < regular) schedule.Add(Species.Mummy);
            if (i < slimeCount) schedule.Add(Species.Slime);
            if (i < turtleCount) schedule.Add(Species.Turtle);
        }
        int regularTotal = schedule.Count;
        for (int i = 0; i < large; i++) schedule.Add(elites[i % elites.Count]);
        var possibleBosses = availableBosses.FindAll(prefab =>
            (prefab != slimePrefab || setNumber > 2) && (prefab != turtlePrefab || setNumber > 4));
        GameObject bossPrefab = bossRound && possibleBosses.Count > 0
            ? possibleBosses[Random.Range(0, possibleBosses.Count)] : mummyPrefab;
        return new RaidWave
        {
            Set = setNumber,
            HealthMultiplier = (number - 1) / 10 + 1,
            Schedule = schedule,
            RegularTotal = regularTotal,
            Boss = bossRound ? bossPrefab : null,
            StartTime = Time.time,
        };
    }

    private IEnumerator RunRaid()
    {
        if (nextRaidButton != null && nextRaidButton.GetComponentInChildren<Text>(true) is Text text)
            text.text = "ADD NEXT RAID";
        SetAdvanceAvailable(true);
        while (!shelter.IsRunEnded)
        {
            if (activeWaves.Count == 0)
                AddNextRaid();

            int remaining = 0;
            for (int i = 0; i < activeWaves.Count;)
            {
                RaidWave wave = activeWaves[i];
                Deploy(wave);
                while (wave.PendingSplits.Count > 0)
                {
                    Split split = wave.PendingSplits.Dequeue();
                    Spawn(wave, split.Route, 0, Species.Slime, false, true, slimePrefab,
                        split.Position, split.Health, split.Generation, split.WallDamage);
                }

                wave.Living.RemoveAll(enemy => enemy == null || !enemy.isActiveAndEnabled || enemy.IsDead);
                if (wave.Remaining == 0 && HasElapsed(wave))
                {
                    shelter.RecoverAfterRound();
                    activeWaves.RemoveAt(i);
                    continue;
                }

                remaining += wave.Remaining;
                i++;
            }

            if (activeWaves.Count == 0)
            {
                AddNextRaid();
                continue;
            }

            int seconds = Mathf.Max(0, Mathf.CeilToInt(latestWave.StartTime + RaidSeconds - Time.time));
            if (latestWave.Boss != null && latestWave.Remaining > 0)
            {
                long bossHealth = 0;
                foreach (EnemyHealth enemy in latestWave.Living)
                    bossHealth += enemy.CurrentHealth;
                Show($"ROUND {raidNumber}  BOSS  {bossHealth} HP  LEFT {remaining}");
            }
            else
                Show($"ROUND {raidNumber}  {(seconds > 0 ? Clock(seconds) : "OVERTIME")}  LEFT {remaining}");
            yield return null;
        }
        SetAdvanceAvailable(false);
    }

    private static bool HasElapsed(RaidWave wave) => wave.Boss != null || Time.time >= wave.StartTime + RaidSeconds;

    private void Deploy(RaidWave wave)
    {
        bool boss = wave.Boss != null;
        while (wave.Spawned < wave.Total &&
               Time.time >= wave.StartTime + DeploymentSeconds * wave.Spawned / Mathf.Max(1, wave.Total - 1))
        {
            int index = wave.Spawned++;
            Transform[] route = SelectRoute(wave.Set, index, boss);
            Species species = boss ? SpeciesOf(wave.Boss) : wave.Schedule[index];
            Spawn(wave, route, index + 1, species, !boss && index >= wave.RegularTotal, boss, wave.Boss);
        }
    }

    private void SetAdvanceAvailable(bool available)
    {
        canAdvance = available;
        if (nextRaidButton != null)
            nextRaidButton.gameObject.SetActive(available);
    }

    private void Update()
    {
        if (Keyboard.current?.nKey.wasPressedThisFrame == true)
            AddNextRaid();
    }

    public void AddNextRaid()
    {
        if (!canAdvance || shelter.IsRunEnded)
            return;

        latestWave = CreateWave(++raidNumber);
        activeWaves.Add(latestWave);
    }

    private Transform[] ReadRoute(string direction)
    {
        Transform markers = routesRoot != null ? routesRoot.Find(direction + " Route/Waypoints") : null;
        Transform spawn = markers != null ? markers.Find("Spawn") : null;
        Transform entry = markers != null ? markers.Find("Shelter Entry") : null;
        return spawn != null && entry != null ? new[] { spawn, entry } : null;
    }

    private Transform[] SelectRoute(int setNumber, int spawnIndex, bool bossRound)
    {
        if (bossRound)
            spawnIndex = Random.Range(0, 4);
        else if (setNumber <= 2)
            return setNumber == 2 && spawnIndex % 2 == 1 ? southRoute : northRoute;

        return (spawnIndex % 4) switch
        {
            1 => eastRoute,
            2 => southRoute,
            3 => westRoute,
            _ => northRoute
        };
    }

    private Species SpeciesOf(GameObject prefab)
        => prefab == slimePrefab ? Species.Slime : prefab == turtlePrefab ? Species.Turtle : Species.Mummy;

    private void Spawn(RaidWave wave, Transform[] route, int number, Species species, bool large, bool boss,
        GameObject prefab = null, Vector3? position = null, int splitHealth = 0, int generation = 0, int wallDamage = BossBreachDamage)
    {
        Vector3 heading = route[1].position - route[0].position;
        Vector3 sideways = Vector3.Cross(Vector3.up, heading).normalized;
        Vector3 spawn = position ?? route[0].position + sideways * Random.Range(-SpawnSpread, SpawnSpread);
        if (prefab == null)
            prefab = species == Species.Slime ? slimePrefab : species == Species.Turtle ? turtlePrefab : mummyPrefab;
        var monster = Instantiate(prefab, spawn, Quaternion.identity, route[0].parent.parent);
        string label = species == Species.Mummy ? "Mummy" : species == Species.Slime ? "Slime" : "Turtle";
        monster.name = boss ? label + " Boss" : large ? $"Elite {label} {number}" : $"{label} {number}";
        var health = monster.GetComponent<EnemyHealth>();
        float speed = walkingSpeed;
        long baseHealth = health.CurrentHealth;
        if (species == Species.Slime)
        {
            speed = 2f;
            baseHealth = large ? 120 : 30;
            health.SetKillReward(large ? 12 : 3);
        }
        else if (species == Species.Turtle)
        {
            speed = 2.5f;
            baseHealth = large ? 150 : 40;
            health.SetKillReward(large ? 15 : 5);
            health.HasShellArmor = true;
        }
        else if (large)
            baseHealth = LargeHealth;

        if (large || boss)
            monster.transform.localScale *= boss ? 2.2f * Mathf.Pow(.72f, generation) : BossScale;

        if (boss)
            baseHealth = BossHealthStep * (bossesCleared + 1L);

        // Split health already includes the parent boss's round multiplier.
        int multiplier = boss ? 1 : wave.HealthMultiplier;
        int initialHealth = splitHealth > 0 ? splitHealth : ScaleHealth(baseHealth, multiplier);
        health.SetSpawnHealth(initialHealth);
        health.SetRewardWallet(rewardWallet);
        if (boss)
        {
            health.SetKillReward(species == Species.Slime ? 0 : BossReward);
            if (species == Species.Slime)
                health.Defeated += () => OnSlimeBossDefeated(wave, route, monster.transform.position, sideways, initialHealth, generation, wallDamage);
            else
                health.Defeated += CountBossClear;
            if (prefab == mummyPrefab && !monster.TryGetComponent<MummyBossRush>(out _))
                monster.AddComponent<MummyBossRush>();
        }

        monster.AddComponent<MummyRouteMovement>().Initialize(route, speed, species == Species.Mummy ? modelYawOffset : 0,
            shelter, boss ? wallDamage : 0);
        wave.Living.Add(health);
    }

    private static int ScaleHealth(long baseHealth, int multiplier)
        => baseHealth > int.MaxValue / multiplier ? int.MaxValue : (int)(baseHealth * multiplier);

    private void OnSlimeBossDefeated(RaidWave wave, Transform[] route, Vector3 position, Vector3 sideways, int health, int generation, int wallDamage)
    {
        wave.SlimeBossKills++;
        if (generation < 2)
        {
            int first = health / 2;
            int firstDamage = wallDamage / 2;
            wave.PendingSplits.Enqueue(new Split(route, position + sideways * .52f, first, generation + 1, firstDamage));
            wave.PendingSplits.Enqueue(new Split(route, position - sideways * .52f, health - first, generation + 1, wallDamage - firstDamage));
        }
        if (wave.SlimeBossKills == 7)
        {
            CountBossClear();
            if (rewardWallet != null)
                rewardWallet.Credit(BossReward);
        }
    }

    private void CountBossClear() => bossesCleared++;

    private static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    private void Show(string text)
    {
        if (roundLabel != null && roundLabel.text != text)
            roundLabel.text = text;
    }
}
