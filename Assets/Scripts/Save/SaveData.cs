using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
  public int day;

  public Vector2 playerPosition;
  public int playerHealth;

  public List<Vector2> sheepPositions = new List<Vector2>();
  public int zombieSheep;
  public List<SlotSave> inventory = new List<SlotSave>();
  public List<SlotSave> chest = new List<SlotSave>();
  public List<DefenseSave> defenses = new List<DefenseSave>();
  public List<FenceSave> fences = new List<FenceSave>();
  public List<SlotSave> cookingStationInput = new List<SlotSave>();
  public List<SlotSave> cookingStationOutput = new List<SlotSave>();
  public bool electricPen;
  public List<GatheredSave> gathered = new List<GatheredSave>();
  public List<int> readLetters = new List<int>();
  public List<string> knownRecipes = new List<string>();
}

[Serializable]
public class SlotSave
{
  public int slot;
  public string item;
  public int count;
}

[Serializable]
public class DefenseSave
{
  public string item;
  public int health;
  public Vector2 position;
  public bool sprung;
}

[Serializable]
public class GatheredSave
{
  public Vector2 position;
  public int days;
}

[Serializable]
public class FenceSave
{
  public Vector2 position;
  public int health;
}