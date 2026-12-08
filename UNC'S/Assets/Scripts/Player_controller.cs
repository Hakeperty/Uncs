using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player_controller : MonoBehaviour
{
    [Header("Move")]
    public float speed = 8f;        // top run speed
    public float accel = 80f;       // how snappy you get up to speed (rayman style)
    public float drag = 60f;        // quick slide to a stop when you let go

    [Header("Jump")]
    public float jumpForce = 13f;
    public float coyoteTime = 0.12f;   // tiny grace window after running off a ledge
    public float jumpCut = 0.45f;       // release jump early = shorter hop

    [Header("Kick")]
    public float kickForce = 16f;   // burst speed while kicking
    public float kickTime = 0.18f;  // how long the kick lasts
    public GameObject kickObject;    // drag the Kick child in here (or leave empty, it auto-finds)

    private Rigidbody2D rb;
    private Collider2D col;
    private Heart_manager hearts;
    int facing = 1;           // last move direction, kicks go this way
    float coyoteCounter;      // coyote time countdown
    float kickTimer;          // kick active countdown
    bool airKickUsed;         // one kick jump per airtime
    bool canCutJump;          // lets us cut the hop only once per jump

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); //Gets rigidbody component
        col = GetComponent<Collider2D>(); //for ground checks
        hearts = FindAnyObjectByType<Heart_manager>(); //finds the heart manager in the scene

        if (kickObject == null)
        {
            var foot = transform.Find("Kick"); // grab the Kick child automatically if it's there
            if (foot != null) kickObject = foot.gameObject;
        }
    }

    private void OnDestroy()
    {
        // unsubscribe from static events so we don't leak references
        Time_manger.OnTimeUp -= HandleTimeUp;
    }

    private void OnEnable()
    {
        Time_manger.OnTimeUp += HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        // Mario-style: running out of time costs you a life (here, all your hearts)
        Debug.Log("Player died from TIME UP!");
        if (hearts != null) hearts.TakeDamage();
    }

    // Call this when the player touches an enemy/hazard (e.g. via a collision trigger)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // mid-kick we're the danger, not the player
        if (kickTimer > 0f && collision.gameObject.CompareTag("Enemy"))
        {
            Destroy(collision.gameObject);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.7f); // bounce off the kick
            return;
        }

        if (collision.gameObject.CompareTag("Enemy") || collision.gameObject.CompareTag("Hazard"))
        {
            if (hearts != null && !hearts.TakeDamage())
            {
                // game over - deactivate the player or reload the level here
                Debug.Log("Player is out of hearts!");
            }
        }
    }

    // Power-up hooks: mushroom makes you big, shrinking puts you back to small (1 heart)
    public void MakeBig()
    {
        if (hearts != null)
        {
            hearts.SetSize(true);
            transform.localScale = transform.localScale * 1.5f; // grow the sprite, Mario-style
        }
    }

    public void MakeSmall()
    {
        if (hearts != null)
        {
            hearts.SetSize(false);
            transform.localScale = transform.localScale / 1.5f;
        }
    }

    private void FixedUpdate()
    {
        float input = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input += 1f;

        // rayman feel: snap toward target speed, slide to a stop fast when idle
        float vx = rb.linearVelocity.x;

        if (input != 0f) facing = input > 0 ? 1 : -1;

        if (kickTimer > 0f)
        {
            // during a kick you're committed, full burst speed
            kickTimer -= Time.fixedDeltaTime;
            vx = facing * kickForce;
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

        bool jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame
            || Keyboard.current.wKey.wasPressedThisFrame
            || Keyboard.current.upArrowKey.wasPressedThisFrame;
        bool jumpHeld = Keyboard.current.spaceKey.isPressed
            || Keyboard.current.wKey.isPressed
            || Keyboard.current.upArrowKey.isPressed;

        // normal jump, coyote time keeps it feeling fair off ledges
        if (jumpPressed && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            coyoteCounter = 0f;
            canCutJump = true;
        }

        // let go of jump early and the hop gets cut short
        if (canCutJump && !jumpHeld && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCut);
            canCutJump = false;
        }

        // kick / kick jump
        bool kickPressed = Keyboard.current.kKey.wasPressedThisFrame
            || Keyboard.current.leftShiftKey.wasPressedThisFrame;
        if (kickPressed) DoKick();
    }

    void DoKick()
    {
        bool grounded = CheckGround();

        // kicking in mid air acts like a double jump, one per airtime
        if (!grounded)
        {
            if (airKickUsed) return;
            airKickUsed = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, jumpForce * 0.8f));
        }

        kickTimer = kickTime;

        // show the little foot for a moment
        if (kickObject != null && !kickObject.activeSelf) StartCoroutine(FlashKick());
    }

    IEnumerator FlashKick()
    {
        kickObject.SetActive(true);
        yield return new WaitForSeconds(kickTime);
        if (gameObject.activeInHierarchy) kickObject.SetActive(false);
    }

    bool CheckGround()
    {
        // small ray under the feet, our own collider doesn't block it since the ray starts inside
        float dist = (col != null ? col.bounds.extents.y : 0.5f) + 0.05f;
        return Physics2D.Raycast(rb.position, Vector2.down, dist);
    }
}
