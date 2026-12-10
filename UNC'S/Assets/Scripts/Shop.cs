using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Runtime shop menu. Attach this to the shop sprite's GameObject - that's all.
// Open it by pressing E while standing near it, or type the secret code anywhere
// to unlock for free. While the menu is open Player_controller.ControlsLocked is
// true (movement/jump/kick ignored); ESC closes it and unlocks the player again.
public class Shop : MonoBehaviour
{
    public static Shop Instance { get; private set; }

    // True once wall jump has been bought or unlocked with the code (whole play session).
    public static bool WallJumpUnlocked { get; private set; }

    [Header("Title art")]
    [Tooltip("Pixel-art sign shown as the shop title (e.g. Assets/graphics/button_1.png). Empty = plain text title.")]
    public string titleSpritePath = "Assets/graphics/button_1.png";

    [Header("Values - tweak freely")]
    public int wallJumpPrice = 0;           // coins the wall jump upgrade costs (0 = free)
    public string secretCode = "WALLJUMP"; // type this anywhere to unlock for free
    public float wallJumpForce = 13f;       // upward boost when jumping off a wall
    public float wallJumpPush = 9f;         // horizontal push away from the wall

    [Header("Heart upgrades")]
    public int heartContainerPrice = 25;   // coins for +4 max hearts (repeatable)
    public int heartContainerHearts = 4;  // how many extra max hearts one container adds
    public int fullHealPrice = 6;          // coins for a full health refill (repeatable)

    [Header("Debug")]
    [Tooltip("F1/F2/F3 buy each item for free while the shop is open, F9 grants debug coins.")]
    public bool debugShortcuts = true;

    [Header("Interaction")]
    public float interactRange = 2.5f;      // how close the player must be to press E
    public float hintHeight = 1.6f;         // world units above the shop where the "Press E" hint floats
    [Range(0.1f, 2f)] public float hintScale = 0.75f; // overall size of the floating E sign

    public bool IsOpen { get { return open; } }

    // True while the player stands inside interactRange of this shop.
    public bool PlayerInRange
    {
        get
        {
            if (playerTf == null) return false;
            float r = interactRange;
            return (playerTf.position - transform.position).sqrMagnitude <= r * r;
        }
    }

