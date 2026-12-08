using UnityEngine;

// Level 2 enemy: the ghost fish.
//
// Quirks:
//  - Floats. No gravity, bobs up and down, and drifts straight through walls and floors.
//  - Haunts you: it chases the player while they're inside its Chase Area box (a trigger
//    BoxCollider2D in the scene) and never leaves that box. Leave the box and it drifts home.
//    Without a Chase Area it uses noticeRange / giveUpRange instead.
//  - Phases: every few seconds it fades out and turns intangible. While faded it can't hurt you,
//    but you can't kick it either. When it fades back in on top of you, it hurts!
[RequireComponent(typeof(Rigidbody2D))]
public class Ghost_behaviour : MonoBehaviour
{
    [Header("Haunting")]
    public Collider2D chaseArea;       // box the ghost hunts in; empty = use the ranges below
    public float speed = 7f;           // drift speed while chasing
    public float returnSpeed = 4f;     // drift speed going home
    public float noticeRange = 30f;    // starts chasing when the player is this close
    public float giveUpRange = 55f;    // stops chasing when the player gets this far away

    [Header("Bobbing")]
    public float bobHeight = 1.2f;
    public float bobSpeed = 2.5f;

    [Header("Phasing")]
    public float solidTime = 3f;       // seconds it stays solid (dangerous, kickable)
    public float fadedTime = 1.5f;     // seconds it stays faded (harmless, unkickable)
    public float fadeSpeed = 6f;       // how fast it fades in/out
    [Range(0f, 1f)] public float fadedAlpha = 0.25f;

    public bool IsFaded { get; private set; }

    private Rigidbody2D rb;
    private Collider2D[] colliders;
    private Sprite_animator anim;
    private Transform player;
    private Vector2 home;
    private bool chasing;
    private float phaseTimer;
    private float alpha = 1f;
    private float bobTime;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // moves itself, ignores gravity and walls, still bumps the player
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        colliders = GetComponents<Collider2D>();
        anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.Play("idle");

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        home = rb.position;
        phaseTimer = solidTime;
        bobTime = Random.value * 10f; // so several ghosts don't bob in sync
    }

    void Update()
    {
        // phase cycle: solid -> faded -> solid ...
        phaseTimer -= Time.deltaTime;
        if (phaseTimer <= 0f) SetFaded(!IsFaded);

        // smooth fade of the sprite
        float target = IsFaded ? fadedAlpha : 1f;
        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
        if (anim != null && anim.Visual != null)
        {
            Color c = anim.Visual.color;
            c.a = alpha;
            anim.Visual.color = c;
        }
    }

    void FixedUpdate()
    {
        // chase / give up / go home
        Vector2 pos = rb.position;
        bool playerAlive = player != null;
        float dist = playerAlive ? Vector2.Distance(pos, player.position) : float.MaxValue;

        if (chaseArea != null)
        {
            // only hunt while the player is inside the box
            chasing = playerAlive && chaseArea.OverlapPoint(player.position);
        }
        else if (!chasing && dist < noticeRange) chasing = true;
        else if (chasing && dist > giveUpRange) chasing = false;

        Vector2 target = chasing ? (Vector2)player.position : home;
        if (chaseArea != null) target = chaseArea.ClosestPoint(target); // never leave the box
        float moveSpeed = chasing ? speed : returnSpeed;
        Vector2 next = Vector2.MoveTowards(pos, target, moveSpeed * Time.fixedDeltaTime);

        // bob on top of the drift (velocity form so it stays smooth while chasing)
        bobTime += Time.fixedDeltaTime;
        next.y += Mathf.Cos(bobTime * bobSpeed) * bobHeight * bobSpeed * Time.fixedDeltaTime;

        if (anim != null && Mathf.Abs(target.x - pos.x) > 0.1f) anim.SetFacing(target.x > pos.x ? 1 : -1);

        rb.MovePosition(next);
    }

    void OnDrawGizmosSelected()
    {
        if (chaseArea == null) return;
        Gizmos.color = new Color(0.6f, 0.2f, 1f, 0.8f);
        Gizmos.DrawWireCube(chaseArea.bounds.center, chaseArea.bounds.size);
    }

    void SetFaded(bool faded)
    {
        IsFaded = faded;
        phaseTimer = faded ? fadedTime : solidTime;

        // intangible while faded: no hurting the player, no getting kicked
        foreach (var col in colliders) col.enabled = !faded;
    }
}
