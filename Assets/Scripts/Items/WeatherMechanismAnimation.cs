using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeatherMechanismAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private BoxCollider2D expandedCollider;
    [SerializeField] private Sprite compactSprite;
    [SerializeField] private Sprite expandedSprite;
    [SerializeField] private Sprite[] expansionFrames;
    [SerializeField, Min(0.01f)] private float secondsPerFrame = 0.2f;
    [SerializeField] private Transform compactVisualBounds;
    [SerializeField] private Transform expandedVisualBounds;

    private float animationTime;
    private float duration;

    private void Awake()
    {
        if (spriteRenderer == null || expandedCollider == null || compactSprite == null
            || expandedSprite == null || expansionFrames == null || expansionFrames.Length == 0)
        {
            Debug.LogError("WeatherMechanismAnimation requires its sprite, frame and collider references.", this);
            enabled = false;
            return;
        }

        duration = expansionFrames.Length * secondsPerFrame;
        animationTime = expandedCollider.gameObject.activeSelf ? duration : 0f;
        ShowFrame();
    }

    private void LateUpdate()
    {
        float targetTime = expandedCollider.gameObject.activeSelf ? duration : 0f;
        if (animationTime == targetTime)
        {
            return;
        }

        animationTime = Mathf.MoveTowards(animationTime, targetTime, Time.deltaTime);
        ShowFrame();
    }

    private void ShowFrame()
    {
        int frameIndex = Mathf.Min((int)(animationTime / secondsPerFrame), expansionFrames.Length - 1);
        Sprite frame = expansionFrames[frameIndex];
        if (animationTime == 0f)
        {
            frame = compactSprite;
        }
        else if (animationTime == duration)
        {
            frame = expandedSprite;
        }

        spriteRenderer.sprite = frame;

        bool expandedFrame = frameIndex > 0 || animationTime == duration;
        Transform visualBounds = expandedFrame ? expandedVisualBounds : compactVisualBounds;
        if (visualBounds == null)
        {
            return;
        }

        Sprite reference = expandedFrame ? expandedSprite : compactSprite;
        Transform visual = spriteRenderer.transform;
        visual.localPosition = transform.InverseTransformPoint(visualBounds.TransformPoint(Vector3.down * 0.5f));
        visual.localScale = new Vector3(
            visualBounds.localScale.x * reference.pixelsPerUnit / reference.rect.width,
            visualBounds.localScale.y * reference.pixelsPerUnit / reference.rect.height,
            1f);
    }
}
