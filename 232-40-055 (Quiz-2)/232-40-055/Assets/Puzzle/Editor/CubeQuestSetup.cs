#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// প্রজেক্ট খুললেই Level 1 সিন খোলে।
// Tools > Cube Quest > Rebuild Scenes দিয়ে চারটা সিন + Build Settings আবার তৈরি করা যায়।
[InitializeOnLoad]
public static class CubeQuestSetup
{
    public const string Folder = "Assets/Puzzle/Scenes";
    static readonly string[] LevelTitles = { "Level1_Meadow", "Level2_Canyon", "Level3_Volcano" };

    static CubeQuestSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var active = EditorSceneManager.GetActiveScene();
            string first = Folder + "/" + LevelTitles[0] + ".unity";
            if (string.IsNullOrEmpty(active.path) && !active.isDirty && System.IO.File.Exists(first))
                EditorSceneManager.OpenScene(first);
        };
    }

    [MenuItem("Tools/Cube Quest/Rebuild Scenes")]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Puzzle", "Scenes");
        var scenes = new List<EditorBuildSettingsScene>();

        for (int i = 0; i < LevelTitles.Length; i++)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera();
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            var gmGo = new GameObject("GameManager");
            gmGo.SetActive(false);
            var gm = gmGo.AddComponent<GameManager>();
            gm.levelNumber = i + 1;
            gmGo.SetActive(true);
            gm.FitCamera();

            string path = Folder + "/" + LevelTitles[i] + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = MakeCamera();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            new GameObject("ResultScreen").AddComponent<ResultScreen>();
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.skybox = null;
            string path = Folder + "/Result.unity";
            EditorSceneManager.SaveScene(scene, path);
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        MakeShaderKeepers();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(scenes[0].path);
        Debug.Log("Cube Quest: scenes rebuilt.");
    }

    static Camera MakeCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        go.AddComponent<AudioListener>();
        cam.allowHDR = true;
        cam.allowMSAA = true;
        return cam;
    }

    // Build করার সময় Unity অব্যবহৃত shader variant বাদ দিয়ে দেয়। কোড দিয়ে বানানো material-গুলো
    // যেন build-এও ঠিকমতো দেখায়, তাই Resources-এ কিছু "keeper" material রাখা হয়।
    static void MakeShaderKeepers()
    {
        const string dir = "Assets/Puzzle/Resources";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Puzzle", "Resources");
        var std = Shader.Find("Standard");
        Save(new Material(std), dir + "/Keep_Plain.mat");
        var a = new Material(std); a.EnableKeyword("_NORMALMAP"); Save(a, dir + "/Keep_Normal.mat");
        var b = new Material(std); b.EnableKeyword("_NORMALMAP"); b.EnableKeyword("_EMISSION"); Save(b, dir + "/Keep_NormalEmission.mat");
        var c = new Material(std); c.EnableKeyword("_EMISSION"); Save(c, dir + "/Keep_Emission.mat");
        var add = Shader.Find("Legacy Shaders/Particles/Additive");
        if (add != null) Save(new Material(add), dir + "/Keep_Additive.mat");
        var alpha = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (alpha != null) Save(new Material(alpha), dir + "/Keep_AlphaBlended.mat");
    }

    static void Save(Material m, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }
}
#endif
