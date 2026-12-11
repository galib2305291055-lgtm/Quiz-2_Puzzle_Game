using System.Collections.Generic;
using UnityEngine;

// LevelDef থেকে লেভেল বানায়: মাটি, মেঝে, দেওয়াল, hazard, goal আর player.
// প্রতিটা world-এর রং, টেক্সচার আর আলো আলাদা।
public class WorldBuilder
{
    public const float Cell = 1.6f;

    readonly LevelDef def;
    readonly Transform root;
    readonly bool preview;
    readonly List<Object> generated;
    readonly System.Random rng;
    int W, H;
    Shader std, additive;

    public float HalfW, HalfH, WallTop;
    public PlayerCube Player;
    public Vector3 GoalPos;

    Material mFloor, mBase, mGround, mWall;
    Material mPatrol, mOrbit, mSpinner, mSpinnerPost, mLava, mLavaRim;
    Material mPlayer, mGoalBase, mGoalRing, mBeam;
    Color goalColor;
    float wallHeight, baseDepth, groundTop;

    public WorldBuilder(LevelDef def, Transform root, bool preview, List<Object> generated)
    {
        this.def = def;
        this.root = root;
        this.preview = preview;
        this.generated = generated;
        rng = new System.Random(1000 + def.number * 97);
    }

    float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

    public void Build()
    {
        W = def.map[0].Length;
        H = def.map.Length;
        HalfW = W * Cell * 0.5f;
        HalfH = H * Cell * 0.5f;

        std = Shader.Find("Standard");
        additive = Shader.Find("Legacy Shaders/Particles/Additive");
        if (additive == null) additive = Shader.Find("Sprites/Default");

        if (def.world == World.Meadow) MeadowMaterials();
        else if (def.world == World.Canyon) CanyonMaterials();
        else VolcanoMaterials();
        CommonMaterials();

        Lighting();
        Terrain();
        Board();
    }

    T Track<T>(T o) where T : Object
    {
        if (preview) o.hideFlags = HideFlags.DontSave;
        generated.Add(o);
        return o;
    }

    TexGen.Set Tex(int size, TexGen.Sampler s, float bump, bool emission = false)
    {
        var set = TexGen.Make(size, s, bump, emission, preview);
        generated.Add(set.albedo);
        generated.Add(set.normal);
        if (set.emission != null) generated.Add(set.emission);
        return set;
    }

