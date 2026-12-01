using System.Linq;
using UnityEngine.InputSystem.Controls;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

[DisallowMultipleComponent]
public sealed class ArenaPistol : MonoBehaviour
{
    [SerializeField] private Transform gunModel;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Material tracerMaterial;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(1)] private int shotDamage = 34;
    [SerializeField, Min(1f)] private float bulletSpeed = 110f;
    [SerializeField, Min(0f)] private float shotInterval = .16f;

    private ArenaUpgradeShop upgradeShop;
    private ArenaTowerShop towerShop;
    private bool triggerHeld;
    private float nextShot;

    public int ShotDamage => shotDamage;

    private void Awake()
    {
        upgradeShop = GetComponent<ArenaUpgradeShop>();
        towerShop = GetComponent<ArenaTowerShop>();
    }

    public void IncreaseDamage(int amount)
    {
        shotDamage += amount;
    }

    private void Update()
    {
        bool tracking = rightHand.gameObject.activeInHierarchy;
        Transform anchor = tracking ? rightHand : aimCamera.transform;
        Vector3 offset = tracking ? new Vector3(0, -.055f, -.035f) : new Vector3(.16f, -.18f, .32f);
        gunModel.gameObject.SetActive(tracking || Application.isEditor);
        gunModel.SetPositionAndRotation(anchor.TransformPoint(offset), anchor.rotation);

        bool pressed = false;
        foreach (var device in InputSystem.devices)
        {
            if (device is XRController controller &&
                controller.usages.Contains(UnityEngine.InputSystem.CommonUsages.RightHand) &&
                controller.TryGetChildControl<AxisControl>("trigger")?.ReadValue() >= .65f)
            {
                pressed = true;
                break;
            }
        }

        bool triggerDown = pressed && !triggerHeld;
        triggerHeld = pressed;
        if (upgradeShop != null && upgradeShop.IsOpen)
            return;

        if (triggerDown && tracking)
        {
            if (towerShop == null || !towerShop.BlocksShot(new Ray(rightHand.position, rightHand.forward)))
                Fire(muzzle.position, muzzle.forward);
            return;
        }

        // In the Editor, mouse aiming follows the simulated headset's view.
        if (Application.isEditor && Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            if (towerShop != null && towerShop.IsOverConsole(Mouse.current.position.ReadValue()))
                return;

            Ray aim = aimCamera.ViewportPointToRay(new Vector3(.5f, .5f));
            Vector3 point = Physics.Raycast(aim, out RaycastHit hit, 100f, hitLayers, QueryTriggerInteraction.Ignore)
                ? hit.point
                : aim.GetPoint(100f);
            Fire(muzzle.position, point - muzzle.position);
        }
    }

    public bool Fire(Vector3 origin, Vector3 direction)
    {
        if (Time.time < nextShot || direction.sqrMagnitude < .001f)
            return false;

        nextShot = Time.time + shotInterval;
        var shot = new GameObject("Pistol Bullet");
        shot.transform.position = origin;
        shot.AddComponent<PistolBullet>().Launch(direction, bulletSpeed, shotDamage, hitLayers, tracerMaterial);
        return true;
    }
}






