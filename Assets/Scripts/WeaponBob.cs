using UnityEngine;

public class WeaponBob : MonoBehaviour
{
    public Transform camera;
    public Transform weaponRoot;
    public Transform playerBody;
    public WeightedMovement movement;

    public float bobPosFrequency = 1.8f;
    public float bobPosFrequencyX = 1f;
    public float bobPosFrequencyY = 1f;
    public float bobPosFrequencyZ = 1f;
    public float bobPosX = 0.012f;
    public float bobPosY = 0.018f;
    public float bobPosZ = 0.008f;

    public float bobRotFrequency = 1.1f;
    public float bobRotFrequencyX = 1f;
    public float bobRotFrequencyY = 1f;
    public float bobRotFrequencyZ = 1f;
    public float bobRotPitch = 1.2f;
    public float bobRotYaw = 0.8f;
    public float bobRotRoll = 1.5f;

    public float arcPitch = 1.5f;
    public float arcYaw = 0.25f;
    public float arcRoll = 0.6f;

    public float swayStrength = 0.0008f;
    public float inertiaStrength = 0.012f;
    public float cameraInertia = 0.02f;
    public float rotateLag = 0.16f;
    public float bobRandom = 0.2f;
    public float smooth = 5f;
    public float motionFps = 12f;
    public float recoilSpeed = 1.5f;

    public float jumpPosKick = -0.03f;
    public float jumpRotKick = -5.5f;
    public float landPosKick = -0.035f;
    public float landRotKick = 3.5f;
    public float landKickMax = 6f;
    public float airPosAmount = 0.02f;
    public float airSwayStrength = 0.003f;
    public float airRotAmount = 1.2f;
    public float airSmooth = 3f;
    public float jumpSpringStiffness = 55f;
    public float jumpSpringDamping = 18f;
    public Vector3 pushPosOffset = new Vector3(0f, -0.045f, -0.3f);
    public Vector3 pushRotOffset = new Vector3(-5.5f, 0f, 7.7f);
    public float pushSmooth = 10f;
    public BoxCollider weaponHitBox;
    public bool isPushed;

    static readonly float[] RecoilKeys = { 1f, 0.8f, 0.6f, 0.4f, 0.2f, 0f };

    Vector3 initialLocalPos;
    Quaternion rootOffset;
    Quaternion weaponOffset;
    Quaternion rootRot;
    Vector3 bobPos;
    Vector3 bobRot;
    Vector3 arcRot;
    Vector3 swayPos;
    Vector3 swayRot;
    Vector3 inertiaPos;
    Vector3 inertiaRot;
    Vector3 recoilPeakPos;
    Vector3 recoilPeakRot;
    Vector3 recoilPos;
    Vector3 recoilRot;
    int recoilKey;
    float recoilTimer;
    Vector3 posPhase;
    Vector3 rotPhase;
    float noiseTime;
    Vector3 jumpPos;
    Vector3 jumpPosVel;
    Vector3 jumpRot;
    Vector3 jumpRotVel;
    Vector3 airPos;
    Vector3 airPosVel;
    Vector3 airRot;
    Vector3 airRotVel;
    float bobGroundFactor = 1f;
    Vector3 pushPos;
    Vector3 pushPosVel;
    Vector3 pushRot;
    Vector3 pushRotVel;
    readonly Collider[] pushOverlaps = new Collider[32];
    float motionTimer;
    Vector3 displayOffsetPos;
    Quaternion displayOffsetRot;
    bool hasDisplay;

    void Start()
    {
        initialLocalPos = transform.localPosition;
        rootOffset = Quaternion.Inverse(camera.rotation) * weaponRoot.rotation;
        weaponOffset = Quaternion.Inverse(weaponRoot.rotation) * transform.rotation;
        rootRot = weaponRoot.rotation;
        noiseTime = Random.value * 10f;
    }

    public void AddRecoil(Vector3 pos, Vector3 rot)
    {
        recoilPeakPos = pos;
        recoilPeakRot = new Vector3(rot.x * 0.12f, rot.y * 0.35f, rot.z * 0.35f);
        recoilKey = 0;
        recoilPos = recoilPeakPos;
        recoilRot = recoilPeakRot;
        recoilTimer = 0f;
        motionTimer = 1f / Mathf.Max(motionFps, 1f);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        float lerp = 1f - Mathf.Exp(-smooth * dt);
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        UpdateBob(dt, lerp);
        UpdateFollow(dt, lerp, mouseX, mouseY);
        UpdateJump(dt);
        UpdateAir(mouseX, mouseY);
        UpdateRecoil(dt);
        UpdatePush();

        Vector3 viewPos = bobPos + swayPos + inertiaPos + recoilPos + jumpPos + airPos;
        Vector3 viewRot = bobRot + arcRot + swayRot + inertiaRot + recoilRot + jumpRot + airRot;
        Vector3 desiredOffsetPos = viewPos + pushPos;
        Quaternion desiredOffsetRot = Quaternion.Euler(viewRot + pushRot);

        float step = 1f / Mathf.Max(motionFps, 1f);
        motionTimer += dt;
        if (!hasDisplay || motionTimer >= step)
        {
            motionTimer = 0f;
            displayOffsetPos = desiredOffsetPos;
            displayOffsetRot = desiredOffsetRot;
            hasDisplay = true;
        }

        transform.localPosition = initialLocalPos + displayOffsetPos;
        transform.rotation = rootRot * weaponOffset * displayOffsetRot;
    }

