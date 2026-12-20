using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class WeightedMovement : MonoBehaviour
{
    public float moveSpeed = 4.5f;
    public float accelerationTime = 0.18f;
    public float decelerationTime = 0.25f;
    public float jumpHeight = 1.2f;
    public float gravity = -19.62f;

    public Vector3 acceleration;
    public Vector3 horizontalVelocity;
    public float moveAmount;
    public bool isGrounded;
    public float verticalVelocity;
    public bool jumpedThisFrame;
    public bool landedThisFrame;
    public float landImpact;

    CharacterController controller;
    Vector3 smoothVelRef;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        jumpedThisFrame = false;
        landedThisFrame = false;
        landImpact = 0f;

        Vector3 input = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical")).normalized;

        float smoothTime = input.sqrMagnitude > 0.01f ? accelerationTime : decelerationTime;
        Vector3 prevVel = horizontalVelocity;
        horizontalVelocity = Vector3.SmoothDamp(horizontalVelocity, input * moveSpeed, ref smoothVelRef, smoothTime);

        moveAmount = Mathf.Clamp01(horizontalVelocity.magnitude / Mathf.Max(moveSpeed, 0.01f));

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
    }
}
