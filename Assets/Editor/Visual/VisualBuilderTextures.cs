using System.IO;
using UnityEditor;
using UnityEngine;

// Texturas procedurais (todas se repetem sem emenda).
public static partial class VisualBuilder
{
    static Texture2D asphaltTex, asphaltNormal, grassTex, gravelTex, gravelNormal, concreteTex, crowdTex, windowTex, adsTex, smokeTex, skidTex;
    static readonly Texture2D[] liveryTex = new Texture2D[2];

    static void BuildTextures()
    {
        asphaltTex = Asphalt(1024, out var asphaltHeight);
        asphaltNormal = NormalFromHeight("Asfalto_normal", asphaltHeight, 1024, 2.2f);
        grassTex = Grass(512);
        gravelTex = Gravel(512, out var gravelHeight);
        gravelNormal = NormalFromHeight("Brita_normal", gravelHeight, 512, 3f);
        concreteTex = Concrete(256);
        crowdTex = Crowd(512, 128);
        windowTex = Windows(256, 256);
        adsTex = Ads(1024, 128);
        smokeTex = Smoke(64);
        skidTex = Skid(32);
        liveryTex[0] = Livery("Pintura_J1", UIColor(0));
        liveryTex[1] = Livery("Pintura_J2", UIColor(1));
    }
    static Color UIColor(int i) => i == 0 ? new Color32(214, 28, 38, 255) : new Color32(28, 96, 230, 255);

