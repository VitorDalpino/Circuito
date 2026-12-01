using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Peças básicas da interface no estilo transmissão de F1, criadas por código.
public static class UIKit
{
    public static readonly Color Ink = new Color32(21, 21, 30, 230);          // fundo dos painéis
    public static readonly Color InkSolid = new Color32(21, 21, 30, 255);
    public static readonly Color InkSoft = new Color32(44, 44, 60, 235);
    public static readonly Color Row = new Color32(30, 30, 42, 225);
    public static readonly Color RowAlt = new Color32(36, 36, 50, 225);
    public static readonly Color F1Red = new Color32(225, 6, 0, 255);
    public static readonly Color TextDim = new Color32(165, 168, 184, 255);
    public static readonly Color Purple = new Color32(178, 92, 255, 255);    // volta mais rápida
    public static readonly Color Green = new Color32(0, 214, 120, 255);
    public static readonly Color Yellow = new Color32(255, 196, 0, 255);
    public static readonly Color LightOff = new Color32(48, 48, 58, 255);
    static readonly Color[] PlayerColors = { new Color32(232, 36, 46, 255), new Color32(36, 116, 255, 255) };
    public static Color PlayerColor(int index) => PlayerColors[Mathf.Clamp(index, 0, PlayerColors.Length - 1)];
    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    // Tempo com números de largura fixa, para não "tremer" enquanto conta.
    public static string Time(double seconds) => "<mspace=0.56em>" + RaceManager.FormatTime(seconds) + "</mspace>";
    public static string Gap(double seconds) => "<mspace=0.56em>+" + seconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "</mspace>";

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = position; rt.sizeDelta = size;
        return rt;
    }
    public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f);
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }
    public static Image Box(string name, Transform parent, Color color, Sprite sprite = null)
    {
        var image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.color = color; image.raycastTarget = false;
        return image;
    }
    public static TextMeshProUGUI Label(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font) label.font = font;
        label.text = text; label.fontSize = size; label.color = color; label.alignment = align;
        label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }
    public static VerticalLayoutGroup Column(RectTransform rt, float spacing, TextAnchor align = TextAnchor.UpperLeft)
    {
        var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing; layout.childAlignment = align;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return layout;
    }
    public static HorizontalLayoutGroup RowLayout(RectTransform rt, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing; layout.childAlignment = align;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        return layout;
    }
    public static Canvas OverlayCanvas(string name, Transform parent, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        return canvas;
    }

    // Texturas geradas em tempo de execução (círculo, anel e degradê).
    static Sprite circle, ring, fade;
    public static Sprite Circle => circle ? circle : (circle = MakeRing(96, 0f, "Circle"));
    public static Sprite Ring => ring ? ring : (ring = MakeRing(256, .82f, "Ring"));
    public static Sprite FadeRight => fade ? fade : (fade = MakeFade());
    // Imagem com preenchimento parcial (Filled) precisa de sprite; este é um quadrado branco.
    static Sprite white;
    public static Sprite White => white ? white : (white = MakeWhite());
    static Sprite MakeWhite()
    {
        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "White" };
        var pixels = new Color32[16];
        for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
        texture.SetPixels32(pixels); texture.Apply(false, true);
        return Sprite.Create(texture, new UnityEngine.Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 100);
    }
    static Sprite MakeRing(int size, float inner, string name)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color32[size * size];
        float radius = size * .5f, edge = 1.5f / radius;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(radius, radius)) / radius;
                float alpha = Mathf.Clamp01((1f - d) / edge) * (inner <= 0 ? 1 : Mathf.Clamp01((d - inner) / edge));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        texture.SetPixels32(pixels); texture.Apply(false, true);
        return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
    }
    static Sprite MakeFade()
    {
        var texture = new Texture2D(256, 1, TextureFormat.RGBA32, false) { name = "Fade", wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 256; x++) texture.SetPixel(x, 0, new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, x / 255f)));
        texture.Apply(false, true);
        return Sprite.Create(texture, new UnityEngine.Rect(0, 0, 256, 1), new Vector2(.5f, .5f), 100);
    }
}
