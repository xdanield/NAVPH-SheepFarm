using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class PauseMenu : MonoBehaviour
{
  public static bool IsOpen { get; private set; }

  private Canvas canvas;
  private CanvasScaler scaler;
  private RectTransform resumeButton;
  private RectTransform exitButton;

  void Start()
  {
    canvas = PixelUI.CreateCanvas("Pause Menu", 300, out scaler);

    var dim = PixelUI.NewImage("Dim", canvas.transform, new Color(0f, 0f, 0f, 0.6f));
    PixelUI.Stretch(dim.rectTransform, 0);

    var box = PixelUI.NewBox("Panel", canvas.transform);
    box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
    box.sizeDelta = new Vector2(140, 90);

    var title = PixelUI.NewText("Title", box, 12, TextAnchor.MiddleCenter);
    title.text = "Paused";
    title.rectTransform.anchoredPosition = new Vector2(0, 28);

    resumeButton = CreateButton(box, "Resume", 2);
    exitButton = CreateButton(box, "Exit", -24);

    canvas.gameObject.SetActive(false);
  }

  void OnDestroy()
  {
    if (IsOpen)
    {
      Time.timeScale = 1f;
      AudioListener.pause = false;
    }
    IsOpen = false;
    if (canvas != null) Destroy(canvas.gameObject);
  }

  void Update()
  {
    var keyboard = Keyboard.current;
    if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

    if (IsOpen) SetOpen(false);
    else if (CanPause()) SetOpen(true);
  }

  void LateUpdate()
  {
    if (!IsOpen) return;
    PixelUI.UpdateScale(scaler);

    var mouse = Mouse.current;
    if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
    Vector2 pointer = mouse.position.ReadValue();

    if (RectTransformUtility.RectangleContainsScreenPoint(resumeButton, pointer, null))
    {
      SetOpen(false);
    }
    else if (RectTransformUtility.RectangleContainsScreenPoint(exitButton, pointer, null))
    {
      SceneManager.LoadScene("MainMenu");
    }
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
    canvas.gameObject.SetActive(open);
    Time.timeScale = open ? 0f : 1f;
    AudioListener.pause = open;
    if (open) PixelUI.UpdateScale(scaler);
  }

  private RectTransform CreateButton(RectTransform parent, string label, float y)
  {
    var button = PixelUI.NewBox(label, parent);
    button.sizeDelta = new Vector2(90, 20);
    button.anchoredPosition = new Vector2(0, y);

    var text = PixelUI.NewText("Label", button, 9, TextAnchor.MiddleCenter);
    text.text = label;
    PixelUI.Stretch(text.rectTransform, 2);
    return button;
  }
}