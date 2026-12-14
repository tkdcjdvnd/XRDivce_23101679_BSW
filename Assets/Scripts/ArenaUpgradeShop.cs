using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class ArenaUpgradeShop : MonoBehaviour
{
    [SerializeField] private ArenaWallet wallet;
    [SerializeField] private ArenaPistol pistol;
    [SerializeField] private ArenaPistol rifle;
    [SerializeField] private ShelterDefense shelter;
    [SerializeField] private ContinuousMoveProvider movement;
    [SerializeField] private Camera view;
    [SerializeField] private Canvas panel;
    [SerializeField] private Text balanceText;
    [SerializeField] private Button[] upgradeButtons;
    [SerializeField] private Text[] statLabels;
    [SerializeField] private Text[] priceLabels;
    [SerializeField] private Button closeButton;

    private static readonly string[] Names = { "Move speed", "Shelter HP", "Recovery per round", "M1911 damage", "HK416 damage" };
    private const float MaxMoveSpeed = 10f;
    private readonly int[] levels = new int[5];
    private InputAction toggleShop;
    private int pistolBaseDamage, rifleBaseDamage;
    private int displayedBalance = -1;
    private bool pistolOwned, rifleOwned;

    public bool IsOpen => panel != null && panel.gameObject.activeSelf;

    private void Awake()
    {
        pistolBaseDamage = pistol.ShotDamage;
        rifleBaseDamage = rifle.ShotDamage;
        toggleShop = new InputAction("Toggle Upgrade Shop", InputActionType.Button);
        toggleShop.AddBinding("<Keyboard>/u");
        toggleShop.AddBinding("<XRController>{LeftHand}/primaryButton");
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            int index = i;
            upgradeButtons[i].onClick.AddListener(() => Buy(index));
        }
        closeButton.onClick.AddListener(Close);
    }

    private void OnEnable() => toggleShop.Enable();
    private void OnDisable() => toggleShop.Disable();
    private void OnDestroy() => toggleShop.Dispose();

    private void Update()
    {
        if (toggleShop.WasPressedThisFrame())
        {
            if (IsOpen) Close();
            else Open();
        }

        if (IsOpen && (displayedBalance != wallet.Balance || pistolOwned != pistol.IsOwned || rifleOwned != rifle.IsOwned))
            Refresh();
    }

    private void Open()
    {
        Transform head = view.transform;
        panel.transform.SetPositionAndRotation(head.position + head.forward * 1.5f, head.rotation);
        Refresh();
        panel.gameObject.SetActive(true);
    }

    private void Close() => panel.gameObject.SetActive(false);

    private long Price(int index)
    {
        int level = levels[index];
        return index switch
        {
            0 => 15 + 5L * level,
            1 => 20 + 10L * level,
            2 => 15 + 10L * level,
            _ => (index == 3 ? 12L : 35L) << Mathf.Min(level, 31)
        };
    }

    private bool Owned(int index) => index < 3 || (index == 3 ? pistol.IsOwned : rifle.IsOwned);

    private void Buy(int index)
    {
        long price = Price(index);
        if ((index == 0 && movement.moveSpeed >= MaxMoveSpeed) || !Owned(index) || price > int.MaxValue || !wallet.TrySpend((int)price))
            return;
        levels[index]++;
        switch (index)
        {
            case 0: movement.moveSpeed = Mathf.Min(MaxMoveSpeed, movement.moveSpeed + .5f); break;
            case 1: shelter.IncreaseMaxHealth(20); break;
            case 2: shelter.IncreaseRoundRecovery(5); break;
            case 3: pistol.IncreaseDamage(pistolBaseDamage); break;
            case 4: rifle.IncreaseDamage(rifleBaseDamage); break;
        }
        Refresh();
    }

    private void Refresh()
    {
        displayedBalance = wallet.Balance;
        pistolOwned = pistol.IsOwned;
        rifleOwned = rifle.IsOwned;
        balanceText.text = $"COINS  {displayedBalance}";
        string[] values = { $"{movement.moveSpeed:0.0} m/s", $"{shelter.MaxHealth} HP", $"+{shelter.RoundRecovery} HP",
            $"{pistol.ShotDamage} damage", $"{rifle.ShotDamage} damage" };
        for (int index = 0; index < upgradeButtons.Length; index++)
        {
            long price = Price(index);
            bool maxed = (index == 0 && movement.moveSpeed >= MaxMoveSpeed) || price > int.MaxValue;
            statLabels[index].text = $"{Names[index]}    {values[index]}";
            priceLabels[index].text = !Owned(index) ? "BUY WEAPON" : maxed ? "MAX" : $"{price} COINS";
            upgradeButtons[index].interactable = !maxed && Owned(index) && displayedBalance >= price;
        }
    }
}
