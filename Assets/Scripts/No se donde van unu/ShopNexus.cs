using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopNexus : MonoBehaviour
{
    [Header("Item")]
    public ItemDefinitionSO ItemToSell;
    public int Cost;

    [Header("UI")]
    public TMP_Text StatusText;
    public Button BuyButton;

    [Header("Unlock System")]
    [SerializeField] private int UnlockAtLevel = 2;
    [SerializeField] private GameObject ShopEntry;

    [SerializeField] SoundData _ClickSound;

    private void Start()
    {
        BuyButton.onClick.AddListener(OnBuyClicked);
        CheckUnlock();
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (BuyButton != null)
        {
            BuyButton.onClick.RemoveListener(OnBuyClicked);
        }
    }

    private void OnEnable()
    {
        BloodEchoesManager.OnBloodEchoesChanged += OnCurrencyChanged;
    }

    private void OnDisable()
    {
        BloodEchoesManager.OnBloodEchoesChanged -= OnCurrencyChanged;
    }

    private void OnCurrencyChanged(float newTotal, float changeAmount)
    {
        UpdateUI();
    }

    public void OnBuyClicked()
    {
        if (ItemToSell == null)
        {
            Debug.LogError("ShopNexus: no hay ningún ItemDefinitionSO asignado");
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("ShopNexus: no hay gamemanager");
            return;
        }

        if (GameManager.Instance.currentLevel < UnlockAtLevel)
        {
            Debug.Log("mejora bloqueada");
            return;
        }

        // chequeo si puedo pagar
        if (!BloodEchoesManager.CanPurchase(Cost))
        {
            Debug.Log("No tenes Ecos de Sangre suficientes.");
            UpdateUI();
            return;
        }

        // guardo el item para cargarlo cuando empieza proc gen
        GameManager.Instance.AddItemToSavedInventory(ItemToSell);

        SoundManager.Instance.CreateSound()
            .WithSoundData(_ClickSound)
            .WithPosition(transform.position)
            .play();

        UpdateUI();

        Debug.Log($"Compraste {ItemToSell.ItemName} por {Cost} Ecos de Sangre.");
    }

    public void UpdateUI()
    {
        if (ItemToSell == null || StatusText == null || BuyButton == null)
            return;

        float currentCurrency = BloodEchoesManager.BloodEchoes;

        StatusText.text =
            $"Costo: {Cost} Blood Echoes. Tienes: {currentCurrency:F0}";

        BuyButton.interactable = currentCurrency >= Cost;
    }

    private void CheckUnlock()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("no hay gm");
            return;
        }

        bool unlocked = GameManager.Instance.currentLevel >= UnlockAtLevel;

        if (ShopEntry != null)
        {
            ShopEntry.SetActive(unlocked);
        }
    }
}
