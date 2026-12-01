using UnityEngine;

public class FlashingPlatform : MonoBehaviour
{
    public struct CheckpointState
    {
        public bool isFlashing;
        public bool playerOnPlatform;
        public bool hasTriggered;
        public float elapsedTime;
        public float flashTimer;
        public float activeWarningDuration;
        public bool hasFinishedWarning;
        public bool rendererEnabled;
        public bool colliderEnabled;
    }

    [Header("Flashing")]
    [Min(0.1f)] public float warningDuration = 2f;
    [Tooltip("Extra warning time before this platform's first disappearance.")]
    [Min(0f)] public float firstWarningExtraDelay = 0f;
    [Min(0.01f)] public float startingFlashInterval = 0.35f;
    [Min(0.01f)] public float fastestFlashInterval = 0.06f;

    [Header("Trap")]
    public bool collapseAtEnd = true;

    private SpriteRenderer spriteRenderer;
    private Collider2D platformCollider;
    private bool isFlashing;
    private bool playerOnPlatform;
    private bool hasTriggered;
    private float elapsedTime;
    private float flashTimer;
    private float activeWarningDuration;
    private bool hasFinishedWarning;

    public CheckpointState CaptureCheckpointState()
    {
        return new CheckpointState
        {
            isFlashing = isFlashing,
            playerOnPlatform = playerOnPlatform,
            hasTriggered = hasTriggered,
            elapsedTime = elapsedTime,
            flashTimer = flashTimer,
            activeWarningDuration = activeWarningDuration,
            hasFinishedWarning = hasFinishedWarning,
            rendererEnabled = spriteRenderer != null && spriteRenderer.enabled,
            colliderEnabled = platformCollider != null && platformCollider.enabled
        };
    }

    public void RestoreCheckpointState(CheckpointState state)
    {
        isFlashing = state.isFlashing;
        playerOnPlatform = false;
        hasTriggered = state.hasTriggered;
        elapsedTime = state.elapsedTime;
        flashTimer = state.flashTimer;
        activeWarningDuration = state.activeWarningDuration;
        hasFinishedWarning = state.hasFinishedWarning;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = state.rendererEnabled;
        }
        if (platformCollider != null)
        {
            platformCollider.enabled = state.colliderEnabled;
        }
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        platformCollider = GetComponent<Collider2D>();

        if (spriteRenderer == null || platformCollider == null)
        {
            Debug.LogError("FlashingPlatform requires a SpriteRenderer and Collider2D.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (!isFlashing)
        {
            return;
        }

        elapsedTime += Time.deltaTime;

        if (elapsedTime >= activeWarningDuration)
        {
            FinishWarning();
            return;
        }

        float progress = elapsedTime / Mathf.Max(activeWarningDuration, 0.01f);
        float interval = Mathf.Lerp(
            startingFlashInterval,
            fastestFlashInterval,
            progress
        );

        flashTimer -= Time.deltaTime;

        if (flashTimer <= 0f)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            flashTimer = Mathf.Max(interval, 0.01f);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasTriggered ||
            collision.gameObject.GetComponent<PlayerController>() == null ||
            collision.transform.position.y <= platformCollider.bounds.center.y)
        {
            return;
        }

        playerOnPlatform = true;
        hasTriggered = true;
        isFlashing = true;
        elapsedTime = 0f;
        activeWarningDuration = warningDuration +
            (hasFinishedWarning ? 0f : firstWarningExtraDelay);
        flashTimer = Mathf.Max(startingFlashInterval, 0.01f);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<PlayerController>() == null)
        {
            return;
        }

        playerOnPlatform = false;

        if (!isFlashing && !collapseAtEnd)
        {
            hasTriggered = false;
        }
    }

    private void OnDisable()
    {
        if (isFlashing && spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
    }

    private void FinishWarning()
    {
        isFlashing = false;
        hasFinishedWarning = true;
        spriteRenderer.enabled = !collapseAtEnd;
        platformCollider.enabled = !collapseAtEnd;

        if (!collapseAtEnd && !playerOnPlatform)
        {
            hasTriggered = false;
        }
    }
}
