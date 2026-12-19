using UnityEngine;

public class AttackCooldownBar : MonoBehaviour
{
    [SerializeField] private Transform fillPivot;

    private PlayerAttack playerAttack;
    private SpriteRenderer[] renderers;

    void Awake()
    {
        playerAttack = GetComponentInParent<PlayerAttack>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
    }

    void Update()
    {
        float timeLeft = playerAttack.GetCooldownLeft();
        bool coolingDown = timeLeft > 0f;

        foreach (SpriteRenderer r in renderers)
        {
            r.enabled = coolingDown;
        }

        if (coolingDown)
        {
            fillPivot.localScale = new Vector3(1f - timeLeft, 1f, 1f);
        }
    }
}
