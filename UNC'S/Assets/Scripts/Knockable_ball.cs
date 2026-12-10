using UnityEngine;

// Sticks a physics ball onto ANY GameObject (the globbob's ball, a crate, whatever).
// The object sits still until the player bumps into it hard enough to knock it loose -
// after that it has real Rigidbody2D physics: it falls, rolls and can be pushed around
// by walking/kicking into it.
[RequireComponent(typeof(BoxCollider2D))]
public class Knockable_ball : MonoBehaviour
{
    [Header("Knock loose")]
    public float knockSpeed = 4f;        // player speed needed to knock the ball off its perch
    public bool startsLoose = false;     // tick if it should already be a physics object at start

    [Header("Collider")]
    public float colliderRadiusOverride = 0f; // >0 forces this world-space radius instead of fitting the sprite

    [Header("Physics (used once knocked)")]
    public float mass = 1.5f;
    public float bounce = 0.3f;
    public float friction = 0.4f;        // low so the player can shove it along the floor
    public float linearDrag = 0.6f;      // gentle stop so it doesn't roll forever
    public float angularDrag = 0.8f;

    [Header("Push by player")]
    public bool pushableByPlayer = true;
    public float maxPushSpeed = 14f;     // cap how fast the player can send it flying

    private Rigidbody2D rb;
    private CircleCollider2D circle;
    private bool loose;

    void Awake()
    {
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = startsLoose ? RigidbodyType2D.Dynamic : RigidbodyType2D.Static;
        rb.mass = mass;
        rb.linearDamping = linearDrag;
        rb.angularDamping = angularDrag;
        rb.freezeRotation = false;

        // round collider for rolling - the original box stays as a trigger-free fallback
        circle = gameObject.AddComponent<CircleCollider2D>();
        circle.radius = 0.5f;
        FitCircleToSprite();

        var pm = new PhysicsMaterial2D("KnockableBall") { bounciness = bounce, friction = friction };
        circle.sharedMaterial = pm;

        if (startsLoose) Loose(true);
    }

    // Match the ball's collider to whatever sprite is on this object (or its Visual child).
    void FitCircleToSprite()
    {
        if (colliderRadiusOverride > 0f)
        {
            circle.radius = colliderRadiusOverride;
            return;
        }

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            circle.radius = Mathf.Max(sr.sprite.bounds.extents.x, sr.sprite.bounds.extents.y);
    }

    void OnCollisionEnter2D(Collision2D col)
    {
        if (!pushableByPlayer || !col.gameObject.CompareTag("Player")) return;

        var prb = col.gameObject.GetComponent<Rigidbody2D>();
        float speed = prb != null ? prb.linearVelocity.magnitude : 0f;

        // a fast enough bump knocks the ball off its perch for good
        if (!loose && speed >= knockSpeed) Loose(false);

        if (loose) Shove(prb, col);
    }

    void Loose(bool silent)
    {
        loose = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        if (!silent) Debug.Log("Knockable ball knocked loose!", this);
    }

    // Called by other scripts (e.g. Globbob when the player touches it) to knock the ball off.
    public void ForceLoose() => Loose(false);

    // Re-measure the circle collider after changing colliderRadiusOverride post-Awake.
    public void RefitCircle() => FitCircleToSprite();

    // Nudge the rolling ball away from the player so walking into it pushes it along.
    void Shove(Rigidbody2D playerRb, Collision2D col)
    {
        if (playerRb == null || rb.linearVelocity.magnitude > maxPushSpeed) return;

        Vector2 ballPos = transform.position;
        Vector2 playerPos = col.transform.position;
        Vector2 dir = ballPos - playerPos;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right * (Random.value > 0.5f ? 1f : -1f);
        dir.Normalize();

        rb.AddForce(dir * mass * 8f, ForceMode2D.Impulse);
    }
}