using UnityEngine;

public class BittenSheepTracker : MonoBehaviour
{
  [SerializeField] private DayNightCycle dayNightCycle;
  [SerializeField] private LaneLayout laneLayout;
  [SerializeField] private SheepBreeder breeder;
  [SerializeField] private GameObject zombieSheepPrefab;
  [SerializeField] private GameObject gameOverScreen;

  public int ZombieSheepCount { get; private set; }
  public int LostThisNight { get; private set; }
  public void ResetLostThisNight() => LostThisNight = 0;
  public void RestoreZombieSheep(int count) => ZombieSheepCount = count;

  void OnDestroy()
  {
    if (dayNightCycle != null) dayNightCycle.PhaseChanged -= OnPhaseChanged;
  }

  void Start()
  {
    if (dayNightCycle == null)
    {
      dayNightCycle = FindFirstObjectByType<DayNightCycle>();
    }
    if (laneLayout == null)
    {
      laneLayout = FindFirstObjectByType<LaneLayout>();
    }
    if (breeder == null)
    {
      breeder = FindFirstObjectByType<SheepBreeder>();
    }
    dayNightCycle.PhaseChanged += OnPhaseChanged;
  }
  public void RegisterBittenSheep()
  {
    ZombieSheepCount++;
    RegisterLostSheep();
  }

  // Blown-up sheep are gone for good: no zombie sheep comes back from them.
  public void RegisterExplodedSheep() => RegisterLostSheep();

  private void RegisterLostSheep()
  {
    LostThisNight++;
    breeder.UpdateSheepList();
    if (breeder.sheep.Count == 0)
    {
      Time.timeScale = 0f;
      for (Transform t = gameOverScreen.transform; t != null; t = t.parent)
        t.gameObject.SetActive(true);
    }
  }

  private void OnPhaseChanged(DayPhase phase)
  {
    if (phase == DayPhase.Day)
    {
      foreach (GrabbableSheep sheep in FindObjectsByType<GrabbableSheep>(FindObjectsSortMode.None))
      {
        if (sheep.IsBitten && !sheep.IsCarried)
        {
          ZombieSheepCount--;
          Destroy(sheep.gameObject);
        }
      }
      return;
    }

    for (int i = 0; i < ZombieSheepCount; i++)
    {
      Vector3 position = laneLayout.GetSpawnPosition(Random.Range(0, laneLayout.Lanes));
      position.x -= Random.Range(0f, 2f);
      Instantiate(zombieSheepPrefab, position, Quaternion.identity);
    }
    ZombieSheepCount = 0;
  }
}