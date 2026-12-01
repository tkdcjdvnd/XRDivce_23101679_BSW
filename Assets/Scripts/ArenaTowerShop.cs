using UnityEngine;
using UnityEngine.UI;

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

    private sealed class Placement
    {
        public readonly GameObject Tower;
        public readonly GameObject Preview;
        public readonly int TypeIndex;
        public readonly int Paid;
        public int Refund => Paid / 2 + Paid % 2;

        public Placement(GameObject tower, GameObject preview, int typeIndex, int paid)
        {
            Tower = tower;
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
        sellButton.onClick.AddListener(Sell);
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

    private void Update()
    {
        if (displayedCoins != wallet.Balance)
            Refresh();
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

        Transform marker = miniature.Find(pad.name);
        var preview = Instantiate(towerModels[selectedTower], marker.position + Vector3.up * .018f, rotation, miniature);
        preview.name = tower.name;
        preview.transform.localScale *= 1.4f / 24f;

        occupied[slot] = new Placement(tower, preview, selectedTower, price);
        inspectedSlot = -1;
        Refresh();
    }

    private void Sell()
    {
        if (inspectedSlot < 0 || occupied[inspectedSlot] == null)
            return;

        var placement = occupied[inspectedSlot];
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

        if (inspected != null)
            status.text = $"{towerSlots[inspectedSlot].name}  |  T{inspected.TypeIndex + 1:00}  |  Refund {inspected.Refund} coins";
        else if (selectedTower < 0)
            status.text = "Select a tower to buy, or an occupied slot to sell.";
        else
            status.text = canPay ? "Select an empty slot to place the tower." : "Not enough coins for this tower.";
    }
}
