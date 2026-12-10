using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pre-main-menu splash: full-screen backdrop, game title and "press any key" prompt.
// Dismisses on first input (key, click, or tap) then destroys itself.
public class Splash_screen : MonoBehaviour
{
    [Header("Splash Settings")]
    public string titleText = "UNC'S";
    public string subtitleText = "Press any key to start";
    public float fadeSpeed = 2f;

    [Header("Art (optional - falls back to flat color / text when null)")]
    // Full-screen backdrop sprite (e.g. a frame of the startingscreen spritesheet).
    public Sprite backgroundSprite;
    // Logo image shown as the title instead of the plain text title.
    public Sprite titleSprite;
    // Height, in reference-resolution pixels, of the title image when titleSprite is set.
    public float titleImageHeight = 260f;

    private Canvas canvas;
    private GameObject overlayGO;
    private Image overlayImage;
    private Text titleLbl;
    private Image titleImg;
    private Text subtitleLbl;
    private bool dismissed;
    private float alpha = 1f;

    void Start()
    {
        BuildUI();
    }

    void Update()
    {
        if (!dismissed)
        {
            // fade out on input (new Input System - legacy UnityEngine.Input throws here)
            var kb = Keyboard.current;
            var ms = Mouse.current;
            bool anyInput = (kb != null && kb.anyKey.wasPressedThisFrame) || (ms != null && ms.leftButton.wasPressedThisFrame);
            if (anyInput)
            {
                dismissed = true;
                Invoke(nameof(DestroySelf), 1f / fadeSpeed);
            }
            return; // stay fully visible until the player actually presses something
        }

        // smooth fade, only after dismissal
        alpha = Mathf.MoveTowards(alpha, 0f, fadeSpeed * Time.deltaTime);
        if (overlayImage != null)
        {
            Color c = overlayImage.color;
            c.a = alpha;
            overlayImage.color = c;
        }
        if (titleLbl != null)
        {
            Color c = titleLbl.color;
            c.a = alpha;
            titleLbl.color = c;
        }
        if (titleImg != null)
        {
            Color c = titleImg.color;
            c.a = alpha;
            titleImg.color = c;
        }
        if (subtitleLbl != null)
        {
            Color c = subtitleLbl.color;
            c.a = alpha;
            subtitleLbl.color = c;
        }
    }

    void BuildUI()
    {
        // canvas on top of everything
        var canvasGO = new GameObject("SplashCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // full-screen dark overlay
        overlayGO = new GameObject("Overlay");
        overlayGO.transform.SetParent(canvasGO.transform, false);
        var rectT = overlayGO.AddComponent<RectTransform>();
        rectT.anchorMin = Vector2.zero;
        rectT.anchorMax = Vector2.one;
        rectT.offsetMin = Vector2.zero;
        rectT.offsetMax = Vector2.zero;

        overlayImage = overlayGO.AddComponent<Image>();
        if (backgroundSprite != null)
        {
            // art backdrop stretched over the whole screen (the fade still drives its alpha)
            overlayImage.sprite = backgroundSprite;
            overlayImage.color = Color.white;
        }
        else
        {
            overlayImage.color = new Color(0.05f, 0.05f, 0.12f, 1f); // dark navy fallback
        }

        // title: logo image when assigned, plain text otherwise
        var titleGO = new GameObject("Title");
        titleGO.transform.SetParent(canvasGO.transform, false);
        var titleRect = titleGO.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.6f);
        titleRect.anchorMax = new Vector2(0.5f, 0.6f);
        titleRect.sizeDelta = new Vector2(800, 120);
        titleRect.anchoredPosition = Vector2.zero;

        if (titleSprite != null)
        {
            // size the logo to titleImageHeight while keeping its aspect ratio
            float aspect = titleSprite.rect.width / Mathf.Max(1f, titleSprite.rect.height);
            float h = titleImageHeight;
            float w = h * aspect;
            if (w > 1400f) { w = 1400f; h = w / aspect; }
            titleRect.sizeDelta = new Vector2(w, h);

            titleImg = titleGO.AddComponent<Image>();
            titleImg.sprite = titleSprite;
            titleImg.preserveAspect = true;
            titleImg.color = Color.white;
        }
        else
        {
            titleLbl = titleGO.AddComponent<Text>();
            titleLbl.text = titleText;
            titleLbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleLbl.fontSize = 96;
            titleLbl.alignment = TextAnchor.MiddleCenter;
            titleLbl.color = new Color(1f, 0.85f, 0.2f, 1f); // golden
        }

        // subtitle / prompt
        var subGO = new GameObject("Subtitle");
        subGO.transform.SetParent(canvasGO.transform, false);
        var subRect = subGO.AddComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.4f);
        subRect.anchorMax = new Vector2(0.5f, 0.4f);
        subRect.sizeDelta = new Vector2(600, 60);
        subRect.anchoredPosition = Vector2.zero;

        subtitleLbl = subGO.AddComponent<Text>();
        subtitleLbl.text = subtitleText;
        subtitleLbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subtitleLbl.fontSize = 36;
        subtitleLbl.alignment = TextAnchor.MiddleCenter;
        subtitleLbl.color = new Color(1f, 1f, 1f, 0.8f);
    }

    void DestroySelf()
    {
        Destroy(gameObject);
    }
}