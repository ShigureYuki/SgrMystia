using System;
using System.Collections.Generic;

namespace SgrMystia;

public static class DLCManager
{
    private static readonly ResourceDataBase registered = new();
    public static bool IsInitialized { get; private set; }

    private static void Register<T>(T id, Func<ResourceDataBase, List<T>> select)
    {
        var ids = select(registered);
        if (ids.Contains(id)) return;
        ids.Add(id);
        if (!IsInitialized) return;
        var local = PlayerManager.Local;
        var current = select(local.DataBase);
        if (!current.Contains(id)) current.Add(id);
        local.IncrementalDataBase = null;
    }

    private static int[] clothingIds = [];
    public static void SetClothingIds(int[] ids) => clothingIds = ids == null ? [] : [.. ids];
    internal static int? ClothingId(int index) => index >= 0 && index < clothingIds.Length ? clothingIds[index] : null;
    internal static int ClothingIndex(int id) => Array.IndexOf(clothingIds, id);

    public static void AddContentPackage(string label)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Length > 128 || registered.PackIds.Length >= 128 ||
            Array.IndexOf(registered.PackIds, label) >= 0) return;
        registered.PackIds = [.. registered.PackIds, label];
        if (!IsInitialized) return;
        PlayerManager.Local.DataBase.PackIds = [.. registered.PackIds];
        PlayerManager.Local.IncrementalDataBase = null;
    }

    public static void AddDLCItem(int id) => Register(id, db => db.Items);
    public static void AddDLCIngredient(int id) => Register(id, db => db.Ingredients);
    public static void AddDLCRecipe(int id) => Register(id, db => db.Recipes);
    public static void AddDLCCooker(int id) => Register(id, db => db.Cookers);
    public static void AddDLCFoods(int id) => Register(id, db => db.Foods);
    public static void AddDLCBeverages(int id) => Register(id, db => db.Beverages);
    public static void AddDLCNormalGuests(int id) => Register(id, db => db.NormalGuests);
    public static void AddDLCSpecialGuests(int id) => Register(id, db => db.SpecialGuests);
    public static void AddDLCCollectables(string id) => Register(id, db => db.Collectables);

    public static bool CollectableAvailable(string id) => PlayerManager.Local.DataBase.CollectableAvailable(id);

    internal static void Apply(ResourceDataBase db)
    {
        db.PackIds = [.. registered.PackIds];
        Merge(db.Items, registered.Items);
        Merge(db.Ingredients, registered.Ingredients);
        Merge(db.Recipes, registered.Recipes);
        Merge(db.Cookers, registered.Cookers);
        Merge(db.Foods, registered.Foods);
        Merge(db.Beverages, registered.Beverages);
        Merge(db.NormalGuests, registered.NormalGuests);
        Merge(db.SpecialGuests, registered.SpecialGuests);
        Merge(db.Collectables, registered.Collectables);
        IsInitialized = true;
    }

    private static void Merge<T>(List<T> target, List<T> extra)
    {
        foreach (var id in extra)
            if (!target.Contains(id)) target.Add(id);
    }
}
