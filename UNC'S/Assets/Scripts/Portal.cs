using UnityEngine;
using UnityEngine.SceneManagement;

// Start / end portal for a level.
//  - Start portal: when the level loads, the player is moved to the portal's glowing side and
//    comes out with their spawn effect (the green swirl).
//  - End portal: when the player touches it they get sucked in (spawn effect played backwards)
//    and the next level loads.
// Both portals drop onto the ground below them, so they stay put even if the floor under them moves.
[RequireComponent(typeof(BoxCollider2D))]
public class Portal : MonoBehaviour
{
    public bool isStartPortal = true;
    public int facing = 1;               // side the green glow is on: 1 = right, -1 = left
    public float exitDistance = 3f;      // how far out from the portal the player appears
    public float exitHeight = 2.5f;      // player spawn height above the portal's base

    [Header("End portal")]
    public string nextScene = "";        // empty = next scene in Build Settings (or restart if this is the last one)

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;     // how far down to look for a "Map" floor

    private bool used;

    void Start()
    {
        if (snapToGround) SnapToGround();

        var anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.SetFacing(facing);

        GetComponent<BoxCollider2D>().isTrigger = true;

        if (isStartPortal) PlacePlayer();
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

    void PlacePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Vector3 pos = transform.position + new Vector3(facing * exitDistance, exitHeight, 0f);
        player.transform.position = pos;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isStartPortal || used || !other.CompareTag("Player")) return;
        used = true;

        Debug.Log("Level complete!");
        var fx = other.GetComponent<Spawn_effect>();
        if (fx != null && fx.sheet != null) StartCoroutine(fx.PlayExit(LoadNext));
        else LoadNext();
    }

    void LoadNext()
    {
        if (!string.IsNullOrEmpty(nextScene)) { SceneManager.LoadScene(nextScene); return; }

        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(next);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // last level: play it again
    }
}
