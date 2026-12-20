using UnityEngine;

public class WeightedCamera : MonoBehaviour
{
    public Transform playerBody;
    public WeightedMovement movement;

    public float sensitivity = 2f;
    public float lookSmoothTime = 0.04f;

    public float inertiaStrength = 0.008f;
    public float springStiffness = 120f;
    public float springDamping = 12f;

    public float recoilStiffness = 240f;
    public float recoilDamping = 30f;
    public float recoilRotStiffness = 280f;
    public float recoilRotDamping = 33f;
    public float recoilRecoveryDelay = 0.2f;
    public float recoilRecoveryMultiplier = 2.4f;

    public float bobPosFrequency = 1.8f;
    public float bobRotFrequency = 0.9f;
    public float bobSpeedMin = 0.6f;
    public float bobSpeedMax = 1.8f;
    public float bobPosX = 0.012f;
    public float bobPosY = 0.018f;
    public float bobPosZ = 0.008f;
    public float bobRotPitch = 0.9f;
    public float bobRotRoll = 1.2f;
    public float bobRotYaw = 0.35f;
    public float bobRandom = 0.25f;
    public float bobSmooth = 8f;

    public float jumpPitchKick = -1.6f;
    public float jumpPosKick = -0.02f;
    public float landPitchKick = 2.4f;
    public float landPosKick = -0.045f;
    public float landKickMax = 6f;
    public float airPitch = 1.1f;
    public float airRoll = 0.6f;
    public float airPos = 0.015f;
    public float airSmooth = 4f;
    public float jumpSpringStiffness = 70f;
    public float jumpSpringDamping = 16f;

    float maxOffset = 0.15f;
    float pitchTilt = 25f;
    float rollTilt = 20f;

