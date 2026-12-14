using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ArenaWeaponStand : MonoBehaviour
{
    private const int PistolPrice = 12;
    private const int RiflePrice = 35;

    [SerializeField] private ArenaWallet wallet;
    [SerializeField] private ArenaPistol pistol;
    [SerializeField] private Button purchaseButton;
    [SerializeField] private Text buttonLabel;
    [SerializeField] private Text balanceLabel;

    [SerializeField] private ArenaPistol rifle;
    [SerializeField] private Button rifleButton;
    [SerializeField] private Text rifleButtonLabel;

    private int lastBalance = -1;

    private void Awake()
    {
        purchaseButton.onClick.AddListener(() => Buy(pistol, PistolPrice));
        rifleButton.onClick.AddListener(() => Buy(rifle, RiflePrice));
    }

    private void Start() => Refresh();

    private void Update()
    {
        if (lastBalance != wallet.Balance)
            Refresh();

        var keyboard = Keyboard.current;
        if (keyboard?.digit1Key.wasPressedThisFrame == true)
            pistol.EquipDesktop();
        if (keyboard?.digit2Key.wasPressedThisFrame == true)
            rifle.EquipDesktop();
    }

    private void Buy(ArenaPistol weapon, int price)
    {
        if (!weapon.isActiveAndEnabled || weapon.IsOwned || !wallet.TrySpend(price))
            return;

        weapon.Acquire();
        Refresh();
    }

    private void Refresh()
    {
        lastBalance = wallet.Balance;
        balanceLabel.text = $"COINS  {lastBalance}";
        DrawOffer(pistol, purchaseButton, buttonLabel, PistolPrice);
        DrawOffer(rifle, rifleButton, rifleButtonLabel, RiflePrice);
    }

    private void DrawOffer(ArenaPistol weapon, Button button, Text label, int price)
    {
        button.interactable = !weapon.IsOwned && lastBalance >= price;
        label.text = weapon.IsOwned ? "PURCHASED" :
            lastBalance >= price ? $"BUY  {price} COINS" : $"NEED  {price} COINS";
    }
}
