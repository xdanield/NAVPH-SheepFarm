using UnityEngine;

public class SpikeDamage : MonoBehaviour
{
    [SerializeField] private int damagePerSecond = 15;
    [SerializeField] private LayerMask enemyLayers;

    private BoxCollider2D area;
    private float timer;

    void Awake()
    {
        area = GetComponent<BoxCollider2D>();
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < 1f) return;
        timer = 0f;

        Collider2D[] hits = Physics2D.OverlapBoxAll(area.bounds.center, area.bounds.size, 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            Health health = hit.GetComponent<Health>();
            if (health != null)
            {
                health.TakeDamage(damagePerSecond);
            }
        }
    }
}