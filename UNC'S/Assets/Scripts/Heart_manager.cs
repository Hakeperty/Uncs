using System;
using UnityEngine;

public class Heart_manager : MonoBehaviour
{
    [Header("Hearts")]
    public int smallMaxHearts = 1;   // small character buffer: 1 heart
    public int bigMaxHearts = 3;     // big character buffer: 3 hearts
    public int currentHearts;

    private bool isBig;

    // Fired when the player runs out of hearts (game over)
    public static event Action OnGameOver;

    void Start()
    {
        SetSize(false); // start small by default
    }

    void Update()
    {

    }

    public int MaxHearts => isBig ? bigMaxHearts : smallMaxHearts;

    public bool IsBig => isBig;

    // Switch between small (1 heart) and big (3 hearts). Keeps current hearts, clamped to the new max.
    public void SetSize(bool big)
    {
        isBig = big;
        currentHearts = Mathf.Min(currentHearts, MaxHearts);
    }

    // Returns true if the hit was survived, false if game over
    public bool TakeDamage()
    {
        currentHearts--;

        if (currentHearts <= 0)
        {
            currentHearts = 0;
            OnGameOver?.Invoke();
            Debug.Log("GAME OVER - out of hearts!");
            return false;
        }

        // Losing your last heart as a big character shrinks you back to small, Mario-style
        if (isBig && currentHearts == 1) SetSize(false);

        return true;
    }

    public void AddHeart()
    {
        currentHearts = Mathf.Min(currentHearts + 1, MaxHearts);
    }

    public void ResetHearts()
    {
        isBig = false;
        currentHearts = smallMaxHearts;
    }
}
