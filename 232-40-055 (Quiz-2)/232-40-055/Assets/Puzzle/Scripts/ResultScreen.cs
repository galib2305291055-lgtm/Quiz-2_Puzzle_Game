using UnityEngine;
using UnityEngine.SceneManagement;

// Result scene: সলিড ব্যাকগ্রাউন্ডে শুধু GAME OVER বা YOU WIN।
//   হারলে R চাপলে একই লেভেল আবার শুরু।
//   জিতলে N চাপলে পরের লেভেল (শেষ লেভেলের পর আবার Level 1)।
public class ResultScreen : MonoBehaviour
{
    Canvas canvas;

    void Start()
    {
        if (Application.isPlaying) Build();
    }

    public void Build()
    {
        if (canvas != null) DestroyImmediate(canvas.gameObject);

        bool won = GameSession.HasResult && GameSession.Won;
        bool last = GameSession.Level >= LevelDef.Count;

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        }
        RenderSettings.fog = false;

        canvas = UIKit.MakeCanvas("ResultCanvas", cam, 5f);
        if (!Application.isPlaying) canvas.gameObject.hideFlags = HideFlags.DontSave;
        var center = new Vector2(0.5f, 0.5f);

        UIKit.Panel(canvas.transform, "Background", new Color(0.08f, 0.08f, 0.1f));

        string title = won ? "YOU WIN" : "GAME OVER";
        Color color = won ? new Color(0.35f, 0.85f, 0.4f) : new Color(0.9f, 0.25f, 0.25f);
        UIKit.Label(canvas.transform, "Title", title, 130, color, center, new Vector2(0f, 60f));

        string hint = !won ? "Press R to restart" : last ? "Press N to play again" : "Press N for next level";
        UIKit.Label(canvas.transform, "Hint", hint, 44, new Color(0.85f, 0.85f, 0.85f), center, new Vector2(0f, -70f));
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        bool won = GameSession.HasResult && GameSession.Won;
        if (!won && InputKeys.RestartPressed()) Restart();
        if (won && InputKeys.NextPressed()) Next();
    }

    public void Restart()
    {
        SceneManager.LoadScene(GameSession.SceneForLevel(GameSession.Level));
    }

    public void Next()
    {
        int next = GameSession.Level >= LevelDef.Count ? 1 : GameSession.Level + 1;
        SceneManager.LoadScene(GameSession.SceneForLevel(next));
    }
}
