using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Letter : Interactable
{
  [SerializeField] private int visibleOnDay = 1;
  [SerializeField] private GameObject message;
  [SerializeField] private bool stayUntilRead;

  public static bool IsOpen { get; private set; }
  public static List<int> ReadDays = new List<int>();
  public int VisibleOnDay => visibleOnDay;
  public override string ActionName => "Read letter";
  private DayNightCycle cycle;
  private bool reading;
  private int openedFrame;
  private bool Visible => !reading && (stayUntilRead ? cycle.DayNumber >= visibleOnDay : cycle.DayNumber == visibleOnDay);
  public override bool IsAvailable => base.IsAvailable && Visible;
  [SerializeField] private AudioClip readSound;

  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    SetShown(false);
  }

  void OnDestroy()
  {
    if (reading) IsOpen = false;
  }

  void LateUpdate()
  {
    spriteRenderer.enabled = Visible;

    if (!reading) return;

    bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

    if (Time.frameCount > openedFrame && pressed)
    {
      Close();
    }
  }

  public override void Interact(PlayerInteractor who)
  {
    who.PlaySound(readSound, 1f);
    reading = true;
    openedFrame = Time.frameCount;
    IsOpen = true;
    SetShown(true);
    Time.timeScale = 0f;
  }

  private void Close()
  {
    SetShown(false);
    IsOpen = false;
    Time.timeScale = 1f;
    ReadDays.Add(visibleOnDay);
    Destroy(gameObject);
  }

  private void SetShown(bool shown)
  {
    if (shown)
    {
      for (Transform t = message.transform; t != null; t = t.parent)
        t.gameObject.SetActive(true);
    }
    else
    {
      message.SetActive(false);
      message.GetComponentInParent<Canvas>(true).gameObject.SetActive(false);
    }
  }
}