using UnityEngine;
using GooglePlayGames;
using GooglePlayGames.BasicApi;

public class PlayGamesManager : MonoBehaviour
{
    public static PlayGamesManager Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            // Zaten var olan Instance'ı koru, yenisini yok et
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Play Games'i aktif et
        PlayGamesPlatform.Activate();

        // Otomatik giriş dene
        Invoke("SignIn", 2f);
    }

    public void SignIn()
    {
        PlayGamesPlatform.Instance.Authenticate((status) =>
        {
            Debug.Log("=== PLAY GAMES SONUÇ ===");
            Debug.Log("Status: " + status.ToString());

            if (status == SignInStatus.Success)
            {
                Debug.Log("Giriş Başarılı: " + PlayGamesPlatform.Instance.GetUserDisplayName());
            }
            else
            {
                Debug.Log("Otomatik giriş başarısız, manuel giriş deneniyor...");
                PlayGamesPlatform.Instance.ManuallyAuthenticate((manualStatus) =>
                {
                    if (manualStatus == SignInStatus.Success)
                    {
                        Debug.Log("Manuel Giriş Başarılı: " + PlayGamesPlatform.Instance.GetUserDisplayName());
                    }
                    else
                    {
                        Debug.Log("Manuel Giriş de Başarısız: " + manualStatus.ToString());
                    }
                });
            }
        });
    }

    // Settings'teki Play Games butonu için
    public void OnPlayGamesButtonClicked()
    {
        if (PlayGamesPlatform.Instance.IsAuthenticated())
        {
            // Zaten giriş yapılmış, kullanıcıya bilgi ver
            string userName = PlayGamesPlatform.Instance.GetUserDisplayName();
            Debug.Log("Giriş yapılmış: " + userName);

            // Manuel giriş ekranını aç (hesap değiştirmek için)
            PlayGamesPlatform.Instance.ManuallyAuthenticate((status) =>
            {
                if (status == SignInStatus.Success)
                {
                    Debug.Log("Hesap değiştirildi: " + PlayGamesPlatform.Instance.GetUserDisplayName());
                }
            });
        }
        else
        {
            // Giriş yapılmamış
            SignIn();
        }
    }

    // Başarılar ekranını aç
    public void ShowAchievements()
    {
        if (PlayGamesPlatform.Instance.IsAuthenticated())
        {
            PlayGamesPlatform.Instance.ShowAchievementsUI();
        }
        else
        {
            Debug.Log("Önce giriş yapmalısınız!");
            SignIn();
        }
    }

    // Liderlik tablosunu aç
    public void ShowLeaderboard()
    {
        if (PlayGamesPlatform.Instance.IsAuthenticated())
        {
            PlayGamesPlatform.Instance.ShowLeaderboardUI();
        }
        else
        {
            Debug.Log("Önce giriş yapmalısınız!");
            SignIn();
        }
    }

    // ===== LEADERBOARD =====
    private const string LEADERBOARD_TOTAL_STARS = "CgkI1t719NEYEAIQAA";

    // ===== ACHIEVEMENTS =====
    private const string ACH_FIRST_LEVEL = "CgkI1t719NEYEAIQAQ";
    private const string ACH_50_STARS = "CgkI1t719NEYEAIQAg";
    private const string ACH_200_STARS = "CgkI1t719NEYEAIQAw";

    // Toplam yıldızı leaderboard'a gönder
    public void SendTotalStarsToLeaderboard()
    {
        if (!PlayGamesPlatform.Instance.IsAuthenticated()) return;

        int totalStars = GetTotalStars();
        PlayGamesPlatform.Instance.ReportScore(totalStars, LEADERBOARD_TOTAL_STARS, (success) =>
        {
            Debug.Log(success ? "Skor gönderildi: " + totalStars : "Skor gönderilemedi");
        });
    }

    // Toplam yıldızı hesapla
    private int GetTotalStars()
    {
        int total = 0;
        int levelCount = LevelsDB.Count;
        for (int i = 1; i <= levelCount; i++)
        {
            total += SaveManager.GetStars(i);
        }
        return total;
    }

    // Başarı aç (genel)
    public void UnlockAchievement(string achievementId)
    {
        if (!PlayGamesPlatform.Instance.IsAuthenticated()) return;

        PlayGamesPlatform.Instance.ReportProgress(achievementId, 100.0f, (success) =>
        {
            Debug.Log(success ? "Başarı açıldı: " + achievementId : "Başarı açılamadı");
        });
    }

    // İlk bölüm başarısı
    public void CheckFirstLevelAchievement()
    {
        UnlockAchievement(ACH_FIRST_LEVEL);
    }

    // Yıldız başarılarını kontrol et
    public void CheckStarAchievements()
    {
        int totalStars = GetTotalStars();

        if (totalStars >= 50)
        {
            UnlockAchievement(ACH_50_STARS);
        }

        if (totalStars >= 200)
        {
            UnlockAchievement(ACH_200_STARS);
        }
    }
}