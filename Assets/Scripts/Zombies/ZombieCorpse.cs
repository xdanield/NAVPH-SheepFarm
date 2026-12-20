using UnityEngine;

public class ZombieCorpse : MonoBehaviour
{
    private const float FallTime = 0.35f;
    private const float LieTime = 1.5f;
    private const float FadeTime = 0.8f;

    private SpriteRenderer sr;
    private float age;
    private float startAngle;
    private float endAngle;

    public static void Spawn(SpriteRenderer source)
    {
        GameObject go = new GameObject("ZombieCorpse");
        go.transform.position = source.transform.position;
        go.transform.localScale = source.transform.lossyScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.color = source.color;
        sr.sharedMaterial = source.sharedMaterial;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;

        ZombieCorpse corpse = go.AddComponent<ZombieCorpse>();
        corpse.sr = sr;
        corpse.endAngle = source.flipX ? -90f : 90f;
    }

    void Update()
    {
        age += Time.deltaTime;

        float fall = Mathf.Clamp01(age / FallTime);
        float eased = fall * fall;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, endAngle, eased));

        float fade = (age - FallTime - LieTime) / FadeTime;
        if (fade >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        if (fade > 0f)
        {
            Color c = sr.color;
            c.a = 1f - fade;
            sr.color = c;
        }
    }
}
