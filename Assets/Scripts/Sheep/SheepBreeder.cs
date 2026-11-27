using UnityEngine;
using System.Collections.Generic;

public class SheepBreeder : MonoBehaviour
{
  [SerializeField] private DayNightCycle dayNightCycle;
  [SerializeField] private GameObject sheepPrefab;

  [SerializeField] private float breedingChance = 0.6f;
  [SerializeField] private float lambSpawnRadius = 1f;
  [SerializeField] private string sheepTag = "Sheep";

  private List<Transform> sheep = new List<Transform>();
  private int lastBreedingDay = -1;

  void Start()
  {
    if (dayNightCycle == null)
    {
      dayNightCycle = FindFirstObjectByType<DayNightCycle>();
    }

    dayNightCycle.PhaseChanged += OnPhaseChanged;
    UpdateSheepList();
  }

  void OnDestroy()
  {
    if (dayNightCycle != null)
    {
      dayNightCycle.PhaseChanged -= OnPhaseChanged;
    }
  }

  private void OnPhaseChanged(DayPhase phase)
  {
    if (phase == DayPhase.Day && dayNightCycle.DayNumber != lastBreedingDay)
    {
      lastBreedingDay = dayNightCycle.DayNumber;
      Breed();
    }
  }

  private void Breed()
  {
    UpdateSheepList();
    int sheepCount = sheep.Count;

    if (sheepCount < 2)
    {
      return;
    }

    int pairCount = sheepCount / 2;

    for (int i = 0; i < pairCount; i++)
    {
      if (Random.value < breedingChance)
      {
        Vector3 parent1Pos = sheep[i * 2].position;
        Vector3 parent2Pos = sheep[i * 2 + 1].position;
        Vector3 lambSpawnPos = (parent1Pos + parent2Pos) / 2f + (Vector3)(Random.insideUnitCircle * lambSpawnRadius);

        Instantiate(sheepPrefab, lambSpawnPos, Quaternion.identity);
      }
    }
  }

  private void UpdateSheepList()
  {
    sheep.Clear();
    GameObject[] sheepGameObjects = GameObject.FindGameObjectsWithTag(sheepTag);

    foreach (GameObject sheepGO in sheepGameObjects)
    {
      sheep.Add(sheepGO.transform);
    }
  }

  void OnGUI()
  {
    GUI.Label(new Rect(10, 50, 200, 20), "Sheep: " + sheep.Count);
  }
}
