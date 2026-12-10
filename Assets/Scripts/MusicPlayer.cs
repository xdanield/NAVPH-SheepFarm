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
  private Coroutine fade;

  void Start()
  {
    audioSource = GetComponent<AudioSource>();
    volume = audioSource.volume;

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
    float startVolume = audioSource.volume;
    float duration = fadeDuration * startVolume / volume;
    for (float t = 0; t < duration; t += Time.deltaTime)
    {
      audioSource.volume = Mathf.Lerp(startVolume, 0, t / duration);
      yield return null;
    }
    audioSource.volume = 0;
  }

  IEnumerator SwitchTracks()
  {
    yield return FadeOut();

    audioSource.Stop();
    audioSource.clip = currentTrackList[Random.Range(0, currentTrackList.Count)];
    audioSource.Play();

    for (float t = 0; t < fadeDuration; t += Time.deltaTime)
    {
      audioSource.volume = Mathf.Lerp(0, volume, t / fadeDuration);
      yield return null;
    }

    audioSource.volume = volume;
    fade = null;
  }

  private void PlayMusic(List<AudioClip> tracks)
  {
    if (tracks.Count == 0 || tracks == currentTrackList) return;

    currentTrackList = tracks;
    audioSource.Stop();
    audioSource.clip = tracks[Random.Range(0, tracks.Count)];
    audioSource.Play();
  }

  void Update()
  {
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
