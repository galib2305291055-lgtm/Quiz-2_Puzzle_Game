using UnityEngine;

public enum World { Meadow, Canyon, Volcano }

// প্রতিটি লেভেলের সব তথ্য এক জায়গায়: কোন ওয়ার্ল্ড, ম্যাপ, সময়, কঠিনতা।
// ম্যাপ লেজেন্ড:
//   #  দেওয়াল            .  রাস্তা
//   S  প্লেয়ারের শুরু     G  লক্ষ্য (Beacon)
//   h  ডানে-বামে চলা hazard   v  উপরে-নিচে চলা hazard
//   o  বৃত্তাকারে ঘোরা hazard  x  ঘূর্ণায়মান বার (Spinner)
//   L  লাভা (ছুঁলেই Game Over)
public class LevelDef
{
    public int number;
    public World world;
    public string worldName;
    public string difficulty;
    public Color difficultyColor;
    public Color accent;
    public float timeLimit;
    public float hazardSpeed;   // hazard-এর গতির গুণক
    public float playerSpeed;
    public float cameraPitch;
    public float cameraFov;
    public string[] map;

    public const int Count = 3;

    public static LevelDef Get(int n)
    {
        n = Mathf.Clamp(n, 1, Count);
        switch (n)
        {
            case 1:
                return new LevelDef
                {
                    number = 1, world = World.Meadow, worldName = "Sunny Meadow",
                    difficulty = "EASY", difficultyColor = new Color(0.36f, 0.86f, 0.45f),
                    accent = new Color(0.62f, 0.92f, 0.42f),
                    timeLimit = 90f, hazardSpeed = 0.75f, playerSpeed = 6.2f,
                    cameraPitch = 90f, cameraFov = 30f,
                    map = new[]
                    {
                        "#################",
                        "#S....#.........#",
                        "#.....#....h....#",
                        "#..####..#####..#",
                        "#........#...#..#",
                        "#####..o.#.G.#..#",
                        "#........#...#..#",
                        "#..#######.###..#",
                        "#...............#",
                        "#.......h.......#",
                        "#################",
                    }
                };
            case 2:
                return new LevelDef
                {
                    number = 2, world = World.Canyon, worldName = "Scorched Canyon",
                    difficulty = "MEDIUM", difficultyColor = new Color(1f, 0.68f, 0.2f),
                    accent = new Color(1f, 0.72f, 0.38f),
                    timeLimit = 75f, hazardSpeed = 1.0f, playerSpeed = 6.4f,
                    cameraPitch = 90f, cameraFov = 30f,
                    map = new[]
                    {
                        "###################",
                        "#S..#...h...#.....#",
                        "#...#.#####.#.###.#",
                        "#.###.#.....#.#...#",
                        "#.....#.......#.o.#",
                        "#####.#...x...#...#",
                        "#...#.#.......###.#",
                        "#.#.#.###...#.....#",
                        "#.#...#..h..#.###.#",
                        "#.....#.###.#.#...#",
                        "#..o....#...#.#.#.#",
                        "#.......#...#v..#G#",
                        "###################",
                    }
                };
            default:
                return new LevelDef
                {
                    number = 3, world = World.Volcano, worldName = "Molten Core",
                    difficulty = "HARD", difficultyColor = new Color(1f, 0.32f, 0.3f),
                    accent = new Color(1f, 0.45f, 0.22f),
                    timeLimit = 65f, hazardSpeed = 1.3f, playerSpeed = 6.6f,
                    cameraPitch = 90f, cameraFov = 30f,
                    map = new[]
                    {
                        "#####################",
                        "#S..#.....L.....#...#",
                        "#...#.###.L.###.#.#.#",
                        "#.LL#.#...L...#...#v#",
                        "#...#.#.o.LL..#####.#",
                        "##.##.#.........h...#",
                        "#.....###.L.#.....#.#",
                        "#.###.....L.#.....#.#",
                        "#.#...v.###.#..x....#",
                        "#.#.LL..#.....LL..#.#",
                        "#.#.....#...o.L...#.#",
                        "#...#.h...#.......#G#",
                        "#####################",
                    }
                };
        }
    }
}
