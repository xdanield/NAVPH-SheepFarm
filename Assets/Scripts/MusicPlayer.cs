using UnityEngine;
using System.Collections.Generic;
using System.Collections;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
  [SerializeField] private List<AudioClip> dayTracks;
  [SerializeField] private List<AudioClip> nightTracks;
  [SerializeField] private float fadeDuration = 2f;
  private DayNightCycle cycle;
  private AudioSource audioSource;
  private List<AudioClip> currentTrackList;
  private float volume;
  private float fadeLevel = 1f;
  private Coroutine fade;

  void Start()
  {
    audioSource = GetComponent<AudioSource>();
    volume = audioSource.volume;

    foreach (AudioClip clip in dayTracks) clip.LoadAudioData();
    foreach (AudioClip clip in nightTracks) clip.LoadAudioData();

    cycle = FindFirstObjectByType<DayNightCycle>();
    cycle.PhaseChanged += OnPhaseChanged;

    PlayMusic(TracksFor(cycle.Phase));
  }

  private List<AudioClip> TracksFor(DayPhase phase)
  {
    return phase == DayPhase.Day ? dayTracks : nightTracks;
  }

  private void OnPhaseChanged(DayPhase phase)
  {
    var tracks = TracksFor(phase);
    if (tracks.Count == 0 || tracks == currentTrackList) return;

    currentTrackList = tracks;
    if (fade != null) StopCoroutine(fade);
    fade = StartCoroutine(SwitchTracks());
  }

  IEnumerator FadeOut()
  {
    float startLevel = fadeLevel;
    float duration = fadeDuration * startLevel;
    for (float t = 0; t < duration; t += Time.deltaTime)
    {
      fadeLevel = Mathf.Lerp(startLevel, 0, t / duration);
      yield return null;
    }
    fadeLevel = 0;
  }

  IEnumerator SwitchTracks()
  {
    yield return FadeOut();

    audioSource.Stop();
    audioSource.clip = currentTrackList[Random.Range(0, currentTrackList.Count)];
    audioSource.Play();

    for (float t = 0; t < fadeDuration; t += Time.deltaTime)
    {
      fadeLevel = Mathf.Lerp(0, 1, t / fadeDuration);
      yield return null;
    }

    fadeLevel = 1;
    fade = null;
  }

  private void PlayMusic(List<AudioClip> tracks)
  {
    if (tracks.Count == 0 || tracks == currentTrackList) return;

    currentTrackList = tracks;
    ApplyVolume();
    audioSource.Stop();
    audioSource.clip = tracks[Random.Range(0, tracks.Count)];
    audioSource.Play();
  }

  private void ApplyVolume()
  {
    audioSource.volume = volume * fadeLevel * GameSettings.MusicVolume;
  }

  void Update()
  {
    ApplyVolume();

    if (cycle.Phase == DayPhase.Day && cycle.TimeLeft <= fadeDuration && fade == null && nightTracks.Count > 0)
    {
      fade = StartCoroutine(FadeOut());
    }

    if (audioSource.isPlaying || PauseMenu.IsOpen || MorningSummaryUI.IsOpen || fade != null) return;
    if (currentTrackList == null || currentTrackList.Count == 0) return;

    int currentIndex = currentTrackList.IndexOf(audioSource.clip);
    int nextIndex = (currentIndex + 1) % currentTrackList.Count;
    audioSource.clip = currentTrackList[nextIndex];
    audioSource.Play();
  }

  void OnDestroy()
  {
    if (cycle != null) cycle.PhaseChanged -= OnPhaseChanged;
  }
}
