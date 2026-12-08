using UnityEngine;
using UnityEngine.SceneManagement;

// Start / end portal for a level.
//  - Start portal: when the level loads, the player is moved to the portal's glowing side and
//    comes out with their spawn effect (the green swirl).
//  - End portal: starts closed. A Globbob opens it. Once open, touching it sucks the player in
//    (spawn effect played backwards) and the next level loads.
//    Closed look: plays a "closed" clip if the Sprite_animator has one, otherwise the portal
//    is shown dark and see-through until it opens.
// Both portals drop onto the ground below them, so they stay put even if the floor under them moves.
[RequireComponent(typeof(BoxCollider2D))]
public class Portal : MonoBehaviour
{
    public bool isStartPortal = true;
    public int facing = 1;               // side the green glow is on: 1 = right, -1 = left
    public float exitDistance = 3f;      // how far out from the portal the player appears
    public float exitHeight = 2.5f;      // player spawn height above the portal's base

    [Header("Portal position (world units)")]
    public float portalX = 0f;            // world X where the portal sits
    public float portalY = 0f;            // world Y where the portal sits (ground snap can still adjust it)

    [Header("Open / closed")]
    public bool startsOpen = false;      // end portals wait for a Globbob; start portals are always open
    public Color closedTint = new Color(0.25f, 0.25f, 0.3f, 0.45f); // used until there's closed-portal art
    public float openFadeTime = 0.6f;

    [Header("End portal")]
    public string nextScene = "";        // empty = next scene in Build Settings (or restart if this is the last one)

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;     // how far down to look for a "Map" floor

    private bool used;
    private Sprite_animator anim;
    private float openBlend;   // 0 = closed look, 1 = open look

    public bool IsOpen { get; private set; }

    void Start()
    {
        transform.position = new Vector3(portalX, portalY, transform.position.z);
        if (snapToGround) SnapToGround();

        anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.SetFacing(facing);

        IsOpen = isStartPortal || startsOpen;
        openBlend = IsOpen ? 1f : 0f;
        if (anim != null) anim.Play(!IsOpen && anim.Has("closed") ? "closed" : "idle");
        ApplyLook();

        GetComponent<BoxCollider2D>().isTrigger = true;

        if (isStartPortal) PlacePlayer();
    }

    // Called by a Globbob.
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (anim != null) anim.Play(anim.Has("open") ? "open" : "idle");
        Debug.Log($"{name} opened!");
    }

    void Update()
    {
        if (anim == null) return;

        // after a one-shot "open" clip, settle on the looping idle
        if (IsOpen && anim.CurrentClip == "open" && anim.IsFinished) anim.Play("idle");

        float target = IsOpen ? 1f : 0f;
        if (!Mathf.Approximately(openBlend, target))
        {
            openBlend = Mathf.MoveTowards(openBlend, target, Time.deltaTime / Mathf.Max(0.01f, openFadeTime));
            ApplyLook();
        }
    }

    void ApplyLook()
    {
        if (anim == null || anim.Visual == null) return;
        // with real closed art, no tint is needed
        bool hasClosedArt = anim.Has("closed");
        anim.Visual.color = hasClosedArt ? Color.white : Color.Lerp(closedTint, Color.white, openBlend);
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

    void PlacePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Vector3 pos = transform.position + new Vector3(facing * exitDistance, exitHeight, 0f);
        player.transform.position = pos;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
    }

    void OnTriggerEnter2D(Collider2D other) => TryEnter(other);
    void OnTriggerStay2D(Collider2D other) => TryEnter(other); // standing in it while it opens

    void TryEnter(Collider2D other)
    {
        if (isStartPortal || used || !IsOpen || !other.CompareTag("Player")) return;
        used = true;

        Debug.Log("Level complete!");
        var fx = other.GetComponent<Spawn_effect>();
        if (fx != null && fx.sheet != null) StartCoroutine(fx.PlayExit(LoadNext));
        else LoadNext();
    }

    void LoadNext()
    {
        if (!string.IsNullOrEmpty(nextScene)) { SceneManager.LoadScene(nextScene); return; }

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(next);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // last level: play it again
    }
}
