using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class ArenaPistol : MonoBehaviour
{
    [SerializeField] private Transform gunModel;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Material tracerMaterial;
    [SerializeField] private LineRenderer aimLine;
    [SerializeField] private XRGrabInteractable grab;
    [SerializeField] private Rigidbody gunBody;
    [SerializeField] private Collider gripCollider;
    [SerializeField] private Transform rest;
    [SerializeField] private GameObject simulator;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(1)] private int shotDamage = 5;
    [SerializeField, Min(1f)] private float bulletSpeed = 110f;
    [SerializeField, Min(0f)] private float shotInterval = .16f;

    [SerializeField] private bool automatic;
    [SerializeField] private AudioClip shotSound;
    [SerializeField, Range(0f, 1f)] private float shotVolume = .7f;
    private AudioSource shotAudio;
    private static ArenaPistol desktopWeapon;
    private bool triggerHeld;

    private ArenaUpgradeShop upgradeShop;
    private ArenaTowerShop towerShop;
    private bool? physicalMode;
    private float nextShot;

    public int ShotDamage => shotDamage;
    public bool IsOwned { get; private set; }

    private bool UpgradeMenuOpen => (upgradeShop != null && upgradeShop.IsOpen) ||
        (towerShop != null && towerShop.IsTowerUpgradeOpen);

    private void Awake()
    {
        upgradeShop = GetComponentInParent<ArenaUpgradeShop>();
        towerShop = GetComponentInParent<ArenaTowerShop>();
        gunModel.gameObject.SetActive(false);
        if (shotSound != null)
        {
            shotAudio = muzzle.gameObject.AddComponent<AudioSource>();
            shotAudio.playOnAwake = false;
            shotAudio.clip = shotSound;
            shotAudio.loop = automatic;
            shotAudio.volume = shotVolume;
            shotAudio.spatialBlend = .85f;
            shotAudio.minDistance = 1f;
            shotAudio.maxDistance = 24f;
            shotAudio.dopplerLevel = 0f;
        }
    }

    private void OnEnable()
    {
        grab.activated.AddListener(OnGrabTrigger);
        grab.deactivated.AddListener(OnGrabTriggerReleased);
        grab.selectExited.AddListener(OnGrabReleased);
    }

    private void OnDisable()
    {
        StopAutomaticSound();
        triggerHeld = false;
        if (desktopWeapon == this)
            desktopWeapon = null;
        if (grab != null)
        {
            grab.activated.RemoveListener(OnGrabTrigger);
            grab.deactivated.RemoveListener(OnGrabTriggerReleased);
            grab.selectExited.RemoveListener(OnGrabReleased);
        }
        if (aimLine != null)
            aimLine.enabled = false;
    }

    public void IncreaseDamage(int amount) => shotDamage += amount;

    public void Acquire()
    {
        if (IsOwned)
            return;

        IsOwned = true;
        SetWeaponMode(!Application.isEditor || XRSettings.isDeviceActive);
        if (physicalMode == true)
            gunModel.gameObject.SetActive(true);
        else
            EquipDesktop();
    }

    public void EquipDesktop()
    {
        if (!IsOwned || !isActiveAndEnabled || physicalMode == true)
            return;

        if (desktopWeapon != null && desktopWeapon != this)
        {
            desktopWeapon.StopAutomaticSound();
            desktopWeapon.gunModel.gameObject.SetActive(false);
        }
        desktopWeapon = this;
        PositionDesktopGun();
        gunModel.gameObject.SetActive(true);
    }

    private void Update()
    {
        bool physical = !Application.isEditor || XRSettings.isDeviceActive;
        if (physicalMode != physical)
            SetWeaponMode(physical);

        if (physical)
        {
            if (automatic && triggerHeld)
                FireHeldWeapon();
            else
                StopAutomaticSound();
            return;
        }

        if (!IsOwned || desktopWeapon != this)
        {
            StopAutomaticSound();
            return;
        }

        PositionDesktopGun();
        if (!UpgradeMenuOpen && (automatic ? Mouse.current?.leftButton.isPressed : Mouse.current?.leftButton.wasPressedThisFrame) == true &&
            (towerShop == null || !towerShop.IsOverConsole(Mouse.current.position.ReadValue())))
            Fire(muzzle.position, DesktopDirection());
        else
            StopAutomaticSound();
    }

    private void LateUpdate()
    {
        bool physical = physicalMode == true;
        aimLine.enabled = IsOwned && !UpgradeMenuOpen && (physical ? grab.isSelected : desktopWeapon == this);
        if (!aimLine.enabled)
            return;

        if (!physical)
            PositionDesktopGun();

        Vector3 start = muzzle.position;
        Vector3 direction = physical ? muzzle.forward : DesktopDirection();
        Vector3 end = Physics.Raycast(start, direction, out RaycastHit hit, PistolBullet.MaxDistance,
            hitLayers, QueryTriggerInteraction.Ignore)
            ? hit.point
            : start + direction * PistolBullet.MaxDistance;

        aimLine.SetPosition(0, start);
        aimLine.SetPosition(1, end);
    }

    private void SetWeaponMode(bool physical)
    {
        StopAutomaticSound();
        physicalMode = physical;
        if (simulator != null)
            simulator.SetActive(!physical);
        if (physical && IsOwned)
        {
            gunModel.SetParent(null, true);
            gunModel.SetPositionAndRotation(rest.position, rest.rotation);
        }

        gripCollider.enabled = physical && IsOwned;
        gunBody.isKinematic = !physical || !IsOwned;
        grab.enabled = physical && IsOwned;
        triggerHeld = false;
        if (IsOwned)
            gunModel.gameObject.SetActive(physical || desktopWeapon == this);
    }

    private void PositionDesktopGun()
    {
        Transform view = aimCamera.transform;
        gunModel.SetPositionAndRotation(view.TransformPoint(new Vector3(.16f, -.18f, .32f)), view.rotation);
    }

    private Vector3 DesktopDirection()
    {
        Ray aim = aimCamera.ViewportPointToRay(new Vector3(.5f, .5f));
        Vector3 point = Physics.Raycast(aim, out RaycastHit hit, PistolBullet.MaxDistance,
            hitLayers, QueryTriggerInteraction.Ignore) ? hit.point : aim.GetPoint(PistolBullet.MaxDistance);
        return (point - muzzle.position).normalized;
    }

    private void OnGrabTrigger(ActivateEventArgs args)
    {
        triggerHeld = true;
        FireHeldWeapon();
    }

    private void OnGrabTriggerReleased(DeactivateEventArgs args) => ReleaseTrigger();
    private void OnGrabReleased(SelectExitEventArgs args) => ReleaseTrigger();

    private void ReleaseTrigger()
    {
        triggerHeld = false;
        StopAutomaticSound();
    }

    private void StopAutomaticSound()
    {
        if (automatic && shotAudio != null && shotAudio.isPlaying)
            shotAudio.Stop();
    }

    private void FireHeldWeapon()
    {
        if (physicalMode == true && grab.isSelected && !UpgradeMenuOpen &&
            (towerShop == null || !towerShop.BlocksShot(new Ray(muzzle.position, muzzle.forward))))
            Fire(muzzle.position, muzzle.forward);
        else
            StopAutomaticSound();
    }

    public bool Fire(Vector3 origin, Vector3 direction)
    {
        if (!IsOwned || Time.time < nextShot || direction.sqrMagnitude < .001f)
            return false;

        nextShot = Time.time + shotInterval;
        var shot = new GameObject("Pistol Bullet");
        shot.transform.position = origin;
        shot.AddComponent<PistolBullet>().Launch(direction, bulletSpeed, shotDamage, hitLayers, tracerMaterial);
        if (shotAudio != null)
        {
            if (!automatic)
                shotAudio.PlayOneShot(shotSound);
            else if (!shotAudio.isPlaying)
                shotAudio.Play();
        }
        return true;
    }
}
