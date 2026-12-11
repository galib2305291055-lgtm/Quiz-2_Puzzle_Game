using UnityEngine;

// সিন বদলালেও যে তথ্য রাখতে হয় (কোন লেভেল, জিতেছি না হেরেছি) সেটা এখানে থাকে।
public static class GameSession
{
    public static readonly string[] LevelScenes = { "Level1_Meadow", "Level2_Canyon", "Level3_Volcano" };
    public const string ResultScene = "Result";

    public static bool HasResult;
    public static int Level = 1;
    public static bool Won;
    public static float TimeUsed;

    public static string SceneForLevel(int level)
    {
        return LevelScenes[Mathf.Clamp(level, 1, LevelScenes.Length) - 1];
    }

    public static void Record(int level, bool won, float timeUsed)
    {
        HasResult = true;
        Level = level;
        Won = won;
        TimeUsed = timeUsed;
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return string.Format("{0:00}:{1:00}", s / 60, s % 60);
    }
}
