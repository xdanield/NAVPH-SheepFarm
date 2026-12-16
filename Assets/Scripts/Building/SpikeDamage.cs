using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floor spike trap: the spikes shoot up when an enemy steps on the tile, hit at once and then every second.
/// </summary>
public class SpikeDamage : MonoBehaviour
{
    [SerializeField] private int damagePerSecond = 15;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Sprite retractedSprite;
    [SerializeField] private Sprite risingSprite;
    [SerializeField] private Sprite extendedSprite;
    [SerializeField] private float riseTime = 0.08f;
    [Tooltip("How long the spikes stay out after the last enemy steps off.")]
    [SerializeField] private float holdTime = 0.5f;

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private BoxCollider2D area;
    private SpriteRenderer spriteRenderer;
    private ContactFilter2D filter;
    private float extended;
    private float sinceEnemy = float.MaxValue;
    private float damageTimer;

    void Awake()
    {
        area = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(enemyLayers);
        ShowSprite();
    }

    void Update()
    {
        Bounds b = area.bounds;
        bool occupied = Physics2D.OverlapBox(b.center, b.size, 0f, filter, hits) > 0;
        sinceEnemy = occupied ? 0f : sinceEnemy + Time.deltaTime;

        float target = sinceEnemy <= holdTime ? 1f : 0f;
        extended = Mathf.MoveTowards(extended, target, Time.deltaTime / Mathf.Max(0.01f, riseTime));

        if (extended < 1f)
        {
            damageTimer = 0f; // first hit lands the moment the spikes are fully out
        }
        else if (occupied)
        {
            damageTimer -= Time.deltaTime;
            if (damageTimer <= 0f)
            {
                damageTimer = 1f;
                foreach (var hit in hits)
                {
                    var health = hit.GetComponent<Health>();
                    if (health != null) health.TakeDamage(damagePerSecond);
                }
            }
        }

        ShowSprite();
    }

    void ShowSprite()
    {
        if (spriteRenderer == null) return;
        var sprite = extended <= 0f ? retractedSprite : extended >= 1f ? extendedSprite : risingSprite;
        if (sprite != null) spriteRenderer.sprite = sprite;
    }
}
