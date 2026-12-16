using System.Collections.Generic;
using UnityEngine;

public class RollingLog : MonoBehaviour
{
    [SerializeField] private int damage = 100;
    [SerializeField] private float speed = 6f;
    [SerializeField] private float height = 5.8f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Sprite[] sprites;

    private SpriteRenderer spriteRenderer;
    private float stopX;
    private List<Health> alreadyHit = new List<Health>();
    private float frameTimer;
    private int frame;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        LaneLayout laneLayout = FindFirstObjectByType<LaneLayout>();
        stopX = laneLayout.GetSpawnPosition(0).x - 2f;
    }

    void Update()
    {
        transform.position += Vector3.left * speed * Time.deltaTime;

        AnimateRolling();
        HitZombies();

        if (transform.position.x < stopX)
        {
            Destroy(gameObject);
        }
    }

    private void HitZombies()
    {
        Vector2 center = (Vector2)transform.position + new Vector2(0f, height / 2f + 0.1f);
        Vector2 size = new Vector2(0.6f, height);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger) continue;

            Health health = hit.GetComponent<Health>();
            if (health != null && !alreadyHit.Contains(health))
            {
                alreadyHit.Add(health);
                health.TakeDamage(damage);
            }
        }
    }

    private void AnimateRolling()
    {
        frameTimer += Time.deltaTime;
        if (frameTimer < 0.08f) return;

        frameTimer = 0f;
        frame = (frame + 1) % sprites.Length;
        spriteRenderer.sprite = sprites[frame];
    }
}
