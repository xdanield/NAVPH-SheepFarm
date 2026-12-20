using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[DefaultExecutionOrder(100)]
public class SaveManager : MonoBehaviour
{
  private DayNightCycle cycle;
  [SerializeField] private List<ItemData> allItems = new List<ItemData>();
  [SerializeField] private List<Recipe> allRecipes = new List<Recipe>();

  void Start()
  {
    cycle = FindFirstObjectByType<DayNightCycle>();
    Letter.ReadDays.Clear();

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
    if (phase == DayPhase.Day) StartCoroutine(SaveLater());
  }

  IEnumerator SaveLater()
  {
    yield return new WaitForSeconds(1f);
    SaveGame();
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

    foreach (Removable defense in FindObjectsByType<Removable>(FindObjectsSortMode.None))
    {
      if (defense.Item == null) continue;

      DefenseSave saved = new DefenseSave();
      saved.item = defense.Item.name;
      saved.position = defense.transform.position;

      Health health = defense.GetComponent<Health>();
      saved.health = health != null ? health.CurrentHealth : -1;
      saved.sprung = defense.TryGetComponent(out ZombieTrap trap) && trap.IsSprung;

      data.defenses.Add(saved);
    }

    foreach (GameObject fence in GameObject.FindGameObjectsWithTag("PenFence"))
    {
      Health health = fence.GetComponent<Health>();
      if (health == null) continue;

      FenceSave saved = new FenceSave();
      saved.position = fence.transform.position;
      saved.health = health.CurrentHealth;
      data.fences.Add(saved);
    }
    CookingStation cookingStation = FindFirstObjectByType<CookingStation>();
    data.cookingStationInput = SaveSlots(cookingStation.InputContainer);
    data.cookingStationOutput = SaveSlots(cookingStation.OutputContainer);

    data.electricPen = ElectricFence.PenIsPowered;

    foreach (Gatherable g in FindObjectsByType<Gatherable>(FindObjectsSortMode.None))
      if (g.IsDepleted) data.gathered.Add(new GatheredSave { position = g.transform.position, days = g.DaysDepleted });

    data.readLetters = new List<int>(Letter.ReadDays);
    data.knownRecipes = new List<string>(RecipeBook.KnownNames);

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
    BuildMode buildMode = FindFirstObjectByType<BuildMode>();

    foreach (Removable defense in FindObjectsByType<Removable>(FindObjectsSortMode.None))
      buildMode.RemoveDefense(defense.gameObject);

    foreach (DefenseSave saved in data.defenses)
    {
      DefenseItem item = allItems.Find(x => x.name == saved.item) as DefenseItem;
      if (item == null) continue;

      GameObject obj = buildMode.RestoreDefense(item, saved.position);
      Health health = obj.GetComponent<Health>();
      if (health != null && saved.health > 0) health.SetCurrent(saved.health);
      if (saved.sprung && obj.TryGetComponent(out ZombieTrap trap)) trap.SetSprung(true);
    }

    if (data.fences.Count > 0)
    {
      foreach (GameObject fence in GameObject.FindGameObjectsWithTag("PenFence"))
      {
        Health health = fence.GetComponent<Health>();
        if (health == null) continue;

        FenceSave saved = data.fences.Find(p => Vector2.Distance(p.position, fence.transform.position) < 0.05f);
        if (saved == null) Destroy(fence);
        else health.SetCurrent(saved.health);
        HealthBar healthBar = fence.GetComponentInChildren<HealthBar>();
        if (healthBar != null) healthBar.UpdateBar(health.CurrentHealth);
      }
    }

    CookingStation cookingStation = FindFirstObjectByType<CookingStation>();
    LoadSlots(cookingStation.InputContainer, data.cookingStationInput);
    LoadSlots(cookingStation.OutputContainer, data.cookingStationOutput);

    if (data.electricPen) ElectricFence.PowerPen();

    Gatherable[] gatherables = FindObjectsByType<Gatherable>(FindObjectsSortMode.None);
    foreach (GatheredSave saved in data.gathered)
    {
      Gatherable match = System.Array.Find(gatherables, g => !g.IsDepleted && Vector2.Distance(g.transform.position, saved.position) < 0.05f);
      if (match != null) match.RestoreDepleted(saved.days);
    }

    RecipeBook.Restore(data.knownRecipes, allRecipes);

    Letter.ReadDays.AddRange(data.readLetters);
    foreach (Letter letter in FindObjectsByType<Letter>(FindObjectsSortMode.None))
      if (Letter.ReadDays.Contains(letter.VisibleOnDay)) Destroy(letter.gameObject);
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