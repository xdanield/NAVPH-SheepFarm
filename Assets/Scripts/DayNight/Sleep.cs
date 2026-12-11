using System.Collections;
using UnityEngine;

public class Sleep : Interactable
{
  public override string ActionName => "Sleep";
  private DayNightCycle cycle;
  [SerializeField] private float fadeTime = 0.8f;
  [SerializeField] private float blackTime = 1f;
  private bool sleeping;

  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
  }

  public override string BlockedReason(PlayerInteractor who)
  {
    if (cycle.Phase == DayPhase.Night || (cycle.Phase == DayPhase.Day && cycle.TimeLeft < 5f))
    {
      return "You can't sleep at night";
    }
    return null;
  }

  public override void Interact(PlayerInteractor who)
  {
    if (cycle == null || sleeping) return;
    StartCoroutine(SleepRoutine(who));
  }

  private IEnumerator SleepRoutine(PlayerInteractor who)
  {
    sleeping = true;
    var fader = ScreenFader.Instance;
    var movement = who.GetComponent<PlayerMovement>();
    var rb = who.GetComponent<Rigidbody2D>();
    var animator = who.GetComponent<Animator>();

    if (movement != null) movement.enabled = false;
    if (rb != null) rb.linearVelocity = Vector2.zero;
    if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool("IsMoving", false);

    yield return fader.Fade(1f, fadeTime);
    cycle.Sleep();
    yield return new WaitForSecondsRealtime(blackTime);
    yield return fader.Fade(0f, fadeTime);

    if (movement != null) movement.enabled = true;
    sleeping = false;
  }
}