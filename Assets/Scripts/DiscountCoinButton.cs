using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ExtraStarPanel'deki "2500 Jeton - 150₺" butonuna ekle
/// Satın alma başarılı olunca ExtraStarPanel'e döner
/// </summary>
public class DiscountCoinButton : MonoBehaviour
{
    private void Start()
    {
        var btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(OnButtonClicked);
        }

        // Satın alma başarılı olunca çağrılacak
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

    private void OnButtonClicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins2500Discount();
        }
        else
        {
            Debug.LogError("IAPManager bulunamadı!");
        }
    }

    private void OnPurchaseSuccess(string productId)
    {
        // İndirimli coin satın alındıysa
        if (productId == IAPManager.PRODUCT_COINS_2500_DISCOUNT)
        {
            // ExtraStarPanel'e dön
            if (PanelController.Instance != null)
            {
                PanelController.Instance.OpenExtraStar();
            }
        }
    }
}