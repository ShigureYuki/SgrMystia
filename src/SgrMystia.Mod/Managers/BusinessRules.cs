using System;

namespace SgrMystia;

internal static class BusinessRules
{
    public static int Seconds(int count) => 60 * (count switch { <= 1 => 4, 2 => 9, 3 => 11, 4 => 13, _ => 15 });

    public static float Fund(float value, int count) => count <= 1 ? value :
        (float)Math.Round(value * (count switch { 2 => .9f, 3 => .85f, 4 => .8f, _ => .7f }));

    public static int Tip(int value, int count) =>
        (int)(value * (count switch { <= 1 => 1f, 2 => .8f, 3 => .75f, 4 => .68f, _ => .6f }));
}
