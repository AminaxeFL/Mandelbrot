using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class WeightedMovement : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    public float runMultiplier = 1.4f;
    public float accelerationTime = 0.18f;
    public float decelerationTime = 0.25f;
    public float jumpHeight = 1.2f;
    public float gravity = -19.62f;
    public float stepInterval = 0.45f;
    public float stepVolume = 0.45f;

    internal Vector3 acceleration;
    internal Vector3 horizontalVelocity;
    internal float moveAmount;
    internal float speedScale = 1f;
    internal bool isRunning;
    internal bool isGrounded;
    internal float verticalVelocity;
    internal bool jumpedThisFrame;
    internal bool landedThisFrame;
    internal float landImpact;

    CharacterController controller;
    Vector3 smoothVelRef;
    AudioSource stepSource;
    AudioClip stepClip;
    float stepTimer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        stepSource = gameObject.AddComponent<AudioSource>();
        stepSource.playOnAwake = false;
        stepSource.spatialBlend = 0f;
        stepClip = SoundClips.GetStep();
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        jumpedThisFrame = false;
        landedThisFrame = false;
        landImpact = 0f;

        isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        speedScale = isRunning ? runMultiplier : 1f;
        float targetSpeed = moveSpeed * speedScale;

        Vector3 input = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical")).normalized;
        float smoothTime = input.sqrMagnitude > 0.01f ? accelerationTime : decelerationTime;
        Vector3 prevVel = horizontalVelocity;
        horizontalVelocity = Vector3.SmoothDamp(horizontalVelocity, input * targetSpeed, ref smoothVelRef, smoothTime);
        moveAmount = Mathf.Clamp01(horizontalVelocity.magnitude / moveSpeed);

        float prevVerticalVel = verticalVelocity;
        bool wasGrounded = controller.isGrounded;
        if (wasGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (wasGrounded && Input.GetButtonDown("Jump"))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpedThisFrame = true;
        }
        verticalVelocity += gravity * dt;

        acceleration = (horizontalVelocity - prevVel) / dt;
        controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);

        isGrounded = controller.isGrounded;
        if (!wasGrounded && isGrounded)
        {
            landedThisFrame = true;
            landImpact = Mathf.Max(0f, -prevVerticalVel);
        }

        UpdateSteps(dt);
    }

    void UpdateSteps(float dt)
    {
        if (!isGrounded || horizontalVelocity.magnitude <= 0.5f)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= dt * (horizontalVelocity.magnitude / moveSpeed);
        if (stepTimer > 0f) return;

        stepTimer = stepInterval;
        stepSource.pitch = Random.Range(0.9f, 1.1f);
        stepSource.PlayOneShot(stepClip, isRunning ? stepVolume : stepVolume * 0.75f);
    }
}
