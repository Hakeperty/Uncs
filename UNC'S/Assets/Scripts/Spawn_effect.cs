using System.Collections;
using UnityEngine;

// Plays a spawn animation when the object appears. While it plays the character is hidden
// and frozen (physics off, its scripts off), then it pops in partway through the effect.
public class Spawn_effect : MonoBehaviour
{
    [Header("Effect sheet")]
    public Texture2D sheet;          // spawn.png / spawn_2.png
    public int cellPixels = 64;
    public int frameCount = 9;
    public float fps = 14f;
    public int revealFrame = 4;      // the character shows up on this frame of the effect

    [Header("Size")]
    public float sizeMultiplier = 1.2f; // effect size compared to the character's art cell
    public int sortingOrder = 10;       // draw in front of the character

    [Header("Frozen while spawning")]
    public MonoBehaviour[] disableWhileSpawning; // e.g. Player_controller / Enemy_behaviour

    public bool IsSpawning { get; private set; }

    private Rigidbody2D rb;
    private Sprite_animator anim;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Sprite_animator>();

        // freeze right away so nothing moves on the first frame
        IsSpawning = sheet != null;
        if (!IsSpawning) return;

        foreach (var b in disableWhileSpawning) if (b != null) b.enabled = false;
        if (rb != null) rb.simulated = false;
    }

    void Start()
    {
        if (IsSpawning) StartCoroutine(PlaySpawn());
    }

    IEnumerator PlaySpawn()
    {
        if (anim != null) anim.SetVisible(false);

        // effect sprite, placed and sized like the character's art
        var go = new GameObject("SpawnEffect");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        if (anim != null && anim.Visual != null)
        {
            sr.sortingLayerID = anim.Visual.sortingLayerID;
            go.transform.localPosition = anim.Visual.transform.localPosition;
            go.transform.localScale = anim.Visual.transform.localScale * sizeMultiplier;
        }

        int cols = Mathf.Max(1, sheet.width / cellPixels);
        float frameTime = 1f / Mathf.Max(1f, fps);

        for (int i = 0; i < frameCount; i++)
        {
            int col = i % cols, row = i / cols;
            var rect = new Rect(col * cellPixels, sheet.height - (row + 1) * cellPixels, cellPixels, cellPixels);
            sr.sprite = Sprite.Create(sheet, rect, new Vector2(0.5f, 0f), cellPixels, 0, SpriteMeshType.FullRect);

            if (i == revealFrame)
            {
                if (anim != null) anim.SetVisible(true);
                Unfreeze();
            }

            yield return new WaitForSeconds(frameTime);
        }

        if (IsSpawning) // reveal frame was past the end of the sheet
        {
            if (anim != null) anim.SetVisible(true);
            Unfreeze();
        }
        Destroy(go);
    }

    void Unfreeze()
    {
        if (!IsSpawning) return;
        IsSpawning = false;
        if (rb != null) rb.simulated = true;
        foreach (var b in disableWhileSpawning) if (b != null) b.enabled = true;
    }
}
