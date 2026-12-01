using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public enum MoveDirection
    {
        Vertical,
        Horizontal
    }

    public MoveDirection direction = MoveDirection.Vertical;
    public float distance = 2.5f;
    public float speed = 1.5f;

    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 startPosition;
    private float phaseOffset;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = rb.position;
    }

    private void FixedUpdate()
    {
        MoveToPhase(Time.time * speed + phaseOffset);
    }

    public float CaptureCheckpointPhase()
    {
        return Time.time * speed + phaseOffset;
    }

    public void RestoreCheckpointPhase(float phase)
    {
        phaseOffset = phase - Time.time * speed;
        MoveToPhase(phase);
        Velocity = Vector2.zero;
    }

    private void MoveToPhase(float phase)
    {
        float movement = (Mathf.Sin(phase) + 1f) * 0.5f;

        Vector2 moveOffset = direction == MoveDirection.Horizontal
            ? Vector2.right * distance
            : Vector2.up * distance;

        Vector2 target = startPosition + moveOffset * movement;

        Velocity = Time.fixedDeltaTime > 0f
            ? (target - rb.position) / Time.fixedDeltaTime
            : Vector2.zero;

        rb.MovePosition(target);
    }
}
