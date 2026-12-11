using UnityEngine;

/// <summary>
/// White-box stall UI in the Shop scene.
/// Three purchase types: WallJumpFree (free unlock), HeartRefill (5 coins),
/// and MaxHeart (20 coins for the 4th max heart).
/// </summary>
public class Shop_stall : MonoBehaviour
{
    public enum Kind { WallJumpFree, HeartRefill, MaxHeart }

    [Header("Inspectors")]
    public Kind kind;
    public int cost; // in coins; 0 for WallJumpFree

    // Called by the UI (Button OnClick) while the player is inside the stall trigger.
    public void Buy()
    {
        // If the shop menu is open, stall presses are inert — prevent double-spend.
        if (ShopMenu.Active) return;

        Purchase(kind, cost);
    }

    // Shared purchase logic so the stall triggers and the ShopMenu canvas behave identically.
    public static bool Purchase(Kind kind, int cost)
    {
        switch (kind)
        {
            case Kind.WallJumpFree:
                Game_progress.SetWallJumpUnlocked(true);
                Debug.Log("[Shop] wall jump unlocked!");
                return true;

            case Kind.HeartRefill:
                if (!Coin_manager.Spend(cost)) return false;
                var hearts = FindAnyObjectByType<Heart_manager>();
                if (hearts != null) hearts.AddHeart(1);
                else Coin_manager.Add(cost); // no manager in this scene: hand the coins back
                Debug.Log("[Shop] heart refilled.");
                return true;

            case Kind.MaxHeart:
                if (Game_progress.OwnedMaxHearts >= 4)
                {
                    Debug.Log("[Shop] you already own the max hearts.");
                    return false;
                }
                if (!Coin_manager.Spend(cost)) return false;
                Game_progress.SetOwnedMaxHearts(4);
                var manager = FindAnyObjectByType<Heart_manager>();
                if (manager != null) manager.SetMaxHearts(4); // live update; Awake picks it up on every future load
                Debug.Log("[Shop] 4th heart unlocked!");
                return true;
        }

        return false;
    }
}