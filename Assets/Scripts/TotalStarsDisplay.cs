using TMPro;
using UnityEngine;

public class TotalStarsDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private bool showMax = true; // "X / Max" yazsın mı?

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        if (!label) return;

        int totalLevels = LevelsDB.Count; // LevelsDB tetikler ve sayıyı verir
        int sum = 0;
        for (int i = 1; i <= totalLevels; i++)
            sum += SaveManager.GetStars(i);

        if (showMax) label.text = $"{sum} / {totalLevels * 3}";
        else         label.text = sum.ToString();
    }
}
