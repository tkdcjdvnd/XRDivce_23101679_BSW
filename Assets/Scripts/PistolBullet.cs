using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public sealed class PistolBullet : MonoBehaviour
{
    private const float MaxDistance = 100f;
    private const float TrailLength = 0.8f;

    private LineRenderer tracer;
    private Vector3 direction;
    private float distanceTravelled;
    private float speed;
    private int damage;
    private LayerMask hitLayers;

    public void Launch(Vector3 heading, float bulletSpeed, int bulletDamage, LayerMask layers, Material material)
    {
        direction = heading.normalized;
        speed = bulletSpeed;
        damage = bulletDamage;
        hitLayers = layers;
        tracer = GetComponent<LineRenderer>();
        tracer.sharedMaterial = material;
        tracer.useWorldSpace = true;
        tracer.positionCount = 2;
        tracer.startWidth = .012f;
        tracer.endWidth = .024f;
        DrawTracer();
    }

    private void Update()
    {
        float step = Mathf.Min(speed * Time.deltaTime, MaxDistance - distanceTravelled);
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit, step, hitLayers,
                QueryTriggerInteraction.Ignore))
        {
            hit.collider.GetComponentInParent<EnemyHealth>()?.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position += direction * step;
        distanceTravelled += step;
        DrawTracer();
        if (distanceTravelled >= MaxDistance)
            Destroy(gameObject);
    }

    private void DrawTracer()
    {
        tracer.SetPosition(0, transform.position - direction * Mathf.Min(TrailLength, distanceTravelled));
        tracer.SetPosition(1, transform.position);
    }
}