    Vector2 targetLook;
    Vector2 currentLook;
    Vector2 lookVel;
    Vector3 initialLocalPos;
    Vector3 springPos;
    Vector3 springVel;
    Vector3 recoilPos;
    Vector3 recoilVel;
    Vector3 recoilRot;
    Vector3 recoilRotVel;
    Vector3 bobPos;
    Vector3 bobRot;
    float bobPosPhase;
    float bobRotPhase;
    float bobNoiseTime;
    float recoilTimer = 1f;
    float jumpPos;
    float jumpPosVel;
    float jumpRot;
    float jumpRotVel;
    Vector3 airOffset;
    Vector3 airOffsetVel;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        initialLocalPos = transform.localPosition;
        bobNoiseTime = Random.value * 10f;
    }

    public void AddRecoil(Vector3 pos, Vector3 rot)
    {
        recoilPos += pos * 0.35f;
        recoilRot += rot * 0.35f;
        recoilVel += pos * 18f;
        recoilRotVel += rot * 18f;
        recoilTimer = 0f;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        targetLook.x += Input.GetAxis("Mouse X") * sensitivity;
        targetLook.y = Mathf.Clamp(targetLook.y - Input.GetAxis("Mouse Y") * sensitivity, -85f, 85f);
        currentLook.x = Mathf.SmoothDamp(currentLook.x, targetLook.x, ref lookVel.x, lookSmoothTime);
        currentLook.y = Mathf.SmoothDamp(currentLook.y, targetLook.y, ref lookVel.y, lookSmoothTime);

        Vector3 localAccel = playerBody.InverseTransformDirection(movement.acceleration);
        Vector3 inertiaForce = -localAccel * inertiaStrength;

        Vector3 springForce = -springPos * springStiffness - springVel * springDamping;
        springVel += (springForce + inertiaForce * springStiffness) * dt;
        springPos += springVel * dt;

        recoilTimer += dt;
        float recoveryMult = recoilTimer >= recoilRecoveryDelay ? recoilRecoveryMultiplier : 1f;

        recoilVel += (-recoilPos * (recoilStiffness * recoveryMult) - recoilVel * recoilDamping) * dt;
        recoilPos += recoilVel * dt;

        recoilRotVel += (-recoilRot * (recoilRotStiffness * recoveryMult) - recoilRotVel * recoilRotDamping) * dt;
        recoilRot += recoilRotVel * dt;

        float moveAmount = movement.moveAmount;
        float bobSpeed = Mathf.Lerp(bobSpeedMin, bobSpeedMax, moveAmount);
        bobPosPhase += dt * bobPosFrequency * bobSpeed;
        bobRotPhase += dt * bobRotFrequency * bobSpeed;
        bobNoiseTime += dt * (0.4f + bobSpeed * 0.6f);

        float n1 = Mathf.PerlinNoise(bobNoiseTime, 0.2f) * 2f - 1f;
        float n2 = Mathf.PerlinNoise(0.7f, bobNoiseTime) * 2f - 1f;
        float n3 = Mathf.PerlinNoise(bobNoiseTime, 1.7f) * 2f - 1f;

        float walk = moveAmount * moveAmount;
        Vector3 targetBobPos = Vector3.zero;
        Vector3 targetBobRot = Vector3.zero;

        targetBobPos.x = (Mathf.Sin(bobPosPhase) * bobPosX + n1 * bobPosX * bobRandom) * walk;
        targetBobPos.y = (Mathf.Abs(Mathf.Cos(bobPosPhase * 2f)) * bobPosY + n2 * bobPosY * bobRandom * 0.5f) * walk;
        targetBobPos.z = (Mathf.Sin(bobPosPhase * 2f) * bobPosZ) * walk;

        targetBobRot.x = (Mathf.Sin(bobRotPhase * 2f) * bobRotPitch + n2 * bobRotPitch * bobRandom) * walk;
        targetBobRot.z = (Mathf.Sin(bobRotPhase) * bobRotRoll + n1 * bobRotRoll * bobRandom) * walk;
        targetBobRot.y = (Mathf.Cos(bobRotPhase) * bobRotYaw + n3 * bobRotYaw * bobRandom) * walk;

        float bobLerp = 1f - Mathf.Exp(-bobSmooth * dt);
        bobPos = Vector3.Lerp(bobPos, targetBobPos, bobLerp);
        bobRot = Vector3.Lerp(bobRot, targetBobRot, bobLerp);

        if (movement.jumpedThisFrame)
        {
            jumpPosVel += jumpPosKick * 14f;
            jumpRotVel += jumpPitchKick * 14f;
        }

        if (movement.landedThisFrame)
        {
            float landT = Mathf.Clamp01(movement.landImpact / landKickMax);
            jumpPosVel += -landPosKick * 18f * landT;
            jumpRotVel += landPitchKick * 18f * landT;
        }

        float jumpPosAcc = -jumpPos * jumpSpringStiffness - jumpPosVel * jumpSpringDamping;
        jumpPosVel += jumpPosAcc * dt;
        jumpPos += jumpPosVel * dt;

        float jumpRotAcc = -jumpRot * jumpSpringStiffness - jumpRotVel * jumpSpringDamping;
        jumpRotVel += jumpRotAcc * dt;
        jumpRot += jumpRotVel * dt;

        Vector3 localVel = playerBody.InverseTransformDirection(movement.horizontalVelocity);
        float vertical = movement.isGrounded ? 0f : movement.verticalVelocity;
        Vector3 targetAirOffset = new Vector3(-localVel.x * airPos * 0.02f, Mathf.Clamp(-vertical, -8f, 8f) * airPos * 0.06f, -Mathf.Clamp(vertical, -10f, 10f) * airPos * 0.015f);
        airOffset = Vector3.SmoothDamp(airOffset, targetAirOffset, ref airOffsetVel, 1f / Mathf.Max(airSmooth, 0.01f));

        float airPitchOffset = movement.isGrounded ? 0f : Mathf.Clamp(-movement.verticalVelocity * 0.08f, -airPitch, airPitch);
        float airRollOffset = movement.isGrounded ? 0f : Mathf.Clamp(-localVel.x * airRoll * 0.05f, -airRoll, airRoll);

        Vector3 finalPos = initialLocalPos + Vector3.ClampMagnitude(springPos, maxOffset) + bobPos + recoilPos + new Vector3(0f, jumpPos, 0f) + airOffset;
        transform.localPosition = finalPos;

        float pitchOffset = springPos.z * pitchTilt + bobRot.x + recoilRot.x + jumpRot + airPitchOffset;
        float rollOffset = -springPos.x * rollTilt + bobRot.z + recoilRot.z + airRollOffset;
        float yawOffset = bobRot.y + recoilRot.y;

        playerBody.rotation = Quaternion.Euler(0f, currentLook.x, 0f);
        transform.localRotation = Quaternion.Euler(currentLook.y + pitchOffset, yawOffset, rollOffset);
    }
}
