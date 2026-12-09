using UnityEngine;

// Shared enemy-death helper. Any script that "kills" an enemy should call
// Enemy_drops.Kill(enemy) instead of Destroy(enemy): this counts the kill,
// spills a few coin pickups at the enemy's position, and then removes it.
public static class Enemy_drops
{
    // Total enemies defeated this play session (shown on the game over screen).
    public static int Defeated { get; private set; }

    // Call on a full game restart if you want the count to go back to zero
    public static void Reset()
    {
        Defeated = 0;
    }

    // Drops
    public const int MinCoins = 1;
    public const int MaxCoins = 3;
    public const float Spread = 0.45f;      // sideways scatter so coins don't stack
    public const float SpawnLift = 0.7f;    // spawn slightly above the enemy

    private const string CoinResourcePath = "Coin"; // Assets/Resources/Coin.prefab
    private static GameObject coinPrefab;

    public static void Kill(GameObject enemy)
    {
        // inactive = already killed this frame (an enemy with several colliders can
        // show up more than once in an overlap query, and a kick spans many physics steps)
        if (enemy == null || !enemy.activeSelf) return;

        Defeated++;
        SpawnCoins(enemy.transform.position);

        // Deactivate first so a kick lasting several physics steps can't kill
        // (and pay out) the same enemy twice before Destroy runs.
        enemy.SetActive(false);
        Object.Destroy(enemy);
    }

    static void SpawnCoins(Vector3 position)
    {
        if (coinPrefab == null) coinPrefab = Resources.Load<GameObject>(CoinResourcePath);
        if (coinPrefab == null)
        {
            Debug.LogWarning("Enemy_drops: no Coin prefab found in Assets/Resources.");
            return;
        }

        int count = Random.Range(MinCoins, MaxCoins + 1);
        for (int i = 0; i < count; i++)
        {
            Vector3 spawn = position + new Vector3(
                Random.Range(-Spread, Spread),
                SpawnLift + Random.Range(0f, 0.35f),
                0f);

            Object.Instantiate(coinPrefab, spawn, Quaternion.identity);
        }
    }
}
