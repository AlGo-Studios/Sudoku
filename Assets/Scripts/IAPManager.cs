using System;
using UnityEngine;
using UnityEngine.Purchasing;

public class IAPManager : MonoBehaviour, IStoreListener
{
    public static IAPManager Instance { get; private set; }

    // Ürün ID'leri - Play Console'daki ile aynı olmalı
    public const string PRODUCT_REMOVE_ADS = "ads_remove";
    public const string PRODUCT_COINS_500 = "coins_500";
    public const string PRODUCT_COINS_1200 = "coins_1200";
    public const string PRODUCT_COINS_2500 = "coins_2500";
    public const string PRODUCT_COINS_5000 = "coins_5000";
    public const string PRODUCT_COINS_2500_DISCOUNT = "coins_2500_discount";

    // Coin miktarları
    private const int COINS_500_AMOUNT = 500;
    private const int COINS_1200_AMOUNT = 1200;
    private const int COINS_2500_AMOUNT = 2500;
    private const int COINS_5000_AMOUNT = 5000;

    // Reklam kaldırma için PlayerPrefs key
    private const string ADS_REMOVED_KEY = "AdsRemoved";

    private IStoreController storeController;

    // Satın alma callback'leri
    public event Action<string> OnPurchaseSuccessEvent;
    public event Action<string, string> OnPurchaseFailedEvent;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializePurchasing();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public bool IsInitialized => storeController != null;

    private void InitializePurchasing()
    {
        if (IsInitialized) return;

        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

        // Ürünleri ekle
        // Non-Consumable (bir kez satın alınır)
        builder.AddProduct(PRODUCT_REMOVE_ADS, ProductType.NonConsumable);

        // Consumable (tekrar tekrar satın alınabilir)
        builder.AddProduct(PRODUCT_COINS_500, ProductType.Consumable);
        builder.AddProduct(PRODUCT_COINS_1200, ProductType.Consumable);
        builder.AddProduct(PRODUCT_COINS_2500, ProductType.Consumable);
        builder.AddProduct(PRODUCT_COINS_5000, ProductType.Consumable);
        builder.AddProduct(PRODUCT_COINS_2500_DISCOUNT, ProductType.Consumable);

        UnityPurchasing.Initialize(this, builder);
    }

    // ==================== SATIN ALMA FONKSİYONLARI ====================

    public void BuyRemoveAds()
    {
        BuyProduct(PRODUCT_REMOVE_ADS);
    }

    public void BuyCoins500()
    {
        BuyProduct(PRODUCT_COINS_500);
    }

    public void BuyCoins1200()
    {
        BuyProduct(PRODUCT_COINS_1200);
    }

    public void BuyCoins2500()
    {
        BuyProduct(PRODUCT_COINS_2500);
    }

    public void BuyCoins5000()
    {
        BuyProduct(PRODUCT_COINS_5000);
    }

    public void BuyCoins2500Discount()
    {
        BuyProduct(PRODUCT_COINS_2500_DISCOUNT);
    }

    private void BuyProduct(string productId)
    {
        if (!IsInitialized)
        {
            Debug.LogError("IAPManager: Henüz başlatılmadı!");
            OnPurchaseFailedEvent?.Invoke(productId, "Store not initialized");
            return;
        }

        Product product = storeController.products.WithID(productId);

        if (product != null && product.availableToPurchase)
        {
            Debug.Log($"Satın alma başlatılıyor: {productId}");
            storeController.InitiatePurchase(product);
        }
        else
        {
            Debug.LogError($"Ürün bulunamadı veya satın alınamaz: {productId}");
            OnPurchaseFailedEvent?.Invoke(productId, "Product not available");
        }
    }

    // ==================== FİYAT BİLGİSİ ====================

    public string GetLocalizedPrice(string productId)
    {
        if (!IsInitialized) return "";

        Product product = storeController.products.WithID(productId);
        if (product != null)
        {
            return product.metadata.localizedPriceString;
        }
        return "";
    }

    // ==================== REKLAM DURUMU ====================

    public bool AreAdsRemoved()
    {
        return PlayerPrefs.GetInt(ADS_REMOVED_KEY, 0) == 1;
    }

    private void SetAdsRemoved()
    {
        PlayerPrefs.SetInt(ADS_REMOVED_KEY, 1);
        PlayerPrefs.Save();

        // AdsManager'a bildir
        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.HideBanner();
        }
    }

    // ==================== IStoreListener IMPLEMENTATION ====================

    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        Debug.Log("IAP başarıyla başlatıldı!");
        storeController = controller;

        // Daha önce satın alınan non-consumable ürünleri kontrol et
        CheckPreviousPurchases();
    }

    private void CheckPreviousPurchases()
    {
        // Remove Ads satın alınmış mı kontrol et
        Product removeAds = storeController.products.WithID(PRODUCT_REMOVE_ADS);
        if (removeAds != null && removeAds.hasReceipt)
        {
            SetAdsRemoved();
            Debug.Log("Önceki 'Reklamları Kaldır' satın alımı bulundu.");
        }
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        Debug.LogError($"IAP başlatma hatası: {error}");
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        Debug.LogError($"IAP başlatma hatası: {error} - {message}");
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        string productId = args.purchasedProduct.definition.id;
        Debug.Log($"Satın alma başarılı: {productId}");

        // Ürüne göre işlem yap
        if (productId == PRODUCT_REMOVE_ADS)
        {
            SetAdsRemoved();
            Debug.Log("Reklamlar kaldırıldı!");
        }
        else if (productId == PRODUCT_COINS_500)
        {
            SaveManager.AddCoins(COINS_500_AMOUNT);
            Debug.Log($"{COINS_500_AMOUNT} coin eklendi!");
        }
        else if (productId == PRODUCT_COINS_1200)
        {
            SaveManager.AddCoins(COINS_1200_AMOUNT);
            Debug.Log($"{COINS_1200_AMOUNT} coin eklendi!");
        }
        else if (productId == PRODUCT_COINS_2500)
        {
            SaveManager.AddCoins(COINS_2500_AMOUNT);
            Debug.Log($"{COINS_2500_AMOUNT} coin eklendi!");
        }
        else if (productId == PRODUCT_COINS_5000)
        {
            SaveManager.AddCoins(COINS_5000_AMOUNT);
            Debug.Log($"{COINS_5000_AMOUNT} coin eklendi!");
        }
        else if (productId == PRODUCT_COINS_2500_DISCOUNT)
        {
            SaveManager.AddCoins(COINS_2500_AMOUNT);
            Debug.Log($"{COINS_2500_AMOUNT} coin (indirimli) eklendi!");
        }
        else
        {
            Debug.LogWarning($"Bilinmeyen ürün: {productId}");
        }

        OnPurchaseSuccessEvent?.Invoke(productId);
        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        Debug.LogError($"Satın alma başarısız: {product.definition.id} - {failureReason}");
        OnPurchaseFailedEvent?.Invoke(product.definition.id, failureReason.ToString());
    }
}