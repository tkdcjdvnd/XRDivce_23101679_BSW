using UnityEngine;

public sealed class MummyRouteMovement : MonoBehaviour
{
    private Transform[] waypoints;
    private float[] distanceFromWaypoint;
    private Animator animator;
    private EnemyHealth health;
    private ShelterDefense shelter;
    private float speed;
    private float yawOffset;
    private int nextWaypoint;
    private int breachDamage;
    private MummyBossRush rush;

    public float DistanceRemaining => nextWaypoint < waypoints.Length
        ? Vector3.Distance(transform.position, waypoints[nextWaypoint].position) + distanceFromWaypoint[nextWaypoint]
        : 0;

    public void Initialize(Transform[] route, float walkingSpeed, float modelYawOffset, ShelterDefense targetShelter = null, int wallDamage = 0)
    {
        waypoints = route;
        shelter = targetShelter;
        breachDamage = wallDamage;
        rush = GetComponent<MummyBossRush>();
        speed = walkingSpeed;
        yawOffset = modelYawOffset;
        animator = GetComponentInChildren<Animator>();
        health = GetComponent<EnemyHealth>();
        int walk = Animator.StringToHash("Base Layer.WalkFWD");
        if (animator != null && animator.HasState(0, walk))
            animator.Play(walk, 0, 0);
        nextWaypoint = 1;
        distanceFromWaypoint = new float[route.Length];
        for (int index = route.Length - 2; index >= 0; index--)
            distanceFromWaypoint[index] = distanceFromWaypoint[index + 1] +
                Vector3.Distance(route[index].position, route[index + 1].position);
        Face(waypoints[1].position - transform.position);
    }

    private void Update()
    {
        if (health != null && health.IsDead)
        {
            enabled = false;
            return;
        }

        if (health != null && health.IsFrozen)
        {
            Animate(false);
            return;
        }

        Animate(true);
        Vector3 target = waypoints[nextWaypoint].position;
        Face(target - transform.position);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * (rush != null ? rush.SpeedMultiplier : 1f) * Time.deltaTime);
        if (transform.position == target && ++nextWaypoint == waypoints.Length)
        {
            Animate(false);
            enabled = false;
            if (shelter != null)
            {
                gameObject.SetActive(false);
                shelter.RegisterBreach(breachDamage);
                Destroy(gameObject);
            }
        }
    }

    private void Face(Vector3 heading)
    {
        heading.y = 0;
        if (heading.sqrMagnitude > .0001f)
            transform.rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0, yawOffset, 0);
    }

    private void Animate(bool walking)
    {
        if (animator != null)
            animator.speed = walking ? 1 : 0;
    }
}
