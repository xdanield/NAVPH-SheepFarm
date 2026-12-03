using UnityEngine;

[DefaultExecutionOrder(100)]
public class SaveManager : MonoBehaviour
{
  private DayNightCycle cycle;

  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();

    if (SaveSystem.LoadOnNextScene && SaveSystem.HasSave())
      LoadGame();
    else
      SaveGame();

    SaveSystem.LoadOnNextScene = false;
    cycle.PhaseChanged += OnPhaseChanged;
  }

  void OnDestroy()
  {
    if (cycle != null) cycle.PhaseChanged -= OnPhaseChanged;
  }

  void OnPhaseChanged(DayPhase phase)
  {
    if (phase == DayPhase.Day) SaveGame();
  }

  void SaveGame()
  {
    GameObject player = GameObject.FindWithTag("Player");
    Health playerHealth = player.GetComponent<Health>();
    GameObject[] sheep = GameObject.FindGameObjectsWithTag("Sheep");

    if (playerHealth.IsDead || sheep.Length == 0) return;

    SaveData data = new SaveData();
    data.day = cycle.DayNumber;
    data.playerPosition = player.transform.position;
    data.playerHealth = playerHealth.CurrentHealth;

    foreach (GameObject s in sheep)
      data.sheepPositions.Add(s.transform.position);

    data.zombieSheep = FindFirstObjectByType<BittenSheepTracker>().ZombieSheepCount;

    SaveSystem.Save(data);
  }

  void LoadGame()
  {
    SaveData data = SaveSystem.Load();
    if (data == null) return;

    cycle.RestoreMorning(data.day);

    GameObject player = GameObject.FindWithTag("Player");
    player.transform.position = data.playerPosition;
    Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
    if (rb != null) rb.position = data.playerPosition;
    player.GetComponent<Health>().SetCurrent(data.playerHealth);
    Location.At(data.playerPosition)?.Enter();

    foreach (GameObject s in GameObject.FindGameObjectsWithTag("Sheep"))
    {
      s.tag = "Untagged";
      Destroy(s);
    }

    SheepBreeder breeder = FindFirstObjectByType<SheepBreeder>();
    foreach (Vector2 pos in data.sheepPositions)
      Instantiate(breeder.SheepPrefab, pos, Quaternion.identity);
    breeder.UpdateSheepList();

    FindFirstObjectByType<BittenSheepTracker>().RestoreZombieSheep(data.zombieSheep);
  }
}