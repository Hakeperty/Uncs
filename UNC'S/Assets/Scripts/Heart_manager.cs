using System;
using UnityEngine;

public class Heart_manager : MonoBehaviour
{
    [Header("Hearts")]
    public int maxHearts = 3;            // player always starts with 3 hearts
    public int currentHearts;

    [Header("Damage")]
    public float invincibilityTime = 1f; // grace period after a hit so one enemy can't drain every heart at once

    private float invincibleUntil;

    // Fired whenever the heart count changes (current, max) - hook your heart UI up to this
    public static event Action<int, int> OnHeartsChanged;

    // Fired when the player runs out of hearts (game over)
    public static event Action OnGameOver;

    public bool IsDead => currentHearts <= 0;
    public bool IsInvincible => Time.time < invincibleUntil;

    void Awake()
    {
        // Honor any previously purchased max-heart upgrades from Game_progress.
        int owned = Game_progress.OwnedMaxHearts;
        if (owned > maxHearts) maxHearts = owned;
        ResetHearts(); // start with full hearts respecting the (possibly upgraded) max
    }

    // Returns true if the player is still alive after the hit, false if game over.
    // Hits during the invincibility window are ignored.
    public bool TakeDamage(int amount = 1)
    {
        if (IsDead) return false;
        if (IsInvincible) return true;

        currentHearts = Mathf.Max(currentHearts - amount, 0);
        invincibleUntil = Time.time + invincibilityTime;
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);

        if (currentHearts == 0)
        {
            Debug.Log("GAME OVER - out of hearts!");
            OnGameOver?.Invoke();
            return false;
        }

        return true;
    }

    // Instantly lose every heart (time up, falling into a pit, etc.). Ignores invincibility.
    public void Kill()
    {
        if (IsDead) return;
        currentHearts = 0;
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
        Debug.Log("GAME OVER - player killed!");
        OnGameOver?.Invoke();
    }

    public void AddHeart(int amount = 1)
    {
        if (IsDead) return;
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }

    // Shop "heart container": permanently raises the maximum heart count and grants the
    // same number of hearts right away.
    public void AddMaxHearts(int amount)
    {
        if (amount <= 0 || IsDead) return;
        maxHearts += amount;
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }

    // Shop "full health": refill every heart.
    public void FullHeal()
    {
        if (IsDead) return;
        currentHearts = maxHearts;
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }

    // Shop "set max hearts": permanently sets the max heart count (e.g. from 3 to 4).
    // If the player already owns this many, it's a no-op.
    public void SetMaxHearts(int count)
    {
        if (count <= maxHearts) return; // already at or above this count
        maxHearts = count;
        currentHearts = Mathf.Min(currentHearts, maxHearts);
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }

    public void ResetHearts()
    {
        currentHearts = maxHearts;
        invincibleUntil = 0f;
        OnHeartsChanged?.Invoke(currentHearts, maxHearts);
    }
}
