
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

[RequireComponent(typeof(BoxCollider2D))]
public class Portal : MonoBehaviour
{
    // Which way the portal points.
    public enum Direction { Right, Left, Up, Down }

    public bool isStartPortal = true;

    [Tooltip("Direction the portal faces.")]
    public Direction direction = Direction.Right;

    [Tooltip("Legacy left/right facing (1 = right, -1 = left).")]
    public int facing = 1;

    public float exitDistance = 3f;
    public float exitHeight = 2.5f;

    [Header("Open / closed")]
    public bool startsOpen = false;
    public Color closedTint = new Color(0.25f, 0.25f, 0.3f, 0.45f);
    public float openFadeTime = 0.6f;

    [Header("End portal")]
    [Tooltip("Enter the destination scene name. Leave empty to load the next scene in Build Settings.")]
    public string nextScene;

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;

    private bool used;
    private Sprite_animator anim;
    private float openBlend;

    public bool IsOpen { get; private set; }

    // Scene to respawn at after death.
    public static string LastCheckpointScene { get; private set; } = "SampleScene";

    public static void SetCheckpoint(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
            LastCheckpointScene = sceneName;
    }

    void Start()
    {
        if (snapToGround)
            SnapToGround();

        anim = GetComponent<Sprite_animator>();

        if (anim != null)
            anim.SetFacing(FlipX());

        IsOpen = isStartPortal || startsOpen;
        openBlend = IsOpen ? 1f : 0f;

        if (anim != null)
            anim.Play(!IsOpen && anim.Has("closed") ? "closed" : "idle");

        ApplyLook();

        GetComponent<BoxCollider2D>().isTrigger = true;

        if (isStartPortal)
            PlacePlayer();
    }

    // Called by a Globbob.
    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;

        if (anim != null)
            anim.Play(anim.Has("open") ? "open" : "idle");

        Debug.Log($"{name} opened!");
    }

    void Update()
    {
        if (anim == null)
            return;

        // After the open animation, return to idle.
        if (IsOpen && anim.CurrentClip == "open" && anim.IsFinished)
            anim.Play("idle");

        float target = IsOpen ? 1f : 0f;

        if (!Mathf.Approximately(openBlend, target))
        {
            openBlend = Mathf.MoveTowards(
                openBlend,
                target,
                Time.deltaTime / Mathf.Max(0.01f, openFadeTime)
            );

            ApplyLook();
        }
    }

    void ApplyLook()
    {
        if (anim == null || anim.Visual == null)
            return;

        bool hasClosedArt = anim.Has("closed");

        anim.Visual.color = hasClosedArt
            ? Color.white
            : Color.Lerp(closedTint, Color.white, openBlend);
    }

    void SnapToGround()
    {
        Vector2 from = (Vector2)transform.position + Vector2.up * 3f;

        foreach (var hit in Physics2D.RaycastAll(
            from,
            Vector2.down,
            snapDistance + 3f))
        {
            if (hit.collider.isTrigger || !hit.collider.CompareTag("Map"))
                continue;

            transform.position = new Vector3(
                transform.position.x,
                hit.point.y,
                transform.position.z
            );

            return;
        }
    }

    int FlipX()
    {
        switch (direction)
        {
            case Direction.Right:
                return 1;

            case Direction.Left:
                return -1;

            default:
                return facing != 0 ? facing : 1;
        }
    }

    void PlacePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        Vector3 pos = transform.position + ExitOffset();

        player.transform.position = pos;

        var rb = player.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.position = pos;
            rb.linearVelocity = Vector2.zero;
        }
    }

    Vector3 ExitOffset()
    {
        switch (direction)
        {
            case Direction.Left:
                return new Vector3(-exitDistance, exitHeight * 0.5f, 0f);

            case Direction.Up:
                return new Vector3(0f, exitDistance + exitHeight, 0f);

            case Direction.Down:
                return new Vector3(0f, -(exitDistance + exitHeight), 0f);

            default:
                return new Vector3(exitDistance, exitHeight, 0f);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryEnter(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryEnter(other);
    }

    void TryEnter(Collider2D other)
    {
        if (isStartPortal || used || !IsOpen || !other.CompareTag("Player"))
            return;

        used = true;

        Debug.Log("Level complete!");

        var fx = other.GetComponent<Spawn_effect>();

        if (fx != null && fx.sheet != null)
            StartCoroutine(fx.PlayExit(LoadNext));
        else
            LoadNext();
    }

    void LoadNext()
    {
        string sceneToLoad = ResolveNextScene();

        // Load the manually specified scene.
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            SetCheckpoint(sceneToLoad);
            SceneManager.LoadScene(sceneToLoad);
            return;
        }

        // Otherwise load the next scene in Build Settings.
        int next = SceneManager.GetActiveScene().buildIndex + 1;

        if (next < SceneManager.sceneCountInBuildSettings)
        {
            SetCheckpoint(SceneManager.GetActiveScene().name);
            SceneManager.LoadScene(next);
        }
        else
        {
            // If this is the last scene, restart it.
            SetCheckpoint(SceneManager.GetActiveScene().name);
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
        }
    }

    string ResolveNextScene()
    {
        return nextScene;
    }

#if UNITY_EDITOR
    // Warn if the destination scene is not in Build Settings.
    void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(nextScene) || isStartPortal)
            return;

        foreach (var sc in UnityEditor.EditorBuildSettings.scenes)
        {
            if (sc.enabled &&
                Path.GetFileNameWithoutExtension(sc.path) == nextScene)
            {
                return;
            }
        }

        Debug.LogWarning(
            $"[Portal] '{nextScene}' is not in Build Settings. Add it to the Scene List.",
            this
        );
    }
#endif
}
