using UnityEngine;
using UnityEngine.UI;

// Shows the level countdown timer at the top-center of the screen (Mario-style).
// Builds its own Canvas at runtime, so it only needs to sit on a persistent object like Manager_obj.
public class Time_UI : MonoBehaviour
{
    [Header("Display")]
    public int fontSize = 56;
    public float offsetY = 18f; // distance from the top of the screen
    public Color normalColor = new Color(1f, 0.85f, 0.2f);            // golden, matches the coin counter
    public Color lowTimeColor = new Color(1f, 0.25f, 0.2f);           // flashes when time is running out
    public float lowTimeThreshold = 30f;                               // seconds left before it turns red

    [Header("Panel")]
    public bool showPanel = true;
    public Color panelColor = new Color(0.05f, 0.05f, 0.12f, 0.75f);   // dark navy, matches the art style
    public float panelPaddingX = 36f;
    public float panelPaddingY = 14f;

    [Header("Low-time pulse")]
    public bool pulseWhenLow = true;
    public float pulseSpeed = 6f;
    [Range(0f, 2f)] public float pulseAmount = 0.15f; // extra scale on the beat

    private Text timerText;
    private RectTransform textRect;
    private Image panelImage;
    private Time_manger timer;
    private GameObject canvasGO;
    private int lastShown = -1;
    private bool lowState;

    void Start()
    {
        BuildCanvas();
        timer = FindAnyObjectByType<Time_manger>();
    }

    // Hide the whole timer HUD when the player dies so it doesn't sit on top of GAME OVER.
    void OnEnable()  { Heart_manager.OnGameOver += HideUI; }
    void OnDestroy() { Heart_manager.OnGameOver -= HideUI; }

    void HideUI()
    {
        if (canvasGO != null) canvasGO.SetActive(false);
    }

    void Update()
    {
        if (timerText == null || timer == null) return;

        // Mario ticks in whole seconds, so only touch the text when the number changes
        int shown = Mathf.CeilToInt(timer.currentTime);
        bool low = timer.currentTime <= lowTimeThreshold;

        if (low != lowState)
        {
            lowState = low;
            timerText.color = low ? lowTimeColor : normalColor;
            if (panelImage != null) panelImage.color = low ? new Color(panelColor.r, panelColor.g * 0.4f, panelColor.b * 0.4f, panelColor.a) : panelColor;
        }

        if (shown == lastShown && !(pulseWhenLow && lowState)) return;
        lastShown = shown;

        timerText.text = "TIME " + shown;

        // gentle heartbeat while time is running out
        if (textRect != null)
        {
            float s = 1f;
            if (pulseWhenLow && lowState) s += Mathf.Abs(Mathf.Sin(Time.time * pulseSpeed)) * pulseAmount;
            textRect.localScale = Vector3.one * s;
        }
    }

    void BuildCanvas()
    {
        canvasGO = new GameObject("Time_UI_Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // draw on top of everything

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var textGO = new GameObject("TimeText", typeof(RectTransform), typeof(Text));
        var rect = textGO.GetComponent<RectTransform>();
        rect.SetParent(canvasGO.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f); // top-center
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(600f, fontSize * 1.5f);
        rect.anchoredPosition = new Vector2(0f, -offsetY);

        timerText = textGO.GetComponent<Text>();
        timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (timerText.font == null) timerText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        timerText.fontSize = fontSize;
        timerText.alignment = TextAnchor.MiddleCenter;
        timerText.color = normalColor;
        timerText.raycastTarget = false;
        textRect = rect;

        // dark outline so the text stays readable over any background
        var outline = textGO.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);

        if (showPanel) BuildPanel(canvasGO.transform);
    }

    // Rounded dark plate behind the text, generated at runtime and 9-sliced so it scales cleanly.
    void BuildPanel(Transform parent)
    {
        var panelGO = new GameObject("TimePanel", typeof(RectTransform), typeof(Image));
        var rect = panelGO.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        float w = timerText.preferredWidth + panelPaddingX * 2f;
        float h = timerText.preferredHeight + panelPaddingY * 2f;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(0f, -offsetY * 0.5f);

        var img = panelGO.GetComponent<Image>();
        img.sprite = MakeRoundedSprite();
        img.color = panelColor;
        img.raycastTarget = false;

        // keep the plate behind the text but above the game world
        panelGO.transform.SetAsFirstSibling();

        panelImage = img;
    }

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
                // signed distance to the rounded-rect edge
                float dx = Mathf.Max(radius - x, x - (size - 1f - radius));
                float dy = Mathf.Max(radius - y, y - (size - 1f - radius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(-dist + 0.5f));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        // border lets Unity's Image component slice the corners instead of stretching them
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}