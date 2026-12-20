using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class SheepBreeder : MonoBehaviour
{
  [SerializeField] private DayNightCycle dayNightCycle;
  [SerializeField] private GameObject sheepPrefab;

  [SerializeField] private float breedingChance = 0.6f;
  [Tooltip("Love Potion: extra chance for a pair where at least one sheep is in love.")]
  [SerializeField] private float loveBonus = 0.3f;
  [SerializeField] private float maxChance = 0.9f;
  [SerializeField] private float lambSpawnRadius = 1f;
  [SerializeField] private string sheepTag = "Sheep";

  [SerializeField] private int startingSheep = 10;
  [SerializeField] private Transform pen;
  [SerializeField] private float spawnMargin = 1.5f;

  public List<Transform> sheep = new List<Transform>();
  private int lastBreedingDay = -1;
  private bool gameWon;
  private bool cutsceneStarted;
  public int BornThisNight { get; private set; }
  public GameObject SheepPrefab => sheepPrefab;

  void Start()
  {
    if (dayNightCycle == null)
    {
      dayNightCycle = FindFirstObjectByType<DayNightCycle>();
    }

    dayNightCycle.PhaseChanged += OnPhaseChanged;
    SpawnStartingFlock();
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
    BornThisNight = 0;
    int sheepCount = sheep.Count;

    if (sheepCount < 2)
    {
      return;
    }

    int pairCount = sheepCount / 2;
    List<Transform> parents = OrderForPairs();

    for (int i = 0; i < pairCount; i++)
    {
      bool inLove = IsInLove(parents[i * 2]) || IsInLove(parents[i * 2 + 1]);
      float chance = inLove ? Mathf.Min(breedingChance + loveBonus, maxChance) : breedingChance;

      if (Random.value < chance)
      {
        Vector3 parent1Pos = parents[i * 2].position;
        Vector3 parent2Pos = parents[i * 2 + 1].position;
        Vector3 lambSpawnPos = (parent1Pos + parent2Pos) / 2f + (Vector3)(Random.insideUnitCircle * lambSpawnRadius);

        Instantiate(sheepPrefab, lambSpawnPos, Quaternion.identity);
        BornThisNight++;
      }
    }

    // Love Potion only lasts for one morning, whether a lamb came or not.
    foreach (Transform s in parents)
    {
      SheepBuffs buffs = s.GetComponent<SheepBuffs>();
      if (buffs != null) buffs.Clear(SheepBuff.Love);
    }

    UpdateSheepList();

    if (sheep.Count >= 100) StartVictory();
  }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
  void Update()
  {
    if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
    {
      UpdateSheepList();
      StartVictory();
    }
  }
#endif

  private void StartVictory()
  {
    if (gameWon || cutsceneStarted) return;

    cutsceneStarted = true;
    VictoryCutscene cutscene = FindFirstObjectByType<VictoryCutscene>();
    if (cutscene != null) cutscene.Play(sheep, ShowWin);
    else ShowWin();
  }

  private void ShowWin()
  {
    gameWon = true;
    Time.timeScale = 0f;
  }

  private static bool IsInLove(Transform s)
  {
    SheepBuffs buffs = s.GetComponent<SheepBuffs>();
    return buffs != null && buffs.Has(SheepBuff.Love);
  }

  // Each sheep in love gets a partner without love first, so two potions boost two pairs instead of one.
  private List<Transform> OrderForPairs()
  {
    List<Transform> loved = new List<Transform>();
    List<Transform> others = new List<Transform>();
    foreach (Transform s in sheep)
    {
      (IsInLove(s) ? loved : others).Add(s);
    }

    List<Transform> ordered = new List<Transform>();
    int next = 0;
    foreach (Transform s in loved)
    {
      ordered.Add(s);
      if (next < others.Count) ordered.Add(others[next++]);
    }
    for (; next < others.Count; next++)
    {
      ordered.Add(others[next]);
    }
    return ordered;
  }

  public void UpdateSheepList()
  {
    sheep.Clear();
    GameObject[] sheepGameObjects = GameObject.FindGameObjectsWithTag(sheepTag);

    foreach (GameObject sheepGO in sheepGameObjects)
    {
      sheep.Add(sheepGO.transform);
    }
  }

  private Bounds GetPenInterior()
  {
    Collider2D[] parts = pen.GetComponentsInChildren<Collider2D>();
    Bounds b = parts[0].bounds;
    foreach (Collider2D c in parts) b.Encapsulate(c.bounds);
    b.Expand(-2f * spawnMargin);
    return b;
  }

  private void SpawnStartingFlock()
  {
    Bounds b = GetPenInterior();
    for (int i = 0; i < startingSheep; i++)
    {
      Vector3 pos = new Vector3(
          Random.Range(b.min.x, b.max.x),
          Random.Range(b.min.y, b.max.y),
          0f);
      Instantiate(sheepPrefab, pos, Quaternion.identity);
    }
  }
}
