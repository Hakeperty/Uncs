using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Start / end portal for a level.
//  - Start portal: when the level loads, the player is moved to the portal's glowing side and
//    comes out with their spawn effect (the green swirl).
//  - End portal: starts closed. A Globbob opens it. Once open, touching it sucks the player in
//    (spawn effect played backwards) and the next level loads.
//    Closed look: plays a "closed" clip if the Sprite_animator has one, otherwise the portal
//    is shown dark and see-through until it opens.
// A portal stays exactly where it is placed in the scene (its art/visual is a child, so it always
// moves with it). With ground snap on it only drops onto the floor right below it.
[RequireComponent(typeof(BoxCollider2D))]
public class Portal : MonoBehaviour
{
    // Which way the portal points / where the player comes out of it.
    public enum Direction { Right, Left, Up, Down }

    public bool isStartPortal = true;
    [Tooltip("Direction the portal faces: flips the art and decides which side the player exits on.")]
    public Direction direction = Direction.Right;
    [Tooltip("Legacy left/right facing (1 = right, -1 = left). Ignored when direction is Up/Down.")]
    public int facing = 1;               // side the green glow is on: 1 = right, -1 = left
    public float exitDistance = 3f;      // how far out from the portal the player appears (horizontal)
    public float exitHeight = 2.5f;      // player spawn height above the portal's base (vertical exits use this too)

    [Header("Open / closed")]
    public bool startsOpen = false;      // end portals wait for a Globbob; start portals are always open
    public Color closedTint = new Color(0.25f, 0.25f, 0.3f, 0.45f); // used until there's closed-portal art
    public float openFadeTime = 0.6f;

    [Header("End portal")]
    [Tooltip("Drag a scene from the Project window here. Leave empty to use the next scene in Build Settings " +
             "(or restart this level if it's the last one). The dragged scene must also be added to Build Settings " +
             "to load at runtime - you'll get a console warning if it isn't.")]
    public SceneAsset nextScene;          // drag & drop from the Project window

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;     // how far down to look for a "Map" floor

    private bool used;
    private Sprite_animator anim;
    private float openBlend;   // 0 = closed look, 1 = open look

    public bool IsOpen { get; private set; }

    // Scene to respawn at after death. Updated to the destination of every portal teleport,
    // so restarting after a death puts you back at the last level you teleported into.
    public static string LastCheckpointScene { get; private set; } = "SampleScene";

    // Call this whenever the player teleports into a new level, so death restarts here.
    public static void SetCheckpoint(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName)) LastCheckpointScene = sceneName;
    }

    void Start()
    {
        // no position override: the portal (and its visual/shadow child) stays where it was placed.
        // Ground snap only drops it onto the floor directly below, never sideways.
        if (snapToGround) SnapToGround();

        anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.SetFacing(FlipX());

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

    // Horizontal component of the facing direction (1 = right, -1 = left). Vertical
    // directions keep whatever horizontal flip was serialized in `facing`.
    int FlipX()
    {
        switch (direction)
        {
            case Direction.Right: return 1;
            case Direction.Left: return -1;
            default: return facing != 0 ? facing : 1; // Up/Down don't flip the art sideways
        }
    }

    void PlacePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Vector3 pos = transform.position + ExitOffset();
        player.transform.position = pos;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
    }

    // Where the player appears relative to the portal, based on which way it points.
    Vector3 ExitOffset()
    {
        switch (direction)
        {
            case Direction.Left: return new Vector3(-exitDistance, exitHeight * 0.5f, 0f);
            case Direction.Up: return new Vector3(0f, exitDistance + exitHeight, 0f);
            case Direction.Down: return new Vector3(0f, -(exitDistance + exitHeight), 0f);
            default: return new Vector3(exitDistance, exitHeight, 0f); // Right
        }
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
        string sceneToLoad = ResolveNextScene();
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            SetCheckpoint(sceneToLoad); // remember where the player teleported to
            SceneManager.LoadScene(sceneToLoad);
            return;
        }

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings)
        {
            SetCheckpoint(SceneManager.GetActiveScene().name);
            SceneManager.LoadScene(next);
        }
        else
        {
            SetCheckpoint(SceneManager.GetActiveScene().name); // last level: replay itself
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // Turns the dragged SceneAsset into something LoadScene understands. In the editor we can read the
    // real asset path; in a build the scene still has to be in Build Settings, so fall back to its name.
    string ResolveNextScene()
    {
        if (nextScene == null) return "";

#if UNITY_EDITOR
        string path = UnityEditor.AssetDatabase.GetAssetPath(nextScene);
        if (!string.IsNullOrEmpty(path)) return System.IO.Path.GetFileNameWithoutExtension(path);
#endif
        return nextScene.name; // asset file name == scene name, works when it's in Build Settings
    }

#if UNITY_EDITOR
    // Warn right away (in the inspector) if a dragged scene was never added to Build Settings -
    // that's the usual reason an end portal "doesn't work".
    void OnValidate()
    {
        if (nextScene == null || isStartPortal) return;
        string path = UnityEditor.AssetDatabase.GetAssetPath(nextScene);
        foreach (var sc in UnityEditor.EditorBuildSettings.scenes)
            if (sc.enabled && System.IO.Path.GetFileNameWithoutExtension(sc.path) == nextScene.name) return;
        Debug.LogWarning($"[Portal] '{nextScene.name}' is not in Build Settings (File > Build Profiles). " +
                         "Add it there or the end portal can't load it.", this);
    }
#endif
}
