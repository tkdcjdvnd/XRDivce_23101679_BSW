using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MummyRoutePreview : MonoBehaviour
{
    [SerializeField] private GameObject mummyPrefab;
    [SerializeField] private Transform waypoints;
    [SerializeField] private ArenaWallet rewardWallet;
    [SerializeField, Min(.1f)] private float walkingSpeed = 2.4f;
    [SerializeField] private float modelYawOffset;
    [SerializeField, Min(1)] private int spawnCount = 1;
    [SerializeField, Min(.1f)] private float spawnInterval = 7f;

    private IEnumerator Start()
    {
        if (mummyPrefab == null || waypoints == null || waypoints.childCount < 2)
        {
            Debug.LogError("Assign a mummy prefab and a route with at least two waypoints.", this);
            yield break;
        }

        var route = new Transform[waypoints.childCount];
        for (int index = 0; index < route.Length; index++)
            route[index] = waypoints.GetChild(index);

        for (int index = 0; index < spawnCount; index++)
        {
            if (index > 0)
                yield return new WaitForSeconds(spawnInterval);

            var mummy = Instantiate(mummyPrefab, route[0].position, Quaternion.identity, transform);
            mummy.name = index == 0 ? "Mummy" : $"Mummy {index + 1}";
            if (mummy.TryGetComponent(out EnemyHealth health))
                health.SetRewardWallet(rewardWallet);
            mummy.AddComponent<MummyRouteMovement>().Initialize(route, walkingSpeed, modelYawOffset);
        }
    }
}
