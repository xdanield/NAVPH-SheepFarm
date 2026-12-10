using UnityEngine;
using System.Collections.Generic;

public class MusicPlayer : MonoBehaviour
{
  [SerializeField] private List<AudioClip> dayTracks;
  [SerializeField] private List<AudioClip> nightTracks;
  private DayNightCycle cycle;
  private AudioSource audioSource;
  private List<AudioClip> currentTrackList;

  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    cycle.PhaseChanged += OnPhaseChanged;
    audioSource = GetComponent<AudioSource>();
    if (cycle.Phase == DayPhase.Day)
    {
      PlayMusic(dayTracks);
    }
    else
    {
      PlayMusic(nightTracks);
    }
  }

  private void OnPhaseChanged(DayPhase phase)
  {
    if (phase == DayPhase.Day)
    {
      PlayMusic(dayTracks);
    }
    else
    {
      PlayMusic(nightTracks);
    }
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
    if (audioSource.isPlaying || PauseMenu.IsOpen) return;
    if (currentTrackList == null) return;
    if (currentTrackList.Count == 0) return;
    var currentIndex = currentTrackList.IndexOf(audioSource.clip);
    int nextIndex = (currentIndex + 1) % currentTrackList.Count;
    audioSource.clip = currentTrackList[nextIndex];
    audioSource.Play();
  }

  void OnDestroy()
  {
    if (cycle != null) cycle.PhaseChanged -= OnPhaseChanged;
  }

}