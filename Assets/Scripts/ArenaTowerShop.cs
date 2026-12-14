using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DefaultExecutionOrder(-40)]
[DisallowMultipleComponent]
public sealed class ArenaTowerShop : MonoBehaviour
{
    [SerializeField] private ArenaWallet wallet;
    [SerializeField] private Camera view;
    [SerializeField] private Transform miniature;
    [SerializeField] private RectTransform console;
    [SerializeField] private Text status;
    [SerializeField] private Text balance;
    [SerializeField] private Button sellButton;
    [SerializeField] private Text sellLabel;
    [SerializeField] private Button[] towerButtons;
    [SerializeField] private Text[] towerLabels;
    [SerializeField] private Button[] slotButtons;
    [SerializeField] private Text[] slotLabels;
    [SerializeField] private Transform[] towerSlots;
    [SerializeField] private GameObject[] towerModels;
    [SerializeField] private Material shotMaterial;

    [SerializeField] private Button[] upgradeButtons;
    [SerializeField] private Text[] upgradeLabels;
    [SerializeField] private Text upgradeHeader;

    [SerializeField] private Canvas towerUpgradeCanvas;
    [SerializeField] private Button closeUpgradeButton;
    private ArenaUpgradeShop playerUpgrades;
    private int upgradeSlot = -1;
    private int openedFrame = -1;
    public bool IsTowerUpgradeOpen => openedFrame == Time.frameCount || (towerUpgradeCanvas != null && towerUpgradeCanvas.gameObject.activeSelf);

    private sealed class Placement
    {
        public readonly GameObject Tower;
        public readonly GameObject Preview;
        public readonly int TypeIndex;
        public readonly int Paid;
        public readonly ArenaTower Combat;
        public int Refund
        {
            get
            {
                long spent = Paid + Combat.UpgradeSpend;
                return (int)System.Math.Min(int.MaxValue, spent / 2 + spent % 2);
            }
        }

        public Placement(GameObject tower, GameObject preview, int typeIndex, int paid)
        {
            Tower = tower;
            Combat = tower.GetComponent<ArenaTower>();
            Preview = preview;
            TypeIndex = typeIndex;
            Paid = paid;
        }
    }

    private Placement[] occupied;
    private int selectedTower = -1;
    private int inspectedSlot = -1;
    private int displayedCoins = -1;

    private void Awake()
    {
        occupied = new Placement[towerSlots.Length];
        playerUpgrades = GetComponent<ArenaUpgradeShop>();
        closeUpgradeButton.onClick.AddListener(CloseTowerUpgrades);
        sellButton.onClick.AddListener(Sell);
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            int index = i;
            upgradeButtons[i].onClick.AddListener(() => Upgrade(index));
        }
        for (int index = 0; index < towerButtons.Length; index++)
        {
            int tower = index;
            towerButtons[tower].onClick.AddListener(() => SelectTower(tower));
        }

