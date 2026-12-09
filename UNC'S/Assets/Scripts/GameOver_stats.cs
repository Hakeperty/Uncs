using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Adds a small "run summary" plate to the Game Over screen and fills it in with
// the numbers from the run: coins collected, enemies defeated and time left.
// Main_menu.GameOver() adds this component automatically, so no scene setup is needed.
[DisallowMultipleComponent]
public class GameOver_stats : MonoBehaviour
{
    [Header("Layout")]
    public Vector2 panelSize = new Vector2(440f, 190f);
    public float padding = 16f;

    [Header("Button layout")]
    // Vertical gap between the stacked rows (GAME OVER title / Restart / Main Menu /
    // summary plate) and the smallest uniform scale allowed when the window is too
    // short to fit the whole column at full size.
    public float stackGap = 14f;
    public float minStackScale = 0.5f;

    [Header("Text")]
    public int headerFontSize = 26;
    public int bodyFontSize = 32;
    public Color headerColor = new Color(1f, 0.85f, 0.2f);             // golden, matches the HUD
    public Color bodyColor = new Color(1f, 1f, 1f, 0.95f);
    public Color panelColor = new Color(0.05f, 0.05f, 0.12f, 0.85f);   // dark navy

    private Text bodyText;
    private RectTransform stackRoot;      // invisible parent that stacks + scales the rows together
    private List<RectTransform> stackRows; // title / Restart / MainMenu / summary plate, top to bottom
    private RectTransform plateRect;

    void Awake()
    {
        Build();
    }

    void OnEnable()
    {
        Refresh();
    }

    // Call this every time the game over panel is shown.
    public void Refresh()
    {
        if (bodyText == null) return;

        LayoutStack();

        var timer = FindAnyObjectByType<Time_manger>();
        int timeLeft = timer != null ? Mathf.Max(0, Mathf.CeilToInt(timer.currentTime)) : 0;

        bodyText.text =
            "COINS   " + Coin_manager.TotalCoins + "\n" +
            "ENEMIES DEFEATED   " + Enemy_drops.Defeated + "\n" +
            "TIME LEFT   " + timeLeft;
    }

    void Build()
    {
        if (GetComponent<Canvas>() == null)
        {
            Debug.LogWarning("GameOver_stats needs to sit on the Game Over Canvas.", this);
            return;
        }

        var panelGO = new GameObject("Run Summary", typeof(RectTransform), typeof(Image));
        var rect = panelGO.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); // centred; stacked by LayoutStack()
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = panelSize;
        plateRect = rect;

        var bg = panelGO.GetComponent<Image>();
        bg.sprite = MakeRoundedSprite();
        bg.type = Image.Type.Sliced;
        bg.color = panelColor;
        bg.raycastTarget = false;

        var header = MakeText(panelGO.transform, "Header", "RUN SUMMARY", headerFontSize, headerColor);
        header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        header.rectTransform.pivot = new Vector2(0.5f, 1f);
        header.rectTransform.anchoredPosition = new Vector2(0f, -padding);
        header.rectTransform.sizeDelta = new Vector2(panelSize.x - padding * 2f, 34f);

        bodyText = MakeText(panelGO.transform, "Body", "", bodyFontSize, bodyColor);
        bodyText.rectTransform.anchorMin = bodyText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        bodyText.rectTransform.pivot = new Vector2(0.5f, 1f);
        bodyText.rectTransform.anchoredPosition = new Vector2(0f, -padding - 42f);
        bodyText.rectTransform.sizeDelta = new Vector2(panelSize.x - padding * 2f, panelSize.y - padding * 2f - 42f);
        bodyText.lineSpacing = 1.25f;
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    // Stacks the GAME OVER title, the Restart / Main Menu buttons and the summary plate
    // into one vertical column centred on screen. The whole column is scaled down
    // uniformly when the window is too short to fit it at full size, so the four rows
    // always read top-to-bottom without overlapping. Idempotent: positions are absolute,
    // never cumulative, so calling it on every refresh is safe.
    void LayoutStack()
    {
        EnsureStackRoot();

        var root = transform as RectTransform;
        float h = root != null ? root.rect.height : 0f;
        if (h < 1f) h = Screen.height; // panel was still inactive when Awake ran

        if (stackRows == null) CollectStackRows();

        float total = -stackGap;
        foreach (var rt in stackRows) total += rt.sizeDelta.y + stackGap;
        if (total <= 0f) return;

        float scale = Mathf.Clamp(h / total, minStackScale, 1f);
        stackRoot.localScale = new Vector3(scale, scale, 1f);

        // Walk the column from its top edge downwards in unscaled stack units.
        float y = total * 0.5f;
        foreach (var rt in stackRows)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            y -= rt.sizeDelta.y * 0.5f;
            rt.anchoredPosition = new Vector2(0f, y);
            y -= rt.sizeDelta.y * 0.5f + stackGap;
        }
    }

    // Creates the invisible parent that holds the stacked rows and scales them together.
    void EnsureStackRoot()
    {
        if (stackRoot != null) return;

        var go = new GameObject("GameOver Stack", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        stackRoot = rt;
    }

    // Grabs the scene's title sprite and buttons once (while they are still direct
    // children of this canvas) and moves them under the stack root.
    void CollectStackRows()
    {
        stackRows = new List<RectTransform>();
        AddRow("RawImage");   // GAME OVER title sprite
        AddRow("Restart");
        AddRow("MainMenu");

        if (plateRect != null)
        {
            plateRect.SetParent(stackRoot, false);
            stackRows.Add(plateRect);
        }
    }

    void AddRow(string childName)
    {
        var rt = transform.Find(childName) as RectTransform;
        if (rt == null) return;

        rt.SetParent(stackRoot, false);
        stackRows.Add(rt);
    }

    Text MakeText(Transform parent, string name, string contents, int fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        var text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = contents;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);

        return text;
    }

    // Rounded dark plate, generated at runtime and 9-sliced so it scales cleanly.
    static Sprite MakeRoundedSprite()
    {
        const int size = 64;
        const float radius = 18f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x, x - (size - 1f - radius));
                float dy = Mathf.Max(radius - y, y - (size - 1f - radius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(-dist + 0.5f));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
