using System.Collections.Generic;
using GameData.Core.Collections.NightSceneUtility;
using GameData.CoreLanguage.Collections;
using SgrYuki.Utils;
using UnityEngine;

namespace SgrMystia;

public static class SpellExProvider<T> where T : SpellBase, ISpellEx
{
    public static bool Registered { get; private set; } = false;
    public static int GuestId;
    public static GameData.CoreLanguage.LanguageBase PositiveSpellLang;
    public static GameData.CoreLanguage.LanguageBase NegativeSpellLang;

    // 对于 counted buff, 如果需要，可以使用 $a 来替换执行的次数
    public static GameData.CoreLanguage.ObjectLanguageBase PositiveBuffDescription;
    public static GameData.CoreLanguage.ObjectLanguageBase NegativeBuffDescription;
    public static ExtendedBuff.Type PositiveBuffType;
    public static ExtendedBuff.Type NegativeBuffType;

    public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<GameData.CoreLanguage.LanguageBase> SpellLang
        => new List<GameData.CoreLanguage.LanguageBase> { PositiveSpellLang, NegativeSpellLang }.ToIl2CppReferenceArray();

    private static ShigureIAssetHandleHelper<SpellBase> SpellAsset;
    private static ShigureIAssetHandleHelper<Sprite> PositiveSpellPortrayal;
    private static ShigureIAssetHandleHelper<Sprite> NegativeSpellPortrayal;

    public static void Register(Sprite positive, Sprite negative)
    {
        RegisterSpell();
        RegisterSpellLang();
        RegisterSpellPortrayal(positive, negative);
        Registered = true;
    }

    private static void RegisterSpell()
    {
        SpellAsset = SpellExAssetHelper.CreateSpellAssetHandle<T>();
        DataBaseNight.SpecialGuestSpell[GuestId] = SpellAsset;

        GameData.Core.Collections.CharacterUtility.DataBaseCharacter.CharacterHasSpell[GuestId] = true;
    }

    private static void RegisterSpellLang()
    {
        DataBaseLanguage.SpellLang[GuestId] = SpellLang;
        if (PositiveBuffType != ExtendedBuff.Type.Null)
        {
            DataBaseLanguage.BuffDescription[PositiveBuffType.GameBuffType()] = PositiveBuffDescription;
        }

        if (NegativeBuffType != ExtendedBuff.Type.Null)
        {
            DataBaseLanguage.BuffDescription[NegativeBuffType.GameBuffType()] = NegativeBuffDescription;
        }
    }

    private static void RegisterSpellPortrayal(Sprite positive, Sprite negative)
    {
        PositiveSpellPortrayal = ShigureIAssetHandleHelper<Sprite>.CreateAssetHandle(positive);
        NegativeSpellPortrayal = ShigureIAssetHandleHelper<Sprite>.CreateAssetHandle(negative);

        Il2CppSystem.ValueTuple<DEYU.AssetHandleUtility.IAssetHandle<Sprite>, DEYU.AssetHandleUtility.IAssetHandle<Sprite>> mySprites = new(PositiveSpellPortrayal, NegativeSpellPortrayal);
        DataBaseNight.SpecialGuestSpellPortrayal.System_Collections_IDictionary_Add(GuestId, mySprites);
    }

    public static void DeRegisterAssetHandle()
    {
        SpellAsset?.InvalidateAsset();
        PositiveSpellPortrayal?.InvalidateAsset();
        NegativeSpellPortrayal?.InvalidateAsset();
        Registered = false;
    }
}
