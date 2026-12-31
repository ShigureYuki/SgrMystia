using System.Collections.Generic;
using System.Linq;

using GameData.Core.Collections;
using GameData.Core.Collections.CharacterUtility;

using SgrYuki.Utils;

namespace SgrMystia;

public static class ResourceDataBaseExtensions
{
    public static ResourceDataBase LoadResourceIds(this ResourceDataBase resources)
    {
        resources.Foods = DataBaseCore.Foods.ToList().Select(f => f.Key).ToList();
        resources.Recipes = DataBaseCore.Recipes.ToList().Select(r => r.Key).ToList();
        resources.Beverages = DataBaseCore.Beverages.ToList().Select(b => b.Key).ToList();
        resources.Ingredients = DataBaseCore.Ingredients.ToList().Select(i => i.Key).ToList();
        resources.Cookers = DataBaseCore.Cookers.ToList().Select(c => c.Key).ToList();
        resources.Items = DataBaseCore.Items.ToList().Select(i => i.Key).ToList();
        resources.Izakayas = DataBaseCore.Izakayas.ToList().Select(i => i.Key).ToList();

        resources.SpecialGuests = DataBaseCharacter.SpecialGuest.ToList().Select(s => s.Key).ToList();
        resources.NormalGuests = DataBaseCharacter.NormalGuest.ToList().Select(n => n.Key).ToList();

        return resources;
    }

    public static void LogDataBase(this ResourceDataBase resources)
    {
        Log.Info($"Foods: {string.Join(", ", resources.Foods)}");
        Log.Info($"Recipes: {string.Join(", ", resources.Recipes)}");
        Log.Info($"Beverages: {string.Join(", ", resources.Beverages)}");
        Log.Info($"Ingredients: {string.Join(", ", resources.Ingredients)}");
        Log.Info($"Cookers: {string.Join(", ", resources.Cookers)}");
        Log.Info($"Items: {string.Join(", ", resources.Items)}");
        Log.Info($"Izakayas: {string.Join(", ", resources.Izakayas)}");

        Log.Info($"SpecialGuests: {string.Join(", ", resources.SpecialGuests)}");
        Log.Info($"NormalGuests: {string.Join(", ", resources.NormalGuests)}");
    }
}
