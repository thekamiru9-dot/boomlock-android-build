using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Block Blast tarzı kısa, keskin ve rahatsız etmeyen yerel dokunsal geri bildirim (haptic) yöneticisi.
/// Sahne nesnesi gerektirmez; iOS'ta Taptic Engine, Android'de VibrationEffect (API 26–35) ve
/// API 25 geriye dönük titreşim desteği sunar.
/// </summary>
public static class HapticsManager
{
    private const string HapticsEnabledPrefsKey = "BoomLock_HapticsEnabled";

    private const float SelectionCooldown = 0.038f;
    private const float LightCooldown = 0.045f;
    private const float MediumCooldown = 0.065f;
    private const float SuccessCooldown = 0.080f;
    private const float WarningCooldown = 0.120f;
    private const float ErrorCooldown = 0.160f;

    // İlk dokunuşun uygulama başında soğuma süresine takılmaması için negatif başlangıç değeri kullanılır.
    private static float lastSelectionTime = -1f;
    private static float lastLightTime = -1f;
    private static float lastMediumTime = -1f;
    private static float lastSuccessTime = -1f;
    private static float lastWarningTime = -1f;
    private static float lastErrorTime = -1f;

#if UNITY_IOS && !UNITY_EDITOR
    private const int ImpactStyleLight = 0;
    private const int ImpactStyleMedium = 1;

    private const int NotificationTypeSuccess = 0;
    private const int NotificationTypeWarning = 1;
    private const int NotificationTypeError = 2;

    [DllImport("__Internal")]
    private static extern void BoomLock_HapticsPrepare();

    [DllImport("__Internal")]
    private static extern void BoomLock_HapticsSelection();

    [DllImport("__Internal")]
    private static extern void BoomLock_HapticsImpact(int style);

    [DllImport("__Internal")]
    private static extern void BoomLock_HapticsNotification(int type);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
    // Unity Android derlemesinin AndroidManifest.xml içine VIBRATE iznini otomatik eklemesini sağlar.
    private static readonly bool KeepVibratePermission = false;

    private const long SelectionFallbackMs = 10L;
    private const long LightFallbackMs = 14L;
    private const long MediumFallbackMs = 22L;
    private const long SuccessFallbackMs = 24L;
    private const long WarningFallbackMs = 28L;
    private const long ErrorFallbackMs = 38L;

    // Sıcak çağrılarda boxing ve params dizi tahsisini önlemek için önceden ayrılmış argümanlar.
    private static readonly object[] VibrateArgs = new object[1];
    private static readonly object SelectionMsArg = SelectionFallbackMs;
    private static readonly object LightMsArg = LightFallbackMs;
    private static readonly object MediumMsArg = MediumFallbackMs;
    private static readonly object SuccessMsArg = SuccessFallbackMs;
    private static readonly object WarningMsArg = WarningFallbackMs;
    private static readonly object ErrorMsArg = ErrorFallbackMs;

    private static readonly long[] SuccessTimings = { 0L, 12L, 42L, 22L };
    private static readonly int[] SuccessAmplitudes = { 0, 125, 0, 200 };

    private static readonly long[] WarningTimings = { 0L, 16L, 48L, 16L };
    private static readonly int[] WarningAmplitudes = { 0, 145, 0, 105 };

    private static readonly long[] ErrorTimings = { 0L, 28L, 38L, 28L };
    private static readonly int[] ErrorAmplitudes = { 0, 210, 0, 210 };

    private static bool androidInitAttempted;
    private static bool hasVibrator;
    private static bool hasAmplitudeControl;
    private static int sdkInt;
    private static int defaultAmplitude = -1;

    private static AndroidJavaObject vibrator;
    private static AndroidJavaClass vibrationEffectClass;

    private static AndroidJavaObject selectionEffect;
    private static AndroidJavaObject lightEffect;
    private static AndroidJavaObject mediumEffect;
    private static AndroidJavaObject successEffect;
    private static AndroidJavaObject warningEffect;
    private static AndroidJavaObject errorEffect;
#endif

