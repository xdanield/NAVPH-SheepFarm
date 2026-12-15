using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;


public class OptionsMenu : MonoBehaviour
{
  [SerializeField] Slider masterSlider;
  [SerializeField] Slider musicSlider;
  [SerializeField] Toggle fullscreenToggle;

  void Awake()
  {
    masterSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
    musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
    fullscreenToggle.onValueChanged.AddListener(on => Screen.fullScreen = on);
  }

  void OnEnable()
  {
    masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
    musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
    fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
  }

  void Update()
  {
    if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !RebindButton.Rebinding) Close();
  }

  public void Close()
  {
    PlayerPrefs.Save();
    gameObject.SetActive(false);
  }

  public void ResetControls()
  {
    GameSettings.ResetBindings();
    foreach (var b in GetComponentsInChildren<RebindButton>(true)) b.Refresh();
  }
}