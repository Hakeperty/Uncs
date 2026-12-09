using UnityEngine;

// Placeable collectible coin. Drop the Coin prefab anywhere on the map: when the player
// touches it, its value is added to Coin_manager's total and the coin disappears.
[RequireComponent(typeof(Collider2D))]
public class Coin_pickup : MonoBehaviour
{
    [Header("Value")]
    public int value = 1; // how many coins this pickup adds

    [Header("Idle bob animation")]
    public bool bob = true;
    public float bobHeight = 0.15f; // world units it floats up and down
    public float bobSpeed = 3f;     // radians per second

    [Header("Shadow (helps the coin stand out against busy backgrounds)")]
    public bool showShadow = true;
    public Color shadowColor = new Color(0f, 0f, 0f, 0.45f);
    public float shadowScale = 1.35f;          // size relative to the coin sprite
    public Vector2 shadowOffset = new Vector2(0f, -0.06f);

    private static Texture2D shadowTexture; // generated once, shared by every coin

    private Vector3 startPos;
    private float phase;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        SetupShadow();
    }

    void SetupShadow()
    {
        if (!showShadow) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return; // nothing to shadow yet

        if (shadowTexture == null) shadowTexture = MakeSoftBlob(64);

        var shadowGO = new GameObject("Shadow", typeof(SpriteRenderer));
        shadowGO.transform.SetParent(transform, false);
        shadowGO.transform.localPosition = new Vector3(shadowOffset.x, shadowOffset.y, 0f);
        shadowGO.transform.localScale = Vector3.one * shadowScale;

        var shadowSR = shadowGO.GetComponent<SpriteRenderer>();
        shadowSR.sprite = Sprite.Create(shadowTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
        shadowSR.color = shadowColor;
        shadowSR.sortingOrder = sr.sortingOrder - 1; // draw just behind the coin
    }

    // soft round blob: solid in the middle, fading smoothly to nothing at the edges
    static Texture2D MakeSoftBlob(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        float c = (size - 1f) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float t = Mathf.Clamp01(1f - d);
                float a = t * t * (3f - 2f * t); // smoothstep falloff
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    void Start()
    {
        startPos = transform.position;
        phase = Random.value * Mathf.PI * 2f; // so rows of coins don't bob in sync
    }

    void Update()
    {
        if (!bob) return;
        Vector3 p = startPos;
        p.y += Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
        transform.position = p;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Coin_manager.Add(value);
        Destroy(gameObject);
    }
}