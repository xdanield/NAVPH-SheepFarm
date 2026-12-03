using System.IO;
using UnityEngine;

public static class SaveSystem
{
  public static bool LoadOnNextScene;
  private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

  public static bool HasSave()
  {
    return File.Exists(FilePath);
  }
  
  public static void Save(SaveData data)
  {
    string json = JsonUtility.ToJson(data, true);
    File.WriteAllText(FilePath, json);
    Debug.Log("Game saved to " + FilePath);
  }

  public static SaveData Load()
  {
    if (!HasSave()) return null;
    string json = File.ReadAllText(FilePath);
    return JsonUtility.FromJson<SaveData>(json);
  }

  public static void DeleteSave()
  {
    if (HasSave()) File.Delete(FilePath);
  }
}