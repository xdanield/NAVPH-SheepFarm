using UnityEngine;

public class BittenSheepTracker : MonoBehaviour
{
  [SerializeField] private DayNightCycle dayNightCycle;
  [SerializeField] private LaneLayout laneLayout;
  [SerializeField] private SheepBreeder breeder;
  [SerializeField] private GameObject zombieSheepPrefab;

  public int ZombieSheepCount { get; private set; }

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
    breeder.UpdateSheepList();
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
  }
}