using System.Collections.Generic;

namespace MetaMystia;

public static class PlayerCharacter
{
    public readonly record struct Character
    {
        public Type Type { get; init; }
        public string Name { get; init; }
        public string NameCHS { get; init; }
        public int ID { get; init; }
    }

    // Let client generate Kyouko for the host and change sprite
    // Mystia's name will change to "Kyouko" for sprite change
    public static readonly Character Mystia = new() { Type = Type.Mystia, Name = "Kyouko", NameCHS = "米斯蒂娅", ID = -1 };
    public static readonly Character Kyouko = new() { Type = Type.Kyouko, Name = "Kyouko", NameCHS = "幽谷响子", ID = 14 };
    public static readonly Character Kosuzu = new() { Type = Type.Kosuzu, Name = "Kosuzu", NameCHS = "本居小铃", ID = 18 };
    public static readonly Character Aunn = new() { Type = Type.Aunn, Name = "Aunn", NameCHS = "高丽野阿吽", ID = 19 };
    public static readonly Character Sakuya = new() { Type = Type.Sakuya, Name = "Sakuya", NameCHS = "十六夜咲夜", ID = 20 };
    public static readonly Character Reisen = new() { Type = Type.Reisen, Name = "Reisen", NameCHS = "铃仙", ID = 21 };
    public static readonly Character Youmu = new() { Type = Type.Youmu, Name = "Youmu", NameCHS = "魂魄妖梦", ID = 39 };

    public enum Type
    {
        Mystia,
        Kyouko,
        Kosuzu,
        Aunn,
        Sakuya,
        Reisen,
        Youmu
    }
    public static Character GetCharacter(this Type t) => t switch
    {
        Type.Mystia => Mystia,
        Type.Kyouko => Kyouko,
        Type.Kosuzu => Kosuzu,
        Type.Aunn => Aunn,
        Type.Sakuya => Sakuya,
        Type.Reisen => Reisen,
        Type.Youmu => Youmu,
        _ => throw new System.NotImplementedException(),
    };

    public static Character? FromName(string name) => name.ToLower() switch
    {
        "mystia" => Mystia,
        "kyouko" => Kyouko,
        "kosuzu" => Kosuzu,
        "aunn" => Aunn,
        "sakuya" => Sakuya,
        "reisen" => Reisen,
        "youmu" => Youmu,
        _ => null
    };

    public static List<Type> CharacterTypeList => [Type.Reisen, Type.Youmu, Type.Kosuzu, Type.Aunn, Type.Sakuya];
    public static List<Character> CharacterList => [Mystia, Kyouko, Kosuzu, Aunn, Sakuya, Reisen, Youmu];

}
