using UnityEngine;

public class NightScaling : MonoBehaviour
{
    [SerializeField] private float increasePerNight = 0.05f;

    void Start()
    {
        DayNightCycle cycle = FindFirstObjectByType<DayNightCycle>();
        if (cycle == null) return;

        float multiplier = 1f + increasePerNight * (cycle.DayNumber - 1);

        Health health = GetComponent<Health>();
        health.SetMaxHealth(Mathf.RoundToInt(health.Max * multiplier));

        ZombieAttack attack = GetComponent<ZombieAttack>();
        attack.MultiplyBuildingDamage(multiplier);
    }
}