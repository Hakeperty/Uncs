using System;

// Tracks the total collected coins for the whole game. It's a static class, so there is
// nothing to set up in the scene - just place Coin prefabs and they count automatically.
public static class Coin_manager
{
    public static int TotalCoins { get; private set; }

    // Fired with the new total whenever a coin is collected - hook your UI up to this
    public static event Action<int> OnCoinsChanged;

    public static void Add(int amount)
    {
        if (amount <= 0) return;
        TotalCoins += amount;
        OnCoinsChanged?.Invoke(TotalCoins);
    }

    // Spends coins (shop purchases). Returns false when the player can't afford it.
    public static bool Spend(int amount)
    {
        if (amount <= 0) return true;      // nothing to pay
        if (TotalCoins < amount) return false;
        TotalCoins -= amount;
        OnCoinsChanged?.Invoke(TotalCoins);
        return true;
    }

    // Call on a full game restart if you want the count to go back to zero
    public static void Reset()
    {
        TotalCoins = 0;
        OnCoinsChanged?.Invoke(TotalCoins);
    }
}