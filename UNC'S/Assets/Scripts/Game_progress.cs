using UnityEngine;

/// <summary>
/// Central persistence store for game-wide progress.
/// Uses PlayerPrefs so values survive scene reloads and editor playmode restarts.
/// Attach this as a component somewhere that survives loads (DontDestroyOnLoad recommended),
/// or reference it statically from other systems.
/// </summary>
public static class Game_progress
{
    // === Wall-jump ===
    private const string WALL_JUMP_UNLOCKED_KEY = "UNC_WALL_JUMP_UNLOCKED";
    public static bool WallJumpUnlocked
    {
        get => PlayerPrefs.GetInt(WALL_JUMP_UNLOCKED_KEY, 0) == 1;
        set => PlayerPrefs.SetInt(WALL_JUMP_UNLOCKED_KEY, value ? 1 : 0);
    }

    public static void SetWallJumpUnlocked(bool unlocked) => WallJumpUnlocked = unlocked;

    // === Max hearts ownership ===
    // Player starts with 3 max hearts; the 4th is a purchasable upgrade.
    private const string OWNED_MAX_HEARTS_KEY = "UNC_OWNED_MAX_HEARTS";
    public static int OwnedMaxHearts
    {
        get => PlayerPrefs.GetInt(OWNED_MAX_HEARTS_KEY, 3);
        set => PlayerPrefs.SetInt(OWNED_MAX_HEARTS_KEY, Mathf.Clamp(value, 3, 4));
    }

    public static void SetOwnedMaxHearts(int count) => OwnedMaxHearts = count;

    // === Coin total (also static, but persisted via its own class) ===
    // Kept here for convenience; Coin_manager.TotalCoins is the canonical source.
    public static int TotalCoins
    {
        get => Coin_manager.TotalCoins;
        set => Coin_manager.TotalCoins = value;
    }

    // Initialize any per-scene state that Awake needs.
    // Call once at app startup from a persistent object.
    [UnityEngine.RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitStaticState()
    {
        // Ensure PlayerPrefs are loaded; no-op if already present.
    }
}