using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Baa-ricade > Nastavit inventar
///     1. Vytvori placeholder predmety (Assets/Items) a ich ikonky (Assets/Art/Placeholder/Items).
///        Existujuce subory neprepisuje, takze vlastne ikonky a upravy predmetov ostanu.
///     2. Na Player prefab prida Inventory + InventoryUI a ak je inventar prazdny,
///        da hracovi par testovacich predmetov na start.
/// Da sa spustit viackrat.
/// </summary>
public static class InventorySetup
{
    const string IconDir = "Assets/Art/Placeholder/Items";
    const string ItemDir = "Assets/Items";
    const string PlayerPrefab = "Assets/Prefabs/Player.prefab";
    const int IconSize = 16;

    class ItemDef
    {
        public string File, Name, Description;
        public int MaxStack, StartCount;
        public Action<Icon> Paint;
        public Type Type = typeof(ItemData);
        public ItemCategory Category;
        public Action<SerializedObject> Extra;
    }

    static readonly ItemDef[] Items =
    {
        new ItemDef { File = "wood", Name = "Wood", Description = "For fences, spikes and traps", MaxStack = 99, StartCount = 12, Paint = Icon.Wood },
        new ItemDef { File = "stone", Name = "Stone", Description = "For spikes", MaxStack = 99, StartCount = 6, Paint = Icon.Stone },
        new ItemDef { File = "fiber", Name = "Fiber", Description = "For crafting", MaxStack = 99, StartCount = 4, Paint = Icon.Fiber },
        new ItemDef { File = "berries", Name = "Berries", Description = "For cooking", MaxStack = 20, StartCount = 3, Paint = Icon.Berries, Category = ItemCategory.Ingredient },
        new ItemDef { File = "mushroom", Name = "Mushroom", Description = "For cooking", MaxStack = 20, StartCount = 0, Paint = Icon.Mushroom, Category = ItemCategory.Ingredient },
        new ItemDef { File = "scrap", Name = "Scrap Metal", Description = "For crafting", MaxStack = 50, StartCount = 0, Paint = Icon.Scrap },
        new ItemDef { File = "herbs", Name = "Herbs", Description = "For cooking", MaxStack = 20, Paint = Icon.Herbs, Category = ItemCategory.Ingredient },
        new ItemDef { File = "gunpowder", Name = "Gunpowder", Description = "For cooking", MaxStack = 20, Paint = Icon.Gunpowder, Category = ItemCategory.Ingredient },
        new ItemDef { File = "fence", Name = "Fence", Description = "Blocks zombies", MaxStack = 10, Paint = Icon.Fence,
                      Type = typeof(DefenseItem), Category = ItemCategory.Defense, Extra = so => SetPrefab(so, "Fence") },
        new ItemDef { File = "spikes", Name = "Spikes", Description = "Hurts zombies that walk over it", MaxStack = 10, Paint = Icon.Spikes,
                      Type = typeof(DefenseItem), Category = ItemCategory.Defense, Extra = so => SetPrefab(so, "Spikes") },
        new ItemDef { File = "zombie_trap", Name = "Zombie Trap", Description = "Catches one zombie, then needs a reset", MaxStack = 10, Paint = Icon.ZombieTrap,
                      Type = typeof(DefenseItem), Category = ItemCategory.Defense, Extra = so => SetPrefab(so, "ZombieTrap") },
        new ItemDef { File = "love_potion", Name = "Love Potion", Description = "+30% chance of a lamb in the morning", MaxStack = 5, Paint = Icon.LovePotion,
                      Type = typeof(SheepFoodItem), Category = ItemCategory.SheepFood, Extra = so => SetBuff(so, SheepBuff.Love) },
        new ItemDef { File = "thick_stew", Name = "Thick Stew", Description = "Takes 3 zombies to steal the sheep for one night", MaxStack = 5, Paint = Icon.ThickStew,
                      Type = typeof(SheepFoodItem), Category = ItemCategory.SheepFood, Extra = so => SetBuff(so, SheepBuff.Sturdy) },
        new ItemDef { File = "explosive_treat", Name = "Explosive Treat", Description = "Sheep runs at zombies and explodes", MaxStack = 5, Paint = Icon.ExplosiveTreat,
                      Type = typeof(SheepFoodItem), Category = ItemCategory.SheepFood, Extra = so => SetBuff(so, SheepBuff.Explosive) },
        new ItemDef { File = "trigger_treat", Name = "Trigger Treat", Description = "Sheep shoots zombies for one night", MaxStack = 5, Paint = Icon.TriggerTreat,
                      Type = typeof(SheepFoodItem), Category = ItemCategory.SheepFood, Extra = so => SetBuff(so, SheepBuff.Cool) },
        new ItemDef { File = "mush", Name = "Mush", Description = "Well, that did not work", MaxStack = 5, Paint = Icon.Mush,
                      Type = typeof(SheepFoodItem), Category = ItemCategory.SheepFood, Extra = so => SetBuff(so, SheepBuff.None) },
        new ItemDef { File = "swift_tonic", Name = "Swift Tonic", Description = "You run faster for a while.", MaxStack = 5, Paint = Icon.SwiftTonic,
                      Type = typeof(SwiftTonicItem), Category = ItemCategory.Potion, Extra = so => so.FindProperty("useMessage").stringValue = "Swift!" },
        new ItemDef { File = "berry_jam", Name = "Berry Jam", Description = "Heals 1 heart", MaxStack = 5, Paint = Icon.BerryJam,
                      Type = typeof(HealingItem), Category = ItemCategory.Food },
        new ItemDef { File = "electric_kit", Name = "Electric Kit", Description = "Shocks zombies that hit the pen", MaxStack = 1, Paint = Icon.ElectricKit,
                      Type = typeof(ElectricKitItem), Category = ItemCategory.Defense },
    };

