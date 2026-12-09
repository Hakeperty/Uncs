using UnityEngine;
using UnityEngine.UI;

// Adds a small "run summary" plate to the Game Over screen and fills it in with
// the numbers from the run: coins collected, enemies defeated and time left.
// Main_menu.GameOver() adds this component automatically, so no scene setup is needed.
[DisallowMultipleComponent]
public class GameOver_stats : MonoBehaviour
{
    [Header("Layout")]
    public Vector2 anchoredPosition = new Vector2(0f, 40f); // distance from the bottom of the screen
    public Vector2 panelSize = new Vector2(440f, 190f);
    public float padding = 16f;

    [Header("Text")]
    public int headerFontSize = 26;
    public int bodyFontSize = 32;
    public Color headerColor = new Color(1f, 0.85f, 0.2f);             // golden, matches the HUD
    public Color bodyColor = new Color(1f, 1f, 1f, 0.95f);
    public Color panelColor = new Color(0.05f, 0.05f, 0.12f, 0.85f);   // dark navy

    private Text bodyText;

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
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f); // bottom-center
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = panelSize;
        rect.anchoredPosition = anchoredPosition;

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
