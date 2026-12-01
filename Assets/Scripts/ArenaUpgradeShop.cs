using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class ArenaUpgradeShop : MonoBehaviour
{
    private const int MaximumLevel = 3;
    private const int SpeedBasePrice = 15;
    private const int DamageBasePrice = 20;
    private const int PricePerLevel = 5;
    private const float SpeedPerUpgrade = .5f;
    private const int DamagePerUpgrade = 10;

    [SerializeField] private ArenaWallet wallet;
    [SerializeField] private ArenaPistol pistol;
    [SerializeField] private ContinuousMoveProvider movement;
    [SerializeField] private Camera view;
    [SerializeField] private Canvas panel;
    [SerializeField] private Text balanceText;
    [SerializeField] private Text speedText;
    [SerializeField] private Text damageText;
    [SerializeField] private Text speedPriceText;
    [SerializeField] private Text damagePriceText;
    [SerializeField] private Button speedButton;
    [SerializeField] private Button damageButton;
    [SerializeField] private Button closeButton;

    private InputAction toggleShop;
    private int speedLevel;
    private int damageLevel;
    private int displayedBalance = -1;

    public bool IsOpen => panel != null && panel.gameObject.activeSelf;

    private void Awake()
    {
        toggleShop = new InputAction("Toggle Upgrade Shop", InputActionType.Button);
        toggleShop.AddBinding("<Keyboard>/u");
        toggleShop.AddBinding("<XRController>{LeftHand}/primaryButton");
        speedButton.onClick.AddListener(BuySpeed);
        damageButton.onClick.AddListener(BuyDamage);
        closeButton.onClick.AddListener(Close);
    }

    private void OnEnable() => toggleShop.Enable();

    private void OnDisable() => toggleShop.Disable();

    private void OnDestroy() => toggleShop.Dispose();

    private void Update()
    {
        if (toggleShop.WasPressedThisFrame())
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        if (IsOpen && displayedBalance != wallet.Balance)
            Refresh();
    }

    private void Open()
    {
        Transform head = view.transform;
        panel.transform.SetPositionAndRotation(head.position + head.forward * 1.5f, head.rotation);
        Refresh();
        panel.gameObject.SetActive(true);
    }

    private void Close()
    {
        panel.gameObject.SetActive(false);
    }

    private void BuySpeed()
    {
        if (speedLevel >= MaximumLevel || !wallet.TrySpend(Price(SpeedBasePrice, speedLevel)))
            return;

        speedLevel++;
        movement.moveSpeed += SpeedPerUpgrade;
        Refresh();
    }

    private void BuyDamage()
    {
        if (damageLevel >= MaximumLevel || !wallet.TrySpend(Price(DamageBasePrice, damageLevel)))
            return;

        damageLevel++;
        pistol.IncreaseDamage(DamagePerUpgrade);
        Refresh();
    }

    private void Refresh()
    {
        displayedBalance = wallet.Balance;
        balanceText.text = $"COINS  {displayedBalance}";
        speedText.text = $"Lv. {speedLevel}/{MaximumLevel}    {movement.moveSpeed:0.0} m/s";
        damageText.text = $"Lv. {damageLevel}/{MaximumLevel}    {pistol.ShotDamage} damage";
        ShowPrice(speedButton, speedPriceText, speedLevel, SpeedBasePrice);
        ShowPrice(damageButton, damagePriceText, damageLevel, DamageBasePrice);
    }

    private void ShowPrice(Button button, Text label, int level, int basePrice)
    {
        int price = Price(basePrice, level);
        button.interactable = level < MaximumLevel && displayedBalance >= price;
        label.text = level >= MaximumLevel ? "MAX" : $"{price} COINS";
    }

    private static int Price(int basePrice, int level) => basePrice + PricePerLevel * level;
}


