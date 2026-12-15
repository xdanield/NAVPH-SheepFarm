using UnityEngine;
using UnityEngine.InputSystem;

public static class GameSettings
{
  public static float MasterVolume
  {
    get => PlayerPrefs.GetFloat("masterVolume", 1f);
    set { PlayerPrefs.SetFloat("masterVolume", value); AudioListener.volume = value; }
  }

  public static float MusicVolume
  {
    get => PlayerPrefs.GetFloat("musicVolume", 1f);
    set => PlayerPrefs.SetFloat("musicVolume", value);
  }

  [RuntimeInitializeOnLoadMethod]
  static void Apply()
  {
    AudioListener.volume = MasterVolume;
    if (InputSystem.actions != null && PlayerPrefs.HasKey("bindings"))
      InputSystem.actions.LoadBindingOverridesFromJson(PlayerPrefs.GetString("bindings"));
  }

  public static void SaveBindings()
  {
    PlayerPrefs.SetString("bindings", InputSystem.actions.SaveBindingOverridesAsJson());
    PlayerPrefs.Save();
  }

  public static void ResetBindings()
  {
    InputSystem.actions.RemoveAllBindingOverrides();
    PlayerPrefs.DeleteKey("bindings");
  }
}