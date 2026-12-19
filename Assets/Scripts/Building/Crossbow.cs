using UnityEngine;

public class Crossbow : MonoBehaviour
{
    [SerializeField] private GameObject boltPrefab;
    [SerializeField] private float fireInterval = 2.5f;
    [SerializeField] private float reloadTime = 1f;
    [SerializeField] private float range = 12f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Sprites")]
    [SerializeField] private Sprite loadedSprite;
    [SerializeField] private Sprite firedSprite;

    private SpriteRenderer spriteRenderer;
    private float timeSinceShot = 999f;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = loadedSprite;
    }

    void Update()
    {
        timeSinceShot += Time.deltaTime;

        if (timeSinceShot >= reloadTime)
        {
            spriteRenderer.sprite = loadedSprite;
        }

        if (timeSinceShot >= fireInterval && IsZombieInLane())
        {
            Fire();
        }
    }

    private bool IsZombieInLane()
    {
        Vector2 center = (Vector2)transform.position + new Vector2(-range / 2f, 1f);
        Vector2 size = new Vector2(range, 1.8f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (!hit.isTrigger) return true;
        }
        return false;
    }

    private void Fire()
    {
        timeSinceShot = 0f;
        spriteRenderer.sprite = firedSprite;

        Vector3 boltPosition = transform.position + new Vector3(-0.6f, 1f, 0f);
        Instantiate(boltPrefab, boltPosition, Quaternion.identity);
    }
}