    void UpdateBob(float dt, float lerp)
    {
        float moveAmount = movement.moveAmount;
        float speed = Mathf.Lerp(0.6f, 1.8f, moveAmount) * movement.speedScale;
        bobGroundFactor = Mathf.Lerp(bobGroundFactor, movement.isGrounded ? 1f : 0f, lerp);
        float walk = moveAmount * moveAmount * bobGroundFactor;

        posPhase.x += dt * bobPosFrequency * bobPosFrequencyX * speed;
        posPhase.y += dt * bobPosFrequency * bobPosFrequencyY * speed;
        posPhase.z += dt * bobPosFrequency * bobPosFrequencyZ * speed;
        rotPhase.x += dt * bobRotFrequency * bobRotFrequencyX * speed;
        rotPhase.y += dt * bobRotFrequency * bobRotFrequencyY * speed;
        rotPhase.z += dt * bobRotFrequency * bobRotFrequencyZ * speed;
        noiseTime += dt * (0.4f + speed * 0.6f);

        float n1 = Mathf.PerlinNoise(noiseTime, 0.3f) * 2f - 1f;
        float n2 = Mathf.PerlinNoise(0.7f, noiseTime) * 2f - 1f;
        float n3 = Mathf.PerlinNoise(noiseTime, 1.7f) * 2f - 1f;

        Vector3 targetBobPos = Vector3.zero;
        targetBobPos.x = (Mathf.Sin(posPhase.x) * bobPosX + n1 * bobPosX * bobRandom) * walk;
        targetBobPos.y = (Mathf.Abs(Mathf.Cos(posPhase.y * 2f)) * bobPosY + n2 * bobPosY * bobRandom * 0.5f) * walk;
        targetBobPos.z = Mathf.Sin(posPhase.z * 2f) * bobPosZ * walk;

        float arcBob = Mathf.Sin(Mathf.Repeat(rotPhase.x / (Mathf.PI * 2f), 1f) * Mathf.PI);

        Vector3 targetBobRot = Vector3.zero;
        targetBobRot.x = (Mathf.Lerp(-bobRotPitch * 0.35f, bobRotPitch * 0.65f, arcBob) + n2 * bobRotPitch * bobRandom) * walk;
        targetBobRot.y = (Mathf.Cos(rotPhase.y) * bobRotYaw * 0.35f + n3 * bobRotYaw * bobRandom) * walk;
        targetBobRot.z = (Mathf.Sin(rotPhase.z) * bobRotRoll * 0.35f - arcBob * bobRotRoll * 0.5f + n1 * bobRotRoll * bobRandom) * walk;

        bobPos = Vector3.Lerp(bobPos, targetBobPos, lerp);
        bobRot = Vector3.Lerp(bobRot, targetBobRot, lerp);
    }

    void UpdateFollow(float dt, float lerp, float mouseX, float mouseY)
    {
        Quaternion targetRootRot = camera.rotation * rootOffset;
        Quaternion cameraDelta = targetRootRot * Quaternion.Inverse(rootRot);
        Vector3 cameraDeltaEuler = NormalizeAngles(cameraDelta.eulerAngles);

        float followLerp = 1f - Mathf.Exp(-dt / Mathf.Max(rotateLag, 0.001f));
        rootRot = Quaternion.Slerp(rootRot, targetRootRot, followLerp);
        weaponRoot.rotation = rootRot;

        Vector3 localCameraDelta = Quaternion.Inverse(rootRot) * cameraDeltaEuler;
        Vector3 localAccel = playerBody.InverseTransformDirection(movement.acceleration);

        Vector3 cameraEuler = NormalizeAngles((Quaternion.Inverse(playerBody.rotation) * camera.rotation).eulerAngles);
        float lookUp = Mathf.Clamp(-cameraEuler.x / 85f, -1f, 1f);
        float lookArc = lookUp * Mathf.Abs(lookUp);
        Vector3 targetArcRot = new Vector3(-lookArc * arcPitch, lookArc * arcYaw, lookArc * arcRoll);

        Vector3 targetInertiaPos = -localAccel * inertiaStrength;
        Vector3 targetInertiaRot = new Vector3(localAccel.z, -localAccel.x, localAccel.y) * inertiaStrength * 0.35f;
        targetInertiaRot -= localCameraDelta * cameraInertia;

        Vector3 targetSwayPos = new Vector3(-mouseX, -mouseY, 0f) * swayStrength;
        Vector3 targetSwayRot = new Vector3(-mouseY, mouseX, -mouseX) * swayStrength * 1.5f;

        arcRot = Vector3.Lerp(arcRot, targetArcRot, lerp);
        swayPos = Vector3.Lerp(swayPos, targetSwayPos, lerp);
        swayRot = Vector3.Lerp(swayRot, targetSwayRot, lerp);
        inertiaPos = Vector3.Lerp(inertiaPos, targetInertiaPos, lerp);
        inertiaRot = Vector3.Lerp(inertiaRot, targetInertiaRot, lerp);
    }

