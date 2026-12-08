using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shows the player's hearts in the top-left corner.
// A full heart uses heartSprite, a lost heart turns into lostHeartSprite (the skull).
// Builds its own Canvas at runtime, so it only needs the two sprites dragged in.
public class Heart_UI : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite heartSprite;      // graphics/heart.png
    public Sprite lostHeartSprite;  // graphics/heart_plus_skull.png -> skull

    [Header("Layout")]
    public float iconSize = 64f;              // size of each heart on screen (pixels at 1920x1080)
    public float spacing = 8f;                // gap between hearts
    public Vector2 margin = new Vector2(24f, 24f); // distance from the top-left corner

    private Heart_manager hearts;
    private readonly List<Image> icons = new List<Image>();
    private RectTransform row;

    void OnEnable()
    {
        Heart_manager.OnHeartsChanged += Refresh;
    }

    void OnDisable()
    {
        Heart_manager.OnHeartsChanged -= Refresh;
    }

    void Start()
    {
        hearts = FindAnyObjectByType<Heart_manager>();
        BuildCanvas();
        if (hearts != null) Refresh(hearts.currentHearts, hearts.maxHearts);
    }

    void BuildCanvas()
    {
        var canvasGO = new GameObject("Heart_UI_Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // draw on top of everything

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var rowGO = new GameObject("Hearts", typeof(RectTransform));
        row = rowGO.GetComponent<RectTransform>();
        row.SetParent(canvasGO.transform, false);
        row.anchorMin = row.anchorMax = new Vector2(0f, 1f); // top-left
        row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(margin.x, -margin.y);
    }

    // make sure there's exactly one icon per max heart
    void EnsureIcons(int count)
    {
        while (icons.Count < count)
        {
            var iconGO = new GameObject("Heart " + (icons.Count + 1), typeof(RectTransform), typeof(Image));
            var rt = iconGO.GetComponent<RectTransform>();
            rt.SetParent(row, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(iconSize, iconSize);
            rt.anchoredPosition = new Vector2(icons.Count * (iconSize + spacing), 0f);

            var img = iconGO.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            icons.Add(img);
        }

        for (int i = 0; i < icons.Count; i++)
            icons[i].gameObject.SetActive(i < count);
    }

    void Refresh(int current, int max)
    {
        if (row == null) return; // canvas not built yet, Start will refresh

        EnsureIcons(max);
        for (int i = 0; i < max; i++)
        {
            bool full = i < current;
            icons[i].sprite = full ? heartSprite : lostHeartSprite;
            icons[i].enabled = icons[i].sprite != null;
        }
    }
}
