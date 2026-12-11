using UnityEngine;

// কোনো ছবি ফাইল ছাড়াই কোড দিয়ে রিয়েলিস্টিক টেক্সচার (albedo + normal map + emission) তৈরি করে।
// সব টেক্সচার tileable, তাই বড় জায়গায় repeat করলেও জোড়া দেখা যায় না।
public static class TexGen
{
    public delegate void Sampler(float u, float v, out Color albedo, out float height, out Color emission);

    public class Set
    {
        public Texture2D albedo, normal, emission;
    }

    // ---------------- Noise ----------------
    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    static int Wrap(int a, int p)
    {
        int r = a % p;
        return r < 0 ? r + p : r;
    }

    static float Value(float x, float y, int px, int py, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int xa = Wrap(x0, px), xb = Wrap(x0 + 1, px), ya = Wrap(y0, py), yb = Wrap(y0 + 1, py);
        float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed);
        float c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    public static float Fbm(float u, float v, int fx, int fy, int octaves, int seed)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Value(u * fx, v * fy, fx, fy, seed + i * 31) * amp;
            norm += amp;
            amp *= 0.5f;
            fx *= 2;
            fy *= 2;
        }
        return sum / norm;
    }

    public static float Fbm(float u, float v, int f, int octaves, int seed)
    {
        return Fbm(u, v, f, f, octaves, seed);
    }

    public static void Voronoi(float u, float v, int cells, int seed, out float f1, out float f2, out int id)
    {
        float x = u * cells, y = v * cells;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        f1 = 9f; f2 = 9f; id = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                int wx = Wrap(gx, cells), wy = Wrap(gy, cells);
                float px = gx + 0.12f + 0.76f * Hash(wx, wy, seed);
                float py = gy + 0.12f + 0.76f * Hash(wx, wy, seed + 7);
                float ddx = px - x, ddy = py - y;
                float d = Mathf.Sqrt(ddx * ddx + ddy * ddy);
                if (d < f1) { f2 = f1; f1 = d; id = wx + wy * cells; }
                else if (d < f2) f2 = d;
            }
    }

    static float Frac(float x) { return x - Mathf.Floor(x); }
    static float S(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }

    // ---------------- Texture builders ----------------
    public static Set Make(int size, Sampler sampler, float bump, bool emission, bool dontSave)
    {
        int n = size * size;
        var alb = new Color[n];
        var hgt = new float[n];
        var em = emission ? new Color[n] : null;
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float u = (i + 0.5f) / size, v = (j + 0.5f) / size;
                sampler(u, v, out Color a, out float h, out Color e);
                a.a = 1f;
                alb[j * size + i] = a;
                hgt[j * size + i] = h;
                if (em != null) { e.a = 1f; em[j * size + i] = e; }
            }

        var nrm = new Color[n];
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float l = hgt[j * size + Wrap(i - 1, size)], r = hgt[j * size + Wrap(i + 1, size)];
                float d = hgt[Wrap(j - 1, size) * size + i], t = hgt[Wrap(j + 1, size) * size + i];
                var nv = new Vector3((l - r) * bump, (d - t) * bump, 1f).normalized;
                nrm[j * size + i] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
            }

        var set = new Set
        {
            albedo = NewTex(size, false, dontSave, alb),
            normal = NewTex(size, true, dontSave, nrm),
        };
        if (em != null) set.emission = NewTex(size, false, dontSave, em);
        return set;
    }

    public static Texture2D Simple(int size, bool dontSave, System.Func<float, float, Color> f)
    {
        var px = new Color[size * size];
        for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
                px[j * size + i] = f((i + 0.5f) / size, (j + 0.5f) / size);
        var t = NewTex(size, false, dontSave, px);
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    static Texture2D NewTex(int size, bool linear, bool dontSave, Color[] px)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8,
        };
        if (dontSave) t.hideFlags = HideFlags.DontSave;
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    // ================= Surfaces =================

    // ---- Meadow ----
    public static void Grass(float u, float v, out Color a, out float h, out Color e)
    {
        float n = Fbm(u, v, 6, 5, 11);
        float blades = Fbm(u, v, 48, 2, 12);
        float patch = Fbm(u, v, 2, 3, 13);
        var dark = new Color(0.12f, 0.25f, 0.06f);
        var light = new Color(0.34f, 0.50f, 0.15f);
        var dry = new Color(0.50f, 0.48f, 0.22f);
        a = Color.Lerp(dark, light, n * 0.75f + blades * 0.45f);
        a = Color.Lerp(a, dry, S(0.55f, 0.8f, patch) * 0.35f);
        h = blades * 0.75f + n * 0.25f;
        e = Color.black;
    }

    public static void Cobble(float u, float v, out Color a, out float h, out Color e)
    {
        Voronoi(u, v, 3, 21, out float f1, out float f2, out int id);
        float edge = f2 - f1;
        float stone = S(0.03f, 0.14f, edge);
        float tint = Hash(id, 7, 22);
        float det = Fbm(u, v, 16, 4, 23);
        Color sc = Color.Lerp(new Color(0.52f, 0.49f, 0.44f), new Color(0.74f, 0.70f, 0.62f), tint);
        sc *= 0.82f + 0.32f * det;
        Color mortar = Color.Lerp(new Color(0.24f, 0.21f, 0.17f), new Color(0.20f, 0.30f, 0.10f), Fbm(u, v, 8, 3, 24));
        a = Color.Lerp(mortar, sc, stone);
        h = stone * (0.55f + 0.45f * Mathf.Sqrt(Mathf.Clamp01(edge * 3f))) + det * 0.1f;
        e = Color.black;
    }

    public static void Hedge(float u, float v, out Color a, out float h, out Color e)
    {
        Voronoi(u, v, 12, 31, out float f1, out float f2, out int id);
        float n = Fbm(u, v, 6, 4, 32);
        float shade = S(0.02f, 0.3f, f2 - f1);
        Color c = Color.Lerp(new Color(0.05f, 0.15f, 0.04f), new Color(0.22f, 0.42f, 0.11f), Hash(id, 3, 33) * 0.6f + n * 0.5f);
        a = Color.Lerp(c * 0.4f, c, shade);
        h = (1f - f1) * 0.7f + n * 0.3f;
        e = Color.black;
    }

    public static void Rock(float u, float v, Color tint, int seed, out Color a, out float h, out Color e)
    {
        float n = Fbm(u, v, 4, 6, seed);
        Voronoi(u, v, 5, seed + 3, out float f1, out float f2, out int id);
        float crack = 1f - S(0f, 0.06f, f2 - f1);
        a = tint * (0.62f + 0.55f * n) * (1f - crack * 0.45f);
        h = n * 0.85f - crack * 0.25f;
        e = Color.black;
    }

    public static void MossyRock(float u, float v, out Color a, out float h, out Color e)
    {
        Rock(u, v, new Color(0.55f, 0.53f, 0.48f), 51, out a, out h, out e);
        float moss = S(0.5f, 0.68f, Fbm(u, v, 3, 4, 52));
        a = Color.Lerp(a, new Color(0.20f, 0.33f, 0.10f) * (0.7f + 0.5f * h), moss * 0.8f);
    }

    // ---- Canyon ----
    public static void Sand(float u, float v, out Color a, out float h, out Color e)
    {
        float warp = Fbm(u, v, 3, 3, 71);
        float rip = Mathf.Sin((v * 10f + warp * 2.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
        float grain = Fbm(u, v, 64, 2, 72);
        float big = Fbm(u, v, 2, 3, 73);
        a = Color.Lerp(new Color(0.76f, 0.56f, 0.34f), new Color(0.93f, 0.76f, 0.52f), big * 0.6f + rip * 0.25f + grain * 0.25f);
        h = rip * 0.55f + grain * 0.45f;
        e = Color.black;
    }

    public static void SandstoneBlocks(float u, float v, out Color a, out float h, out Color e)
    {
        const int rows = 4;
        int row = Mathf.FloorToInt(v * rows);
        float off = (row % 2) * 0.5f;
        float bx = u * 2f + off;
        int col = Mathf.FloorToInt(bx) % 2;
        float bu = Frac(bx), bv = Frac(v * rows);
        float d = Mathf.Min(Mathf.Min(bu, 1f - bu) * 0.5f, Mathf.Min(bv, 1f - bv) * 0.25f);
        float block = S(0.004f, 0.022f, d);
        float band = Mathf.Sin((v * 24f + Fbm(u, v, 3, 3, 81) * 4f) * Mathf.PI * 2f) * 0.5f + 0.5f;
        float weather = Fbm(u, v, 8, 5, 82);
        float hue = Hash(col, row & 3, 83);
        Color c = Color.Lerp(new Color(0.48f, 0.22f, 0.12f), new Color(0.74f, 0.42f, 0.25f), band * 0.45f + hue * 0.35f + weather * 0.3f);
        Color mortar = new Color(0.30f, 0.17f, 0.10f);
        a = Color.Lerp(mortar, c, block);
        h = block * (0.75f + 0.25f * weather);
        e = Color.black;
    }

    public static void Flagstone(float u, float v, out Color a, out float h, out Color e)
    {
        Voronoi(u, v, 2, 101, out float f1, out float f2, out int id);
        float edge = f2 - f1;
        float stone = S(0.02f, 0.08f, edge);
        float det = Fbm(u, v, 12, 5, 102);
        Color sc = Color.Lerp(new Color(0.74f, 0.64f, 0.50f), new Color(0.92f, 0.84f, 0.70f), Hash(id, 1, 103) * 0.6f + det * 0.4f);
        Color gap = new Color(0.62f, 0.50f, 0.36f) * (0.85f + 0.2f * Fbm(u, v, 32, 2, 104));
        a = Color.Lerp(gap, sc, stone);
        h = stone * (0.8f + 0.2f * det);
        e = Color.black;
    }

    public static void Wood(float u, float v, out Color a, out float h, out Color e)
    {
        float grain = Fbm(u, v, 2, 24, 4, 121);
        float ring = Mathf.Sin((u * 3f + grain * 1.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
        a = Color.Lerp(new Color(0.28f, 0.16f, 0.08f), new Color(0.55f, 0.36f, 0.20f), ring * 0.5f + grain * 0.5f);
        h = grain;
        e = Color.black;
    }

    // ---- Volcano ----
    public static void Basalt(float u, float v, out Color a, out float h, out Color e)
    {
        Voronoi(u, v, 4, 131, out float f1, out float f2, out int id);
        float edge = f2 - f1;
        float crack = 1f - S(0f, 0.045f, edge);
        float n = Fbm(u, v, 6, 5, 132);
        a = new Color(0.075f, 0.068f, 0.064f) * (0.7f + 0.7f * n);
        a = Color.Lerp(a, new Color(0.25f, 0.06f, 0.02f), crack * 0.8f);
        float glow = crack * (0.35f + 0.65f * Hash(id, 2, 133)) * S(0.3f, 0.6f, Fbm(u, v, 3, 3, 134));
        e = new Color(1f, 0.32f, 0.05f) * glow;
        h = S(0f, 0.12f, edge) * 0.7f + n * 0.3f;
    }

    public static void ObsidianTiles(float u, float v, out Color a, out float h, out Color e)
    {
        float d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float tile = S(0.006f, 0.035f, d);
        float n = Fbm(u, v, 8, 5, 141);
        int id = 0;
        Voronoi(u, v, 6, 142, out float f1, out float f2, out int _);
        float scratch = 1f - S(0f, 0.03f, f2 - f1);
        a = new Color(0.11f, 0.095f, 0.09f) * (0.75f + 0.5f * n + 0.25f * Hash(id, 9, 143));
        a = Color.Lerp(a, new Color(0.05f, 0.04f, 0.04f), scratch * 0.6f);
        a = Color.Lerp(new Color(0.30f, 0.08f, 0.02f), a, tile);
        e = new Color(1f, 0.30f, 0.04f) * (1f - tile) * 0.9f;
        h = tile * (0.85f + 0.15f * n) - scratch * 0.1f;
    }

    public static void Lava(float u, float v, out Color a, out float h, out Color e)
    {
        float t = Fbm(u, v, 3, 5, 151);
        Voronoi(u, v, 5, 152, out float f1, out float f2, out int id);
        float crust = S(0.05f, 0.18f, f2 - f1) * S(0.62f, 0.4f, t);
        float hot = S(0.35f, 0.75f, t);
        Color molten = Color.Lerp(new Color(0.9f, 0.22f, 0.02f), new Color(1f, 0.78f, 0.25f), hot);
        Color rock = new Color(0.10f, 0.04f, 0.02f) * (0.7f + 0.6f * Fbm(u, v, 16, 3, 153));
        a = Color.Lerp(molten, rock, crust);
        e = molten * (1f - crust) * (0.6f + 0.8f * hot);
        h = crust * 0.8f + (1f - hot) * 0.2f;
    }

    public static void HotIron(float u, float v, out Color a, out float h, out Color e)
    {
        float n = Fbm(u, v, 16, 4, 4, 161);
        a = new Color(0.16f, 0.14f, 0.13f) * (0.7f + 0.5f * n);
        float glow = S(0.45f, 0.75f, Fbm(u, v, 4, 3, 162));
        e = new Color(1f, 0.35f, 0.05f) * glow * 0.9f;
        h = n * 0.5f;
    }

    // ---- Player ----
    public static void TechPanel(float u, float v, out Color a, out float h, out Color e)
    {
        float d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float brushed = Fbm(u, v, 2, 64, 3, 171);
        a = new Color(0.16f, 0.18f, 0.22f) * (0.8f + 0.4f * brushed);
        float edge = 1f - S(0.05f, 0.075f, d);
        float bevel = S(0.075f, 0.11f, d);
        float cu = Mathf.Abs(u - 0.5f), cv = Mathf.Abs(v - 0.5f);
        float box = Mathf.Max(cu, cv);
        float core = (box > 0.16f && box < 0.2f) ? 1f : 0f;
        float dot = box < 0.06f ? 1f : 0f;
        float glowMask = Mathf.Max(edge, Mathf.Max(core, dot));
        a = Color.Lerp(a, new Color(0.1f, 0.6f, 0.7f), glowMask);
        e = new Color(0.2f, 0.9f, 1f) * Mathf.Max(edge, Mathf.Max(core, dot) * 0.8f);
        h = bevel * 0.6f + brushed * 0.1f - core * 0.2f;
    }
}
