using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ===============================================================
//  CUBE QUEST - প্রতিটি লেভেল সিনের মূল কন্ট্রোলার।
//  [ExecuteAlways] থাকায় Play না চাপলেও Scene/Game view-তে পুরো ওয়ার্ল্ড দেখা যায়।
//  জিতলে বা হারলে আলাদা "Result" সিনে চলে যায় (সেখানে গেম দেখা যায় না)।
// ===============================================================
[ExecuteAlways]
public class GameManager : MonoBehaviour
{
    public enum State { Playing, Won, Lost }
    public static GameManager Instance { get; private set; }

    [Range(1, 3)] public int levelNumber = 1;
    [HideInInspector] public State state = State.Playing;

    public LevelDef Def { get; private set; }
    public WorldBuilder World { get { return world; } }

    float timeLeft, elapsed;
    Transform root;
    WorldBuilder world;
    HUD hud;
    bool previewDirty;
    readonly List<Object> generated = new List<Object>();
    const string PreviewName = "World (Editor Preview)";

    // ---------------- Unity callbacks ----------------
    void OnEnable()
    {
        Instance = this;
        if (!Application.isPlaying) Build(true);
    }

    void OnDisable()
    {
        Clear();
        if (Instance == this) Instance = null;
    }

    void OnValidate() { previewDirty = true; }

    public void RebuildPreview()
    {
        if (!Application.isPlaying) Build(true);
    }

    void Start()
    {
        if (!Application.isPlaying) return;
        var leftover = GameObject.Find(PreviewName);
        while (leftover != null) { DestroyImmediate(leftover); leftover = GameObject.Find(PreviewName); }
        Build(false);
        FitCamera();
        hud = HUD.Create(Def, Camera.main);
    }

    void Update()
    {
        if (!Application.isPlaying)
        {
            if (previewDirty) { previewDirty = false; Build(true); }
            FitCamera();
            return;
        }

        FitCamera();
        if (state == State.Playing)
        {
            elapsed += Time.deltaTime;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { timeLeft = 0f; Lose(); }
            else if (InputKeys.RestartPressed()) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        if (hud != null) hud.SetTime(timeLeft);
    }

    // ---------------- Build ----------------
    void Build(bool preview)
    {
        Clear();
        Def = LevelDef.Get(levelNumber);
        state = State.Playing;
        timeLeft = Def.timeLimit;
        elapsed = 0f;

        root = new GameObject(preview ? PreviewName : "World").transform;
        world = new WorldBuilder(Def, root, preview, generated);
        world.Build();

        if (preview)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                t.gameObject.hideFlags = HideFlags.DontSave;
    }

    void Clear()
    {
        if (root != null)
        {
            if (Application.isPlaying) Destroy(root.gameObject);
            else DestroyImmediate(root.gameObject);
        }
        root = null;
        foreach (var o in generated)
        {
            if (o == null) continue;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
        generated.Clear();
    }

    // ---------------- Camera: পুরো বোর্ড সবসময় স্ক্রিনে ----------------
    public void FitCamera()
    {
        var cam = Camera.main;
        if (cam == null || world == null) return;
        cam.orthographic = false;
        cam.fieldOfView = Def.cameraFov;
        cam.nearClipPlane = 0.3f;

        Quaternion rot = Quaternion.Euler(Def.cameraPitch, 0f, 0f);
        Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, u = rot * Vector3.up;
        float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanV = tanHalf / 1.1f;                  // উপরে লেখার জন্য একটু জায়গা
        float tanH = tanHalf * cam.aspect / 1.05f;
        float ex = world.HalfW + 0.3f, ez = world.HalfH + 0.3f, top = world.WallTop;

        Vector3 target = Vector3.zero;
        float d = 0f;
        for (int pass = 0; pass < 3; pass++)
        {
            d = 0f;
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Corner(i, ex, ez, top) - target;
                float px = Vector3.Dot(p, r), py = Vector3.Dot(p, u), pz = Vector3.Dot(p, f);
                d = Mathf.Max(d, Mathf.Abs(px) / tanH - pz, Mathf.Abs(py) / tanV - pz);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Corner(i, ex, ez, top) - target;
                float sy = Vector3.Dot(p, u) / (Vector3.Dot(p, f) + d);
                yMin = Mathf.Min(yMin, sy);
                yMax = Mathf.Max(yMax, sy);
            }
            target += u * ((yMin + yMax) * 0.5f * d);
        }
        cam.transform.SetPositionAndRotation(target - f * d, rot);
    }

    static Vector3 Corner(int i, float ex, float ez, float top)
    {
        return new Vector3((i & 1) == 0 ? -ex : ex, (i & 2) == 0 ? 0f : top, (i & 4) == 0 ? -ez : ez);
    }

    // ---------------- Win / Lose ----------------
    public void Win()
    {
        if (state != State.Playing) return;
        state = State.Won;
        if (world != null && world.Player != null) world.Player.Ascend(world.GoalPos);
        StartCoroutine(EndRoutine(true));
    }

    public void Lose()
    {
        if (state != State.Playing) return;
        state = State.Lost;
        if (world != null && world.Player != null) world.Player.Shatter();
        StartCoroutine(EndRoutine(false));
    }

    IEnumerator EndRoutine(bool won)
    {
        yield return new WaitForSeconds(1f);
        GameSession.Record(Def.number, won, elapsed);
        SceneManager.LoadScene(GameSession.ResultScene);
    }
}
