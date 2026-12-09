using UnityEngine;

[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(SpriteRenderer))]
public class ScrollingBackground : MonoBehaviour
{
    [Header("Background Selection")]
    public bool usePanorama = true;
    public Sprite originalBackground;
    public Sprite panoramaBackground;

    [Header("Panorama Idle Sway")]
    [Tooltip("Horizontal sway distance in world units.")]
    [Min(0f)] public float horizontalSway = 0.2f;
    [Tooltip("Vertical sway distance in world units.")]
    [Min(0f)] public float verticalSway = 0.07f;
    [Tooltip("Sway angular speed in radians per second.")]
    [Min(0f)] public float swaySpeed = 1.2f;

    [Header("Panorama Framing")]
    public Vector2 panoramaOffset = Vector2.zero;
    [Tooltip("Scale multiplier above camera-cover size; increase to crop more.")]
    [Min(1f)] public float panoramaScale = 1.02f;

    [Header("Camera Follow")]
    [Tooltip("Follow smoothing time in seconds. Set to 0 for no smoothing.")]
    [Min(0f)] public float followSmoothTime = 0.04f;

    private SpriteRenderer backgroundRenderer;
    private Camera backgroundCamera;
    private Vector3 startLocalPosition;
    private Vector3 startLocalScale;
    private float backgroundDepthOffset;
    private Vector3 followVelocity;

    private void Start()
    {
        backgroundRenderer = GetComponent<SpriteRenderer>();
        backgroundCamera = Camera.main;

        if (backgroundCamera == null || !backgroundCamera.orthographic)
        {
            Debug.LogError("ScrollingBackground requires an orthographic Main Camera.", this);
            enabled = false;
            return;
        }

        if (originalBackground == null || panoramaBackground == null)
        {
            Debug.LogError("Assign both background sprites in the Inspector.", this);
            enabled = false;
            return;
        }

        startLocalPosition = transform.localPosition;
        startLocalScale = transform.localScale;
        backgroundDepthOffset = transform.position.z - backgroundCamera.transform.position.z;
    }

    private void LateUpdate()
    {
        if (!usePanorama)
        {
            if (backgroundRenderer.sprite != originalBackground)
                backgroundRenderer.sprite = originalBackground;

            transform.localPosition = startLocalPosition;
            transform.localScale = startLocalScale;
            followVelocity = Vector3.zero;
            return;
        }

        if (backgroundRenderer.sprite != panoramaBackground)
            backgroundRenderer.sprite = panoramaBackground;

        Vector2 spriteSize = panoramaBackground.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            Debug.LogError("ScrollingBackground panorama must have non-zero dimensions.", this);
            enabled = false;
            return;
        }

        float viewHeight = backgroundCamera.orthographicSize * 2f;
        float viewWidth = viewHeight * backgroundCamera.aspect;
        float coverScale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y) * panoramaScale;
        transform.localScale = new Vector3(coverScale, coverScale, startLocalScale.z);

        float phase = Time.time * swaySpeed;
        Vector3 targetPosition = backgroundCamera.transform.position;
        targetPosition.z += backgroundDepthOffset;
        targetPosition.x += panoramaOffset.x + Mathf.Sin(phase) * horizontalSway;
        targetPosition.y += panoramaOffset.y + Mathf.Sin(phase * 0.75f) * verticalSway;

        if (followSmoothTime <= 0f)
        {
            transform.position = targetPosition;
            followVelocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPosition,
                ref followVelocity,
                followSmoothTime,
                Mathf.Infinity,
                Time.deltaTime);
        }
    }
}
