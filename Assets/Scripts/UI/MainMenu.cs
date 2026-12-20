using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class MainMenu : MonoBehaviour
{
  [SerializeField] GameObject continueButton;
  [SerializeField] GameObject newGameButton;
  [SerializeField] GameObject optionsButton;
  [SerializeField] GameObject exitButton;

  [Header("Audio")]
  [SerializeField] AudioSource bleatSource;
  [SerializeField] AudioClip[] bleatClips;
  [SerializeField] float minBleatPause = 3f;
  [SerializeField] float maxBleatPause = 8f;
  [SerializeField] AudioClip musicClip;
  [SerializeField] float musicVolume = 0.2f;

  AudioSource musicSource;

  void Start()
  {
    continueButton.GetComponent<Button>().interactable = SaveSystem.HasSave();

    if (musicClip != null)
    {
      musicSource = gameObject.AddComponent<AudioSource>();
      musicSource.clip = musicClip;
      musicSource.loop = true;
      musicSource.volume = musicVolume * GameSettings.MusicVolume;
      musicSource.Play();
    }

    if (bleatSource != null && bleatClips.Length > 0) StartCoroutine(BleatLoop());
  }

  void Update()
  {
    if (musicSource != null) musicSource.volume = musicVolume * GameSettings.MusicVolume;
  }

  IEnumerator BleatLoop()
  {
    yield return new WaitForSeconds(Random.Range(minBleatPause, maxBleatPause));
    while (true)
    {
      var clip = bleatClips[Random.Range(0, bleatClips.Length)];
      bleatSource.pitch = Random.Range(0.9f, 1.1f);
      bleatSource.PlayOneShot(clip);
      yield return new WaitForSeconds(clip.length + Random.Range(minBleatPause, maxBleatPause));
    }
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