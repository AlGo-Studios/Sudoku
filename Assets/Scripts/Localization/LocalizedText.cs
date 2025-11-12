using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;
    [SerializeField] private bool uppercase = false;

    TMP_Text label;

    void OnEnable()
    {
        label = GetComponent<TMP_Text>();
        LocalizationManager.OnLanguageChanged += Refresh;
        Refresh();
    }

    void OnDisable() => LocalizationManager.OnLanguageChanged -= Refresh;

    void Refresh()
    {
        var lm = LocalizationManager.Instance; if (!lm || !label) return;
        string val = lm.GetText(key, label.text);
        label.text = uppercase ? val.ToUpper() : val;
    }
}
