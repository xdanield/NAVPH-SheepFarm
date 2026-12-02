using UnityEngine;
using UnityEngine.SceneManagement;


public class MainMenu : MonoBehaviour
{
  [SerializeField] GameObject continueButton;
  [SerializeField] GameObject newGameButton;
  [SerializeField] GameObject optionsButton;
  [SerializeField] GameObject exitButton;

  public void onExitClicked()
  {
#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();    
#endif
  }

  public void onNewGameClicked()
  {
    SceneManager.LoadScene("Farm");
  }

  public void onContinueClicked()
  {
    SceneManager.LoadScene("Farm");
  }  
}