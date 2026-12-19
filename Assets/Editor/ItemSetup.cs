using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Baa-ricade > Nastavit itemy
/// Creates all items, recipes and gatherable prefabs, adds Chest / CraftingStation / CookingStation
/// to the farm prefabs and PlayerBuffs / PlayerItemUser to the player. Safe to run repeatedly;
/// existing assets and Inspector tweaks are kept.
/// </summary>
public static class ItemSetup
{
    const string RecipeDir = "Assets/Items/Recipes";
    const string EnvironmentDir = "Assets/Prefabs/Environment";
    const string PlayerPrefab = "Assets/Prefabs/Player.prefab";

    class RecipeDef
    {
        public string Name;
        public RecipeStation Station;
        public (string item, int count)[] Ingredients;
        public string Result;
        public int Count = 1;
    }

    static readonly RecipeDef[] Recipes =
    {
        new RecipeDef { Name = "Craft_Fence", Station = RecipeStation.CraftingTable, Ingredients = new[] { ("wood", 2) }, Result = "fence" },
        new RecipeDef { Name = "Craft_Spikes", Station = RecipeStation.CraftingTable, Ingredients = new[] { ("wood", 2), ("stone", 1) }, Result = "spikes" },
        new RecipeDef { Name = "Craft_ZombieTrap", Station = RecipeStation.CraftingTable, Ingredients = new[] { ("scrap", 2), ("wood", 3), ("fiber", 1) }, Result = "zombie_trap" },
        new RecipeDef { Name = "Craft_ElectricKit", Station = RecipeStation.CraftingTable, Ingredients = new[] { ("scrap", 12), ("gunpowder", 4), ("fiber", 10), ("wood", 20) }, Result = "electric_kit" },
        new RecipeDef { Name = "Cook_LovePotion", Station = RecipeStation.CookingPot, Ingredients = new[] { ("berries", 1), ("herbs", 1) }, Result = "love_potion", Count = 2 },
        new RecipeDef { Name = "Cook_ThickStew", Station = RecipeStation.CookingPot, Ingredients = new[] { ("mushroom", 1), ("herbs", 1) }, Result = "thick_stew", Count = 3 },
        new RecipeDef { Name = "Cook_ExplosiveTreat", Station = RecipeStation.CookingPot, Ingredients = new[] { ("gunpowder", 1), ("berries", 1) }, Result = "explosive_treat" },
        new RecipeDef { Name = "Cook_TriggerTreat", Station = RecipeStation.CookingPot, Ingredients = new[] { ("gunpowder", 1), ("mushroom", 1) }, Result = "trigger_treat" },
        new RecipeDef { Name = "Cook_SwiftTonic", Station = RecipeStation.CookingPot, Ingredients = new[] { ("berries", 1), ("mushroom", 1) }, Result = "swift_tonic", Count = 2 },
        new RecipeDef { Name = "Cook_BerryJam", Station = RecipeStation.CookingPot, Ingredients = new[] { ("berries", 1), ("berries", 1) }, Result = "berry_jam" },
    };

    [MenuItem("Baa-ricade/Nastavit itemy")]
    public static void Setup()
    {
        PlaceholderMapBuilder.SetupGathering();
        var items = InventorySetup.EnsureItems();
        var recipes = EnsureRecipes(items);

        EditPrefab($"{EnvironmentDir}/Chest.prefab", root => GetOrAdd<Chest>(root));
        EditPrefab($"{EnvironmentDir}/CraftingTable.prefab", root =>
        {
            var so = new SerializedObject(GetOrAdd<CraftingStation>(root));
            FillRecipes(so.FindProperty("recipes"), recipes.Where(r => r.Station == RecipeStation.CraftingTable));
            so.ApplyModifiedPropertiesWithoutUndo();
        });
        EditPrefab($"{EnvironmentDir}/CookingPot.prefab", root =>
        {
            var so = new SerializedObject(GetOrAdd<CookingStation>(root));
            FillRecipes(so.FindProperty("recipes"), recipes.Where(r => r.Station == RecipeStation.CookingPot));
            var mush = so.FindProperty("mush");
            if (mush.FindPropertyRelative("item").objectReferenceValue == null)
            {
                mush.FindPropertyRelative("item").objectReferenceValue = items["mush"];
                mush.FindPropertyRelative("count").intValue = 1;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        });
        EditPrefab(PlayerPrefab, root =>
        {
            GetOrAdd<PlayerBuffs>(root);
            GetOrAdd<PlayerItemUser>(root);
        });
        EditPrefab("Assets/Prefabs/Sheep.prefab", root =>
        {
            GetOrAdd<SheepBuffs>(root);
            GetOrAdd<SheepFeeding>(root);
            GetOrAdd<ExplosiveSheep>(root);
            GetOrAdd<CoolSheep>(root);
        });

        AssetDatabase.SaveAssets();
        Debug.Log($"Itemy nastavene: {items.Count} predmetov, {recipes.Count} receptov, truhla / stol / hrniec / hrac. " +
                  "Nove zbieratelne veci (HerbPatch, PowderCrate) sa do The Wilds dostanu cez Baa-ricade > Vygenerovat Explore lokaciu.");
    }

    static List<Recipe> EnsureRecipes(Dictionary<string, ItemData> items)
    {
        EnsureFolder(RecipeDir);
        var result = new List<Recipe>();
        foreach (var def in Recipes)
        {
            string path = $"{RecipeDir}/{def.Name}.asset";
            var recipe = AssetDatabase.LoadAssetAtPath<Recipe>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<Recipe>();
                AssetDatabase.CreateAsset(recipe, path);

                var so = new SerializedObject(recipe);
                so.FindProperty("station").enumValueIndex = (int)def.Station;
                var list = so.FindProperty("ingredients");
                list.arraySize = def.Ingredients.Length;
                for (int i = 0; i < def.Ingredients.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("item").objectReferenceValue = items[def.Ingredients[i].item];
                    element.FindPropertyRelative("count").intValue = def.Ingredients[i].count;
                }
                var res = so.FindProperty("result");
                res.FindPropertyRelative("item").objectReferenceValue = items[def.Result];
                res.FindPropertyRelative("count").intValue = def.Count;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(recipe);
            }
            result.Add(recipe);
        }
        return result;
    }

    static void FillRecipes(SerializedProperty list, IEnumerable<Recipe> recipes)
    {
        var present = new HashSet<Object>();
        for (int i = 0; i < list.arraySize; i++) present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
        foreach (var recipe in recipes)
        {
            if (present.Contains(recipe)) continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = recipe;
        }
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"{path} not found, skipped.");
            return;
        }
        using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            edit(scope.prefabContentsRoot);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
