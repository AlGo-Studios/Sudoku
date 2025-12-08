using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Oyun içinde çıkan "2500 Jeton - İndirimli ₺150" popup'ı için controller
/// Bu scripti popup paneline ekle ve butonu bağla
/// </summary>
public class ExtraCoinPopUpController : MonoBehaviour
{
    [SerializeField] private Button btnBuyDiscountCoins;
    [SerializeField] private Button btnClose;
    [SerializeField] private GameObject popupPanel;

    private void Awake()
    {
        if (btnBuyDiscountCoins) 
            btnBuyDiscountCoins.onClick.AddListener(OnBuyDiscountCoinsClicked);
        
        if (btnClose) 
            btnClose.onClick.AddListener(ClosePopup);
    }

    private void OnBuyDiscountCoinsClicked()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.BuyCoins2500Discount();
        }
    }

    public void ShowPopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
        }
    }

    public void ClosePopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }
}
