namespace Viernes.App.Controls;

/// <summary>
/// Pixel frames of the assistant face on a 16x13 grid: sparkles, happy arc eyes and a smiling mouth.
/// </summary>
internal static class FaceFrames
{
    public const int Columns = 16;
    public const int Rows = 13;

    private const int SparkRow = 0;
    private const int EyesRow = 5;
    private const int MouthRow = 10;

    // '#' marks a lit pixel. Parts are drawn over each other on the grid.
    private static readonly string[] SparkOne =
    [
        "............#...",
        "............#...",
        "...........#....",
    ];

    private static readonly string[] SparkTwo =
    [
        "...............#",
        "..............#.",
        "................",
    ];

    private static readonly string[] EyesOpen =
    [
        "...##......##...",
        "..#..#....#..#..",
        ".#....#..#....#.",
        "................",
    ];

    private static readonly string[] EyesClosed =
    [
        "................",
        "................",
        ".######..######.",
        "................",
    ];

    // Mouth frames, from the resting smile to wide open.
    private static readonly string[][] Mouths =
    [
        [
            "................",
            "......####......",
            ".......##.......",
        ],
        [
            "................",
            ".....######.....",
            "......####......",
        ],
        [
            ".....######.....",
            ".....######.....",
            "......####......",
        ],
    ];

    public static int MouthCount => Mouths.Length;

    /// <summary>Returns which pixels are lit; <paramref name="sparkPhase"/> null shows both sparkles.</summary>
    public static bool[,] Compose(bool eyesClosed, int mouth, bool? sparkPhase)
    {
        var lit = new bool[Rows, Columns];
        Stamp(lit, SparkRow, SparkOne, sparkPhase ?? true);
        Stamp(lit, SparkRow, SparkTwo, !(sparkPhase ?? false));
        Stamp(lit, EyesRow, eyesClosed ? EyesClosed : EyesOpen, true);
        Stamp(lit, MouthRow, Mouths[mouth], true);
        return lit;
    }

    private static void Stamp(bool[,] lit, int top, string[] part, bool visible)
    {
        if (!visible)
        {
            return;
        }

        for (var row = 0; row < part.Length; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                if (part[row][column] == '#')
                {
                    lit[top + row, column] = true;
                }
            }
        }
    }
}
