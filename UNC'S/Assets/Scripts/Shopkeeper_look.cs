using UnityEngine;

// Makes the shopkeeper follow / look at the player: when the player moves to another side,
// the sprite smoothly turns around (squash -> flip -> unsquash) to face them. No vertical
// movement - it stays put behind the counter. Shop adds this component automatically in Awake.
public class Shopkeeper_look : MonoBehaviour
{
    [Header("Look at player")]
    public bool flipWithPlayer = true;
    public float deadZone = 0.35f;                    // don't turn while the player is basically in front
    public bool artLooksRightWhenUnflipped = true;     // untick if the png faces left by default

    [Header("Turn animation")]
    public float turnDuration = 0.18f;                 // seconds for one squash-flip-unsquash; 0 = instant snap

    private SpriteRenderer sr;
    private Transform playerTf;
    private Vector3 baseWorldPos;      // spawn position - the shopkeeper is pinned here forever
    private float baseScaleX = 1f;
    private int currentSign = 1;       // sign of the renderer's localScale.x right now
    private int lastSide = 0;           // -1 left, +1 right, 0 unknown/not in range yet
    private float turnTimer = -1f;      // >= 0 while a turn animation is playing

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        baseWorldPos = transform.position;

        // A shopkeeper behind a counter needs no physics and no scene animation - if the
        // object carries a Rigidbody2D or an Animator they can make it fall/bounce/jump,
        // so neutralise both. All motion here is done by this script alone (and it never
        // moves the object - see LateUpdate pinning).
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) Destroy(rb);
        var anim = GetComponent<Animator>();
        if (anim != null) anim.enabled = false;

        if (sr != null)
        {
            float sx = sr.transform.localScale.x;
            baseScaleX = Mathf.Abs(sx) < 0.0001f ? 1f : Mathf.Abs(sx);
            currentSign = sx < 0f ? -1 : 1;
        }
    }

    // Hard-pin the shopkeeper to where it was placed: whatever else lives on this object
    // (physics, animation, a kick from the player), it never moves an inch.
    void LateUpdate()
    {
        if (transform.position != baseWorldPos) transform.position = baseWorldPos;
    }

    void Update()
    {
        CachePlayer();

        if (playerTf != null && flipWithPlayer)
        {
            float dx = playerTf.position.x - transform.position.x;
            int side = Mathf.Abs(dx) <= deadZone ? 0 : (dx > 0f ? 1 : -1);

            if (side != lastSide)
            {
                lastSide = side;
                if (side != 0 && sr != null)
                {
                    int artSign = artLooksRightWhenUnflipped ? 1 : -1;
                    int scaleSign = side * artSign;          // localScale sign that makes the art face the player
                    if (scaleSign != currentSign)
                    {
                        currentSign = scaleSign;
                        turnTimer = 0f;                      // start a smooth turn
                        if (turnDuration <= 0f) ApplyTurn(1f);
                    }
                }
            }
        }

        // drive the squash-flip-unsquash curve while turning
        if (turnTimer >= 0f && sr != null)
        {
            turnTimer += Time.deltaTime;
            float t = turnDuration <= 0f ? 1f : Mathf.Clamp01(turnTimer / turnDuration);
            ApplyTurn(t);
            if (t >= 1f) turnTimer = -1f;
        }
    }

    // t: 0..1 through the turn. X scale dips to zero at the midpoint, then comes back on the new side.
    void ApplyTurn(float t)
    {
        var s = sr.transform.localScale;
        float dip = Mathf.Abs(1f - 2f * t);                 // 1 -> 0 -> 1
        s.x = baseScaleX * currentSign * Mathf.Max(dip, 0.0001f);
        sr.transform.localScale = s;
    }

    void CachePlayer()
    {
        if (playerTf != null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null)
        {
            var pc = FindAnyObjectByType<Player_controller>();
            if (pc != null) p = pc.gameObject;
        }
        if (p != null) playerTf = p.transform;
    }
}