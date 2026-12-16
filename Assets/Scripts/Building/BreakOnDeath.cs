using UnityEngine;

public class BreakOnDeath : MonoBehaviour
{
    [SerializeField] private Color brokenColor = new Color(1f, 1f, 1f, 0.35f);

    private Health health;
    private Collider2D[] colliders;
    private SpriteRenderer spriteRenderer;
    private bool broken;

    void Awake()
    {
        health = GetComponent<Health>();
        colliders = GetComponents<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (!broken && health.IsDead)
        {
            SetBroken(true);
        }
        else if (broken && !health.IsDead)
        {
            SetBroken(false);
        }
    }

    private void SetBroken(bool value)
    {
        broken = value;

        foreach (Collider2D col in colliders)
        {
            col.enabled = !value;
        }

        if (value)
        {
            spriteRenderer.color = brokenColor;
        }
        else
        {
            spriteRenderer.color = Color.white;
        }
    }
}
