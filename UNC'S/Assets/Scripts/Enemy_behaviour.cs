using UnityEngine;

// Level 1 enemy: walks back and forth with real physics, like a goomba.
// It turns around when it reaches the edge of a platform, bumps into a wall,
// hits an EnemyWall marker, or runs into another enemy.
// EnemyWalls are triggers (the player walks straight through them); enemies still
// see and turn at them via raycasts and trigger contacts below.
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy_behaviour : MonoBehaviour
{
    [Header("Walking")]
    public float walkSpeed = 10f;      // units per second
    public int startDirection = 1;     // 1 = right, -1 = left
    public float gravityScale = 8f;

    [Header("Turning")]
    public float edgeCheckDepth = 1.5f;   // how far below its feet it looks for floor before calling it an edge
    public float edgeLookAhead = 0.2f;    // how far in front of its front foot the edge check reaches
    public float wallCheckDistance = 0.3f;
    public float turnCooldown = 0.2f;     // stops it flip-flopping on the same frame

    public GameObject Player;
    public Rigidbody2D rb;
    public int enemyType = 1;

    private Collider2D col;
    private Sprite_animator anim;
    private int direction;
    private float turnTimer;
    private readonly Collider2D[] overlapResults = new Collider2D[8];

    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); // grab the rigidbody BEFORE touching it
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravityScale;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        col = GetComponent<Collider2D>();
        Player = GameObject.FindGameObjectWithTag("Player");
        anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.Play("walk");

        direction = startDirection >= 0 ? 1 : -1;
    }

    void FixedUpdate()
    {
        turnTimer -= Time.fixedDeltaTime;

        bool grounded = IsGrounded();
        if (turnTimer <= 0f && (HitsWall() || (grounded && AtEdge()))) Turn();

        // walk: set the sideways speed, leave falling to gravity
        rb.linearVelocity = new Vector2(direction * walkSpeed, rb.linearVelocity.y);
        if (anim != null) anim.SetFacing(direction);
    }

    void Turn()
    {
        direction = -direction;
        turnTimer = turnCooldown;
    }

    // Overlap-box checks instead of raycasts: a resting enemy's collider slightly sinks into the
    // floor tiles, and a raycast started inside a collider hits nothing - that made IsGrounded()
    // fail and let enemies walk straight off edges. Overlaps don't care about penetration.

    // floor directly under us?
    bool IsGrounded()
    {
        Bounds b = col.bounds;
        float depth = 0.2f;
        var center = new Vector2(b.center.x, b.min.y - depth * 0.5f + 0.02f);
        int count = Physics2D.OverlapBoxNonAlloc(center, new Vector2(b.size.x * 0.8f, depth), 0f, overlapResults);
        return AnyUsable(count);
    }

    // no floor just ahead of our front foot?
    bool AtEdge()
    {
        Bounds b = col.bounds;
        float ahead = Mathf.Max(edgeLookAhead, 0.05f);
        float cx = direction > 0 ? b.max.x + ahead * 0.5f : b.min.x - ahead * 0.5f;
        var center = new Vector2(cx, b.min.y - edgeCheckDepth * 0.5f); // box hanging below the front foot
        int count = Physics2D.OverlapBoxNonAlloc(center, new Vector2(ahead, edgeCheckDepth), 0f, overlapResults);
        return !AnyUsable(count);
    }

    // something solid right in front of us?
    bool HitsWall()
    {
        Bounds b = col.bounds;
        float dist = Mathf.Max(wallCheckDistance, 0.05f);
        float cx = direction > 0 ? b.max.x + dist * 0.5f : b.min.x - dist * 0.5f;
        var center = new Vector2(cx, b.center.y);
        int count = Physics2D.OverlapBoxNonAlloc(center, new Vector2(dist, b.size.y * 0.8f), 0f, overlapResults);
        return AnyUsable(count);
    }

    // shared filter: real level geometry and EnemyWall markers count; the player and other
    // triggers (portals/globbob/etc.) don't make us turn
    bool AnyUsable(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Collider2D other = overlapResults[i];
            if (other == null || other.attachedRigidbody == rb) continue; // ignore ourselves
            if (other.CompareTag("Player")) continue;                      // walk into the player, don't turn
            if (other.isTrigger && !other.CompareTag("EnemyWall")) continue;
            return true;
        }
        return false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // backup for the raycasts: markers and other enemies always turn us around
        if (collision.gameObject.CompareTag("EnemyWall") || collision.gameObject.CompareTag("Enemy"))
        {
            if (turnTimer <= 0f) Turn();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // EnemyWalls are triggers now, so bumping one shows up here instead of in OnCollisionEnter2D.
        // (Enter only - staying inside would flip-flop us; the raycasts handle that.)
        if (other != null && other.CompareTag("EnemyWall") && turnTimer <= 0f) Turn();
    }
}
