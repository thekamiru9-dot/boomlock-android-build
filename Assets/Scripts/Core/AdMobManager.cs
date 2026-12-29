using System;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using System.Collections;
using System.Collections.Generic;
using GoogleMobileAds.Api;
#endif

/// <summary>
/// BoomLock Mobile için Google Mobile Ads (AdMob) geçiş reklamı (Interstitial) yöneticisi.
/// Her 3 kaybedişte 1 kez (BoomLock_AdLossCount) ve her 2 kazanışta 1 kez (BoomLock_AdWinCount)
/// geçiş reklamı tetikler; SDK projede kurulu değilse derleme hatası vermeden güvenli fallback ile çalışır.
/// </summary>
public class AdMobManager : MonoBehaviour
{
    public const string LossCountPrefsKey = "BoomLock_AdLossCount";
    public const string WinCountPrefsKey = "BoomLock_AdWinCount";
    public const string AdsRemovedPrefsKey = "BoomLock_AdsRemoved";

    private const string DefaultAndroidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
    private const string DefaultIosTestInterstitialId = "ca-app-pub-3940256099942544/4411468910";

#if GOOGLE_MOBILE_ADS
    private const float InitialRetryDelaySeconds = 4f;
    private const float MaxRetryDelaySeconds = 60f;
#endif

    [Header("AdMob Geçiş Reklamı Kimlikleri (Varsayılan: Google Resmi Test ID'leri)")]
    [SerializeField] private string androidInterstitialId = DefaultAndroidTestInterstitialId;
    [SerializeField] private string iosInterstitialId = DefaultIosTestInterstitialId;
    [SerializeField] private string[] testDeviceIds = Array.Empty<string>();

    [Header("Reklam Sıklık Kuralları")]
    [SerializeField, Min(1)] private int lossesUntilAd = 3;
    [SerializeField, Min(1)] private int winsUntilAd = 2;

    public static AdMobManager Instance { get; private set; }

    /// <summary>
    /// Geçiş reklamı sıklık eşiğine ulaşıp tetiklendiğinde ("loss" veya "win" nedeni ile) yayınlanır.
    /// </summary>
    public static event Action<string> OnInterstitialTriggered;

    /// <summary>
    /// Oyuncu Reklamları Kaldır paketini satın aldıysa true döner; reklam yüklenmez ve gösterilmez.
    /// </summary>
    public static bool IsAdsRemoved => PlayerPrefs.GetInt(AdsRemovedPrefsKey, 0) == 1;

    public static int CurrentLossCount => Mathf.Max(0, PlayerPrefs.GetInt(LossCountPrefsKey, 0));
    public static int CurrentWinCount => Mathf.Max(0, PlayerPrefs.GetInt(WinCountPrefsKey, 0));

    public string AndroidInterstitialId => androidInterstitialId;
    public string IosInterstitialId => iosInterstitialId;
    public string[] TestDeviceIds => testDeviceIds;

    public string ActiveAdUnitId
    {
        get
        {
#if UNITY_IOS
            return iosInterstitialId;
#else
            return androidInterstitialId;
#endif
        }
    }