    private bool open;
    private GameObject canvasGO;
    private Text coinsLbl, statusLbl, buyBtnText, healBtnText, fullBtnText;
    private Button buyBtn, healBtn, fullBtn;
    private int selectedIndex;            // WASD navigation: which button is highlighted
    private Transform playerTf;
    private readonly List<char> typed = new List<char>();
    private Keyboard subscribedKb;           // the keyboard instance we hooked onTextInput to (may differ from Keyboard.current later)
    private GameObject hintGO;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject); // only one shop in the scene

        // the shopkeeper should face/look at the player - add that behaviour automatically
        if (GetComponent<Shopkeeper_look>() == null) gameObject.AddComponent<Shopkeeper_look>();
    }

    void OnEnable()
    {
        Coin_manager.OnCoinsChanged += HandleCoinsChanged;
        EnsureKeyboardSubscription();
    }

    void OnDisable()
    {
        Coin_manager.OnCoinsChanged -= HandleCoinsChanged;
        if (subscribedKb != null)
        {
            subscribedKb.onTextInput -= HandleTypedChar;
            subscribedKb = null;
        }
        Player_controller.ControlsLocked = false; // never leave the player frozen
        if (Instance == this) Instance = null;
    }

    // Keyboard.current can be null while the input system initializes, so hook the text
    // event lazily from Update instead of trusting OnEnable to catch it.
    void EnsureKeyboardSubscription()
    {
        if (subscribedKb != null) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        kb.onTextInput += HandleTypedChar;
        subscribedKb = kb;
    }

    void HandleCoinsChanged(int total)
    {
        if (coinsLbl != null) coinsLbl.text = "Coins: " + total;
    }

    void HandleTypedChar(char c)
    {
        typed.Add(c);
        while (typed.Count > 64) typed.RemoveAt(0); // keep the buffer small
    }

    string TypedText()
    {
        return new string(typed.ToArray()).ToLowerInvariant();
    }

    void Update()
    {
        EnsureKeyboardSubscription();

        var kb = Keyboard.current;
        if (kb == null) return;

        CachePlayer();

        // typing the secret code anywhere unlocks wall jump for free
        string code = secretCode.Trim().ToLowerInvariant();
        if (code.Length > 0 && TypedText().EndsWith(code))
        {
            typed.Clear();
            UnlockWallJump("Secret code accepted - WALL JUMP unlocked!");
        }

        if (open)
        {
            if (kb.escapeKey.wasPressedThisFrame) Close();

            // WASD navigation: W/S move the selection, Space/Enter buys it (mouse still works too)
            if (kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                MoveSelection(kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ? 1 : -1);

            bool confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            if (confirm && ActivateSelected()) { /* bought */ }

            // debug layer: buy anything for free straight from the keyboard while browsing
            if (debugShortcuts)
            {
                if (kb.f1Key.wasPressedThisFrame) TryBuy(true);
                else if (kb.f2Key.wasPressedThisFrame) TryBuyHeartContainer(true);
                else if (kb.f3Key.wasPressedThisFrame) TryBuyFullHeal(true);
                else if (kb.f9Key.wasPressedThisFrame)
                {
                    Coin_manager.Add(100);
                    SetStatus("Debug: +100 coins");
                    Refresh();
                }
            }
        }
        else if (PlayerInRange && kb.eKey.wasPressedThisFrame) Open();

        UpdateHint();
    }

    // Floating "Press E" label above the shop while the player stands in front of it,
    // so it's obvious the shop can be opened. Hidden again when out of range / open.
    void UpdateHint()
    {
        bool want = !open && PlayerInRange;
        if (want && hintGO == null) BuildHint();
        else if (!want && hintGO != null) { Destroy(hintGO); hintGO = null; }

        if (hintGO != null && Camera.main != null)
        {
            Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * hintHeight);
            var rt = hintGO.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = screen; // overlay canvas: anchored position is screen pixels
        }
    }

    void BuildHint()
    {
        var canvasGO = new GameObject("ShopHintCanvas");
        hintGO = canvasGO;
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 997;

        // pixel-art button sign (button_1.png) instead of a plain text label;
        // falls back to the runtime-drawn keycap if the asset is missing
        var imgGO = new GameObject("Keycap", typeof(RectTransform), typeof(Image));
        imgGO.transform.SetParent(canvasGO.transform, false);
        var rt = imgGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(220f * hintScale, 96f * hintScale);
        var img = imgGO.GetComponent<Image>();
        var sign = LoadTitleSprite();
        if (sign != null)
        {
            img.sprite = sign;
            img.preserveAspect = true; // keep the sign's own proportions
        }
        else
        {
            rt.sizeDelta = new Vector2(76f * hintScale, 76f * hintScale);
            img.sprite = MakeKeycapSprite();
        }
        img.color = Color.white;
    }

    // Draws a keyboard-key style "E" keycap at runtime: dark rounded plate, warm outline and glyph.
    static Sprite MakeKeycapSprite()
    {
        const int S = 48;                 // texture size (kept small + point-filtered for the pixel look)
        const float radius = 7f;           // corner rounding of the key
        const float border = 3.5f;         // outline thickness

        var warm = new Color(1f, 0.95f, 0.6f);            // same color the old hint text used
        var fill = new Color(0.05f, 0.05f, 0.12f, 0.85f); // dark navy plate

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var px = new Color[S * S];

        // E glyph laid out on the 48px grid: left stem + top/middle/bottom bars
        const int gx0 = 15, gx1 = 32;   // glyph horizontal span (inclusive)
        const int gy0 = 10, gy1 = S - 11; // glyph vertical span (inclusive)
        const int stemW = 5;              // vertical stem width
        const int barH = 5;               // horizontal bar height

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // signed distance to a rounded-rect edge (same trick as Time_UI's plate)
                float dx = Mathf.Max(radius - x, x - (S - 1f - radius));
                float dy = Mathf.Max(radius - y, y - (S - 1f - radius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                Color c = Color.clear;
                if (dist <= 0.5f) // inside the key plate
                {
                    bool onBorder = dist >= -border;

                    bool inGlyph = false;
                    if (x >= gx0 && x <= gx1 && y >= gy0 && y <= gy1)
                    {
                        bool isStem    = x < gx0 + stemW;
                        bool topBar    = y > gy1 - barH;
                        bool bottomBar = y < gy0 + barH;
                        int mid = (gy0 + gy1) / 2;
                        bool midBar    = y >= mid - barH / 2 && y <= mid + barH / 2;
                        // middle arm is a touch shorter, like a real keycap glyph
                        inGlyph = isStem || topBar || bottomBar || (midBar && x < gx1 - 3);
                    }

                    c = onBorder ? warm : (inGlyph ? warm : fill);
                }
                px[y * S + x] = c;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f), S);
    }

    void CachePlayer()
    {
        if (playerTf != null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null)
        {
            var pc = FindAnyObjectByType<Player_controller>();
            if (pc != null) p = pc.gameObject;
        }
        if (p != null) playerTf = p.transform;
    }

    void Open()
    {
        if (open) return;
        open = true;
        selectedIndex = 0; // first button starts highlighted for WASD navigation
        Player_controller.ControlsLocked = true; // freeze gameplay input until ESC
        BuildUI();
        Refresh();
    }

    void Close()
    {
        if (!open) return;
        open = false;
        Player_controller.ControlsLocked = false;
        if (canvasGO != null) Destroy(canvasGO);
        canvasGO = null;
        coinsLbl = statusLbl = buyBtnText = healBtnText = fullBtnText = null;
        buyBtn = healBtn = fullBtn = null;
    }

    // Shop "heart container": +N max hearts (and N current), repeatable while affordable.
    void TryBuyHeartContainer() => TryBuyHeartContainer(false);

    void TryBuyHeartContainer(bool free)
    {
        var hearts = FindAnyObjectByType<Heart_manager>();
        if (hearts == null)
        {
            SetStatus("No Heart manager in the scene!");
            return;
        }
        if (!free && !Coin_manager.Spend(heartContainerPrice))
        {
            SetStatus("Not enough coins - you have " + Coin_manager.TotalCoins + ".");
            return;
        }
        hearts.AddMaxHearts(heartContainerHearts);
        SetStatus("Heart container! Max hearts: " + hearts.maxHearts);
        Refresh();
    }

    // Shop "full health": refill to max, repeatable while affordable.
    void TryBuyFullHeal() => TryBuyFullHeal(false);

    void TryBuyFullHeal(bool free)
    {
        var hearts = FindAnyObjectByType<Heart_manager>();
        if (hearts == null)
        {
            SetStatus("No Heart manager in the scene!");
            return;
        }
        if (!free && !Coin_manager.Spend(fullHealPrice))
        {
            SetStatus("Not enough coins - you have " + Coin_manager.TotalCoins + ".");
            return;
        }
        hearts.FullHeal();
        SetStatus("Health refilled!");
        Refresh();
    }

    void UnlockWallJump(string message)
    {
        bool first = !WallJumpUnlocked;
        WallJumpUnlocked = true;

        if (first)
        {
            // hand the tuned values to every player in the scene (and future ones via Start)
            var players = FindObjectsByType<Player_controller>(FindObjectsSortMode.None);
            foreach (var pc in players) pc.ApplyShopWallJump(wallJumpForce, wallJumpPush);
        }

        if (statusLbl != null) statusLbl.text = message;
    }

    void TryBuy() => TryBuy(false);

    // free=true skips the coin check (debug F1 shortcut)
    void TryBuy(bool free)
    {
        if (WallJumpUnlocked) return;
        if (free || Coin_manager.Spend(wallJumpPrice)) UnlockWallJump("WALL JUMP purchased!");
        else SetStatus("Not enough coins - you have " + Coin_manager.TotalCoins + ".");
    }

    void SetStatus(string message)
    {
        Debug.Log("[Shop] " + message, this);
        if (statusLbl != null) statusLbl.text = message;
    }

    Button[] ShopButtons() => new[] { buyBtn, healBtn, fullBtn };

    // W/S navigation: move the highlight to the next/previous button that can actually be bought.
    void MoveSelection(int dir)
    {
        var buttons = ShopButtons();
        for (int step = 0; step < buttons.Length; step++)
        {
            selectedIndex = ((selectedIndex + dir) % buttons.Length + buttons.Length) % buttons.Length;
            if (buttons[selectedIndex] != null && buttons[selectedIndex].interactable) break;
        }
        HighlightSelection();
    }

    // Space/Enter on the highlighted button - returns true when something was bought.
    bool ActivateSelected()
    {
        var buttons = ShopButtons();
        if (selectedIndex < 0 || selectedIndex >= buttons.Length) return false;
        var btn = buttons[selectedIndex];
        if (btn == null || !btn.interactable) return false;

        int coinsBefore = Coin_manager.TotalCoins;
        bool wallJumpBefore = WallJumpUnlocked;
        btn.onClick.Invoke();
        // onClick only fires purchase logic when it actually changed something
        return Coin_manager.TotalCoins != coinsBefore || WallJumpUnlocked != wallJumpBefore;
    }

    void HighlightSelection()
    {
        var buttons = ShopButtons();
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            var img = buttons[i].GetComponent<Image>();
            if (img != null) img.color = i == selectedIndex ? SelectedColor : IdleColor;
        }
    }

    static readonly Color IdleColor = new Color(0.35f, 0.28f, 0.16f, 1f);
    static readonly Color SelectedColor = new Color(0.62f, 0.5f, 0.2f, 1f);
    static readonly Color PanelColor = new Color(0.09f, 0.07f, 0.13f, 1f);   // fully opaque panel
    static readonly Color FrameColor = new Color(0.85f, 0.68f, 0.25f, 1f);  // gold border
    const float FrameThickness = 6f;

    // Four thin images forming a rectangular outline around `parent`'s rect.
    static void MakeFrame(RectTransform parent, float t, Color color)
    {
        MakeEdge(parent, "FrameTop", new Vector2(0.5f, 1f), new Vector2(0f, -t * 0.5f), new Vector2(parent.rect.width, t), color);
        MakeEdge(parent, "FrameBottom", new Vector2(0.5f, 0f), new Vector2(0f, t * 0.5f), new Vector2(parent.rect.width, t), color);
        MakeEdge(parent, "FrameLeft", new Vector2(0f, 0.5f), new Vector2(t * 0.5f, 0f), new Vector2(t, parent.rect.height), color);
        MakeEdge(parent, "FrameRight", new Vector2(1f, 0.5f), new Vector2(-t * 0.5f, 0f), new Vector2(t, parent.rect.height), color);
    }

    static void MakeEdge(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false; // frame is decoration only - clicks pass through to buttons/panel
    }

    void Refresh()
    {
        if (coinsLbl != null) coinsLbl.text = "Coins: " + Coin_manager.TotalCoins;
        if (buyBtnText != null) buyBtnText.text = WallJumpUnlocked ? "WALL JUMP OWNED" : (wallJumpPrice <= 0 ? "Get Wall Jump - FREE" : "Buy Wall Jump - " + wallJumpPrice + " coins");
        if (buyBtn != null) buyBtn.interactable = !WallJumpUnlocked;
        if (healBtnText != null) healBtnText.text = "Heart Container (+" + heartContainerHearts + " hearts) - " + heartContainerPrice + " coins";
        if (fullBtnText != null) fullBtnText.text = "Full Health - " + fullHealPrice + " coins";
    }

    void BuildUI()
    {
        canvasGO = new GameObject("ShopCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // dim the whole screen behind the panel so it reads as a modal
        var dimGO = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dimGO.transform.SetParent(canvasGO.transform, false);
        StretchFull(dimGO.GetComponent<RectTransform>());
        dimGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        var panelGO = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelGO.transform.SetParent(canvasGO.transform, false);
        var panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(980f, 760f);
        // force the rect to its final size now so MakeFrame can read parent.rect reliably
        panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 980f);
        panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 760f);
        panelGO.GetComponent<Image>().color = PanelColor;

        // gold frame around the whole panel (4 thin images: top/bottom/left/right)
        MakeFrame(panelRect, FrameThickness, FrameColor);

        var titleGO = MakeText("Title", "SHOP", 84, new Color(1f, 0.85f, 0.2f), panelRect);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -45f);
        titleRect.sizeDelta = new Vector2(920f, 100f);

        // swap the plain "SHOP" text for the pixel-art sign (button_1.png) when available
        var titleSprite = LoadTitleSprite();
        if (titleSprite != null)
        {
            var imgGO = new GameObject("TitleImage", typeof(RectTransform), typeof(Image));
            imgGO.transform.SetParent(panelRect, false);
            var imgRt = imgGO.GetComponent<RectTransform>();
            imgRt.anchorMin = imgRt.anchorMax = new Vector2(0.5f, 1f);
            imgRt.anchoredPosition = new Vector2(0f, -70f);
            float signH = 130f; // keep the square sign a readable size at the top of the panel
            imgRt.sizeDelta = new Vector2(signH, signH);
            var titleImg = imgGO.GetComponent<Image>();
            titleImg.sprite = titleSprite;
            titleImg.preserveAspect = true;
            titleImg.raycastTarget = false;

            // hide the text version behind the image (keeps layout code untouched)
            var txt = titleGO.GetComponent<Text>();
            if (txt != null) txt.enabled = false;
        }

        coinsLbl = MakeText("Coins", "Coins: 0", 48, Color.white, panelRect).GetComponent<Text>();
        var coinsRect = coinsLbl.GetComponent<RectTransform>();
        coinsRect.anchorMin = coinsRect.anchorMax = new Vector2(0.5f, 1f);
        coinsRect.anchoredPosition = new Vector2(0f, -160f);
        coinsRect.sizeDelta = new Vector2(920f, 70f);

        statusLbl = MakeText("Status", "", 38, new Color(0.6f, 1f, 0.6f), panelRect).GetComponent<Text>();
        var statusRect = statusLbl.GetComponent<RectTransform>();
        statusRect.anchorMin = statusRect.anchorMax = new Vector2(0.5f, 1f);
        statusRect.anchoredPosition = new Vector2(0f, -235f);
        statusRect.sizeDelta = new Vector2(920f, 70f);

        // three purchase buttons stacked down the middle of the panel
        buyBtn = MakeButton("WallJumpButton", panelRect, TryBuy, new Vector2(0f, -40f));
        buyBtnText = buyBtn.transform.Find("Label").GetComponent<Text>();
        healBtn = MakeButton("HeartContainerButton", panelRect, TryBuyHeartContainer, new Vector2(0f, -165f));
        healBtnText = healBtn.transform.Find("Label").GetComponent<Text>();
        fullBtn = MakeButton("FullHealButton", panelRect, TryBuyFullHeal, new Vector2(0f, -290f));
        fullBtnText = fullBtn.transform.Find("Label").GetComponent<Text>();

        var hintGO = MakeText("Hint", "W/S select - Space/Enter or mouse to buy - ESC closes - F1/F2/F3 free (debug)", 28, new Color(1f, 1f, 1f, 0.7f), panelRect);
        var hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 35f);
        hintRect.sizeDelta = new Vector2(940f, 60f);

        Refresh();
        HighlightSelection();
    }

    // One shop button: image + centred label text, anchored centre-relative at the given offset.
    Button MakeButton(string name, RectTransform parent, UnityEngine.Events.UnityAction onClick, Vector2 anchoredPos)
    {
        var btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(parent, false);
        var btn = btnGO.GetComponent<Button>();
        var img = btnGO.GetComponent<Image>();
        img.color = IdleColor;
        btn.onClick.AddListener(onClick);

        // hover/pressed feedback so the buttons clearly react to the mouse
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.55f, 0.45f, 0.22f, 1f);
        colors.pressedColor = new Color(0.7f, 0.6f, 0.3f, 1f);
        colors.disabledColor = new Color(0.25f, 0.25f, 0.25f, 1f);
        btn.colors = colors;

        var btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = anchoredPos;
        btnRect.sizeDelta = new Vector2(860f, 110f);

        MakeText("Label", "Button", 44, Color.white, btnRect);
        return btn;
    }

    // Loads the pixel-art shop sign. Tries the Assets path first (editor), then Resources
    // (works in builds too - a copy lives at Assets/Resources/button_1.png). Returns null when
    // nothing is found so the plain text title stays as fallback.
    Sprite LoadTitleSprite()
    {
        if (string.IsNullOrEmpty(titleSpritePath)) return null;
#if UNITY_EDITOR
        var editorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(titleSpritePath);
        if (editorSprite != null) return editorSprite;
#endif
        var fromResources = Resources.Load<Sprite>("button_1");
        if (fromResources != null) return fromResources;
        Debug.LogWarning($"[Shop] title sprite not found ('{titleSpritePath}' or Resources/button_1) - using text title.", this);
        return null;
    }

    GameObject MakeText(string name, string content, int size, Color color, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var lbl = go.GetComponent<Text>();
        lbl.text = content;
        lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lbl.fontSize = size;
        lbl.alignment = TextAnchor.MiddleCenter;
        lbl.color = color;
        // keep labels on one line - wrapping inside the small rects was clipping the text
        lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
        lbl.verticalOverflow = VerticalWrapMode.Overflow;
        return go;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}