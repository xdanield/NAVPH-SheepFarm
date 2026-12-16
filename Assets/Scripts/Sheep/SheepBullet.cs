using UnityEngine;

/// <summary>
/// A cool sheep's bullet (CoolSheep). It homes in on its zombie, so it never visibly misses, and flies over fences.
/// If the zombie dies before the bullet arrives, the bullet just vanishes.
/// </summary>
public class SheepBullet : MonoBehaviour
{
    const float MaxLifetime = 2f;

    static readonly Color BulletColor = new Color(1f, 0.9f, 0.45f);
    static readonly Color SplatColor = new Color(0.45f, 0.62f, 0.3f);

    private static Sprite bulletSprite;

    private Health target;
    private SpriteRenderer targetSprite;
    private SpriteRenderer sr;
    private float speed;
    private int damage;
    private float age;

    private static Sprite BulletSprite => bulletSprite != null
        ? bulletSprite
        : bulletSprite = PixelFx.Paint(new[] { "XXX" }, _ => Color.white, new Vector2(0.5f, 0.5f));

    public static void Fire(Vector3 from, Health target, SpriteRenderer targetSprite, float speed, int damage, SpriteRenderer like)
    {
        var go = new GameObject("Bullet");
        go.transform.position = from;
        var bullet = go.AddComponent<SheepBullet>();
        bullet.sr = PixelFx.AddRenderer(go, BulletSprite, like);
        bullet.sr.color = BulletColor;
        bullet.target = target;
        bullet.targetSprite = targetSprite;
        bullet.speed = speed;
        bullet.damage = damage;
        bullet.Fly(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > MaxLifetime)
        {
            Destroy(gameObject);
            return;
        }
        Fly(Time.deltaTime);
    }

    private void Fly(float dt)
    {
        if (target == null || target.IsDead || targetSprite == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 aim = targetSprite.bounds.center;
        Vector3 to = aim - transform.position;
        to.z = 0f;
        float step = speed * dt;

        if (dt > 0f && to.magnitude <= step)
        {
            target.TakeDamage(damage);
            PixelFx.Burst(PixelFx.Dot, aim, 4, 1f, SplatColor, 0.25f, sr);
            Destroy(gameObject);
            return;
        }

        if (to.sqrMagnitude > 0.0001f) transform.right = to.normalized;
        transform.position += to.normalized * step;
    }
}
