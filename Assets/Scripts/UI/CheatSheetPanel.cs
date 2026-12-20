using UnityEngine;
using UnityEngine.InputSystem;

public class CheatSheetPanel : MonoBehaviour
{
  void Update()
  {
    if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
  }

  public void Close()
  {
    gameObject.SetActive(false);
  }
}
