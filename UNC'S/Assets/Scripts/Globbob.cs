using UnityEngine;

// The globbob: a rock pile with a glowing eye. Touch it (walk into it or kick it) and it opens
// the end portal. Leave "portal To Open" empty to open every end portal in the level.
[RequireComponent(typeof(BoxCollider2D))]
public class Globbob : MonoBehaviour
{
    public Portal portalToOpen;          // empty = all end portals in the scene
    public Color usedTint = new Color(0.55f, 0.6f, 0.6f, 1f); // dims after it's been triggered

    [Header("Ground snap")]
    public bool snapToGround = true;
    public float snapDistance = 20f;

    public bool Triggered { get; private set; }

    private Sprite_animator anim;

    void Start()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        anim = GetComponent<Sprite_animator>();
        if (snapToGround) SnapToGround();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Triggered || !other.CompareTag("Player")) return;
        Triggered = true;

        if (portalToOpen != null) portalToOpen.Open();
        else
        {
            foreach (var p in FindObjectsByType<Portal>())
                if (!p.isStartPortal) p.Open();
        }

        if (anim != null && anim.Visual != null) anim.Visual.color = usedTint;

        // knock any ball riding on the globbob loose so it falls with real physics
        foreach (var ball in GetComponentsInParent<Knockable_ball>(true))
            ball.ForceLoose();
        foreach (var ball in GetComponentsInChildren<Knockable_ball>(true))
            ball.ForceLoose();

        Debug.Log("Globbob triggered - the portal is open!");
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
}
