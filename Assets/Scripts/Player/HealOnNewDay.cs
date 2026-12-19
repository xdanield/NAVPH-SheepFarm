using UnityEngine;

public class HealOnNewDay : MonoBehaviour
{
    private Health health;
    private DayNightCycle dayNightCycle;

    void Start()
    {
        health = GetComponent<Health>();
        dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        dayNightCycle.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (dayNightCycle != null)
        {
            dayNightCycle.PhaseChanged -= OnPhaseChanged;
        }
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Day)
        {
            health.Heal(health.Max);
        }
    }
}
