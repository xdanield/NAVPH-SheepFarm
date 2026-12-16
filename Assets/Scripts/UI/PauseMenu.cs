using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
  public static bool IsOpen { get; private set; }
  [SerializeField] private GameObject panel;


  void Start()
  {
    panel.SetActive(false);
  }

  void OnDestroy()
  {
    if (IsOpen)
    {
      Time.timeScale = 1f;
      AudioListener.pause = false;
    }
    IsOpen = false;
  }

  void Update()
  {
    if (OptionsMenu.IsOpen) return;
    var keyboard = Keyboard.current;
    if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

    if (IsOpen) SetOpen(false);
    else if (CanPause()) SetOpen(true);
  }

  public void OnResumeClicked()
  {
    SetOpen(false);
  }

  public void OnExitClicked()
  {
    SceneManager.LoadScene("MainMenu");
  }

  private bool CanPause()
  {
    return Time.timeScale > 0f
        && !InventoryUI.IsOpen
        && !MorningSummaryUI.IsOpen
        && !LocationExit.Traveling;
  }

  private void SetOpen(bool open)
  {
    IsOpen = open;
    panel.SetActive(open);
    Time.timeScale = open ? 0f : 1f;
    AudioListener.pause = open;
  }
}