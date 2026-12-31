using SgrMystia;
using SgrMystia.Network;

namespace SgrMystia
{
    static class PlayerManager
    {
        internal static readonly TestPlayer Local = new();
        internal class TestPlayer
        {
            internal ResourceDataBase DataBase = new();
            internal ResourceDataBase? IncrementalDataBase;
        }
    }
}

static partial class Checks
{
    static void RegisteredResources()
    {
        var local = PlayerManager.Local;
        var db = local.DataBase;
        DLCManager.AddDLCRecipe(998);
        DLCManager.Apply(db);
        local.IncrementalDataBase = db.ToIncremental();
        DLCManager.AddDLCRecipe(998);
        DLCManager.AddDLCFoods(999);
        DLCManager.AddDLCIngredient(29001);
        DLCManager.AddContentPackage("demo@0.7.3");
        DLCManager.AddContentPackage("demo@0.7.3");
        DLCManager.SetClothingIds([31, 54]);
        var clothing = DLCManager.ClothingId(1);
        DLCManager.SetClothingIds([54, 81]);
        Assert(clothing == 54 && DLCManager.ClothingIndex(clothing.Value) == 0 &&
            DLCManager.ClothingIndex(31) == -1, "不同服装表按 ID 映射，缺失时回退");
        DLCManager.AddDLCBeverages(9001);
        DLCManager.AddDLCCooker(9002);
        DLCManager.AddDLCNormalGuests(9003);
        DLCManager.AddDLCSpecialGuests(9004);
        DLCManager.AddDLCCollectables("external");
        Assert(local.IncrementalDataBase == null && db.Recipes.Count == 1, "重复注册不重复写入，新增资源失效增量缓存");
        db.Clear();
        var lists = new[] { db.Foods, db.Recipes, db.Beverages, db.Ingredients, db.Cookers, db.Items,
            db.Izakayas, db.SpecialGuests, db.NormalGuests };
        for (int i = 0; i < lists.Length; i++)
            lists[i].AddRange(DlcStandardTable.Get(DlcPack.Core, (ResourceCategory)i));
        DLCManager.Apply(db);
        var wire = db.ToIncremental().Copy();
        Assert(wire.DlcFlags.HasFlag(DlcPack.Core) && wire.Foods.Contains(999) && wire.Recipes.Contains(998),
            "完整核心包压缩保留同号段额外 ID");
        var restored = Protocol.Read<ResourceDataBase>(Protocol.Pack(wire)).Expand();
        Assert(restored.Ingredients.Contains(29001) && restored.PackIds.SequenceEqual(["demo@0.7.3"]),
            "自定义食材及版本随资源表重建、压缩、序列化并恢复");
        Assert(restored.FoodAvailable(999) && restored.RecipeAvailable(998) && restored.BeverageAvailable(9001)
            && restored.CookerAvailable(9002) && restored.NormalGuestAvailable(9003)
            && restored.SpecialGuestAvailable(9004) && restored.CollectableAvailable("external"),
            "七类外部注册经过重载及传输后保留");
    }
}
