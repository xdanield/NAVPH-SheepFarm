using System.Collections.Generic;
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

        List<Health> enemies = EnemyFinder.FindInBox(transform.position, new Vector2(0.5f, 1.8f), enemyLayers);
        if (enemies.Count > 0)
        {
            enemies[0].TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        if (startX - transform.position.x > maxDistance)
        {
            Destroy(gameObject);
        }
    }
}
