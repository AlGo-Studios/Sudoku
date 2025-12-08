using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MarketController : MonoBehaviour
{
    [SerializeField] private MainMenuManager main;
    [SerializeField] private Button backButton;
    [SerializeField] private Button[] disabledForNow;

    [Header("Daily Reward")]
    [SerializeField] private Button btnDailyReward;

    [Header("IAP Buttons")]
    [SerializeField] private Button btnRemoveAds;
    [SerializeField] private Button btnCoins500;
    [SerializeField] private Button btnCoins1200;
    [SerializeField] private Button btnCoins2500;
    [SerializeField] private Button btnCoins5000;

    [Header("Price Texts (Optional)")]
    [SerializeField] private TMP_Text txtRemoveAdsPrice;
    [SerializeField] private TMP_Text txtCoins500Price;
    [SerializeField] private TMP_Text txtCoins1200Price;
    [SerializeField] private TMP_Text txtCoins2500Price;
    [SerializeField] private TMP_Text txtCoins5000Price;

    [Header("Remove Ads Visual")]
    [SerializeField] private GameObject removeAdsButtonObject; // Satın alındıysa gizlenecek

    private void Awake()
    {
        if (backButton) backButton.onClick.AddListener(() => main.BacktoMenu());
        if (btnDailyReward) btnDailyReward.onClick.AddListener(OnDailyRewardClicked);

        // IAP Butonları
        if (btnRemoveAds) btnRemoveAds.onClick.AddListener(OnRemoveAdsClicked);
        if (btnCoins500) btnCoins500.onClick.AddListener(OnCoins500Clicked);
        if (btnCoins1200) btnCoins1200.onClick.AddListener(OnCoins1200Clicked);
        if (btnCoins2500) btnCoins2500.onClick.AddListener(OnCoins2500Clicked);
        if (btnCoins5000) btnCoins5000.onClick.AddListener(OnCoins5000Clicked);
    }

    private void Start()
    {
        UpdateUI();
        
        // IAP başarılı olunca UI güncelle
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.OnPurchaseSuccessEvent += OnPurchaseSuccess;
        }
    }

    private void OnDestroy()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.OnPurchaseSuccessEvent -= OnPurchaseSuccess;
        }
    }

    private void UpdateUI()
    {
        // Reklamlar kaldırıldıysa butonu gizle veya deaktif et
        if (IAPManager.Instance != null && IAPManager.Instance.AreAdsRemoved())
        {
            if (removeAdsButtonObject != null)
            {
                removeAdsButtonObject.SetActive(false);
            }
            else if (btnRemoveAds != null)
            {
                btnRemoveAds.interactable = false;
            }
        }

        // Fiyatları güncelle (opsiyonel)
        UpdatePriceTexts();
    }

    private void UpdatePriceTexts()
    {
        if (IAPManager.Instance == null || !IAPManager.Instance.IsInitialized) return;

        if (txtRemoveAdsPrice != null)
            txtRemoveAdsPrice.text = IAPManager.Instance.GetLocalizedPrice(IAPManager.PRODUCT_REMOVE_ADS);
        
        if (txtCoins500Price != null)
            txtCoins500Price.text = IAPManager.Instance.GetLocalizedPrice(IAPManager.PRODUCT_COINS_500);
        
        if (txtCoins1200Price != null)
            txtCoins1200Price.text = IAPManager.Instance.GetLocalizedPrice(IAPManager.PRODUCT_COINS_1200);
        
        if (txtCoins2500Price != null)
            txtCoins2500Price.text = IAPManager.Instance.GetLocalizedPrice(IAPManager.PRODUCT_COINS_2500);
        
        if (txtCoins5000Price != null)
            txtCoins5000Price.text = IAPManager.Instance.GetLocalizedPrice(IAPManager.PRODUCT_COINS_5000);
    }

    // ==================== BUTON CLICK HANDLERS ====================

    private void OnDailyRewardClicked()
    {
        if (AdsManager.Instance == null) return;

        if (AdsManager.Instance.CanShowDailyReward())
        {
            AdsManager.Instance.ShowRewardedDailyCoin();
        }
        else
        {
            Debug.Log("Günlük limit doldu!");
            // İsteğe bağlı: Kullanıcıya mesaj göster
        }
    }

    private void OnRemoveAdsClicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyRemoveAds();
        }
        else
        {
            Debug.LogError("IAPManager bulunamadı!");
        }
    }

    private void OnCoins500Clicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins500();
        }
    }

    private void OnCoins1200Clicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins1200();
        }
    }

    private void OnCoins2500Clicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins2500();
        }
    }

    private void OnCoins5000Clicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins5000();
        }
    }

    // ==================== CALLBACKS ====================

    private void OnPurchaseSuccess(string productId)
    {
        Debug.Log($"Satın alma başarılı: {productId}");
        UpdateUI();
        
        // Coin göstergesini güncelle (eğer varsa)
        // CoinDisplay.Instance?.UpdateDisplay();
    }
}
