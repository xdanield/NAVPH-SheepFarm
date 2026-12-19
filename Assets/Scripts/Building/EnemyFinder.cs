using System.Collections.Generic;
using UnityEngine;

public static class EnemyFinder
{
    public static List<Health> FindInBox(Vector2 center, Vector2 size, LayerMask enemyLayers)
    {
        List<Health> enemies = new List<Health>();

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            Health health = hit.GetComponent<Health>();
            if (health != null && !enemies.Contains(health))
            {
                enemies.Add(health);
            }
        }
        return enemies;
    }
}
