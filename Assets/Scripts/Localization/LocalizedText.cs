using TMPro;
using UnityEngine;
using System.Text;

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
        var lm = LocalizationManager.Instance;
        if (!lm || !label) return;

        string val = lm.GetText(key, label.text);

        if (uppercase)
        {
            // Türkçe ise özel büyük harf
            if (lm.CurrentCode == "tr")
                val = ToUpperTurkish(val);
            else
                val = val.ToUpperInvariant();
        }

        label.text = val;
    }

    public void SetKey(string newKey, bool refreshNow = true)
    {
        key = newKey;
        if (refreshNow) Refresh();
    }

    private string ToUpperTurkish(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            switch (c)
            {
                case 'i': sb.Append('İ'); break;  // noktalı i -> büyük noktalı İ
                case 'ı': sb.Append('I'); break;  // noktasız ı -> büyük I
                default: sb.Append(char.ToUpperInvariant(c)); break;
            }
        }
        return sb.ToString();
    }
}
