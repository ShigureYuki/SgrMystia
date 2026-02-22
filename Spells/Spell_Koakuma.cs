using System;
using GameData.Core.Collections.NightSceneUtility;
using GameData.CoreLanguage.Collections;
using NightScene.EventUtility;
using NightScene.GuestManagementUtility;
using UnityEngine;

namespace SgrMystia;

using Spell_Koakuma_Info = SpellExProvider<Spell_Koakuma>;

public class Spell_Koakuma : SpellBase, ISpellEx
{
    public Spell_Koakuma()
    {
    }

    public Spell_Koakuma(IntPtr pointer) : base(pointer)
    {
    }

    public override string OnGettingSpellOwnerIdentifier()
    {
        return "Koakuma";
    }

    public override Il2CppSystem.Collections.IEnumerator OnNegativeBuffExecute(SpellExecutionContext spellExecutionContext)
    {
        EventManager.Instance.RegisterTimedBuff(30, ExtendedBuff.Type.Koakuma_Negative.GameBuffType(), out _, null);
        return null;
    }

    public override Il2CppSystem.Collections.IEnumerator OnPositiveBuffExecute(SpellExecutionContext spellExecutionContext)
    {
        EventManager.Instance.RegisterCountedBuff(ExtendedBuff.Type.Koakuma_Positive.GameBuffType(), MaxNotifyCount, EventManager.MathOperation.Add, null, null);
        return null;
    }

    public static void TryTriggerPositiveBuffEffect(GuestGroupController guestGroup)
    {
        if (guestGroup.ControllType == GuestsManager.GuestType.Special && CheckPositiveBuff())
        {
            var order = guestGroup.PeekOrders();
            if (order == null) return;
            var foodTag = order.foodRequest.GetFoodTag();
            Notify.Show($"似乎 {guestGroup.OnGetGuestName()} 想要 {foodTag} 的料理...");

            DeductPositiveBuff();
        }
    }

    public static bool CheckPositiveBuff() => Registered && EventManager.Instance.CheckCountedBuffExists(ExtendedBuff.Type.Koakuma_Positive.GameBuffType());
    public static bool CheckNegativeBuff() => Registered && EventManager.Instance.CheckTimedBuffExists(ExtendedBuff.Type.Koakuma_Negative.GameBuffType());
    private static void DeductPositiveBuff() => EventManager.Instance.TryDeductCountedBuffValue(ExtendedBuff.Type.Koakuma_Positive.GameBuffType());

    public const int MaxNotifyCount = 3;

    public static void Register(Sprite positive, Sprite negative)
    {
        Spell_Koakuma_Info.GuestId = 9001;
        Spell_Koakuma_Info.PositiveSpellLang = new("灵符「遗失典籍的回响」", "小恶魔从图书馆搬来一本百科全书，接下来 3 次稀客点单会告诉你具体tag");
        Spell_Koakuma_Info.NegativeSpellLang = new("幻符「献给巴瓦鲁的镇魂曲」", "30秒内料理面板里的食材顺序被打乱，酒水柜里的酒水顺序被打乱，过滤功能不可用，交互的厨具变成随机厨具");
        Spell_Koakuma_Info.PositiveBuffDescription = new("灵符「遗失典籍的回响」", "小恶魔从图书馆搬来一本百科全书，接下来 $a 次稀客点单会告诉你具体tag", EventManager.BuffType.PhilosopherStone.RefBuffLang().Visual); ;
        Spell_Koakuma_Info.NegativeBuffDescription = new("幻符「献给巴瓦鲁的镇魂曲」", "$a 秒内料理面板里的食材顺序被打乱，酒水柜里的酒水顺序被打乱，过滤功能不可用，交互的厨具变成随机厨具", EventManager.BuffType.Skill_Youmu_Punishment.RefBuffLang().Visual); ;
        Spell_Koakuma_Info.PositiveBuffType = ExtendedBuff.Type.Koakuma_Positive;
        Spell_Koakuma_Info.NegativeBuffType = ExtendedBuff.Type.Koakuma_Negative;

        Spell_Koakuma_Info.Register(positive, negative);
    }

    public static void DeRegister() => Spell_Koakuma_Info.DeRegisterAssetHandle();
    public static bool Registered => Spell_Koakuma_Info.Registered;

}



