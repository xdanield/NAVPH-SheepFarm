using UnityEngine;

public class CrossbowBolt : MonoBehaviour
{
    [SerializeField] private int damage = 20;
    [SerializeField] private float speed = 12f;
    [SerializeField] private float maxDistance = 12f;
    [SerializeField] private LayerMask enemyLayers;

    private float startX;

    void Start()
    {
        startX = transform.position.x;
    }

    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;

        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(0.5f, 1.8f), 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            Health health = hit.GetComponent<Health>();
            if (health != null)
            {
                health.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }

        if (startX - transform.position.x > maxDistance)
        {
            Destroy(gameObject);
        }
    }
}
