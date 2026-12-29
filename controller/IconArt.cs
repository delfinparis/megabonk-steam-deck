using System;
using System.Collections.Generic;

namespace BonkQoLController;

public enum IconKind { Shady, Microwave, Moai, Curse, Magnet, Challenge, Charge, Greed, Bald, Pin }

/// <summary>The map icons, drawn as 16 x 16 pixels. # is the icon's color, o a dark outline, w white.</summary>
public static class IconArt
{
    public const int Size = 16;

    public static readonly string[] Names =
    {
        "Shady Guy", "Microwave", "Moai", "Boss Curse", "Magnet Shrine", "Challenge Shrine", "Charge Shrine", "Greed Shrine", "Bald Head", "Your pin",
    };

    /// <summary>Common, Rare, Epic, Legendary.</summary>
    public static readonly uint[] RarityColors = { 0xE6E6E6, 0x4DA3FF, 0xF06BE0, 0xFFC928 };

    static readonly uint[] Colors = { 0xE6E6E6, 0xE6E6E6, 0xA8B8A0, 0xE0483C, 0xFF6A6A, 0xFF9A3C, 0x5CE07A, 0xD9A531, 0xF2C9A0, 0x36E0E8 };

    public static uint ColorOf(IconKind kind, int rarity) =>
        kind is IconKind.Shady or IconKind.Microwave ? RarityColors[Math.Clamp(rarity, 0, 3)]
        : kind == IconKind.Charge && rarity >= 3 ? RarityColors[3] : Colors[(int)kind];

    static readonly Dictionary<IconKind, string[]> Art = new()
    {
        [IconKind.Shady] = new[] // a hat over two eyes
        {
            "................", "....oooooooo....", "...o########o...", "...o########o...", "...o########o...", "...o########o...", "...oooooooooo...", "ooo##########ooo",
            "o##############o", "oooooooooooooooo", "..oooooooooooo..", "..ooowwoowwooo..", "..ooowwoowwooo..", "..oooooooooooo..", "...oooooooooo...", "....oooooooo....",
        },
        [IconKind.Microwave] = new[]
        {
            "................", "................", "oooooooooooooooo", "o##############o", "o#oooooooooo#w#o", "o#owwwwwwwwo###o", "o#owwwwwwwwo#w#o", "o#owwwwwwwwo###o",
            "o#owwwwwwwwo#o#o", "o#owwwwwwwwo#o#o", "o#oooooooooo#o#o", "o##############o", "oooooooooooooooo", "..ooo......ooo..", "................", "................",
        },
        [IconKind.Moai] = new[]
        {
            "....oooooooo....", "...o########o...", "...o########o...", "..o##########o..", "..oooo####oooo..", "..o#ooo##ooo#o..", "..o####oo####o..", "..o####oo####o..",
            "..o####oo####o..", "..o###o##o###o..", "..o###oooo###o..", "..o##########o..", "..o##oooooo##o..", "..o##########o..", "...o########o...", "....oooooooo....",
        },
        [IconKind.Curse] = new[] // a skull
        {
            "....oooooooo....", "..oo########oo..", ".o############o.", ".o############o.", "o##############o", "o##oooo##oooo##o", "o##oooo##oooo##o", "o##oooo##oooo##o",
            "o##############o", ".o#####oo#####o.", ".oo####oo####oo.", "...o########o...", "...o#o#oo#o#o...", "...o#o#oo#o#o...", "...o########o...", "....oooooooo....",
        },
        [IconKind.Magnet] = new[]
        {
            "ooooo......ooooo", "owwwo......owwwo", "owwwo......owwwo", "ooooo......ooooo", "o###o......o###o", "o###o......o###o", "o###o......o###o", "o###o......o###o",
            "o###o......o###o", "o###o......o###o", "o####o....o####o", ".o####oooo####o.", ".o############o.", "..o##########o..", "...oo######oo...", ".....oooooo.....",
        },
        [IconKind.Challenge] = new[] // an exclamation mark
        {
            ".....oooooo.....", "....o######o....", "....o######o....", "....o######o....", "....o######o....", "....o######o....", ".....o####o.....", ".....o####o.....",
            ".....o####o.....", "......o##o......", "......oooo......", ".....oooooo.....", "....o######o....", "....o######o....", "....o######o....", ".....oooooo.....",
        },
        [IconKind.Charge] = new[] // a lightning bolt
        {
            ".......oooooooo.", "......o######o..", ".....o######o...", "....o######o....", "...o######o.....", "..o######oooo...", ".o##########o...", "o##########o....",
            "ooooo#####o.....", "...o#####o......", "..o#####o.......", "..o####o........", ".o####o.........", ".o##oo..........", "o#oo............", "oo..............",
        },
        [IconKind.Greed] = new[] // a coin
        {
            ".....oooooo.....", "...oo######oo...", "..o##########o..", ".o####oooo####o.", ".o###o####o###o.", "o####o#########o", "o####o#########o", "o#####oooo#####o",
            "o#########o####o", "o#########o####o", ".o###o####o###o.", ".o####oooo####o.", "..o##########o..", "...oo######oo...", ".....oooooo.....", "................",
        },
        [IconKind.Bald] = new[]
        {
            "....oooooooo....", "..oo###ww###oo..", ".o####wwww####o.", ".o#####ww#####o.", "o##############o", "o##############o", "o###oo####oo###o", "o###oo####oo###o",
            "o##############o", "o##############o", "o###o######o###o", ".o###oooooo###o.", ".o############o.", "..o##########o..", "...oo######oo...", ".....oooooo.....",
        },
        [IconKind.Pin] = new[] // a flag
        {
            ".oo.............", "owwoooooooo.....", "oww########ooo..", "oww###########oo", "oww############o", "oww###########o.", "oww##########o..", "oww#########o...",
            "oww##########oo.", "oww############o", "owwooooooooooooo", "owwo............", "owwo............", "owwo............", "owwo............", ".oo.............",
        },
    };

    /// <summary>The icon's pixels as 0xAARRGGBB, from the bottom row up, the way Unity wants them.</summary>
    public static uint[] Pixels(IconKind kind, int rarity)
    {
        uint color = 0xFF000000 | ColorOf(kind, rarity);
        string[] rows = Art[kind];
        var pixels = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[(Size - 1 - y) * Size + x] = rows[y][x] switch { '#' => color, 'o' => 0xFF101014, 'w' => 0xFFFFFFFF, _ => 0 };
        return pixels;
    }
}
