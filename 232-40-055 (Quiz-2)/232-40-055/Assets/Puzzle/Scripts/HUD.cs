using UnityEngine;
using UnityEngine.UI;

// খেলার সময় উপরে লেভেল নাম্বার আর বাকি সময় দেখায়।
public class HUD : MonoBehaviour
{
    Text timeText;

    public static HUD Create(LevelDef def, Camera cam)
    {
        var canvas = UIKit.MakeCanvas("HUD", cam, 0.5f);
        var hud = canvas.gameObject.AddComponent<HUD>();
        UIKit.Label(canvas.transform, "Level", "Level " + def.number, 44, Color.white,
                    new Vector2(0f, 1f), new Vector2(30f, -20f), TextAnchor.UpperLeft);
        hud.timeText = UIKit.Label(canvas.transform, "Time", "", 44, Color.white,
                    new Vector2(1f, 1f), new Vector2(-30f, -20f), TextAnchor.UpperRight);
        hud.SetTime(def.timeLimit);
        return hud;
    }

    public void SetTime(float secondsLeft)
    {
        timeText.text = "Time " + GameSession.FormatTime(secondsLeft);
        timeText.color = secondsLeft <= 10f ? new Color(1f, 0.35f, 0.3f) : Color.white;
    }
}
