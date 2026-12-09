using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player_controller : MonoBehaviour
{
    [Header("Move")]
    public float speed = 8f;        // top run speed
    public float accel = 80f;       // how snappy you get up to speed (rayman style)
    public float drag = 60f;        // quick slide to a stop when you let go
    public float sprint = 12f;

    [Header("Jump")]
    public float jumpForce = 13f;
    public float coyoteTime = 0.12f;   // tiny grace window after running off a ledge
    public float jumpCut = 0.45f;       // release jump early = shorter hop

    [Header("Kick")]
    public float kickForce = 16f;   // burst speed while kicking
    public float kickTime = 0.18f;  // how long the kick lasts
    public GameObject kickObject;    // drag the Kick child in here (or leave empty, it auto-finds)

    [Header("Debug")]
    public bool debugGrounding = true; // tick on to spam grounding logs to the Console

    [Header("Animation")]
    public float blinkRate = 12f;   // how fast the player blinks while invincible after a hit
    public float flipTime = 0.8f;   // how long the F "flip off" pose stays up (longer if you hold F)

    [Header("Fall death")]
    public bool fallDeathEnabled = true;
    public float fallBarrierY = -192f; // player dies once they fall below this world Y

    private Rigidbody2D rb;
    private Heart_manager hearts;
    private Sprite_animator anim;
    public Main_menu menu;
    public GameObject player;
    private readonly HashSet<GameObject> floorContacts = new HashSet<GameObject>();
    int facing = 1;           // last move direction, kicks go this way
    float coyoteCounter;      // coyote time countdown
    float kickTimer;          // kick active countdown
    bool airKickUsed;         // one kick jump per airtime
    bool canCutJump;          // lets us cut the hop only once per jump
    float flipTimer;          // flip-off pose countdown

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); // Finds rigidbody
        hearts = FindAnyObjectByType<Heart_manager>(); // finds heart managaer
        anim = GetComponent<Sprite_animator>(); // sprite sheet animations (idle/run/air/kick/jumpkick)

        if (kickObject == null)
        {
            var foot = transform.Find("Kick"); // grab the Kick child automatically if it's there
            if (foot != null) kickObject = foot.gameObject;
        }

        // the kick is drawn by the animation now, so hide the old placeholder foot bar
        if (anim != null && kickObject != null)
        {
            var footRenderer = kickObject.GetComponent<SpriteRenderer>();
            if (footRenderer != null) footRenderer.enabled = false;
        }
    }

    private void OnDisable()
    {
        // Calls TimeUp when out of 300 seconds.
        Time_manger.OnTimeUp -= HandleTimeUp;
        if (menu != null) menu.GameOver(); // guard: the menu may already be destroyed on scene unload
    }

    private void OnEnable()
    {
        Time_manger.OnTimeUp += HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        Debug.Log("Player died from TIME UP!");
        if (hearts != null) hearts.Kill();
    }

    // TODO Enemy-Player collission
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // grounded state comes from real physics contacts, not raycasts
        bool isFloor = IsFloorContact(collision);
        if (isFloor) floorContacts.Add(collision.gameObject);

        if (debugGrounding)
        {
            var go = collision.gameObject;
            string normals = "";
            for (int i = 0; i < collision.contactCount; i++)
                normals += collision.GetContact(i).normal.ToString("F2") + " ";
            Debug.Log($"[GROUND] ENTER '{go.name}' tag='{go.tag}' floor={isFloor} contacts={collision.contactCount} normals=[{normals.Trim()}] floorObjects={floorContacts.Count}", this);
        }

        // mid-kick we're the danger, not the player
        if (kickTimer > 0f && collision.gameObject.CompareTag("Enemy"))
        {
            Enemy_drops.Kill(collision.gameObject); // counts the kill and spills coins
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.7f); // bounce off the kick
            return;
        }

        if (collision.gameObject.CompareTag("Enemy") || collision.gameObject.CompareTag("Hazard"))
        {
            // lose 1 of 3 hearts (ignored while still invincible from the last hit)
            if (hearts != null && !hearts.TakeDamage())
            {
                // game over - deactivate the player or reload the level here
                Debug.Log("Player is out of hearts!");
                hearts.TakeDamage(1);
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        bool isFloor = floorContacts.Remove(collision.gameObject);

        if (debugGrounding)
            Debug.Log($"[GROUND] EXIT '{collision.gameObject.name}' tag='{collision.gameObject.tag}' floor={isFloor} floorObjects={floorContacts.Count}", this);
    }

  
    // While a kick is active, anything tagged Enemy overlapping the player dies.
    // OnCollisionEnter2D only fires once per contact pair, so a kick that starts while
    // already touching an enemy (or a fast pass-through) would never register there.
    private readonly Collider2D[] kickOverlapResults = new Collider2D[8];

    void KillTouchedEnemies()
    {
        if (rb == null) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Bounds b = sr.bounds;
        // stretch the box a bit toward the facing direction so kicks connect just before touching
        float reach = 0.35f;
        Vector2 center = (Vector2)b.center + new Vector2(facing * reach * 0.5f, 0f);
        Vector2 size = (Vector2)b.size + new Vector2(reach, 0f);

        int count = Physics2D.OverlapBoxNonAlloc(center, size, 0f, kickOverlapResults);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = kickOverlapResults[i];
            if (other == null) continue;
            if (other.CompareTag("Enemy")) Enemy_drops.Kill(other.gameObject);
        }
    }

    private bool IsFloorContact(Collision2D collision)
    {
        if (rb == null) return false;

        var go = collision.gameObject;
        if (go.CompareTag("Enemy") || go.CompareTag("Hazard")) return false;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D p = collision.GetContact(i);
            if (Mathf.Abs(p.normal.y) > 0.5f && p.point.y <= rb.position.y) return true;
        }
        return false;
    }

    // horizontal movement
    private void FixedUpdate()
    {
        float input = 0f;
        var keyboard = Keyboard.current;

        // Keyboard.current can be null briefly while the input system initializes.
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input += 1f;
        }

        // accel and deaccel
        float vx = rb.linearVelocity.x;

        if (input != 0f) facing = input > 0 ? 1 : -1;

        if (kickTimer > 0f)
        {
            // dashes during kick
            kickTimer -= Time.fixedDeltaTime;
            vx = facing * kickForce;
            KillTouchedEnemies(); // overlap check: collision-enter alone misses kicks that start while already touching an enemy
        }
        else if (input != 0f)
        {
            vx = Mathf.MoveTowards(vx, input * speed, accel * Time.fixedDeltaTime);
        }
        else
        {
            vx = Mathf.MoveTowards(vx, 0f, drag * Time.fixedDeltaTime);
        }

        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    void Update()
    {
        bool grounded = CheckGround();

        if (grounded)
        {
            coyoteCounter = coyoteTime;
            airKickUsed = false; // landing refreshes the kick jump
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        var keyboard = Keyboard.current;

        bool jumpPressed = keyboard != null && (keyboard.spaceKey.wasPressedThisFrame
            || keyboard.wKey.wasPressedThisFrame
            || keyboard.upArrowKey.wasPressedThisFrame);
        bool jumpHeld = keyboard != null && (keyboard.spaceKey.isPressed
            || keyboard.wKey.isPressed
            || keyboard.upArrowKey.isPressed);

        // normal jump
        if (jumpPressed && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            coyoteCounter = 0f;
            canCutJump = true;

            if (debugGrounding)
                Debug.Log($"[GROUND] JUMP! grounded={grounded} floorObjects={floorContacts.Count} vy={rb.linearVelocity.y:F2}", this);
        }

        // let go of jump early and the hop gets cut short
        if (canCutJump && !jumpHeld && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCut);
            canCutJump = false;
        }

        // kick / kick jump
        bool kickPressed = keyboard != null && (keyboard.eKey.wasPressedThisFrame);
        if (kickPressed) DoKick();

        // F = flip off. Holding F keeps the pose up.
        if (keyboard != null && keyboard.fKey.isPressed) flipTimer = flipTime;
        else flipTimer -= Time.deltaTime;

        UpdateAnimation(grounded);

        // Fall death: kill the player once they drop below the barrier (falling into a pit / off the level).
        if (fallDeathEnabled && hearts != null && hearts.currentHearts > 0 && rb.position.y < fallBarrierY)
        {
            Debug.Log("Player fell below the death barrier at Y=" + fallBarrierY);
            hearts.Kill(); // fires OnGameOver -> timer stops, game over screen shows
        }

        // DEATH
        if (hearts != null && hearts.currentHearts == 0)
        {
            GameObject.Destroy(player);
        }
    }

    void DoKick()
    {
        bool grounded = CheckGround();

        // kicking in mid air acts like a double jump, one per airtime
        if (!grounded)
        {
            if (airKickUsed)
            {
                if (debugGrounding) Debug.Log($"[GROUND] KICK blocked - air kick already used. floorObjects={floorContacts.Count}", this);
                return;
            }
            airKickUsed = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, jumpForce * 0.8f));

            if (debugGrounding) Debug.Log($"[GROUND] AIR KICK used! floorObjects={floorContacts.Count} vy={rb.linearVelocity.y:F2}", this);
        }

        kickTimer = kickTime;
        flipTimer = 0f; // kicking cancels the flip-off pose

        if (anim != null)
        {
            anim.SetFacing(facing);
            anim.Play(grounded ? "kick" : "jumpkick", true);
        }

        //[CHINESE HYPERLINK]
        if (kickObject != null && !kickObject.activeSelf) StartCoroutine(FlashKick());
    }

    // Makes kick disappear after some time.
    IEnumerator FlashKick()
    {
        kickObject.SetActive(true);
        yield return new WaitForSeconds(kickTime);
        if (gameObject.activeInHierarchy) kickObject.SetActive(false);
    }

    void UpdateAnimation(bool grounded)
    {
        if (anim == null) return;

        anim.SetFacing(facing);

        // blink while invincible after taking a hit
        bool blinkOff = hearts != null && hearts.IsInvincible && Mathf.Repeat(Time.time * blinkRate, 1f) < 0.5f;
        anim.SetVisible(!blinkOff);

        // let a kick animation finish before switching back
        string clip = anim.CurrentClip;
        if ((clip == "kick" || clip == "jumpkick") && !anim.IsFinished) return;

        if (flipTimer > 0f && grounded) anim.Play("flip");
        else if (!grounded) anim.Play("air");
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.5f) anim.Play("run");
        else anim.Play("idle");
    }

    bool CheckGround()
    {
        // true only while physically touching a floor object, coyote time and kick jump refresh on a landing.
        return floorContacts.Count > 0;
    }
}
