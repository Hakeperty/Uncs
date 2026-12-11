using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// White-box shop canvas list menu.
/// Navigate with W/S or Arrow Up/Down, buy with E/Space.
/// Shows live coin count and [OWNED] / affordability state per item.
/// </summary>
public class ShopMenu : MonoBehaviour
{
    [Header("References")]
    public Text coinText; // UI Text showing current coin total
    public GameObject purchasePanel; // panel that shows the selected item's info
    public Text itemLabel; // label showing "WALL JUMP", "HEART REFILL", "4TH HEART"
    public Text itemCost; // cost text
    public Text itemStatus; // "[OWNED]" or affordability message

    [Header("Layout")]
    public float verticalSpacing = 40f; // space between menu items

    // ==== Data ====

    public struct Entry
    {
        public Shop_stall.Kind kind;
        public string label;
        public int cost;
    }

    [Header("Items")]
    public Entry[] items; // filled by the builder (UNCLevelBuilder.BuildShopMenu)

    // ==== State ====

    private int selectedIndex = 0;
    private bool isActive = false;

    // UI cache
    private Transform _content;

    // ==== Public API ====

    /// <summary>Call when the menu is opened (from the Shop scene loader).</summary>
    public static bool Active { get; private set; }

    // ==== Unity lifecycle ====

    private void Awake()
    {
        // Ensure only one shop menu exists across loads.
        var existing = FindObjectsByType<ShopMenu>(FindObjectsSortMode.None);
        foreach (var other in existing)
        {
            if (other != this) Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        // Subscribe to coin changes so UI updates automatically.
        Coin_manager.OnCoinsChanged += UpdateCoinUI;
        UpdateCoinUI(Coin_manager.TotalCoins);
    }

    private void OnDisable()
    {
        Coin_manager.OnCoinsChanged -= UpdateCoinUI;
    }

    private void Start()
    {
        // Cache content transform.
        _content = transform.Find("Viewport/Content");
        if (_content == null) _content = transform; // fallback
        // Select the first item.
        SelectIndex(0);
    }

    private void Update()
    {
        if (!isActive) return;

        // W/S or Arrow navigation using Unity Input.
        var input = UnityEngine.Input.inputString;
        // Simplified: check keyboard state via GetKeyDown for W/A/S/D or Up/Down/Enter
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            SelectIndex(selectedIndex - 1);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            SelectIndex(selectedIndex + 1);

        // E or Space to buy.
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
        {
            BuySelected();
        }
    }

    // ==== Navigation ====

    private void SelectIndex(int target)
    {
        int n = Mathf.Clamp(target, 0, items.Length - 1);
        if (n == selectedIndex) return;
        selectedIndex = n;
        UpdateSelectionUI();
    }

    private void UpdateSelectionUI()
    {
        // Update label/cost/status for the selected entry.
        var entry = items[selectedIndex];
        itemLabel.text = entry.label;
        itemCost.text = $"Cost: {entry.cost} coins";

        if (Game_progress.WallJumpUnlocked && entry.kind == Shop_stall.Kind.WallJumpFree)
        {
            itemStatus.text = "[OWNED]";
            itemStatus.color = Color.green;
        }
        else if (Game_progress.OwnedMaxHearts >= 4 && entry.kind == Shop_stall.Kind.MaxHeart)
        {
            itemStatus.text = "[OWNED]";
            itemStatus.color = Color.green;
        }
        else if (Coin_manager.TotalCoins >= entry.cost)
        {
            itemStatus.text = "BUY";
            itemStatus.color = Color.white;
        }
        else
        {
            itemStatus.text = "NOT ENOUGH";
            itemStatus.color = Color.red;
        }
    }

    // ==== Purchase ====

    private void BuySelected()
    {
        var entry = items[selectedIndex];

        // Wall Jump Free is always available (free).
        if (entry.kind == Shop_stall.Kind.WallJumpFree)
        {
            Game_progress.SetWallJumpUnlocked(true);
            itemStatus.text = "[OWNED]";
            itemStatus.color = Color.green;
            Debug.Log("[Shop] wall jump unlocked from menu!");
            return;
        }

        // Heart Refill: costs coins, grants 1 heart.
        if (entry.kind == Shop_stall.Kind.HeartRefill)
        {
            if (!Coin_manager.Spend(entry.cost))
            {
                itemStatus.text = "NOT ENOUGH";
                itemStatus.color = Color.red;
                return;
            }
            var hearts = FindAnyObjectByType<Heart_manager>();
            if (hearts != null) hearts.AddHeart(1);
            else Coin_manager.Add(entry.cost); // no manager in this scene: hand the coins back
            itemStatus.text = "HEALED";
            itemStatus.color = Color.green;
            Debug.Log("[Shop] heart refilled from menu!");
            UpdateSelectionUI(); // refresh cost state
            return;
        }

        // 4th Max Heart: costs coins, unlocks permanently.
        if (entry.kind == Shop_stall.Kind.MaxHeart)
        {
            if (Game_progress.OwnedMaxHearts >= 4)
            {
                itemStatus.text = "OWNED";
                itemStatus.color = Color.green;
                return;
            }
            if (!Coin_manager.Spend(entry.cost))
            {
                itemStatus.text = "NOT ENOUGH";
                itemStatus.color = Color.red;
                return;
            }
            Game_progress.SetOwnedMaxHearts(4);
            var manager = FindAnyObjectByType<Heart_manager>();
            if (manager != null) manager.SetMaxHearts(4);
            Debug.Log("[Shop] 4th heart unlocked from menu!");
            itemStatus.text = "[OWNED]";
            itemStatus.color = Color.green;
            UpdateSelectionUI();
            return;
        }
    }

    // ==== API: called by the Shop scene builder ====

    /// <summary>Open the shop menu. Call from the Shop scene's loader.</summary>
    public static void Open()
    {
        var menu = FindAnyObjectByType<ShopMenu>();
        if (menu != null)
        {
            menu.isActive = true;
            menu.gameObject.SetActive(true);
            Active = true;
            // Ensure selection resets.
            menu.SelectIndex(0);
        }
        else
        {
            Debug.LogWarning("[ShopMenu] No ShopMenu instance found in Shop scene.");
        }
    }

    /// <summary>Close the shop menu.</summary>
    public static void Close()
    {
        var menu = FindAnyObjectByType<ShopMenu>();
        if (menu != null)
        {
            menu.isActive = false;
            menu.gameObject.SetActive(false);
            Active = false;
        }
    }

    private void UpdateCoinUI(int total)
    {
        if (coinText != null) coinText.text = $"Coins: {total}";
    }
}