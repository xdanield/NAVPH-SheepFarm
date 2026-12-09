using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(100)]
public class SaveManager : MonoBehaviour
{
  private DayNightCycle cycle;
  [SerializeField] private List<ItemData> allItems = new List<ItemData>();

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

    Inventory inventory = FindFirstObjectByType<Inventory>();
    data.inventory = SaveSlots(inventory.Container);

    Chest chest = FindFirstObjectByType<Chest>();
    data.chest = SaveSlots(chest.Container);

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

    Inventory inventory = FindFirstObjectByType<Inventory>();
    LoadSlots(inventory.Container, data.inventory);

    Chest chest = FindFirstObjectByType<Chest>();
    LoadSlots(chest.Container, data.chest);
  }

  List<SlotSave> SaveSlots(ItemContainer container)
  {
    List<SlotSave> slots = new List<SlotSave>();
    for (int i = 0; i < container.Count; i++)
    {
      ItemStack stack = container.Get(i);
      if (stack.IsEmpty) continue;

      SlotSave slot = new SlotSave();
      slot.slot = i;
      slot.item = stack.item.name;
      slot.count = stack.count;
      slots.Add(slot);
    }
    return slots;
  }

  void LoadSlots(ItemContainer container, List<SlotSave> slots)
  {
    for (int i = 0; i < container.Count; i++)
      container.Set(i, ItemStack.Empty);

    foreach (SlotSave slot in slots)
    {
      ItemData item = allItems.Find(x => x.name == slot.item);
      if (item != null)
        container.Set(slot.slot, new ItemStack(item, slot.count));
    }
  }
}