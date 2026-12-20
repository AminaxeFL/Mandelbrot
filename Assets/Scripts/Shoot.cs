using UnityEngine;

public class Shoot : MonoBehaviour
{
    public Camera viewCamera;
    public WeightedCamera cameraImpact;
    public WeaponBob weaponImpact;
    public Renderer muzzleQuad;
    public Light muzzleLight;

    public float fireRate = 0.8f;
    public int pellets = 9;
    public float spread = 0.032f;
    public float range = 60f;
    public float impactForce = 140f;

    public Vector3 weaponKickPos = new Vector3(0f, 0.008f, -0.055f);
    public Vector3 weaponKickRot = new Vector3(-3.8f, 0.45f, 0.8f);
    public Vector3 cameraKickPos = new Vector3(0f, 0.005f, -0.014f);
    public Vector3 cameraKickRot = new Vector3(-1.9f, 0.25f, 0.45f);
    public float recoilDistance = 1f;
    public float randomPos = 0.2f;
    public float randomRot = 0.25f;

    public float muzzleTime = 0.01f;

    public RectTransform crosshair;
    public float crosshairImpactScale = 1.35f;
    public float crosshairReturnSpeed = 12f;
    public float shotVolume = 0.8f;

    float nextFire;
    float muzzleHideAt;
    float crosshairImpact;
    Vector3 crosshairBaseScale;
    MaterialPropertyBlock muzzleBlock;
    AudioSource audioSource;
    AudioClip shotClip;
    static readonly int SeedId = Shader.PropertyToID("_Seed");

    void Awake()
    {
        muzzleBlock = new MaterialPropertyBlock();
        muzzleQuad.enabled = false;
        muzzleLight.enabled = false;
        crosshairBaseScale = crosshair.localScale;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        shotClip = SoundClips.GetShot();
    }

    void Update()
    {
        if (muzzleHideAt > 0f && Time.time >= muzzleHideAt)
        {
            muzzleHideAt = 0f;
            muzzleQuad.enabled = false;
            muzzleLight.enabled = false;
        }

        float returnStep = Time.deltaTime * crosshairReturnSpeed;
        crosshairImpact = Mathf.MoveTowards(crosshairImpact, 0f, returnStep);
        crosshair.localScale = crosshairBaseScale * (1f + (crosshairImpactScale - 1f) * crosshairImpact);

        if (weaponImpact.isPushed) return;
        if (!Input.GetMouseButtonDown(0) || Time.time < nextFire) return;

        nextFire = Time.time + fireRate;
        Fire();
    }

    void Fire()
    {
        crosshairImpact = 1f;

        muzzleQuad.enabled = true;
        muzzleQuad.GetPropertyBlock(muzzleBlock);
        muzzleBlock.SetFloat(SeedId, Random.Range(0f, 1000f));
        muzzleQuad.SetPropertyBlock(muzzleBlock);
        muzzleLight.enabled = true;
        muzzleHideAt = Time.time + muzzleTime;

        audioSource.pitch = Random.Range(0.94f, 1.06f);
        audioSource.PlayOneShot(shotClip, shotVolume);

        float side = Random.Range(-1f, 1f);
        Vector3 posNoise = new Vector3(side * 0.004f, Random.Range(-0.2f, 0.2f) * weaponKickPos.y, Random.Range(-0.15f, 0.15f) * weaponKickPos.z);
        Vector3 rotNoise = new Vector3(Random.Range(-0.15f, 0.15f) * weaponKickRot.x, side * weaponKickRot.y, side * weaponKickRot.z);

        Vector3 weaponPos = (weaponKickPos + posNoise * randomPos) * recoilDistance;
        Vector3 weaponRot = (new Vector3(weaponKickRot.x, 0f, 0f) + rotNoise * (0.5f + randomRot)) * recoilDistance;
        weaponImpact.AddRecoil(weaponPos, weaponRot);

        Vector3 cameraPos = (cameraKickPos + Vector3.Scale(new Vector3(side, Random.Range(-0.2f, 0.2f), Random.Range(-0.15f, 0.15f)), new Vector3(0.002f, cameraKickPos.y, cameraKickPos.z)) * randomPos) * recoilDistance;
        Vector3 cameraRot = (new Vector3(cameraKickRot.x, 0f, 0f) + new Vector3(Random.Range(-0.15f, 0.15f) * cameraKickRot.x, side * cameraKickRot.y, side * cameraKickRot.z) * (0.5f + randomRot)) * recoilDistance;
        cameraImpact.AddRecoil(cameraPos, cameraRot);

        Transform view = viewCamera.transform;

        for (int i = 0; i < pellets; i++)
        {
            Vector2 offset = Random.insideUnitCircle * spread;
            Vector3 direction = (view.forward + view.right * offset.x + view.up * offset.y).normalized;

            if (!Physics.Raycast(view.position, direction, out RaycastHit hit, range)) continue;

            Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
            if (enemy) enemy.Hit(direction);
            else if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(direction * impactForce, hit.point, ForceMode.Impulse);
        }
    }
}