    Material Std(Color color, TexGen.Set set, Vector2 tiling, float smooth, float metal = 0f, Color? emission = null)
    {
        var m = Track(new Material(std));
        m.color = color;
        if (set != null)
        {
            m.mainTexture = set.albedo;
            m.mainTextureScale = tiling;
            m.SetTexture("_BumpMap", set.normal);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            if (set != null && set.emission != null) m.SetTexture("_EmissionMap", set.emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        return m;
    }

    // ---------------- materials ----------------
    void MeadowMaterials()
    {
        var grass = Tex(256, TexGen.Grass, 5f);
        var cobble = Tex(256, TexGen.Cobble, 7f);
        var hedge = Tex(256, TexGen.Hedge, 6f);
        var rock = Tex(256, TexGen.MossyRock, 6f);

        mGround = Std(Color.white, grass, new Vector2(70, 70), 0.06f);
        mFloor = Std(new Color(0.86f, 0.84f, 0.8f), cobble, new Vector2(W, H), 0.2f);
        mBase = Std(new Color(0.85f, 0.82f, 0.76f), rock, new Vector2(6, 1), 0.15f);
        mWall = Std(Color.white, hedge, Vector2.one, 0.1f);
        mPatrol = Std(Color.white, rock, Vector2.one, 0.2f);
        mOrbit = Std(new Color(0.8f, 0.78f, 0.74f), rock, Vector2.one, 0.2f);

        wallHeight = 1.25f; baseDepth = 0.6f; groundTop = -0.03f;
        goalColor = new Color(1f, 0.82f, 0.3f);
    }

    void CanyonMaterials()
    {
        var sand = Tex(256, TexGen.Sand, 4f);
        var flag = Tex(256, TexGen.Flagstone, 7f);
        var blocks = Tex(256, TexGen.SandstoneBlocks, 8f);
        var wood = Tex(128, TexGen.Wood, 5f);
        var rock = Tex(256, (float u, float v, out Color a, out float h, out Color e) =>
            TexGen.Rock(u, v, new Color(0.80f, 0.52f, 0.32f), 201, out a, out h, out e), 6f);

        mGround = Std(Color.white, sand, new Vector2(60, 60), 0.12f);
        mFloor = Std(Color.white, flag, new Vector2(W, H), 0.18f);
        mBase = Std(new Color(0.8f, 0.7f, 0.6f), rock, new Vector2(6, 1), 0.1f);
        mWall = Std(Color.white, blocks, Vector2.one, 0.12f);
        mPatrol = Std(Color.white, rock, Vector2.one, 0.15f);
        mOrbit = Std(new Color(0.75f, 0.55f, 0.3f), null, Vector2.one, 0.6f, 0.85f);
        mSpinner = Std(Color.white, wood, new Vector2(3, 1), 0.2f);
        mSpinnerPost = Std(new Color(0.55f, 0.5f, 0.46f), wood, Vector2.one, 0.25f);

        wallHeight = 1.35f; baseDepth = 0.8f; groundTop = -0.03f;
        goalColor = new Color(0.25f, 0.95f, 0.88f);
    }

    void VolcanoMaterials()
    {
        var lava = Tex(256, TexGen.Lava, 4f, true);
        var tiles = Tex(256, TexGen.ObsidianTiles, 8f, true);
        var basalt = Tex(256, TexGen.Basalt, 7f, true);
        var iron = Tex(128, TexGen.HotIron, 3f, true);
        var rock = Tex(256, (float u, float v, out Color a, out float h, out Color e) =>
            TexGen.Rock(u, v, new Color(0.17f, 0.15f, 0.14f), 301, out a, out h, out e), 7f);

        mGround = Std(Color.white, lava, new Vector2(30, 30), 0.6f, 0f, new Color(2.2f, 2.2f, 2.2f));
        mFloor = Std(Color.white, tiles, new Vector2(W, H), 0.5f, 0.1f, new Color(0.55f, 0.55f, 0.55f));
        mBase = Std(Color.white, rock, new Vector2(6, 2), 0.2f);
        mWall = Std(new Color(2.2f, 1.9f, 1.8f), basalt, Vector2.one, 0.3f, 0f, new Color(3.5f, 3.5f, 3.5f));
        mPatrol = Std(Color.white, basalt, Vector2.one, 0.3f, 0f, new Color(3f, 3f, 3f));
        mOrbit = Std(Color.white, lava, Vector2.one, 0.7f, 0f, new Color(4f, 4f, 4f));
        mSpinner = Std(Color.white, iron, new Vector2(4, 1), 0.45f, 0.6f, new Color(2.2f, 2.2f, 2.2f));
        mSpinnerPost = Std(Color.white, rock, Vector2.one, 0.25f);
        mLava = Std(Color.white, lava, new Vector2(0.5f, 0.5f), 0.7f, 0f, new Color(4f, 4f, 4f));
        mLavaRim = Std(new Color(0.6f, 0.55f, 0.5f), rock, Vector2.one, 0.2f);

        wallHeight = 1.45f; baseDepth = 2.4f; groundTop = -1.5f;
        goalColor = new Color(0.45f, 0.82f, 1f);
    }

    void CommonMaterials()
    {
        var tech = Tex(128, TexGen.TechPanel, 4f, true);
        mPlayer = Std(Color.white, tech, Vector2.one, 0.7f, 0.65f, new Color(1.6f, 1.6f, 1.6f));
        mGoalBase = Std(new Color(0.18f, 0.19f, 0.22f), null, Vector2.one, 0.75f, 0.8f);
        mGoalRing = Std(goalColor, null, Vector2.one, 0.6f, 0f, goalColor * 2f);
        var beamTex = Track(TexGen.Simple(64, preview, (u, v) => new Color(1f, 1f, 1f, Mathf.Pow(1f - v, 1.6f))));
        mBeam = Track(new Material(additive));
        mBeam.mainTexture = beamTex;
        if (mBeam.HasProperty("_TintColor")) mBeam.SetColor("_TintColor", new Color(goalColor.r, goalColor.g, goalColor.b, 0.45f));
    }

    // ---------------- light, fog ----------------
    void Lighting()
    {
        Light sun = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && !l.transform.IsChildOf(root)) { sun = l; break; }
        if (sun == null)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(root, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = 0.04f;
        sun.shadowNormalBias = 0.3f;

        Color bg;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.fog = false;
        if (def.world == World.Meadow)
        {
            sun.transform.rotation = Quaternion.Euler(60f, -35f, 0f);
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.2f;
            sun.shadowStrength = 0.6f;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.66f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.52f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.16f);
            bg = new Color(0.3f, 0.45f, 0.2f);
        }
        else if (def.world == World.Canyon)
        {
            sun.transform.rotation = Quaternion.Euler(55f, -62f, 0f);
            sun.color = new Color(1f, 0.8f, 0.6f);
            sun.intensity = 1.3f;
            sun.shadowStrength = 0.65f;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.58f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.42f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.19f, 0.11f);
            bg = new Color(0.8f, 0.6f, 0.4f);
        }
        else
        {
            sun.transform.rotation = Quaternion.Euler(65f, 28f, 0f);
            sun.color = new Color(0.95f, 0.5f, 0.3f);
            sun.intensity = 0.8f;
            sun.shadowStrength = 0.7f;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.10f, 0.10f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.09f, 0.05f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.14f, 0.03f);
            bg = new Color(0.25f, 0.06f, 0.02f);
        }
        RenderSettings.skybox = null;
        RenderSettings.sun = sun;
        QualitySettings.shadowDistance = 90f;
        QualitySettings.pixelLightCount = 8;

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.farClipPlane = 300f;
        }
    }

    void Terrain()
    {
        var ground = Prim(PrimitiveType.Cube, "Ground", mGround, false);
        ground.transform.position = new Vector3(0f, groundTop - 0.5f, 0f);
        ground.transform.localScale = new Vector3(300f, 1f, 300f);
        if (def.world == World.Volcano && !preview) ground.AddComponent<TextureScroller>();

        float pad = def.world == World.Volcano ? 1.4f : 0.7f;
        var bas = Prim(PrimitiveType.Cube, "Base", mBase, false);
        bas.transform.position = new Vector3(0f, -0.06f - baseDepth * 0.5f, 0f);
        bas.transform.localScale = new Vector3(W * Cell + pad * 2f, baseDepth, H * Cell + pad * 2f);
    }

    // ---------------- board ----------------
    Vector3 CellPos(int r, int c)
    {
        return new Vector3((c - (W - 1) * 0.5f) * Cell, 0f, ((H - 1) * 0.5f - r) * Cell);
    }

    char At(int r, int c)
    {
        if (r < 0 || r >= H || c < 0 || c >= W) return '#';
        return def.map[r][c];
    }

    bool PatrolOpen(int r, int c)
    {
        char ch = At(r, c);
        return ch != '#' && ch != 'L' && ch != 'G' && ch != 'S';
    }

    void Board()
    {
        var floor = Prim(PrimitiveType.Cube, "Floor", mFloor, true);
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        floor.transform.localScale = new Vector3(W * Cell, 0.1f, H * Cell);

        WallTop = wallHeight;
        Vector3 start = Vector3.zero;
        int orbits = 0, spinners = 0;
        for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                Vector3 p = CellPos(r, c);
                switch (At(r, c))
                {
                    case '#': Wall(p); break;
                    case 'S': start = p; break;
                    case 'G': Goal(p); break;
                    case 'h': Patrol(r, c, p, true); break;
                    case 'v': Patrol(r, c, p, false); break;
                    case 'o': Orbiter(p, orbits++); break;
                    case 'x': Spinner(p, spinners++); break;
                    case 'L': LavaTile(p); break;
                }
            }
        MakePlayer(start);
    }

    void Wall(Vector3 p)
    {
        var w = Prim(PrimitiveType.Cube, "Wall", mWall, true);
        w.transform.position = p + Vector3.up * (wallHeight * 0.5f);
        w.transform.localScale = new Vector3(Cell + 0.02f, wallHeight, Cell + 0.02f);
    }

    void Goal(Vector3 p)
    {
        GoalPos = p;
        var g = new GameObject("Goal");
        g.transform.SetParent(root, false);
        g.transform.position = p;

        var ring = Prim(PrimitiveType.Cylinder, "Ring", mGoalRing, false, g.transform);
        ring.transform.localPosition = new Vector3(0f, 0.015f, 0f);
        ring.transform.localScale = new Vector3(1.45f, 0.015f, 1.45f);
        var pad = Prim(PrimitiveType.Cylinder, "Pad", mGoalBase, false, g.transform);
        pad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        pad.transform.localScale = new Vector3(1.2f, 0.04f, 1.2f);
        var core = Prim(PrimitiveType.Cylinder, "Core", mGoalRing, false, g.transform);
        core.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        core.transform.localScale = new Vector3(0.6f, 0.03f, 0.6f);

        var beam = Prim(PrimitiveType.Cylinder, "Beam", mBeam, false, g.transform);
        beam.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        beam.transform.localScale = new Vector3(1.05f, 1.2f, 1.05f);
        beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lightGo = new GameObject("GoalLight");
        lightGo.transform.SetParent(g.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        var lt = lightGo.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = goalColor;
        lt.range = 5f;
        lt.intensity = 2f;

        if (!preview)
        {
            var trig = g.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1f, 0f);
            trig.size = new Vector3(1f, 2f, 1f);
            g.AddComponent<GoalZone>();
        }
    }

    void MakePlayer(Vector3 p)
    {
        var g = new GameObject("Player");
        g.transform.SetParent(root, false);
        g.transform.position = p + Vector3.up * 0.41f;
        var body = Prim(PrimitiveType.Cube, "Body", mPlayer, false, g.transform);
        body.transform.localScale = Vector3.one * 0.8f;

        if (!preview)
        {
            var bc = g.AddComponent<BoxCollider>();
            bc.size = Vector3.one * 0.8f;
            g.AddComponent<Rigidbody>();
            Player = g.AddComponent<PlayerCube>();
            Player.speed = def.playerSpeed;
            Player.body = body.transform;
            Player.material = mPlayer;
        }
    }

    // ---------------- hazards ----------------
    GameObject HazardRoot(string name, Vector3 pos)
    {
        var g = new GameObject(name);
        g.transform.SetParent(root, false);
        g.transform.position = pos;
        return g;
    }

    Hazard AttachHazard(GameObject g)
    {
        if (preview) return null;
        var rb = g.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        return g.AddComponent<Hazard>();
    }

    void Patrol(int r, int c, Vector3 p, bool horizontal)
    {
        int a = horizontal ? c : r, b = a;
        if (horizontal)
        {
            while (PatrolOpen(r, a - 1)) a--;
            while (PatrolOpen(r, b + 1)) b++;
        }
        else
        {
            while (PatrolOpen(a - 1, c)) a--;
            while (PatrolOpen(b + 1, c)) b++;
        }
        Vector3 pa = horizontal ? CellPos(r, a) : CellPos(a, c);
        Vector3 pb = horizontal ? CellPos(r, b) : CellPos(b, c);

        const float radius = 0.55f;
        var g = HazardRoot("Boulder", p + Vector3.up * radius);
        var vis = Prim(PrimitiveType.Sphere, "Mesh", mPatrol, false, g.transform);
        vis.transform.localScale = Vector3.one * radius * 2f;
        vis.transform.localRotation = Quaternion.Euler(R(0, 360), R(0, 360), R(0, 360));

        var col = g.AddComponent<SphereCollider>();
        col.radius = radius * 0.95f;
        var hz = AttachHazard(g);
        if (hz == null) return;
        hz.mode = Hazard.Mode.Patrol;
        hz.pointA = pa + Vector3.up * radius;
        hz.pointB = pb + Vector3.up * radius;
        hz.speed = 3.2f * def.hazardSpeed;
        hz.phase = R(0.2f, 0.8f);
        hz.visual = vis.transform;
        hz.rollRadius = radius;
    }

    void Orbiter(Vector3 p, int index)
    {
        const float y = 0.5f, radius = 0.42f;
        float orbit = Cell * 0.9f;
        float start = R(0f, 360f);
        var g = HazardRoot("Orbiter", p + Vector3.up * y);
        var vis = Prim(PrimitiveType.Sphere, "Mesh", mOrbit, false, g.transform);
        vis.transform.localScale = Vector3.one * radius * 2f;
        if (def.world == World.Volcano)
        {
            var lt = new GameObject("Light").AddComponent<Light>();
            lt.transform.SetParent(g.transform, false);
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.5f, 0.15f);
            lt.range = 3f;
            lt.intensity = 2f;
        }
        float a = start * Mathf.Deg2Rad;
        g.transform.position = p + Vector3.up * y + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * orbit;

        var col = g.AddComponent<SphereCollider>();
        col.radius = radius * 0.95f;
        var hz = AttachHazard(g);
        if (hz == null) return;
        hz.mode = Hazard.Mode.Orbit;
        hz.center = p + Vector3.up * y;
        hz.radius = orbit;
        hz.angle = start;
        hz.speed = 115f * def.hazardSpeed * (index % 2 == 0 ? 1f : -1f);
        hz.visual = vis.transform;
        hz.rollRadius = radius;
    }

    void Spinner(Vector3 p, int index)
    {
        float arm = Cell * 1.9f;
        var g = HazardRoot("Spinner", p);
        g.transform.rotation = Quaternion.Euler(0f, R(0f, 180f), 0f);

        var post = Prim(PrimitiveType.Cylinder, "Post", mSpinnerPost, false, g.transform);
        post.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        post.transform.localScale = new Vector3(0.45f, 0.4f, 0.45f);

        var bar = Prim(PrimitiveType.Cube, "Bar", mSpinner, true, g.transform);
        bar.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        bar.transform.localScale = new Vector3(arm * 2f, 0.3f, 0.3f);

        var hz = AttachHazard(g);
        if (hz == null) return;
        hz.mode = Hazard.Mode.Spin;
        hz.angle = g.transform.eulerAngles.y;
        hz.speed = 62f * def.hazardSpeed * (index % 2 == 0 ? 1f : -1f);
    }

    void LavaTile(Vector3 p)
    {
        var rim = Prim(PrimitiveType.Cube, "LavaRim", mLavaRim, false);
        rim.transform.position = p + Vector3.up * 0.01f;
        rim.transform.localScale = new Vector3(Cell, 0.02f, Cell);
        var lava = Prim(PrimitiveType.Cube, "Lava", mLava, false);
        lava.transform.position = p + Vector3.up * 0.02f;
        lava.transform.localScale = new Vector3(Cell * 0.9f, 0.03f, Cell * 0.9f);
        if (preview) return;
        var trig = lava.AddComponent<BoxCollider>();
        trig.isTrigger = true;
        trig.size = new Vector3(0.76f, 60f, 0.76f);
        lava.AddComponent<Hazard>().mode = Hazard.Mode.Static;
    }

    GameObject Prim(PrimitiveType type, string name, Material m, bool keepCollider, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent != null ? parent : root, false);
        if (!keepCollider)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }
}
