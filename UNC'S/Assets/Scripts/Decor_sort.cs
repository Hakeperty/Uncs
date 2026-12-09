using UnityEngine;

// Keeps a decoration drawn in front of or behind the player.
// AutoByY uses painter's order (lower on screen draws in front), like classic 2D depth sorting.
[RequireComponent(typeof(SpriteRenderer))]
public class Decor_sort : MonoBehaviour
{
    public enum PlayerSort { AutoByY, BehindPlayer, InFrontOfPlayer }

    [Tooltip("Auto: drawn in front when lower on screen than the player.\n" +
             "Behind/InFront: fixed relative to the player's sorting order.")]
    public PlayerSort mode = PlayerSort.AutoByY;

    // Extra nudge on top of the computed order, handy for ties or layering tweaks.
    public int sortingOffset = 0;

    [Tooltip("Tag used to find the player.")]
    public string playerTag = "Player";

    private SpriteRenderer sr;
    private Transform playerTf;
    private SpriteRenderer playerSr;
    private int playerOrder;
    private bool resolved;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        TryFindPlayer();
        ApplySort();
    }

    void LateUpdate()
    {
        // retry until the player exists, then keep AutoByY fresh every frame
        if (!resolved) TryFindPlayer();
        ApplySort();
    }

    bool TryFindPlayer()
    {
        var p = GameObject.FindGameObjectWithTag(playerTag);
        if (p == null) return false;

        playerTf = p.transform;
        playerSr = p.GetComponent<SpriteRenderer>();
        if (playerSr == null) playerSr = p.GetComponentInChildren<SpriteRenderer>(true);
        playerOrder = playerSr != null ? playerSr.sortingOrder : 0;
        resolved = true;
        return true;
    }

    void ApplySort()
    {
        if (!resolved || sr == null) return;

        int order;
        switch (mode)
        {
            case PlayerSort.BehindPlayer:
                order = playerOrder - 1 + sortingOffset;
                break;
            case PlayerSort.InFrontOfPlayer:
                order = playerOrder + 1 + sortingOffset;
                break;
            default: // AutoByY: painter's order by bottom edge vs the player's feet
                float myBottom = sr.bounds.min.y;
                float playerFeet = playerTf.position.y;
                order = playerOrder + (myBottom < playerFeet ? 1 : -1) + sortingOffset;
                break;
        }

        // safeguard: never go below the background layer (typically -1 or lower in scene)/
        // if the background is at -1, clamp extras to >= 0 so they don't hide it
        if (order < 0 && playerOrder >= 0) order = 0;

        if (sr.sortingOrder != order) sr.sortingOrder = order;
    }
}