    private bool isShowingAd;
    private bool pausedAudioForAd;
    private Action pendingOnClosed;

#if GOOGLE_MOBILE_ADS
    private bool previousAudioListenerPause;
    private InterstitialAd interstitialAd;
    private bool isSdkInitialized;
    private bool isSdkInitializing;
    private bool isLoadingAd;
    private int retryAttempt;
    private Coroutine retryCoroutine;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticsOnSubsystemRegistration()
    {
        Instance = null;
        OnInterstitialTriggered = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BootstrapBeforeSceneLoad()
    {
        EnsureInstance();
    }

    /// <summary>
    /// Sahneye dokunmadan kalıcı AdMobManager tekil örneğini bulur veya oluşturur.
    /// </summary>
    public static AdMobManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        AdMobManager existing = FindFirstObjectByType<AdMobManager>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject go = new GameObject("AdMobManager");
        Instance = go.AddComponent<AdMobManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    /// <summary>
    /// Reklamları Kaldır (IAP) durumunu günceller; aktifse yüklü reklamı anında temizler.
    /// </summary>
    public static void SetAdsRemoved(bool removed)
    {
        PlayerPrefs.SetInt(AdsRemovedPrefsKey, removed ? 1 : 0);
        PlayerPrefs.Save();

        if (removed && Instance != null)
        {
            Instance.DisposeLoadedAdAndRetries();
        }
    }

    /// <summary>
    /// Kayıp ve kazanma reklam sayaçlarını sıfırlar.
    /// </summary>
    public static void ResetAdCounters()
    {
        PlayerPrefs.SetInt(LossCountPrefsKey, 0);
        PlayerPrefs.SetInt(WinCountPrefsKey, 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Bir bölüm kaybını işler; her 3 kayıpta 1 kez geçiş reklamını tetikler.
    /// Reklam eşiğine ulaşıldıysa true, ulaşılmadıysa veya reklamlar kaldırıldıysa false döndürür.
    /// </summary>
    public static bool RecordLossAndTryShowAd(Action onClosed = null)
    {
        if (IsAdsRemoved)
        {
            onClosed?.Invoke();
            return false;
        }

        int threshold = Instance != null ? Mathf.Max(1, Instance.lossesUntilAd) : 3;
        int nextCount = CurrentLossCount + 1;
        if (nextCount < threshold)
        {
            PlayerPrefs.SetInt(LossCountPrefsKey, nextCount);
            PlayerPrefs.Save();
            onClosed?.Invoke();
            return false;
        }

        // Eşik doldu: reklam hazır olsa da olmasa da sayacı önce 0'la ki sıklık kuralı kaymasın
        PlayerPrefs.SetInt(LossCountPrefsKey, 0);
        PlayerPrefs.Save();

        TriggerInterstitial("loss", onClosed);
        return true;
    }

    /// <summary>
    /// Bir bölüm kazanımını işler; her 2 kazanımda 1 kez geçiş reklamını tetikler.
    /// Reklam eşiğine ulaşıldıysa true, ulaşılmadıysa veya reklamlar kaldırıldıysa false döndürür.
    /// </summary>
    public static bool RecordWinAndTryShowAd(Action onClosed = null)
    {
        if (IsAdsRemoved)
        {
            onClosed?.Invoke();
            return false;
        }

        int threshold = Instance != null ? Mathf.Max(1, Instance.winsUntilAd) : 2;
        int nextCount = CurrentWinCount + 1;
        if (nextCount < threshold)
        {
            PlayerPrefs.SetInt(WinCountPrefsKey, nextCount);
            PlayerPrefs.Save();
            onClosed?.Invoke();
            return false;
        }

        // Eşik doldu: reklam hazır olsa da olmasa da sayacı önce 0'la ki sıklık kuralı kaymasın
        PlayerPrefs.SetInt(WinCountPrefsKey, 0);
        PlayerPrefs.Save();

        TriggerInterstitial("win", onClosed);
        return true;
    }

    private static void TriggerInterstitial(string reason, Action onClosed)
    {
        OnInterstitialTriggered?.Invoke(reason);

        if (Application.isPlaying)
        {
            AdMobManager manager = EnsureInstance();
            manager.ShowInterstitialInternal(reason, onClosed);
        }
        else
        {
            onClosed?.Invoke();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeSdkIfNeeded();
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        DisposeLoadedAdAndRetries();
        RestoreAudioIfPausedForAd();
        InvokeAndClearPendingCallback();
        Instance = null;
    }

    private void InitializeSdkIfNeeded()
    {
        if (IsAdsRemoved)
        {
            return;
        }

#if GOOGLE_MOBILE_ADS
        if (isSdkInitialized || isSdkInitializing)
        {
            return;
        }

        isSdkInitializing = true;
        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        if (testDeviceIds != null && testDeviceIds.Length > 0)
        {
            RequestConfiguration config = new RequestConfiguration
            {
                TestDeviceIds = new List<string>(testDeviceIds)
            };
            MobileAds.SetRequestConfiguration(config);
        }

        MobileAds.Initialize(_ =>
        {
            if (this == null)
            {
                return;
            }

            isSdkInitializing = false;
            isSdkInitialized = true;
            if (!IsAdsRemoved)
            {
                PreloadInterstitial();
            }
        });
#endif
    }

    private void ShowInterstitialInternal(string reason, Action onClosed)
    {
        if (IsAdsRemoved || isShowingAd)
        {
            onClosed?.Invoke();
            return;
        }

#if GOOGLE_MOBILE_ADS
        if (interstitialAd != null && interstitialAd.CanShowAd())
        {
            isShowingAd = true;
            pendingOnClosed = onClosed;
            PauseAudioForAd();
            interstitialAd.Show();
            return;
        }

        // Reklam henüz hazır değilse oyun akışını bekletmeden devam ettir ve arka planda yenisini yükle
        if (!isSdkInitialized)
        {
            InitializeSdkIfNeeded();
        }
        else
        {
            PreloadInterstitial();
        }

        onClosed?.Invoke();
#else
        Debug.Log($"[AdMobManager] Geçiş reklamı tetiklendi (SDK kurulu değil) | neden={reason}, unitId={ActiveAdUnitId}");
        onClosed?.Invoke();
#endif
    }

#if GOOGLE_MOBILE_ADS
    private void PauseAudioForAd()
    {
        if (pausedAudioForAd)
        {
            return;
        }

        previousAudioListenerPause = AudioListener.pause;
        AudioListener.pause = true;
        pausedAudioForAd = true;
    }
#endif

    private void RestoreAudioIfPausedForAd()
    {
        if (!pausedAudioForAd)
        {
            return;
        }

#if GOOGLE_MOBILE_ADS
        AudioListener.pause = previousAudioListenerPause;
#endif
        pausedAudioForAd = false;
    }

    private void InvokeAndClearPendingCallback()
    {
        Action callback = pendingOnClosed;
        pendingOnClosed = null;
        callback?.Invoke();
    }

    private void DisposeLoadedAdAndRetries()
    {
#if GOOGLE_MOBILE_ADS
        if (retryCoroutine != null)
        {
            StopCoroutine(retryCoroutine);
            retryCoroutine = null;
        }

        if (interstitialAd != null)
        {
            interstitialAd.Destroy();
            interstitialAd = null;
        }

        isLoadingAd = false;
        isShowingAd = false;
#endif
    }

#if GOOGLE_MOBILE_ADS
    private void PreloadInterstitial()
    {
        if (IsAdsRemoved || !isSdkInitialized || isLoadingAd || interstitialAd != null)
        {
            return;
        }

        string adUnitId = ActiveAdUnitId;
        if (string.IsNullOrWhiteSpace(adUnitId))
        {
            return;
        }

        isLoadingAd = true;
        AdRequest request = new AdRequest();
        InterstitialAd.Load(adUnitId, request, (InterstitialAd loadedAd, LoadAdError loadError) =>
        {
            if (this == null)
            {
                loadedAd?.Destroy();
                return;
            }

            isLoadingAd = false;

            if (IsAdsRemoved)
            {
                loadedAd?.Destroy();
                return;
            }

            if (loadError != null || loadedAd == null)
            {
                ScheduleRetryPreload();
                return;
            }

            retryAttempt = 0;
            interstitialAd = loadedAd;
            RegisterInterstitialEvents(loadedAd);
        });
    }

    private void RegisterInterstitialEvents(InterstitialAd ad)
    {
        ad.OnAdFullScreenContentOpened += () =>
        {
            if (this == null)
            {
                return;
            }

            isShowingAd = true;
            PauseAudioForAd();
        };

        ad.OnAdFullScreenContentClosed += () =>
        {
            if (this == null)
            {
                return;
            }

            HandleAdFinished();
        };

        ad.OnAdFullScreenContentFailed += _ =>
        {
            if (this == null)
            {
                return;
            }

            HandleAdFinished();
        };
    }

    private void HandleAdFinished()
    {
        isShowingAd = false;
        RestoreAudioIfPausedForAd();

        if (interstitialAd != null)
        {
            interstitialAd.Destroy();
            interstitialAd = null;
        }

        InvokeAndClearPendingCallback();

        if (!IsAdsRemoved)
        {
            PreloadInterstitial();
        }
    }

    private void ScheduleRetryPreload()
    {
        if (IsAdsRemoved || retryCoroutine != null)
        {
            return;
        }

        float delay = Mathf.Min(MaxRetryDelaySeconds, InitialRetryDelaySeconds * Mathf.Pow(2f, retryAttempt));
        retryAttempt = Mathf.Min(retryAttempt + 1, 5);
        retryCoroutine = StartCoroutine(RetryPreloadRoutine(delay));
    }

    private IEnumerator RetryPreloadRoutine(float delaySeconds)
    {
        yield return new WaitForSecondsRealtime(delaySeconds);
        retryCoroutine = null;
        PreloadInterstitial();
    }
#endif
}