        for (int index = 0; index < slotButtons.Length; index++)
        {
            int slot = index;
            slotButtons[slot].onClick.AddListener(() => SelectSlot(slot));
        }
    }

    private void Start() => Refresh();

    private void OnDisable()
    {
        if (towerUpgradeCanvas != null)
            CloseTowerUpgrades();
    }

    private void Update()
    {
        if (displayedCoins != wallet.Balance)
            Refresh();
        if (IsTowerUpgradeOpen && playerUpgrades != null && playerUpgrades.IsOpen)
            CloseTowerUpgrades();
        if (IsTowerUpgradeOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            CloseTowerUpgrades();
        if (Application.isEditor && !UnityEngine.XR.XRSettings.isDeviceActive &&
            Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            Vector2 point = Mouse.current.position.ReadValue();
            if (!IsTowerUpgradeOpen && !IsOverConsole(point) && UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() != true)
            {
                var ray = view.ScreenPointToRay(point);
                if (Physics.Raycast(ray, out RaycastHit hit, 35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                {
                    var tower = hit.collider.GetComponentInParent<ArenaTower>();
                    if (tower != null)
                    {
                        int slot = System.Array.FindIndex(occupied, entry => entry?.Combat == tower);
                        OpenTowerUpgrades(slot);
                    }
                }
            }
        }
    }

    public bool IsOverConsole(Vector2 screenPoint)
    {
        var ray = view.ScreenPointToRay(screenPoint);
        return BlocksShot(ray);
    }

    public bool BlocksShot(Ray ray)
    {
        if (!console.gameObject.activeInHierarchy || Vector3.Dot(ray.direction, console.forward) <= 0)
            return false;

        var surface = new Plane(console.forward, console.position);
        if (!surface.Raycast(ray, out float distance))
            return false;

        Vector3 point = console.InverseTransformPoint(ray.GetPoint(distance));
        return console.rect.Contains(new Vector2(point.x, point.y));
    }

    private void SelectTower(int index)
    {
        selectedTower = index;
        inspectedSlot = -1;
        Refresh();
    }

    private void SelectSlot(int slot)
    {
        if (occupied[slot] != null)
        {
            inspectedSlot = slot;
            Refresh();
            return;
        }

        if (selectedTower < 0)
            return;

        var kind = (ArenaTowerType)selectedTower;
        int price = ArenaTowerCatalog.Get(kind).Price;
        if (!wallet.TrySpend(price))
            return;

        Transform pad = towerSlots[slot];
        Vector3 outward = pad.position - miniature.position;
        outward.y = 0;
        Quaternion rotation = Quaternion.LookRotation(outward);
        Bounds padBounds = pad.GetComponent<Renderer>().bounds;
        Vector3 position = new Vector3(pad.position.x, padBounds.max.y, pad.position.z);
        var tower = Instantiate(towerModels[selectedTower], position, rotation);
        tower.name = $"T{selectedTower + 1:00} - {pad.name}";
        tower.AddComponent<ArenaTower>().Initialize(kind, shotMaterial);
        var renderers = tower.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        var selection = new GameObject("Tower Selection");
        selection.transform.SetParent(tower.transform, false);
        selection.transform.position = bounds.center;
        selection.transform.rotation = Quaternion.identity;
        var hitbox = selection.AddComponent<BoxCollider>();
        hitbox.size = bounds.size + Vector3.one * .1f;

        var interactable = selection.AddComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(_ => OpenTowerUpgrades(slot));

        Transform marker = miniature.Find(pad.name);
        var preview = Instantiate(towerModels[selectedTower], marker.position + Vector3.up * .018f, rotation, miniature);
        preview.name = tower.name;
        preview.transform.localScale *= 1.4f / 24f;

        occupied[slot] = new Placement(tower, preview, selectedTower, price);
        inspectedSlot = -1;
        Refresh();
    }

    private void OpenTowerUpgrades(int slot)
    {
        if (slot < 0 || occupied[slot] == null || Time.timeScale <= 0 ||
            (playerUpgrades != null && playerUpgrades.IsOpen))
            return;

        inspectedSlot = slot;
        upgradeSlot = slot;
        openedFrame = Time.frameCount;
        Transform head = view.transform;
        towerUpgradeCanvas.transform.SetPositionAndRotation(head.position + head.forward * 1.5f, head.rotation);
        towerUpgradeCanvas.gameObject.SetActive(true);
        Refresh();
    }

    private void CloseTowerUpgrades()
    {
        upgradeSlot = -1;
        openedFrame = Time.frameCount;
        towerUpgradeCanvas.gameObject.SetActive(false);
    }

    private void Upgrade(int index)
    {
        if (upgradeSlot >= 0 && occupied[upgradeSlot]?.Combat.TryUpgrade(index, wallet) == true)
            Refresh();
    }

    private void Sell()
    {
        if (inspectedSlot < 0 || occupied[inspectedSlot] == null)
            return;

        var placement = occupied[inspectedSlot];
        if (upgradeSlot == inspectedSlot)
            CloseTowerUpgrades();
        occupied[inspectedSlot] = null;
        inspectedSlot = -1;
        placement.Tower.SetActive(false);
        placement.Preview.SetActive(false);
        Destroy(placement.Tower);
        Destroy(placement.Preview);
        wallet.Credit(placement.Refund);
        Refresh();
        status.text = $"Sold T{placement.TypeIndex + 1:00} for {placement.Refund} coins.";
    }

    private void Refresh()
    {
        displayedCoins = wallet.Balance;
        balance.text = $"COINS  {displayedCoins}";
        for (int index = 0; index < towerButtons.Length; index++)
        {
            var entry = ArenaTowerCatalog.Get((ArenaTowerType)index);
            towerLabels[index].text = $"{(index == selectedTower ? ">" : " ")} T{index + 1:00}  {entry.Name}   {entry.Price}";
        }

        bool canPay = selectedTower >= 0 && displayedCoins >= ArenaTowerCatalog.Get((ArenaTowerType)selectedTower).Price;
        for (int index = 0; index < slotButtons.Length; index++)
        {
            var placement = occupied[index];
            slotButtons[index].interactable = placement != null || canPay;
            slotLabels[index].text = placement == null
                ? towerSlots[index].name
                : $"{towerSlots[index].name}\nT{placement.TypeIndex + 1:00}";
        }

        Placement inspected = inspectedSlot < 0 ? null : occupied[inspectedSlot];
        sellButton.interactable = inspected != null;
        sellLabel.text = inspected == null ? "SELL" : $"SELL  +{inspected.Refund}";

        Placement upgrading = upgradeSlot < 0 ? null : occupied[upgradeSlot];
        upgradeHeader.text = upgrading == null ? "Select an installed tower to upgrade" : $"T{upgrading.TypeIndex + 1:00}  {towerSlots[upgradeSlot].name}  UPGRADES";
        for (int index = 0; index < upgradeButtons.Length; index++)
        {
            bool visible = upgrading != null && index < upgrading.Combat.Options.Length;
            upgradeButtons[index].gameObject.SetActive(visible);
            if (!visible)
                continue;
            var option = upgrading.Combat.Options[index];
            int level = upgrading.Combat.Level(index);
            long price = option.Price(level);
            bool capped = level >= option.Limit;
            upgradeButtons[index].interactable = !capped && price <= displayedCoins;
            string cost = capped ? "MAX" : $"{price} coins";
            upgradeLabels[index].text = $"{option.Kind}  {upgrading.Combat.Value(option.Kind)}   {cost}";
        }

        if (inspected != null)
            status.text = $"{towerSlots[inspectedSlot].name}  |  T{inspected.TypeIndex + 1:00}  |  Refund {inspected.Refund} coins";
        else if (selectedTower < 0)
            status.text = "Select a tower to buy, or an occupied slot to sell.";
        else
            status.text = canPay ? "Select an empty slot to place the tower." : "Not enough coins for this tower.";
    }
}