    /// <summary>
    /// Titreşim (haptic) geri bildiriminin açık olup olmadığını döndürür.
    /// </summary>
    public static bool IsEnabled =>
        AudioFeedbackManager.Instance != null
            ? AudioFeedbackManager.Instance.IsHapticsEnabled
            : PlayerPrefs.GetInt(HapticsEnabledPrefsKey, 1) == 1;

    /// <summary>
    /// Düşük gecikme için platform titreşim motorunu önceden hazırlar.
    /// </summary>
    public static void Prepare()
    {
        if (!IsEnabled)
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsPrepare();
#elif UNITY_ANDROID && !UNITY_EDITOR
        EnsureAndroidInitialized();
#endif
    }

    /// <summary>
    /// Hücreler üzerinde sürükleme sırasında keskin ve hafif kademeli tık hissi verir.
    /// </summary>
    public static void PlaySelection()
    {
        if (!CanTrigger(ref lastSelectionTime, SelectionCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsSelection();
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(selectionEffect, SelectionMsArg);
#endif
    }

    /// <summary>
    /// Taş alma, buton dokunuşu veya düğüm seçimi için hafif titreşim verir.
    /// </summary>
    public static void PlayLight()
    {
        if (!CanTrigger(ref lastLightTime, LightCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsImpact(ImpactStyleLight);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(lightEffect, LightMsArg);
#endif
    }

    /// <summary>
    /// Taş bırakma, yerleştirme veya Veri-Köprü takası için orta sertlikte titreşim verir.
    /// </summary>
    public static void PlayMedium()
    {
        if (!CanTrigger(ref lastMediumTime, MediumCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsImpact(ImpactStyleMedium);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(mediumEffect, MediumMsArg);
#endif
    }

    /// <summary>
    /// Veri yok etme, süre bonusu veya seviye tamamlama için neşeli çift vuruş titreşimi verir.
    /// </summary>
    public static void PlaySuccess()
    {
        if (!CanTrigger(ref lastSuccessTime, SuccessCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsNotification(NotificationTypeSuccess);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(successEffect, SuccessMsArg);
#endif
    }

    /// <summary>
    /// Kilitli düğüme dokunulduğunda uyarı titreşimi verir.
    /// </summary>
    public static void PlayWarning()
    {
        if (!CanTrigger(ref lastWarningTime, WarningCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsNotification(NotificationTypeWarning);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(warningEffect, WarningMsArg);
#endif
    }

    /// <summary>
    /// Tehlike düğümüne çarpıldığında belirgin hata titreşimi verir.
    /// </summary>
    public static void PlayError()
    {
        if (!CanTrigger(ref lastErrorTime, ErrorCooldown))
        {
            return;
        }

#if UNITY_IOS && !UNITY_EDITOR
        BoomLock_HapticsNotification(NotificationTypeError);
#elif UNITY_ANDROID && !UNITY_EDITOR
        PlayAndroid(errorEffect, ErrorMsArg);
#endif
    }

    private static bool CanTrigger(ref float lastTime, float cooldown)
    {
        if (!IsEnabled)
        {
            return false;
        }

        float now = Time.unscaledTime;
        if (now >= lastTime && now - lastTime < cooldown)
        {
            return false;
        }

        lastTime = now;
        return true;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void EnsureAndroidInitialized()
    {
        if (KeepVibratePermission)
        {
            Handheld.Vibrate();
        }

        if (androidInitAttempted)
        {
            return;
        }

        try
        {
            using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                sdkInt = versionClass.GetStatic<int>("SDK_INT");
            }

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (currentActivity == null)
                {
                    // Aktivite henüz hazır değilse sonraki çağrıda tekrar denenir.
                    return;
                }

                androidInitAttempted = true;

                if (sdkInt >= 31)
                {
                    // Android 12+ (API 31–35) sürümlerinde öncelikli VibratorManager yolu kullanılır.
                    using (AndroidJavaObject vibratorManager = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                    {
                        if (vibratorManager != null)
                        {
                            vibrator = vibratorManager.Call<AndroidJavaObject>("getDefaultVibrator");
                        }
                    }
                }

                // Eski sürümlerde veya VibratorManager boş dönerse klasik servise düşülür.
                if (vibrator == null)
                {
                    vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }

            if (vibrator == null || !vibrator.Call<bool>("hasVibrator"))
            {
                hasVibrator = false;
                DisposeAndroidObjects();
                return;
            }

            hasVibrator = true;

            if (sdkInt >= 26)
            {
                CacheVibrationEffects();
            }
        }
        catch (System.Exception)
        {
            androidInitAttempted = true;
            hasVibrator = false;
            DisposeAndroidObjects();
        }
    }

    private static void CacheVibrationEffects()
    {
        try
        {
            vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            defaultAmplitude = vibrationEffectClass.GetStatic<int>("DEFAULT_AMPLITUDE");
        }
        catch (System.Exception)
        {
            defaultAmplitude = -1;
            vibrationEffectClass?.Dispose();
            vibrationEffectClass = null;
            return;
        }

        try
        {
            hasAmplitudeControl = vibrator.Call<bool>("hasAmplitudeControl");
        }
        catch (System.Exception)
        {
            hasAmplitudeControl = false;
        }

        selectionEffect = TryCreateOneShot(8L, 55);
        lightEffect = TryCreateOneShot(12L, 95);
        mediumEffect = TryCreateOneShot(20L, 150);
        successEffect = TryCreateWaveform(SuccessTimings, SuccessAmplitudes);
        warningEffect = TryCreateWaveform(WarningTimings, WarningAmplitudes);
        errorEffect = TryCreateWaveform(ErrorTimings, ErrorAmplitudes);
    }

    private static AndroidJavaObject TryCreateOneShot(long durationMs, int amplitude)
    {
        try
        {
            int effectiveAmplitude = hasAmplitudeControl ? amplitude : defaultAmplitude;
            return vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, effectiveAmplitude);
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    private static AndroidJavaObject TryCreateWaveform(long[] timings, int[] amplitudes)
    {
        try
        {
            if (hasAmplitudeControl)
            {
                return vibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1);
            }

            // Genlik kontrolü olmayan cihazlarda yalnızca zamanlama dizisi ile güvenli dalga formu oluşturulur.
            return vibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1);
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    private static void PlayAndroid(AndroidJavaObject cachedEffect, object fallbackMsArg)
    {
        EnsureAndroidInitialized();

        if (!hasVibrator || vibrator == null)
        {
            return;
        }

        try
        {
            if (sdkInt >= 26 && cachedEffect != null)
            {
                VibrateArgs[0] = cachedEffect;
                vibrator.Call("vibrate", VibrateArgs);
            }
            else
            {
                VibrateArgs[0] = fallbackMsArg;
                vibrator.Call("vibrate", VibrateArgs);
            }
        }
        catch (System.Exception)
        {
            // Titreşim donanımı kısıtlı veya beklenmeyen şekilde hata veren cihazlarda oyunu etkileme.
        }
    }

    private static void DisposeAndroidObjects()
    {
        selectionEffect?.Dispose();
        selectionEffect = null;

        lightEffect?.Dispose();
        lightEffect = null;

        mediumEffect?.Dispose();
        mediumEffect = null;

        successEffect?.Dispose();
        successEffect = null;

        warningEffect?.Dispose();
        warningEffect = null;

        errorEffect?.Dispose();
        errorEffect = null;

        vibrationEffectClass?.Dispose();
        vibrationEffectClass = null;

        vibrator?.Dispose();
        vibrator = null;
    }
#endif
}
