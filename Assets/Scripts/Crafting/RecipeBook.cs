using System;
using System.Collections.Generic;
using UnityEngine;

public static class RecipeBook
{
    private static readonly HashSet<Recipe> known = new HashSet<Recipe>();

    public static event Action<Recipe> Learned;

    public static bool IsKnown(Recipe recipe) => recipe != null && known.Contains(recipe);

    public static bool Learn(Recipe recipe)
    {
        if (recipe == null || !known.Add(recipe)) return false;
        Learned?.Invoke(recipe);
        return true;
    }

    public static IEnumerable<string> KnownNames
    {
        get { foreach (var r in known) yield return r.name; }
    }

    public static void Restore(IEnumerable<string> names, IEnumerable<Recipe> allRecipes)
    {
        known.Clear();
        var wanted = new HashSet<string>(names);
        foreach (var r in allRecipes)
            if (r != null && wanted.Contains(r.name)) known.Add(r);
    }

    public static void Clear() => known.Clear();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        known.Clear();
        Learned = null;
    }
}
