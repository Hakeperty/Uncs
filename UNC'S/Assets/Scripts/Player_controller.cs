using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


public class Player_controller : MonoBehaviour
{
    [Header("Move")]
    public float speed = 8f;        // top run speed
    public float accel = 80f;       // how snappy you get up to speed (rayman style)
    public float drag = 60f;        // quick slide to a stop when you let go
    public float sprint = 12f;       // top speed while holding L-Shift (run)

    [Header("Wall Jump (the Shop unlocks this for you)")]
    public bool wallJump = false;      // shop sets this true when the ability is bought/unlocked
    public float wallJumpForce = 13f;  // upward boost when jumping off a wall
    public float wallJumpPush = 9f;    // horizontal push away from the wall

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

    // While the shop menu is open this is true and every gameplay input is ignored.
    public static bool ControlsLocked { get; set; }
    private readonly HashSet<GameObject> floorContacts = new HashSet<GameObject>();
    private readonly HashSet<GameObject> wallContacts = new HashSet<GameObject>();
    float lastWallNormalSign;      // sign of the wall contact normal: +1 wall on the left, -1 wall on the right
    int facing = 1;           // last move direction, kicks go this way
    float coyoteCounter;      // coyote time countdown
    float kickTimer;          // kick active countdown
    bool airKickUsed;         // one kick jump per airtime
    bool canCutJump;          // lets us cut the hop only once per jump
    float flipTimer;          // flip-off pose countdown
    float wallJumpAnimTimer;  // holds the wall-jump pose briefly after a wall jump

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); // Finds rigidbody
        hearts = FindAnyObjectByType<Heart_manager>(); // finds heart managaer

        // levels without a Heart manager (e.g. the shop level) get one spawned automatically,
        // so TakeDamage / game over / shop heart purchases all work everywhere
        if (hearts == null)
        {
            var hmGO = new GameObject("Heart_manager");
            hearts = hmGO.AddComponent<Heart_manager>();
            Debug.Log("No Heart manager in this scene - spawned one automatically.", this);
        }

        anim = GetComponent<Sprite_animator>(); // sprite sheet animations (idle/run/air/kick/jumpkick)

        // fresh run started at level 1: reset the checkpoint so death always returns here
        if (SceneManager.GetActiveScene().name == "SampleScene")
            Portal.SetCheckpoint("SampleScene");

        // the shop unlocks wall jumping for the whole game; re-apply after scene loads / respawns
        var shop = Shop.Instance;
        if (shop != null && Shop.WallJumpUnlocked) ApplyShopWallJump(shop.wallJumpForce, shop.wallJumpPush);
        // Fallback: if no Shop in this scene, check the persistent Game_progress flag
        // (set when the player buys wall-jump in the Shop, or when the builder runs Lvl_3).
        else if (Game_progress.WallJumpUnlocked) ApplyShopWallJump(13f, 9f);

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
        // Only show the game over screen when the player is actually dead. This component also
        // gets disabled by Spawn_effect (disableWhileSpawning) during spawn/portal-exit effects,
        // which used to trigger a bogus GameOver every time the end portal was entered.
        if (menu != null && hearts != null && hearts.IsDead) menu.GameOver();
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
        else TrackWallContact(collision);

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
        wallContacts.Remove(collision.gameObject);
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

    // Side contacts (walls) enable wall jumping once the ability is unlocked.
    void TrackWallContact(Collision2D collision)
    {
        var go = collision.gameObject;
        if (go.CompareTag("Enemy") || go.CompareTag("Hazard")) return;

        float bestX = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            float nx = collision.GetContact(i).normal.x;
            if (Mathf.Abs(nx) > Mathf.Abs(bestX)) bestX = nx;
        }
        if (Mathf.Abs(bestX) <= 0.5f) return; // mostly a floor/ceiling touch, not a wall

        if (!wallContacts.Contains(go)) lastWallNormalSign = bestX > 0 ? 1f : -1f;
        wallContacts.Add(go);
    }

    // Called by the Shop when wall jumping is bought/unlocked.
    public void ApplyShopWallJump(float force, float push)
    {
        wallJump = true;
        wallJumpForce = force;
        wallJumpPush = push;
    }

    // True while a shop exists and either its menu is open or the player stands in front of it.
    static bool ShopBlocksInput()
    {
        var shop = Shop.Instance;
        return shop != null && (shop.IsOpen || shop.PlayerInRange);
    }

    // horizontal movement
    private void FixedUpdate()
    {
        float input = 0f;
        var keyboard = Keyboard.current;

        // Keyboard.current can be null briefly while the input system initializes.
        if (keyboard != null && !ControlsLocked)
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
            // holding L-Shift runs at the sprint speed instead of the walk speed
            bool running = keyboard != null && !ControlsLocked && keyboard.leftShiftKey.isPressed;
            float targetSpeed = running ? sprint : speed;
            vx = Mathf.MoveTowards(vx, input * targetSpeed, accel * Time.fixedDeltaTime);
        }
        else
        {
            vx = Mathf.MoveTowards(vx, 0f, drag * Time.fixedDeltaTime);
        }

        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    void Update()
    {
        if (wallJumpAnimTimer > 0f) wallJumpAnimTimer -= Time.deltaTime;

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

        // normal jump (ignored while the shop menu has controls locked)
        if (jumpPressed && coyoteCounter > 0f && !ControlsLocked)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            coyoteCounter = 0f;
            canCutJump = true;

            if (debugGrounding)
                Debug.Log($"[GROUND] JUMP! grounded={grounded} floorObjects={floorContacts.Count} vy={rb.linearVelocity.y:F2}", this);
        }

        // wall jump: mid-air against a wall, jump pushes you away from it
        if (wallJump && jumpPressed && !grounded && coyoteCounter <= 0f && wallContacts.Count > 0)
        {
            float pushDir = -lastWallNormalSign; // contact normals point at the player, so flip to push away
            rb.linearVelocity = new Vector2(pushDir * wallJumpPush, wallJumpForce);
            canCutJump = true;

            // face away from the wall and hold the dedicated wall-jump pose for a moment
            int pushSign = (int)Mathf.Sign(rb.linearVelocity.x);
            if (pushSign != 0) facing = pushSign;
            if (anim != null && anim.Has("walljump"))
            {
                anim.Play("walljump", true);
                wallJumpAnimTimer = 0.35f;
            }

            if (debugGrounding)
                Debug.Log($"[GROUND] WALL JUMP! walls={wallContacts.Count} vy={rb.linearVelocity.y:F2}", this);
        }

        // let go of jump early and the hop gets cut short
        if (canCutJump && !jumpHeld && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCut);
            canCutJump = false;
        }

        // kick / kick jump - E opens the shop when standing in front of it, so don't
        // also kick on that same press while near a shop or with the menu open
        bool kickPressed = keyboard != null && (keyboard.eKey.wasPressedThisFrame);
        if (kickPressed && !ShopBlocksInput()) DoKick();

        // ESC restarts the current level without checkpoints (fresh reload). Disabled in the
        // shop level so it can't interfere with shop mechanics, and while the shop menu is open.
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame
            && !ControlsLocked && !ShopBlocksInput()
            && SceneManager.GetActiveScene().name != "Shop")
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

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

        // hold the wall-jump pose for a moment after a wall jump (before the air state takes over).
        // Play WITHOUT restart so a multi-frame sheet actually animates through its frames instead of
        // being reset to frame 0 every tick.
        if (wallJumpAnimTimer > 0f)
        {
            anim.Play("walljump");
            return;
        }

        // sliding along a wall: show the sideways brace pose while in contact with it, so the
        // character reads as clinging to the wall instead of floating in the air state.
        if (!grounded && wallContacts.Count > 0 && anim.Has("wallslide"))
        {
            anim.Play("wallslide");
            return;
        }

        // holding L-Shift runs: use the dedicated sprint art when it's available
        var keyboard = Keyboard.current;
        bool running = keyboard != null && !ControlsLocked && keyboard.leftShiftKey.isPressed;

        if (flipTimer > 0f && grounded) anim.Play("flip");
        else if (!grounded) anim.Play("air");
        else if (Mathf.Abs(rb.linearVelocity.x) > 0.5f) anim.Play(running && anim.Has("sprint") ? "sprint" : "run");
        else anim.Play("idle");
    }

    bool CheckGround()
    {
        // true only while physically touching a floor object, coyote time and kick jump refresh on a landing.
        return floorContacts.Count > 0;
    }
}
