using System.Collections.Generic;
using UnityEngine;

// The globbob: a rock pile with a glowing eye. Touch it (walk into it or kick it) and it opens
// the end portal. Leave "portal To Open" empty to open every end portal in the level.
[RequireComponent(typeof(BoxCollider2D))]
public class Globbob : MonoBehaviour
{
    public Portal portalToOpen;          // empty = all end portals in the scene
    public Color usedTint = new Color(0.55f, 0.6f, 0.6f, 1f); // dims after it's been triggered

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;

    [Header("Top ball split")]
    public bool separateTopBall = true;      // cut the round ball off the sprite on trigger and drop it as a physics object
    [Range(0.5f, 1.5f)] public float ballRadiusScale = 1f; // fatten/thin the detected ball circle

    public bool Triggered { get; private set; }

    private Sprite_animator anim;

    void Start()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        anim = GetComponent<Sprite_animator>();
        if (snapToGround) SnapToGround();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Triggered || !other.CompareTag("Player")) return;
        Triggered = true;

        if (portalToOpen != null) portalToOpen.Open();
        else
        {
            foreach (var p in FindObjectsByType<Portal>())
                if (!p.isStartPortal) p.Open();
        }

        if (anim != null && anim.Visual != null) anim.Visual.color = usedTint;

        // cut the round top ball off the sprite so it becomes a real physics object
        if (separateTopBall) SplitTopBall();

        // knock any ball riding on the globbob loose so it falls with real physics
        foreach (var ball in GetComponentsInParent<Knockable_ball>(true))
            ball.ForceLoose();
        foreach (var ball in GetComponentsInChildren<Knockable_ball>(true))
            ball.ForceLoose();

        Debug.Log("Globbob triggered - the portal is open!");
    }

    // Cuts the round top ball out of the current sprite frame: the pile keeps a transparent hole
    // where the ball sat, and the ball itself becomes its own Rigidbody2D object that falls/rolls.
    void SplitTopBall()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null && anim != null) sr = anim.Visual;
        if (sr == null || sr.sprite == null) return;

        Sprite src = sr.sprite;
        Texture2D tex = src.texture;
        Rect rect = src.rect;
        int w = (int)rect.width, h = (int)rect.height;
        if (w <= 0 || h <= 0) return;

        Color[] px;
        try { px = tex.GetPixels((int)rect.xMin, (int)rect.yMin, w, h); }
        catch (System.Exception e) { Debug.LogWarning("Globbob ball split needs Read/Write Enabled on the sheet: " + e.Message, this); return; }

        // --- find the round top ball: scan rows from the sprite's visual top for the waist ---
        int[] rowMin = new int[h], rowMax = new int[h];
        for (int y = 0; y < h; y++) { rowMin[y] = -1; rowMax[y] = -1; }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (px[y * w + x].a > 0.5f)
                {
                    if (rowMin[y] < 0) rowMin[y] = x;
                    rowMax[y] = x;
                }

        int top = -1, bottom = -1;
        for (int y = h - 1; y >= 0; y--) if (rowMin[y] >= 0) { top = y; break; }   // GetPixels rows: index 0 = texture bottom
        for (int y = 0; y < h; y++) if (rowMin[y] >= 0) { bottom = y; break; }

        int waist = -1, waistWidth = int.MaxValue;
        int scanTop = top + Mathf.Max(4, (top - bottom) / 3);
        for (int y = bottom; y <= scanTop; y++)
        {
            if (rowMin[y] < 0) continue;
            int width = rowMax[y] - rowMin[y] + 1;
            if (width < waistWidth) { waistWidth = width; waist = y; }
        }
        if (waist < 0 || waist >= top) return; // no clear neck between ball and pile

        // circle centre/radius from the rows above the waist
        float sumX = 0f, sumY = 0f; int count = 0, widest = 0;
        for (int y = waist + 1; y <= top; y++)
        {
            if (rowMin[y] < 0) continue;
            sumX += (rowMin[y] + rowMax[y]) * 0.5f;
            sumY += y;
            count++;
            widest = Mathf.Max(widest, rowMax[y] - rowMin[y] + 1);
        }
        if (count == 0) return;
        float cx = sumX / count, cy = sumY / count;
        float radius = Mathf.Max(4f, widest * 0.5f) * ballRadiusScale;

        // --- two textures: the pile with a hole, and the ball on its own ---
        Color[] basePx = new Color[px.Length];
        System.Array.Copy(px, basePx, px.Length);
        int S = Mathf.CeilToInt(radius * 2f) + 2;
        var ballTex = new Texture2D(S, S, TextureFormat.RGBA32, false);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= radius * radius) basePx[y * w + x] = new Color(0f, 0f, 0f, 0f); // hole in the pile
            }

        var baseTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        baseTex.SetPixels(basePx);
        baseTex.Apply(false);

        Color[] ballPx = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x - (S - 1) * 0.5f, dy = y - (S - 1) * 0.5f;
                if (dx * dx + dy * dy <= radius * radius)
                {
                    int sx = Mathf.RoundToInt(cx + (x - (S - 1) * 0.5f));
                    int sy = Mathf.RoundToInt(cy + (y - (S - 1) * 0.5f));
                    if (sx >= 0 && sx < w && sy >= 0 && sy < h) ballPx[y * S + x] = px[sy * w + sx];
                }
            }
        ballTex.SetPixels(ballPx);
        ballTex.Apply(false);

        float ppu = src.pixelsPerUnit > 0f ? src.pixelsPerUnit : 100f;
        // ball gets a centre pivot so its transform.position IS the ball's centre in world space;
        // the pile keeps the source frame's pivot so it doesn't shift when swapped
        var ballSprite = Sprite.Create(ballTex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        ballSprite.name = src.name + "_topball";
        // src.pivot is in pixels; Sprite.Create expects a normalized (0-1) pivot
        var baseSprite = Sprite.Create(baseTex, new Rect(0f, 0f, w, h), new Vector2(src.pivot.x / w, src.pivot.y / h), ppu, 0, SpriteMeshType.FullRect);
        baseSprite.name = src.name + "_pile";

        // stop the animator overwriting our cut sprite, then show the headless pile
        if (anim != null) anim.enabled = false;
        sr.sprite = baseSprite;

        // world position of the ball's centre inside the source sprite (pivot-relative, flip-aware)
        // cx/cy are in rect-local pixels; src.pivot is in pixels (same space). No rect offset / width multiply.
        float flip = sr.flipX ? -1f : 1f;
        Vector2 localCenter = new Vector2(
            (cx + 0.5f - src.pivot.x) / ppu * flip,
            (cy + 0.5f - src.pivot.y) / ppu);
        Vector3 worldCenter = sr.transform.position + sr.transform.TransformVector(localCenter);

        var ballGO = new GameObject("Globbob_TopBall");
        ballGO.transform.position = worldCenter;
        ballGO.transform.localScale = sr.transform.lossyScale;
        var ballSr = ballGO.AddComponent<SpriteRenderer>();
        ballSr.sprite = ballSprite;
        ballSr.sortingLayerID = sr.sortingLayerID;
        ballSr.sortingOrder = sr.sortingOrder + 1;
        ballSr.color = sr.color;

        // Knockable_ball's RequireComponent adds a BoxCollider2D - the rolling ball wants circle only
        // Knockable_ball's Awake already ran with default settings - push ours in afterwards:
        // startsLoose is only read in Awake, so ForceLoose() is what actually makes it dynamic.
        var knock = ballGO.AddComponent<Knockable_ball>();
        knock.startsLoose = true;
        // radius is in local sprite units; CircleCollider2D.radius is also local (transform scale applies).
        knock.colliderRadiusOverride = radius / ppu;
        knock.RefitCircle();
        knock.ForceLoose();

        // Knockable_ball has [RequireComponent(BoxCollider2D)], so Unity refuses to DESTROY the box
        // while the script lives - disable it instead. The rolling circle collider takes over.
        var box = ballGO.GetComponent<BoxCollider2D>();
        if (box != null) box.enabled = false;

        // little pop away from the pile so it visibly drops off (and make sure it actually simulates)
        var rb = ballGO.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.simulated = true;
            rb.gravityScale = 1f;
            rb.constraints = RigidbodyConstraints2D.None;
            rb.WakeUp();
            rb.linearVelocity = new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 3f));
        }
    }

    void SnapToGround()
    {
        Vector2 from = (Vector2)transform.position + Vector2.up * 3f;
        foreach (var hit in Physics2D.RaycastAll(from, Vector2.down, snapDistance + 3f))
        {
            if (hit.collider.isTrigger || !hit.collider.CompareTag("Map")) continue;
            transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
            return;
        }
    }
}