    static void SetPrefab(SerializedObject so, string prefab)
    {
        var prop = so.FindProperty("buildPrefab");
        if (prop.objectReferenceValue == null)
            prop.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Environment/{prefab}.prefab");
    }

    static void SetBuff(SerializedObject so, SheepBuff buff) => so.FindProperty("buff").enumValueIndex = (int)buff;

    [MenuItem("Baa-ricade/Nastavit inventar")]
    public static void Setup()
    {
        var items = EnsureItems();
        SetupPlayer(Items.Select(d => items[d.File]).ToArray());
        Debug.Log($"Inventar nastaveny: {Items.Length} predmetov v {ItemDir}, Inventory + InventoryUI na {PlayerPrefab}.");
    }

    /// <summary>Vytvori chybajuce predmety a ikonky. Kluc je nazov suboru ikonky ("wood", "stone"...).</summary>
    public static Dictionary<string, ItemData> EnsureItems()
    {
        EnsureFolder(IconDir);
        EnsureFolder(ItemDir);

        var result = new Dictionary<string, ItemData>();
        foreach (var def in Items)
            result[def.File] = CreateItem(def, CreateIcon(def));
        AssetDatabase.SaveAssets();
        return result;
    }

    static Sprite CreateIcon(ItemDef def)
    {
        string path = $"{IconDir}/{def.File}.png";
        if (!File.Exists(path))
        {
            var icon = new Icon(IconSize);
            def.Paint(icon);
            File.WriteAllBytes(path, icon.ToPng());
            // ArtImportSettings nastavi novy subor ako pixelart sprite.
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static ItemData CreateItem(ItemDef def, Sprite icon)
    {
        string path = $"{ItemDir}/{def.Name.Replace(" ", "")}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        bool isNew = item == null;
        if (isNew)
        {
            item = (ItemData)ScriptableObject.CreateInstance(def.Type);
            AssetDatabase.CreateAsset(item, path);
        }
        else if (!def.Type.IsInstanceOfType(item))
        {
            Debug.LogWarning($"{path} is {item.GetType().Name}, expected {def.Type.Name}. Delete it and run the setup again.", item);
        }

        var so = new SerializedObject(item);
        if (isNew)
        {
            so.FindProperty("displayName").stringValue = def.Name;
            so.FindProperty("description").stringValue = def.Description;
            so.FindProperty("maxStack").intValue = def.MaxStack;
        }
        so.FindProperty("category").enumValueIndex = (int)def.Category;
        if (def.Type.IsInstanceOfType(item)) def.Extra?.Invoke(so);
        var iconProp = so.FindProperty("icon");
        if (iconProp.objectReferenceValue == null) iconProp.objectReferenceValue = icon;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(item);
        return item;
    }

    static void SetupPlayer(ItemData[] items)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) == null)
        {
            Debug.LogWarning($"{PlayerPrefab} nenajdeny, inventar sa na hraca nepridal.");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
        try
        {
            var inventory = root.GetComponent<Inventory>();
            if (inventory == null) inventory = root.AddComponent<Inventory>();
            if (root.GetComponent<InventoryUI>() == null) root.AddComponent<InventoryUI>();

            var so = new SerializedObject(inventory);
            var start = so.FindProperty("startingItems");
            if (start.arraySize == 0)
            {
                for (int i = 0; i < Items.Length; i++)
                {
                    if (Items[i].StartCount <= 0) continue;
                    int n = start.arraySize;
                    start.InsertArrayElementAtIndex(n);
                    var element = start.GetArrayElementAtIndex(n);
                    element.FindPropertyRelative("item").objectReferenceValue = items[i];
                    element.FindPropertyRelative("count").intValue = Items[i].StartCount;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ---------------------------------------------------------------- placeholder ikonky 16x16

    class Icon
    {
        readonly int size;
        readonly Color32[] px;

        public Icon(int size)
        {
            this.size = size;
            px = new Color32[size * size];
        }

        static Color32 Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        // y = 0 je hore, aby sa kreslilo ako v Aseprite
        void Set(int x, int y, string hex)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            px[(size - 1 - y) * size + x] = Hex(hex);
        }

        void Rect(int x0, int y0, int x1, int y1, string hex)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    Set(x, y, hex);
        }

        void Disc(float cx, float cy, float r, string hex)
        {
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r)
                        Set(x, y, hex);
        }

        public byte[] ToPng()
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return png;
        }

        public static void Wood(Icon i)
        {
            // dve polena na sebe
            foreach (int y in new[] { 4, 9 })
            {
                i.Rect(2, y, 12, y + 3, "8a5a32");
                i.Rect(2, y, 12, y, "a8743f");
                i.Rect(2, y + 3, 12, y + 3, "5e3b20");
                i.Disc(13f, y + 2f, 2.2f, "d9b27a");
                i.Set(13, y + 1, "a8743f");
            }
        }

        public static void Stone(Icon i)
        {
            i.Disc(8f, 9.5f, 5.5f, "6f7480");
            i.Disc(7f, 8.5f, 4.5f, "8c929e");
            i.Disc(6f, 7f, 2f, "b3b8c2");
            i.Rect(3, 14, 12, 14, "4b4f58");
        }

        public static void Fiber(Icon i)
        {
            string[] greens = { "4f8a3a", "6aa84f", "8cc265" };
            for (int s = 0; s < 4; s++)
            {
                int x = 4 + s * 2;
                for (int y = 2; y < 14; y++)
                    i.Set(x + ((y / 3 + s) % 2), y, greens[s % 3]);
            }
            i.Rect(3, 9, 12, 10, "c9a86a"); // povrazok okolo zvazku
        }

        public static void Berries(Icon i)
        {
            i.Rect(7, 2, 8, 4, "4f8a3a");
            i.Rect(9, 2, 11, 3, "6aa84f");
            i.Disc(5.5f, 8.5f, 3f, "a3253a");
            i.Disc(10.5f, 8.5f, 3f, "c2304a");
            i.Disc(8f, 12f, 3f, "d13b55");
            i.Set(5, 7, "f08a9b");
            i.Set(10, 7, "f08a9b");
            i.Set(7, 11, "f08a9b");
        }

        public static void Mushroom(Icon i)
        {
            i.Rect(6, 8, 9, 14, "e8dcc0");
            i.Rect(9, 8, 9, 14, "c7b896");
            i.Disc(8f, 7f, 6f, "b8322a");
            i.Rect(1, 7, 14, 15, "00000000");
            i.Rect(6, 7, 9, 14, "e8dcc0");
            i.Rect(9, 7, 9, 14, "c7b896");
            i.Set(5, 3, "f2eadb");
            i.Set(10, 4, "f2eadb");
            i.Set(7, 5, "f2eadb");
        }

        static void Bottle(Icon i, string liquid, string light)
        {
            i.Rect(6, 1, 9, 2, "8a5a32");
            i.Rect(7, 3, 8, 5, "c9d6df");
            i.Disc(8f, 10f, 5f, "c9d6df");
            i.Disc(8f, 10.5f, 4f, liquid);
            i.Set(6, 9, light);
            i.Set(6, 10, light);
            i.Set(7, 8, light);
        }

        static void Bowl(Icon i, string food, string dot)
        {
            i.Rect(3, 7, 12, 9, food);
            i.Rect(2, 9, 13, 9, food);
            i.Rect(2, 10, 13, 11, "8a5a32");
            i.Rect(3, 12, 12, 13, "6e4526");
            i.Rect(5, 14, 10, 14, "5e3b20");
            i.Set(5, 7, dot);
            i.Set(9, 7, dot);
            i.Set(11, 8, dot);
        }

        public static void Herbs(Icon i)
        {
            i.Rect(7, 9, 8, 14, "4f8a3a");
            i.Disc(5f, 7f, 3f, "6aa84f");
            i.Disc(11f, 7f, 3f, "6aa84f");
            i.Disc(8f, 4f, 3f, "8cc265");
            i.Disc(5f, 11f, 2.2f, "4f8a3a");
            i.Disc(11f, 11f, 2.2f, "4f8a3a");
            i.Set(8, 3, "f2eadb");
            i.Set(4, 6, "f2eadb");
            i.Set(12, 6, "f2eadb");
        }

        public static void Gunpowder(Icon i)
        {
            i.Disc(8f, 10f, 5.5f, "c9a86a");
            i.Disc(8f, 10.5f, 4f, "a8874f");
            i.Rect(6, 3, 9, 5, "c9a86a");
            i.Rect(5, 4, 10, 4, "8a5a32");
            i.Disc(8f, 11f, 2.5f, "2b2b30");
            i.Set(7, 10, "4b4b55");
        }

        public static void Fence(Icon i)
        {
            foreach (int x in new[] { 3, 11 })
            {
                i.Rect(x, 2, x + 2, 14, "8a5a32");
                i.Rect(x, 2, x, 14, "a8743f");
            }
            i.Rect(1, 5, 15, 6, "c08552");
            i.Rect(1, 10, 15, 11, "c08552");
            i.Rect(1, 6, 15, 6, "8a5a32");
            i.Rect(1, 11, 15, 11, "8a5a32");
        }

        public static void Spikes(Icon i)
        {
            i.Rect(1, 12, 14, 14, "8a5a32");
            i.Rect(1, 12, 14, 12, "a8743f");
            foreach (int x in new[] { 2, 6, 10 })
                for (int y = 0; y < 9; y++)
                {
                    int half = y / 3;
                    i.Rect(x + 1 - half, 3 + y, x + 2 + half, 3 + y, y < 3 ? "d8dde3" : "9aa1aa");
                }
        }

        public static void ZombieTrap(Icon i)
        {
            i.Disc(8f, 8.5f, 7f, "50545b");
            i.Disc(8f, 8.5f, 5.5f, "00000000");
            i.Rect(1, 8, 14, 8, "7a7f87");
            foreach (int x in new[] { 4, 7, 10 })
            {
                i.Rect(x, 3, x + 1, 4, "d8dde3");
                i.Rect(x, 12, x + 1, 13, "d8dde3");
            }
            i.Disc(8f, 8.5f, 2f, "9c5a2e");
        }

        public static void LovePotion(Icon i) => Bottle(i, "e05a8a", "ffc2d6");
        public static void SwiftTonic(Icon i) => Bottle(i, "3fc1d9", "c4f3fb");
        public static void ThickStew(Icon i) => Bowl(i, "9c6b3e", "c79a5a");
        public static void Mush(Icon i) => Bowl(i, "8f8c7a", "6f6c5c");

        public static void BerryJam(Icon i)
        {
            i.Rect(5, 1, 10, 1, "e8b878");
            i.Rect(4, 2, 11, 3, "c9935a");
            i.Rect(4, 4, 11, 4, "8a5a32");
            i.Rect(4, 5, 11, 5, "f3d6e0");
            i.Rect(3, 6, 12, 13, "b3304f");
            i.Rect(4, 14, 11, 14, "7c1f3a");
            i.Rect(4, 7, 4, 11, "e8718c");
            i.Rect(6, 8, 10, 11, "f5e6c8");
            i.Rect(7, 9, 9, 10, "5a4fb0");
        }

        public static void ElectricKit(Icon i)
        {
            i.Rect(4, 1, 5, 2, "9aa8b8");
            i.Rect(10, 1, 11, 2, "9aa8b8");
            i.Rect(2, 3, 13, 13, "2e3440");
            i.Rect(3, 4, 12, 12, "4a5568");
            i.Rect(3, 4, 12, 4, "6b7890");
            i.Rect(2, 11, 13, 13, "c08552");
            i.Rect(2, 13, 13, 13, "8a5a32");
            i.Rect(8, 5, 9, 5, "ffe066");
            i.Rect(7, 6, 8, 6, "ffe066");
            i.Rect(6, 7, 9, 7, "ffe066");
            i.Rect(7, 8, 8, 8, "f2c14e");
            i.Rect(6, 9, 7, 9, "f2c14e");
            i.Rect(1, 5, 1, 9, "4fb8e8");
            i.Rect(14, 5, 14, 9, "4fb8e8");
        }

        public static void ExplosiveTreat(Icon i)
        {
            i.Disc(8f, 9.5f, 5.5f, "2b2b30");
            i.Disc(6.5f, 8f, 1.5f, "5a5a66");
            i.Disc(8f, 10f, 2.5f, "c2304a");
            i.Rect(8, 2, 9, 4, "c9a86a");
            i.Set(10, 1, "f2c14e");
            i.Set(9, 0, "ff6b5a");
        }

        public static void TriggerTreat(Icon i)
        {
            i.Disc(8f, 8.5f, 6.5f, "8a5a32");
            i.Disc(8f, 8.5f, 5.5f, "c9935a");
            i.Disc(6.5f, 6.5f, 1.5f, "dcae74");
            i.Rect(2, 6, 13, 6, "111018");
            i.Rect(3, 7, 6, 9, "111018");
            i.Rect(9, 7, 12, 9, "111018");
            i.Set(4, 7, "ffffff");
            i.Set(10, 7, "ffffff");
            i.Rect(6, 12, 10, 12, "5e3b20");
            i.Set(5, 11, "5e3b20");
            i.Set(11, 11, "5e3b20");
        }

        public static void Scrap(Icon i)
        {
            i.Rect(2, 4, 13, 12, "7a7f87");
            i.Rect(2, 4, 13, 4, "a2a8b0");
            i.Rect(2, 12, 13, 12, "50545b");
            i.Rect(9, 9, 12, 11, "9c5a2e"); // hrdza
            i.Set(4, 6, "3a3d42");
            i.Set(11, 6, "3a3d42");
            i.Set(4, 10, "3a3d42");
        }
    }
}