    void UpdateJump(float dt)
    {
        if (movement.jumpedThisFrame)
        {
            jumpPosVel += new Vector3(0f, jumpPosKick * 24f, jumpPosKick * 9f);
            jumpRotVel += new Vector3(jumpRotKick * 26f, 0f, jumpRotKick * 3.5f);
        }

        if (movement.landedThisFrame)
        {
            float landT = Mathf.Clamp01(movement.landImpact / landKickMax);
            jumpPosVel += new Vector3(0f, -landPosKick * 18f * landT, landPosKick * 4f * landT);
            jumpRotVel += new Vector3(landRotKick * 18f * landT, 0f, 0f);
        }

        jumpPosVel += (-jumpPos * jumpSpringStiffness - jumpPosVel * jumpSpringDamping) * dt;
        jumpPos += jumpPosVel * dt;
        jumpRotVel += (-jumpRot * jumpSpringStiffness - jumpRotVel * jumpSpringDamping) * dt;
        jumpRot += jumpRotVel * dt;
    }

    void UpdateAir(float mouseX, float mouseY)
    {
        Vector3 localVel = playerBody.InverseTransformDirection(movement.horizontalVelocity);
        float airborne = movement.isGrounded ? 0f : 1f;
        float vertical = movement.verticalVelocity * airborne;

        Vector3 targetAirPos = new Vector3(
            -localVel.x * airPosAmount * 0.015f + -mouseX * airSwayStrength,
            Mathf.Clamp(-vertical, -8f, 8f) * airPosAmount * 0.04f + -mouseY * airSwayStrength,
            -Mathf.Clamp(vertical, -10f, 10f) * airPosAmount * 0.02f) * airborne;
        Vector3 targetAirRot = new Vector3(Mathf.Clamp(-vertical * 0.12f, -airRotAmount, airRotAmount), 0f, Mathf.Clamp(-localVel.x * 0.08f, -airRotAmount, airRotAmount)) * airborne;

        float smoothTime = 1f / Mathf.Max(airSmooth, 0.01f);
        airPos = Vector3.SmoothDamp(airPos, targetAirPos, ref airPosVel, smoothTime);
        airRot = Vector3.SmoothDamp(airRot, targetAirRot, ref airRotVel, smoothTime);
    }

    void UpdateRecoil(float dt)
    {
        recoilTimer += dt;
        float recoilStep = 1f / Mathf.Max(motionFps * recoilSpeed, 1f);
        if (recoilTimer < recoilStep || recoilKey >= RecoilKeys.Length - 1) return;

        recoilTimer = 0f;
        recoilKey++;
        float k = RecoilKeys[recoilKey];
        recoilPos = recoilPeakPos * k;
        recoilRot = recoilPeakRot * k;
    }

    void UpdatePush()
    {
        Physics.SyncTransforms();

        Vector3 center = weaponHitBox.transform.TransformPoint(weaponHitBox.center);
        Quaternion boxRotation = weaponHitBox.transform.rotation;
        Vector3 worldSize = Vector3.Scale(weaponHitBox.size, weaponHitBox.transform.lossyScale);
        Vector3 halfExtents = new Vector3(Mathf.Abs(worldSize.x), Mathf.Abs(worldSize.y), Mathf.Abs(worldSize.z)) * 0.5f;
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, pushOverlaps, boxRotation, ~0, QueryTriggerInteraction.Ignore);

        isPushed = false;
        for (int i = 0; i < count; i++)
        {
            Collider hit = pushOverlaps[i];
            if (hit == weaponHitBox || hit.transform.root == playerBody.root) continue;
            isPushed = true;
            break;
        }

        Vector3 targetPushPos = isPushed ? pushPosOffset : Vector3.zero;
        Vector3 targetPushRot = isPushed ? pushRotOffset : Vector3.zero;
        float pushTime = 1f / Mathf.Max(pushSmooth, 0.01f);
        pushPos = Vector3.SmoothDamp(pushPos, targetPushPos, ref pushPosVel, pushTime);
        pushRot = Vector3.SmoothDamp(pushRot, targetPushRot, ref pushRotVel, pushTime);
    }

    static Vector3 NormalizeAngles(Vector3 euler)
    {
        if (euler.x > 180f) euler.x -= 360f;
        if (euler.y > 180f) euler.y -= 360f;
        if (euler.z > 180f) euler.z -= 360f;
        return euler;
    }
}
