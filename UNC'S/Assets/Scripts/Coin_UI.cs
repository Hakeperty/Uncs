using UnityEngine;
using UnityEngine.UI;

// Shows the collected coin count in the top-right corner. Builds its own Canvas at runtime
// (same approach as Heart_UI), so it only needs to sit on a persistent object like Manager_obj.
public class Coin_UI : MonoBehaviour
{
    [Header("Display")]
    public Sprite coinSprite;   // graphics/coins_profilvecka_2026.png
    public float iconSize = 48f;                  // on-screen size at 1920x1080
    public int fontSize = 48;
    public Vector2 margin = new Vector2(24f, 24f); // distance from the top-right corner

    private Text countText;
    private RectTransform iconRect;
    private int lastShown = -1;

    void OnEnable()
    {
        Coin_manager.OnCoinsChanged += Refresh;
    }

    void OnDisable()
    {
        Coin_manager.OnCoinsChanged -= Refresh;
    }

    void Start()
    {
        BuildCanvas();
        Refresh(Coin_manager.TotalCoins);
    }

    void BuildCanvas()
    {
        var canvasGO = new GameObject("Coin_UI_Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // draw on top of everything

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // coin icon, pinned to the top-right corner
        var iconGO = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.SetParent(canvasGO.transform, false);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(1f, 1f);
        iconRect.pivot = new Vector2(1f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        iconRect.anchoredPosition = new Vector2(-margin.x, -margin.y);

        var img = iconGO.GetComponent<Image>();
        img.sprite = coinSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = coinSprite != null;

        // count text just to the left of the icon
        var textGO = new GameObject("CoinCount", typeof(RectTransform), typeof(Text));
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.SetParent(canvasGO.transform, false);
        textRect.anchorMin = textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(1f, 0.5f);
        textRect.sizeDelta = new Vector2(400f, fontSize * 1.5f);
        textRect.anchoredPosition = new Vector2(-(margin.x + iconSize + 8f), -margin.y);

        countText = textGO.GetComponent<Text>();
        countText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (countText.font == null) countText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        countText.fontSize = fontSize;
        countText.alignment = TextAnchor.MiddleRight;
        countText.color = new Color(1f, 0.85f, 0.2f); // golden
        countText.raycastTarget = false;
    }

    void Refresh(int total)
    {
        if (countText == null || total == lastShown) return; // only touch the text when it changed
        lastShown = total;
        countText.text = "x " + total;
    }
}