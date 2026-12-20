using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class MainMenu : MonoBehaviour
{
  [SerializeField] GameObject continueButton;
  [SerializeField] GameObject newGameButton;
  [SerializeField] GameObject optionsButton;
  [SerializeField] GameObject exitButton;

  void Start()
  {
    continueButton.GetComponent<Button>().interactable = SaveSystem.HasSave();
  }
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
    SaveSystem.DeleteSave();
    RecipeBook.Clear();
    SaveSystem.LoadOnNextScene = false;
    Time.timeScale = 1f;
    SceneManager.LoadScene("Farm");
  }

  public void onContinueClicked()
  {
    SaveSystem.LoadOnNextScene = true;
    Time.timeScale = 1f;
    SceneManager.LoadScene("Farm");
  }
}