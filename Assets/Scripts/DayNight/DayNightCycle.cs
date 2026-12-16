using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DayPhase { Day, Night }

public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private float dayLength = 120f;

    public DayPhase Phase { get; private set; }
    public int DayNumber { get; private set; } = 1;
    public float TimeLeft { get; private set; }
    public float PhaseLength => dayLength;

    [Tooltip("Len na testovanie: ked drzis T, cas bezi takto rychlejsie.")]
    [SerializeField] private float debugSpeed = 10f;

    [Tooltip("Seconds before nightfall when GettingLate fires.")]
    [SerializeField, Min(0f)] private float lateWarningTime = 20f;
    private bool lateWarned;

    public event Action<DayPhase> PhaseChanged;
    public event Action GettingLate;

    void Start()
    {
        StartDay();
    }

    void Update()
    {
        if (Phase == DayPhase.Night) return;

        float speed = 1f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.tKey.isPressed) speed = debugSpeed;
#endif
        TimeLeft -= Time.deltaTime * speed;
        if (!lateWarned && TimeLeft <= lateWarningTime)
        {
            lateWarned = true;
            GettingLate?.Invoke();
        }
        if (TimeLeft > 0f) return;

        StartNight();
    }

    public void EndNight()
    {
        if (Phase != DayPhase.Night) return;

        DayNumber++;
        StartDay();
    }

    public void RestoreMorning(int day)
    {
        DayNumber = day;
        Phase = DayPhase.Day;
        TimeLeft = dayLength;
        lateWarned = false;
    }

    private void StartDay()
    {
        Phase = DayPhase.Day;
        TimeLeft = dayLength;
        lateWarned = false;
        PhaseChanged?.Invoke(Phase);
    }

    private void StartNight()
    {
        Phase = DayPhase.Night;
        TimeLeft = 0f;
        PhaseChanged?.Invoke(Phase);
    }

    public void Sleep()
    {
        TimeLeft = 5f;
        lateWarned = true; // the player chose to skip the day
    }
}