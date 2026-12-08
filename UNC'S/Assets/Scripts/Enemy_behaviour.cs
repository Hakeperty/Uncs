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
    public float edgeCheckDepth = 1.5f;  // how far below its feet it looks for floor before calling it an edge
    public float wallCheckDistance = 0.3f;
    public float turnCooldown = 0.2f;    // stops it flip-flopping on the same frame

    public GameObject Player;
    public Rigidbody2D rb;
    public int enemyType = 1;

    private Collider2D col;
    private Sprite_animator anim;
    private int direction;
    private float turnTimer;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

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

    // floor directly under us?
    bool IsGrounded()
    {
        Bounds b = col.bounds;
        return IsSolid(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.2f);
    }

    // no floor just ahead of our front foot?
    bool AtEdge()
    {
        Bounds b = col.bounds;
        var front = new Vector2(direction > 0 ? b.max.x + 0.1f : b.min.x - 0.1f, b.min.y + 0.05f);
        return !IsSolid(front, Vector2.down, edgeCheckDepth);
    }

    // something solid right in front of us?
    bool HitsWall()
    {
        Bounds b = col.bounds;
        var from = new Vector2(direction > 0 ? b.max.x : b.min.x, b.center.y);
        return IsSolid(from, new Vector2(direction, 0f), wallCheckDistance);
    }

    bool IsSolid(Vector2 from, Vector2 dir, float distance)
    {
        // triggers included so we see EnemyWall markers; everything else trigger-ish is ignored below
        int count = Physics2D.Raycast(from, dir, new ContactFilter2D { useTriggers = true }, hits, distance);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = hits[i].collider;
            if (other == null || other.attachedRigidbody == rb) continue; // ignore ourselves
            if (other.CompareTag("Player")) continue;                     // walk into the player, don't turn
            if (other.isTrigger && !other.CompareTag("EnemyWall")) continue; // portals/globbob/etc. are not walls or floor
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
