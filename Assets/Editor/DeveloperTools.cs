using UnityEditor;
using UnityEngine;

public static class DeveloperTools
{
    [MenuItem("Developer Tools/🧹 PlayerPrefs'i Sıfırla")]
    public static void ClearPlayerPrefs()
    {
        if (EditorUtility.DisplayDialog("PlayerPrefs Sıfırlama",
            "Tüm PlayerPrefs verilerini silmek istediğine emin misin?", "Evet, sil", "İptal"))
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("✅ PlayerPrefs başarıyla sıfırlandı.");
        }
        else
        {
            Debug.Log("❌ İşlem iptal edildi.");
        }
    }
}
