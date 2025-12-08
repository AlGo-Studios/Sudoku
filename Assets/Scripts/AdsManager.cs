using UnityEngine;
using GoogleMobileAds.Api;
using System;

public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance;

    /*[Header("Ad Unit IDs")]
    [SerializeField] private string bannerMainMenuId = "ca-app-pub-6357654918613424/4008892765";
    [SerializeField] private string bannerGameplayId = "ca-app-pub-6357654918613424/2695811095";
    [SerializeField] private string interstitialId = "ca-app-pub-6357654918613424/1371831578";
    [SerializeField] private string rewardedDailyCoinId = "ca-app-pub-6357654918613424/6384485104";
    [SerializeField] private string rewardedExtraStarId = "ca-app-pub-6357654918613424/7440871310";*/

    [Header("Ad Unit IDs - TEST")]
    [SerializeField] private string bannerMainMenuId = "ca-app-pub-3940256099942544/6300978111";
    [SerializeField] private string bannerGameplayId = "ca-app-pub-3940256099942544/6300978111";
    [SerializeField] private string interstitialId = "ca-app-pub-3940256099942544/1033173712";
    [SerializeField] private string rewardedDailyCoinId = "ca-app-pub-3940256099942544/5224354917";
    [SerializeField] private string rewardedExtraStarId = "ca-app-pub-3940256099942544/5224354917";

    private BannerView bannerView;
    private InterstitialAd interstitialAd;
    private RewardedAd rewardedDailyCoinAd;
    private RewardedAd rewardedExtraStarAd;

    // Interstitial için level sayacı
    private int levelCompleteCount = 0;
    private const int LEVELS_BETWEEN_ADS = 3;

    // Daily reward için
    private const string DAILY_REWARD_DATE_KEY = "DailyRewardDate";
    private const string DAILY_REWARD_COUNT_KEY = "DailyRewardCount";
    private const int MAX_DAILY_REWARDS = 3;

    // Callback'ler
    public Action OnDailyCoinRewardEarned;
    public Action OnExtraStarRewardEarned;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Google Mobile Ads SDK'yı başlat
        MobileAds.Initialize(initStatus =>
        {
            Debug.Log("AdMob SDK başlatıldı");
            LoadInterstitialAd();
            LoadRewardedAds();
        });
    }

    // ==================== BANNER ====================

    public void ShowBanner(bool isMainMenu)
    {
        if (IAPManager.Instance != null && IAPManager.Instance.AreAdsRemoved())
        return;
        
        // Önce varsa eskiyi kaldır
        HideBanner();

        string adUnitId = isMainMenu ? bannerMainMenuId : bannerGameplayId;

        bannerView = new BannerView(adUnitId, AdSize.Banner, AdPosition.Bottom);

        var adRequest = new AdRequest();
        bannerView.LoadAd(adRequest);

        Debug.Log("Banner gösteriliyor: " + (isMainMenu ? "MainMenu" : "Gameplay"));
    }

    public void HideBanner()
    {
        if (bannerView != null)
        {
            bannerView.Destroy();
            bannerView = null;
        }
    }

    // ==================== INTERSTITIAL ====================

    private void LoadInterstitialAd()
    {
        if (interstitialAd != null)
        {
            interstitialAd.Destroy();
            interstitialAd = null;
        }

        var adRequest = new AdRequest();

        InterstitialAd.Load(interstitialId, adRequest, (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogError("Interstitial yüklenemedi: " + error);
                return;
            }

            interstitialAd = ad;
            Debug.Log("Interstitial yüklendi");

            interstitialAd.OnAdFullScreenContentClosed += () =>
            {
                Debug.Log("Interstitial kapandı");
                LoadInterstitialAd(); // Yenisini yükle
            };
        });
    }

    // Level bitince çağır
    public void OnLevelComplete()
    {
        levelCompleteCount++;

        if (levelCompleteCount >= LEVELS_BETWEEN_ADS)
        {
            ShowInterstitial();
            levelCompleteCount = 0;
        }
    }

    private void ShowInterstitial()
    {
        if (interstitialAd != null && interstitialAd.CanShowAd())
        {
            interstitialAd.Show();
            Debug.Log("Interstitial gösterildi");
        }
        else
        {
            Debug.Log("Interstitial hazır değil");
            LoadInterstitialAd();
        }
    }

    // ==================== REWARDED - DAILY COIN ====================

    private void LoadRewardedAds()
    {
        LoadRewardedDailyCoin();
        LoadRewardedExtraStar();
    }

    private void LoadRewardedDailyCoin()
    {
        if (rewardedDailyCoinAd != null)
        {
            rewardedDailyCoinAd.Destroy();
            rewardedDailyCoinAd = null;
        }

        var adRequest = new AdRequest();

        RewardedAd.Load(rewardedDailyCoinId, adRequest, (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogError("Rewarded Daily yüklenemedi: " + error);
                return;
            }

            rewardedDailyCoinAd = ad;
            Debug.Log("Rewarded Daily yüklendi");

            rewardedDailyCoinAd.OnAdFullScreenContentClosed += () =>
            {
                LoadRewardedDailyCoin();
            };
        });
    }

    public bool CanShowDailyReward()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        string savedDate = PlayerPrefs.GetString(DAILY_REWARD_DATE_KEY, "");

        if (savedDate != today)
        {
            // Yeni gün, sayacı sıfırla
            PlayerPrefs.SetString(DAILY_REWARD_DATE_KEY, today);
            PlayerPrefs.SetInt(DAILY_REWARD_COUNT_KEY, 0);
            PlayerPrefs.Save();
        }

        int count = PlayerPrefs.GetInt(DAILY_REWARD_COUNT_KEY, 0);
        return count < MAX_DAILY_REWARDS;
    }

    public int GetRemainingDailyRewards()
    {
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        string savedDate = PlayerPrefs.GetString(DAILY_REWARD_DATE_KEY, "");

        if (savedDate != today)
        {
            return MAX_DAILY_REWARDS;
        }

        int count = PlayerPrefs.GetInt(DAILY_REWARD_COUNT_KEY, 0);
        return MAX_DAILY_REWARDS - count;
    }

    public void ShowRewardedDailyCoin()
    {
        if (!CanShowDailyReward())
        {
            Debug.Log("Günlük limit doldu");
            return;
        }

        if (rewardedDailyCoinAd != null && rewardedDailyCoinAd.CanShowAd())
        {
            rewardedDailyCoinAd.Show((Reward reward) =>
            {
                Debug.Log("Daily Coin ödülü kazanıldı: " + reward.Amount);

                // Sayacı artır
                int count = PlayerPrefs.GetInt(DAILY_REWARD_COUNT_KEY, 0);
                PlayerPrefs.SetInt(DAILY_REWARD_COUNT_KEY, count + 1);
                PlayerPrefs.Save();

                // Coin ekle
                SaveManager.AddCoins(100);

                OnDailyCoinRewardEarned?.Invoke();
            });
        }
        else
        {
            Debug.Log("Rewarded Daily hazır değil");
            LoadRewardedDailyCoin();
        }
    }

    // ==================== REWARDED - EXTRA STAR ====================

    private void LoadRewardedExtraStar()
    {
        if (rewardedExtraStarAd != null)
        {
            rewardedExtraStarAd.Destroy();
            rewardedExtraStarAd = null;
        }

        var adRequest = new AdRequest();

        RewardedAd.Load(rewardedExtraStarId, adRequest, (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogError("Rewarded ExtraStar yüklenemedi: " + error);
                return;
            }

            rewardedExtraStarAd = ad;
            Debug.Log("Rewarded ExtraStar yüklendi");

            rewardedExtraStarAd.OnAdFullScreenContentClosed += () =>
            {
                LoadRewardedExtraStar();
            };
        });
    }

    public void ShowRewardedExtraStar(Action onRewarded)
    {
        if (rewardedExtraStarAd != null && rewardedExtraStarAd.CanShowAd())
        {
            rewardedExtraStarAd.Show((Reward reward) =>
            {
                Debug.Log("Extra Star ödülü kazanıldı");
                onRewarded?.Invoke();
                OnExtraStarRewardEarned?.Invoke();
            });
        }
        else
        {
            Debug.Log("Rewarded ExtraStar hazır değil");
            LoadRewardedExtraStar();
        }
    }

    private void OnDestroy()
    {
        bannerView?.Destroy();
        interstitialAd?.Destroy();
        rewardedDailyCoinAd?.Destroy();
        rewardedExtraStarAd?.Destroy();
    }
}