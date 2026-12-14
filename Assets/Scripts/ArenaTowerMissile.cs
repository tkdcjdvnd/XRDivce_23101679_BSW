using UnityEngine;

public sealed class ArenaTowerMissile : MonoBehaviour
{
    private const float Speed = 20f;
    private EnemyHealth target;
    private Vector3 destination;
    private int damage;
    private float radiusSquared;
    private float impactTime;

    public static void Launch(Vector3 start, EnemyHealth target, Vector3 destination, int damage, float radius, Material material)
    {
        var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "Tower Missile";
        visual.transform.position = start;
        visual.transform.localScale = new Vector3(.18f, .18f, .72f);
        var collider = visual.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);

        var renderer = visual.GetComponent<Renderer>();
        if (material != null)
            renderer.sharedMaterial = material;
        var properties = new MaterialPropertyBlock();
        var gray = new Color(.22f, .24f, .27f);
        properties.SetColor("_Color", gray);
        properties.SetColor("_BaseColor", gray);
        renderer.SetPropertyBlock(properties);

        var missile = visual.AddComponent<ArenaTowerMissile>();
        missile.target = target;
        missile.destination = destination;
        missile.damage = damage;
        missile.radiusSquared = radius * radius;
        missile.impactTime = Time.time + Mathf.Max(.12f, Vector3.Distance(start, destination) / Speed);
    }

    private void Update()
    {
        if (target != null && !target.IsDead)
            destination = target.AimPoint;

        Vector3 direction = destination - transform.position;
        if (direction.sqrMagnitude > .0001f)
            transform.rotation = Quaternion.LookRotation(direction);

        float remaining = impactTime - Time.time;
        if (remaining > 0f)
        {
            transform.position = Vector3.Lerp(transform.position, destination, Time.deltaTime / (remaining + Time.deltaTime));
            return;
        }

        foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
            if (!enemy.IsDead && (enemy.AimPoint - destination).sqrMagnitude <= radiusSquared)
                enemy.TakeDamage(damage);

        Destroy(gameObject);
    }
}
