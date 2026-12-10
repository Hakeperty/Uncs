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

    [Header("Values - tweak freely")]
    public int wallJumpPrice = 10;          // coins the wall jump upgrade costs
    public string secretCode = "WALLJUMP"; // type this anywhere to unlock for free
    public float wallJumpForce = 13f;       // upward boost when jumping off a wall
    public float wallJumpPush = 9f;         // horizontal push away from the wall

    [Header("Interaction")]
    public float interactRange = 2.5f;      // how close the player must be to press E
    public float hintHeight = 1.6f;         // world units above the shop where the "Press E" hint floats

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
    private Text coinsLbl, statusLbl, buyBtnText;
    private Button buyBtn;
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

        var lblGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
        lblGO.transform.SetParent(canvasGO.transform, false);
        var rt = lblGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 80f);
        var lbl = lblGO.GetComponent<Text>();
        lbl.text = "Press E to shop";
        lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lbl.fontSize = 42;
        lbl.alignment = TextAnchor.MiddleCenter;
        lbl.color = new Color(1f, 0.95f, 0.6f);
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
        coinsLbl = statusLbl = buyBtnText = null;
        buyBtn = null;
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

    void TryBuy()
    {
        if (WallJumpUnlocked) return;
        if (Coin_manager.Spend(wallJumpPrice)) UnlockWallJump("WALL JUMP purchased!");
        else if (statusLbl != null) statusLbl.text = "Not enough coins - you have " + Coin_manager.TotalCoins + ".";
    }

    void Refresh()
    {
        if (coinsLbl != null) coinsLbl.text = "Coins: " + Coin_manager.TotalCoins;
        if (buyBtnText != null) buyBtnText.text = WallJumpUnlocked ? "WALL JUMP OWNED" : "Buy Wall Jump - " + wallJumpPrice + " coins";
        if (buyBtn != null) buyBtn.interactable = !WallJumpUnlocked;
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
        dimGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        var panelGO = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelGO.transform.SetParent(canvasGO.transform, false);
        var panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 460f);
        panelGO.GetComponent<Image>().color = new Color(0.12f, 0.1f, 0.16f, 0.97f);

        var titleGO = MakeText("Title", "SHOP", 72, new Color(1f, 0.85f, 0.2f), panelRect);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -40f);
        titleRect.sizeDelta = new Vector2(700f, 90f);

        coinsLbl = MakeText("Coins", "Coins: 0", 40, Color.white, panelRect).GetComponent<Text>();
        var coinsRect = coinsLbl.GetComponent<RectTransform>();
        coinsRect.anchorMin = coinsRect.anchorMax = new Vector2(0.5f, 1f);
        coinsRect.anchoredPosition = new Vector2(0f, -140f);
        coinsRect.sizeDelta = new Vector2(700f, 60f);

        statusLbl = MakeText("Status", "", 34, new Color(0.6f, 1f, 0.6f), panelRect).GetComponent<Text>();
        var statusRect = statusLbl.GetComponent<RectTransform>();
        statusRect.anchorMin = statusRect.anchorMax = new Vector2(0.5f, 0.5f);
        statusRect.anchoredPosition = new Vector2(0f, -40f);
        statusRect.sizeDelta = new Vector2(700f, 60f);

        var btnGO = new GameObject("BuyButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(panelRect, false);
        buyBtn = btnGO.GetComponent<Button>();
        var btnImage = btnGO.GetComponent<Image>();
        btnImage.color = new Color(0.35f, 0.28f, 0.16f, 1f);
        buyBtn.onClick.AddListener(TryBuy);

        var btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = btnRect.anchorMax = new Vector2(0.5f, 0.5f);
        btnRect.anchoredPosition = new Vector2(0f, -140f);
        btnRect.sizeDelta = new Vector2(460f, 90f);

        buyBtnText = MakeText("Label", "Buy Wall Jump", 38, Color.white, btnGO.GetComponent<RectTransform>()).GetComponent<Text>();
        StretchFull(buyBtnText.GetComponent<RectTransform>());

        var hintGO = MakeText("Hint", "ESC closes the shop - type the secret code anywhere to unlock free", 26, new Color(1f, 1f, 1f, 0.7f), panelRect);
        var hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 30f);
        hintRect.sizeDelta = new Vector2(720f, 50f);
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