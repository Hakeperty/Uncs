using System.Collections;
using UnityEngine;

// Plays a spawn animation when the object appears. While it plays the character is hidden
// and frozen (physics off, its scripts off), then it pops in partway through the effect.
// With waitForPlayer on (enemies), the character stays hidden and frozen until the player
// comes within triggerRange, and only then spawns in.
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

    [Header("Trigger")]
    public bool waitForPlayer = false;  // enemies: stay hidden until the player gets close
    public float triggerRange = 35f;    // how close the player has to be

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
        if (!IsSpawning) return;
        if (anim != null) anim.SetVisible(false); // hidden until the effect reveals it
        StartCoroutine(waitForPlayer ? WaitThenSpawn() : PlaySpawn());
    }

    IEnumerator WaitThenSpawn()
    {
        Transform player = null;
        var check = new WaitForSeconds(0.1f);
        while (true)
        {
            if (player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) player = p.transform;
            }
            if (player != null && Vector2.Distance(player.position, transform.position) <= triggerRange) break;
            yield return check;
        }
        yield return PlaySpawn();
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

    // The reverse: the character gets sucked into the effect (used by the end portal).
    // Freezes it, plays the effect backwards, hides it partway, then calls onDone.
    public IEnumerator PlayExit(System.Action onDone)
    {
        foreach (var bh in disableWhileSpawning) if (bh != null) bh.enabled = false;
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.simulated = false; }

        var go = new GameObject("ExitEffect");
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
        for (int i = frameCount - 1; i >= 0; i--)
        {
            int col = i % cols, row = i / cols;
            var rect = new Rect(col * cellPixels, sheet.height - (row + 1) * cellPixels, cellPixels, cellPixels);
            sr.sprite = Sprite.Create(sheet, rect, new Vector2(0.5f, 0f), cellPixels, 0, SpriteMeshType.FullRect);
            if (i == revealFrame && anim != null) anim.SetVisible(false);
            yield return new WaitForSeconds(frameTime);
        }
        if (anim != null) anim.SetVisible(false);
        Destroy(go);
        onDone?.Invoke();
    }

    void Unfreeze()
    {
        if (!IsSpawning) return;
        IsSpawning = false;
        if (rb != null) rb.simulated = true;
        foreach (var b in disableWhileSpawning) if (b != null) b.enabled = true;
    }
}
