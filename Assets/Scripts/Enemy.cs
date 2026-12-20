using UnityEngine;

public class Enemy : MonoBehaviour
{
    public Transform target;
    public float flySpeed = 4f;
    public float arriveDistance = 1f;
    public float turnSpeed = 6f;
    public float hitForce = 5f;
    public float dieDelay = 0.8f;
    public float deathVolume = 0.9f;

    Rigidbody body;
    AudioSource audioSource;
    float capsuleHalfHeight = 1f;
    float capsuleRadius = 0.5f;
    bool hit;
    bool touched;
    readonly Collider[] wallOverlaps = new Collider[8];

    void Awake()
    {
        SphereCollider sphere = GetComponent<SphereCollider>();
        capsuleHalfHeight = sphere.radius;
        capsuleRadius = sphere.radius;

        body = GetComponent<Rigidbody>();
        body.isKinematic = true;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 30f;
    }

    void Start()
    {
        Collider ownCollider = GetComponent<Collider>();
        Collider[] playerColliders = target.GetComponentsInChildren<Collider>();
        for (int i = 0; i < playerColliders.Length; i++)
            Physics.IgnoreCollision(ownCollider, playerColliders[i], true);
    }

    public void Hit(Vector3 direction)
    {
        if (hit) return;
        hit = true;

        KillCounter.instance.AddKill();
        audioSource.PlayOneShot(SoundClips.GetDeath(), deathVolume);

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
        direction.Normalize();

        body.isKinematic = false;
        body.useGravity = true;
        body.AddForce(direction * hitForce, ForceMode.VelocityChange);
        Destroy(gameObject, dieDelay);
    }

    void Update()
    {
        if (hit) return;

        Vector3 offset = target.position - transform.position;
        float distance = offset.magnitude;

        if (!touched && distance <= arriveDistance)
        {
            touched = true;
            ScreenFade.instance.Hit();
        }

        if (distance > 0.05f) Move(offset, distance);

        if (offset.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(offset), turnSpeed * Time.deltaTime);
    }

    void Move(Vector3 offset, float distance)
    {
        Vector3 direction = offset / distance;
        float stepLength = Mathf.Min(flySpeed * Time.deltaTime, distance);
        Vector3 step = direction * stepLength;

        if (!HasWall(transform.position + step))
        {
            transform.position += step;
            return;
        }

        Vector3 flatStep = new Vector3(step.x, 0f, step.z);
        if (flatStep.sqrMagnitude > 0.0001f && !HasWall(transform.position + flatStep))
        {
            transform.position += flatStep;
            return;
        }

        Vector3 side = Vector3.Cross(Vector3.up, direction);
        if (side.sqrMagnitude < 0.001f) side = transform.right;
        side.Normalize();
        Vector3 sideStep = side * stepLength;
        Vector3 left = transform.position + sideStep;
        Vector3 right = transform.position - sideStep;
        bool leftFree = !HasWall(left);
        bool rightFree = !HasWall(right);

        if (leftFree && rightFree)
            transform.position = Vector3.Distance(left, target.position) < Vector3.Distance(right, target.position) ? left : right;
        else if (leftFree)
            transform.position = left;
        else if (rightFree)
            transform.position = right;
        else if (!HasWall(transform.position + Vector3.up * step.y))
            transform.position += Vector3.up * step.y;
    }

    bool HasWall(Vector3 position)
    {
        float segment = Mathf.Max(capsuleHalfHeight - capsuleRadius - 0.05f, 0f);
        Vector3 bottom = position - Vector3.up * segment;
        Vector3 top = position + Vector3.up * segment;

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, capsuleRadius, wallOverlaps, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider other = wallOverlaps[i];
            if (other.transform.IsChildOf(transform)) continue;
            if (other.transform.IsChildOf(target)) continue;
            if (other is MeshCollider) return true;
        }

        return false;
    }
}
