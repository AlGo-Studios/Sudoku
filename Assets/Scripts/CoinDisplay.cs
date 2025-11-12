using TMPro;
using UnityEngine;

public class CoinDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string prefix = ""; // örn: "" ya da "x "

    private void OnEnable()
    {
        Refresh();
        SaveManager.OnCoinsChanged += HandleCoinsChanged;
    }

    private void OnDisable()
    {
        SaveManager.OnCoinsChanged -= HandleCoinsChanged;
    }

    private void HandleCoinsChanged(int value) => Refresh();

    public void Refresh()
    {
        if (!label) return;
        label.text = prefix + SaveManager.GetCoins().ToString();
    }
}