    // ---------- Ruído periódico (repete a cada "period" células) ----------
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }
    static float ValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int ax = ((x0 % period) + period) % period, ay = ((y0 % period) + period) % period;
        int bx = (ax + 1) % period, by = (ay + 1) % period;
        float a = Hash(ax, ay, seed), b = Hash(bx, ay, seed), c = Hash(ax, by, seed), d = Hash(bx, by, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }
    static float Fbm(float u, float v, int period, int octaves, int seed)
    {
        float sum = 0, amp = .5f, norm = 0;
        for (int o = 0; o < octaves; o++)
        {
            sum += ValueNoise(u * period, v * period, period, seed + o * 31) * amp;
            norm += amp; amp *= .5f; period *= 2;
        }
        return sum / norm;
    }

    static Texture2D SaveTex(string name, Color32[] pixels, int w, int h, bool normal = false, bool clamp = false)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels); tex.Apply();
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 8;
        importer.alphaIsTransparency = !normal;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D NormalFromHeight(string name, float[] height, int size, float strength)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float l = height[y * size + (x - 1 + size) % size], r = height[y * size + (x + 1) % size];
                float d = height[((y - 1 + size) % size) * size + x], u = height[((y + 1) % size) * size + x];
                var n = new Vector3((l - r) * strength, (d - u) * strength, 1).normalized;
                px[y * size + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
            }
        return SaveTex(name, px, size, size, true);
    }

    static Texture2D Asphalt(int size, out float[] height)
    {
        var px = new Color32[size * size]; height = new float[size * size];
        var rnd = new System.Random(11);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float patches = Fbm(u, v, 3, 3, 5) - .5f;
                float grain = Fbm(u, v, 128, 2, 9) - .5f;
                float g = .21f + patches * .07f + grain * .09f;
                float speck = 0;
                double r = rnd.NextDouble();
                if (r < .045) speck = .16f; else if (r < .08) speck = -.07f;
                g += speck;
                height[y * size + x] = grain * .6f + speck * 1.5f;
                px[y * size + x] = new Color(g * .96f, g * .98f, g * 1.04f, 1);
            }
        return SaveTex("Asfalto", px, size, size);
    }
    static Texture2D Grass(int size)
    {
        var px = new Color32[size * size];
        var rnd = new System.Random(3);
        Color dark = new Color(.16f, .33f, .11f), light = new Color(.33f, .52f, .19f), dry = new Color(.52f, .55f, .27f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float big = Fbm(u, v, 4, 3, 21);
                float blades = Fbm(u, v, 96, 2, 33);
                Color c = Color.Lerp(dark, light, Mathf.SmoothStep(.25f, .75f, big));
                c = Color.Lerp(c, dry, Mathf.Clamp01((Fbm(u, v, 2, 2, 77) - .62f) * 3f) * .6f);
                c *= .82f + blades * .36f + (rnd.NextDouble() < .04 ? .12f : 0);
                c.a = 1;
                px[y * size + x] = c;
            }
        return SaveTex("Grama", px, size, size);
    }
    static Texture2D Gravel(int size, out float[] height)
    {
        var px = new Color32[size * size]; height = new float[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                // "Pedras": células de ruído com tons diferentes.
                float cell = ValueNoise(u * 96, v * 96, 96, 41);
                float edge = Fbm(u, v, 192, 1, 43);
                float tone = .48f + cell * .22f + (Fbm(u, v, 4, 2, 47) - .5f) * .1f;
                height[y * size + x] = cell * .8f + edge * .2f;
                px[y * size + x] = new Color(tone * 1.08f, tone, tone * .82f, 1);
            }
        return SaveTex("Brita", px, size, size);
    }
    static Texture2D Concrete(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float g = .78f + (Fbm(u, v, 8, 4, 61) - .5f) * .12f + (Fbm(u, v, 64, 1, 63) - .5f) * .06f;
                px[y * size + x] = new Color(g, g, g * .98f, 1);
            }
        return SaveTex("Concreto", px, size, size);
    }
    static Texture2D Crowd(int w, int h)
    {
        var px = new Color32[w * h];
        var rnd = new System.Random(7);
        Color seat = new Color(.08f, .16f, .32f);
        for (int i = 0; i < px.Length; i++) px[i] = seat;
        Color[] shirts = { new Color(1f, .85f, .1f), new Color(.1f, .62f, .25f), new Color(.92f, .92f, .95f), new Color(.85f, .12f, .1f),
                           new Color(.15f, .35f, .85f), new Color(.08f, .08f, .1f), new Color(1f, .5f, .1f), new Color(.6f, .2f, .7f) };
        Color[] skins = { new Color(.95f, .78f, .62f), new Color(.82f, .6f, .42f), new Color(.6f, .4f, .26f), new Color(.38f, .24f, .15f) };
        int slots = 7; float slotW = w / (float)slots;
        for (int s = 0; s < slots; s++)
        {
            if (rnd.NextDouble() < .1) continue; // cadeira vazia
            float cx = (s + .5f) * slotW + (float)(rnd.NextDouble() - .5) * slotW * .2f;
            Color shirt = shirts[rnd.Next(shirts.Length)], skin = skins[rnd.Next(skins.Length)];
            bool arms = rnd.NextDouble() < .25;
            float bodyW = slotW * (.32f + (float)rnd.NextDouble() * .08f), bodyTop = h * (.62f + (float)rnd.NextDouble() * .06f);
            float headR = h * .13f, headY = bodyTop + headR * .9f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx, dy = y;
                    bool body = Mathf.Abs(dx) < bodyW && dy < bodyTop && (dy < bodyTop - bodyW * .3f || Mathf.Abs(dx) < bodyW * .8f);
                    bool head = (dx * dx + (y - headY) * (y - headY)) < headR * headR;
                    bool arm = arms && Mathf.Abs(Mathf.Abs(dx) - bodyW * 1.15f) < slotW * .05f && y > bodyTop * .55f && y < h * .98f;
                    if (head) px[y * w + x] = skin;
                    else if (body || arm) px[y * w + x] = arm && !body ? skin : shirt * (.85f + .15f * y / bodyTop);
                }
        }
        // Grade de cadeiras atrás do público.
        for (int y = 0; y < 6; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color(.05f, .05f, .07f);
        return SaveTex("Torcida", px, w, h);
    }
    static Texture2D Windows(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Cada quadro da textura = 2 janelas de largura x 2 andares.
                int cx = x % (w / 2), cy = y % (h / 2);
                bool window = cx > w * .06f && cx < w * .44f && cy > h * .11f && cy < h * .43f;
                float n = (Fbm(x / (float)w, y / (float)h, 8, 2, 91) - .5f) * .06f;
                Color c = window ? Color.Lerp(new Color(.18f, .26f, .36f), new Color(.45f, .58f, .7f), y / (float)h) : new Color(.86f + n, .86f + n, .84f + n);
                px[y * w + x] = c;
            }
        return SaveTex("Janelas", px, w, h);
    }
    static Texture2D Ads(int w, int h)
    {
        var px = new Color32[w * h];
        int panel = w / 4;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int p = x / panel; float u = (x % panel) / (float)panel, v = y / (float)h;
                Color c;
                switch (p)
                {
                    case 0: c = Mathf.Repeat(u * 6 + Mathf.Abs(v - .5f) * 3, 1) < .5f ? new Color(.85f, .05f, .05f) : new Color(.98f, .98f, .98f); break; // divisas
                    case 1:
                        c = BrazilPanel(u, v); // bandeira do Brasil
                        break;
                    case 2: c = v > .45f && v < .62f ? new Color(1f, .82f, .05f) : new Color(.05f, .45f, .2f); break; // verde e amarelo
                    default: c = ((int)(u * 16) + (int)(v * 4)) % 2 == 0 ? new Color(.05f, .05f, .06f) : new Color(.95f, .95f, .95f); break; // quadriculado
                }
                if (y < 4 || y > h - 5) c = new Color(.05f, .05f, .06f);
                px[y * w + x] = c;
            }
        return SaveTex("Placas", px, w, h);
    }
    // Bandeira do Brasil no meio de uma placa. Na pista cada placa tem ~4 m x 0,8 m (a textura estica),
    // então o desenho é feito em metros para a bandeira sair na proporção certa.
    static Color BrazilPanel(float u, float v)
    {
        float x = (u - .5f) * 4f, y = (v - .5f) * .8f;
        const float W = 1.0f, H = .7f;
        Color white = new Color(.97f, .97f, .97f), green = new Color(0f, .58f, .23f), yellow = new Color(1f, .84f, 0f), blue = new Color(0f, .16f, .46f);
        if (Mathf.Abs(x) > W * .5f || Mathf.Abs(y) > H * .5f) return white;
        if (Mathf.Abs(x) / (W * .5f - .085f) + Mathf.Abs(y) / (H * .5f - .085f) > 1) return green;   // losango amarelo
        const float r = .175f;
        if (x * x + y * y > r * r) return yellow;                                                    // círculo azul
        float d = Mathf.Sqrt(x * x + (y + .38f) * (y + .38f));
        if (Mathf.Abs(d - .4f) < .022f) return white;                                                // faixa branca
        if (d < .37f && Hash(Mathf.FloorToInt((x + 1) * 70), Mathf.FloorToInt((y + 1) * 70), 3) > .975f) return white; // estrelas
        return blue;
    }
    static Texture2D Smoke(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float n = Fbm(x / (float)size, y / (float)size, 4, 3, 101);
                float a = Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d) * (.6f + .8f * n);
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
            }
        return SaveTex("Fumaca", px, size, size, false, true);
    }
    static Texture2D Skid(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float across = Mathf.Abs(y / (float)(size - 1) - .5f) * 2;
                float a = Mathf.Clamp01((1 - across) * 2.2f) * (.75f + .25f * Hash(x, y, 5));
                px[y * size + x] = new Color(1, 1, 1, a);
            }
        return SaveTex("Marca_pneu", px, size, size, false, true);
    }
    // Pintura do carro: U dá a volta na carroceria (0 = embaixo, 0.5 = em cima), V vai da frente para trás.
    static Texture2D Livery(string name, Color baseColor)
    {
        int size = 256;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1), v = y / (float)(size - 1);
                float side = Mathf.Abs(u - .5f) * 2; // 0 em cima, 1 embaixo
                Color c = baseColor * Mathf.Lerp(1.05f, .8f, side);
                bool stripe = Mathf.Abs(Mathf.Abs(u - .5f) - .035f) < .014f;
                bool pin = Mathf.Abs(side - .55f) < .012f;
                if (stripe || pin) c = new Color(.97f, .97f, .97f);
                if (side > .8f) c = new Color(.06f, .06f, .07f); // saia de "carbono"
                c.a = 1;
                px[y * size + x] = c;
            }
        return SaveTex(name, px, size, size, false, true);
    }
}
