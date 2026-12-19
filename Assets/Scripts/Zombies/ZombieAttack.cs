using System;
using UnityEngine;

public class ZombieAttack : MonoBehaviour
{
    public static event Action<Health> BuildingAttacked;

    [SerializeField] private int buildingDamage = 1;
    [SerializeField] private int playerDamage = 1;
    [SerializeField] private float range = 1f;
    [SerializeField] private float cooldown = 1f;

    private Health playerHealth;
    private float cooldownTimer;
    private Animator animator;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerHealth = player.GetComponent<Health>();
        }
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        if (playerHealth == null || playerHealth.IsDead) return;

        float distance = Vector2.Distance(transform.position, playerHealth.transform.position);
        if (distance <= range)
        {
            Attack(playerHealth);
        }
    }

    public void Attack(Health target)
    {
        animator.SetTrigger("Attack");
        if (target == null || target.IsDead || cooldownTimer > 0f) return;

        int damage = target.CompareTag("Player") ? playerDamage : buildingDamage;
        target.TakeDamage(damage);
        if (!target.CompareTag("Player"))
        {
            BuildingAttacked?.Invoke(target);
            if (target.TryGetComponent(out ElectricFence fence)) fence.Shock(GetComponent<ZombieAI>());
        }
        cooldownTimer = cooldown;
    }

    public void MultiplyBuildingDamage(float multiplier)
    {
        buildingDamage = Mathf.RoundToInt(buildingDamage * multiplier);
    }
}