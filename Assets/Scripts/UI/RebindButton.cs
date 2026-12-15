using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class RebindButton : MonoBehaviour
{
  static bool active;
  static int endFrame;
  public static bool Rebinding => active || Time.frameCount == endFrame;

  [SerializeField] string actionName;
  InputAction action;
  int index;
  Text keyText;

  void Awake()
  {
    action = InputSystem.actions.FindAction(actionName);
    index = action.bindings.IndexOf(b => b.path.StartsWith("<Keyboard>"));
    keyText = GetComponentInChildren<Text>();
    GetComponent<Button>().onClick.AddListener(StartRebind);
  }

  void OnEnable() => Refresh();

  public void Refresh() =>
   keyText.text = action.GetBindingDisplayString(index, InputBinding.DisplayStringOptions.DontIncludeInteractions);

  void StartRebind()
  {
    if (active) return;
    active = true;
    keyText.text = " ";
    action.Disable();
    action.PerformInteractiveRebinding(index)
      .WithControlsExcluding("<Mouse>")
      .WithCancelingThrough("<Keyboard>/escape")
      .OnComplete(Finish)
      .OnCancel(Finish)
      .Start();
  }

  void Finish(InputActionRebindingExtensions.RebindingOperation op)
  {
    op.Dispose();
    action.Enable();
    if (IsDuplicate()) action.RemoveBindingOverride(index);
    GameSettings.SaveBindings();
    active = false;
    endFrame = Time.frameCount;
    Refresh();
  }

  bool IsDuplicate()
  {
    string path = action.bindings[index].effectivePath;
    foreach (var other in InputSystem.actions)
      if (other != action)
        foreach (var b in other.bindings)
          if (b.effectivePath == path) return true;
    return false;
  }
}