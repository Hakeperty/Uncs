using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DistantBackground : MonoBehaviour
{
    [Tooltip("Leave empty to follow the Main Camera automatically.")]
    public Transform target;

    [Range(0.8f, 1f)]
    [Tooltip("0.98 makes the background follow 98% of camera movement for subtle parallax.")]
    public float followFactor = 0.98f;

    private Camera backgroundCamera;
    private SpriteRenderer backgroundRenderer;
    private Vector3 startPosition;
    private Vector3 targetStartPosition;

    private void Awake()
    {
        backgroundRenderer = GetComponent<SpriteRenderer>();

        if (target == null)
        {
            backgroundCamera = Camera.main;
            if (backgroundCamera == null)
            {
                Debug.LogError("DistantBackground requires a Main Camera or an assigned target.", this);
                enabled = false;
                return;
            }

            target = backgroundCamera.transform;
        }
        else
        {
            backgroundCamera = target.GetComponent<Camera>();
            if (backgroundCamera == null) backgroundCamera = Camera.main;
        }

        if (backgroundCamera == null || !backgroundCamera.orthographic)
        {
            Debug.LogError("DistantBackground requires an orthographic camera.", this);
            enabled = false;
            return;
        }

        startPosition = transform.position;
        targetStartPosition = target.position;
    }

    private void LateUpdate()
    {
        Vector3 distanceMoved = target.position - targetStartPosition;
        transform.position = new Vector3(
            startPosition.x + distanceMoved.x * followFactor,
            startPosition.y + distanceMoved.y * followFactor,
            startPosition.z
        );

        Sprite sprite = backgroundRenderer.sprite;
        if (sprite == null) return;

        Vector2 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            Debug.LogError("DistantBackground sprite must have non-zero dimensions.", this);
            enabled = false;
            return;
        }

        float viewHeight = backgroundCamera.orthographicSize * 2f;
        float viewWidth = viewHeight * backgroundCamera.aspect;
        float coverScale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y);
        transform.localScale = new Vector3(coverScale, coverScale, transform.localScale.z);
    }
}
