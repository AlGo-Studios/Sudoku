using UnityEngine;
using UnityEngine.UI;

public class MarketController : MonoBehaviour
{
    [SerializeField] private MainMenuManager main;   // menüye dönmek için
    [SerializeField] private Button backButton;

    // Şimdilik kapalı tutmak istediğin butonlar (Buy Coins, Remove Ads vs.)
    [SerializeField] private Button[] disabledForNow;

    private void Awake()
    {
        if (backButton) backButton.onClick.AddListener(() => main.BacktoMenu()); 
        // Eğer sende yöntem BackToMenu() ise yukarıyı ona göre değiştir.

        if (disabledForNow != null)
            foreach (var b in disabledForNow)
                if (b) b.interactable = false;
    }
}
