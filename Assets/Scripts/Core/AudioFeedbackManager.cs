using UnityEngine;

/// <summary>
/// Harici ses dosyası gerektirmeden, Block Blast tarzı yumuşak seramik ve marimba
/// ses efektlerini prosedürel olarak üreten ve mobil titreşim (haptic) geri bildirimini
/// yöneten sınıf.
/// </summary>
public class AudioFeedbackManager : MonoBehaviour
{
    private const string SoundEnabledPrefsKey = "BoomLock_SoundEnabled";
    private const string HapticsEnabledPrefsKey = "BoomLock_HapticsEnabled";

    private const int SampleRate = 44100;
    private const float MinDestroyPitch = 1.0f;
    private const float MaxDestroyPitch = 1.45f;
    private const float PitchStepPerCombo = 0.09f;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void BoomLock_EnsureAudioSession();
#endif

    public static AudioFeedbackManager Instance { get; private set; }

    [Header("Ses Ayarları")]
    [Range(0f, 1f)]
    [SerializeField] private float masterVolume = 0.7f;

    [SerializeField] private bool defaultSoundEnabled = true;
    [SerializeField] private bool defaultHapticsEnabled = true;

    private AudioSource sfxSource;
    private AudioSource destroySfxSource;

    private AudioClip tapClip;
    private AudioClip bridgeMoveClip;
    private AudioClip destroyClip;
    private AudioClip hazardClip;
    private AudioClip timeBonusClip;
    private AudioClip levelCompleteClip;
    private AudioClip gameOverClip;
    private AudioClip crackClip;
    private AudioClip portalClip;

    private bool isInitialized;

    /// <summary>
    /// Ses efektlerinin açık olup olmadığını döndürür.
    /// </summary>
    public bool IsSoundEnabled { get; private set; }

    /// <summary>
    /// Titreşim (haptic) geri bildiriminin açık olup olmadığını döndürür.
    /// </summary>
    public bool IsHapticsEnabled { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        LoadPreferences();
        EnsurePlatformAudioSession();
        EnsureAudioSources();
        GenerateClips();
        HapticsManager.Prepare();
        isInitialized = true;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            return;
        }

        // Uygulama öne döndüğünde mobil ses oturumunu (arka plan müziği karışımı) ve haptic motorunu yeniden doğrula.
        EnsurePlatformAudioSession();
        HapticsManager.Prepare();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            return;
        }

        // Arka plandan dönüşte (resume) harici müziklerin kesilmemesi için ses oturumunu yeniden doğrula.
        EnsurePlatformAudioSession();
        HapticsManager.Prepare();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        DestroyGeneratedClip(ref tapClip);
        DestroyGeneratedClip(ref bridgeMoveClip);
        DestroyGeneratedClip(ref destroyClip);
        DestroyGeneratedClip(ref hazardClip);
        DestroyGeneratedClip(ref timeBonusClip);
        DestroyGeneratedClip(ref levelCompleteClip);
        DestroyGeneratedClip(ref gameOverClip);
        DestroyGeneratedClip(ref crackClip);
        DestroyGeneratedClip(ref portalClip);
    }

    /// <summary>
    /// Ses ayarını günceller ve kalıcı olarak kaydeder.
    /// </summary>
    public void SetSoundEnabled(bool enabled)
    {
        IsSoundEnabled = enabled;
        PlayerPrefs.SetInt(SoundEnabledPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();

        if (enabled)
        {
            // Ses tekrar açıldığında iOS sessiz anahtarını yoksayacak oturumu garanti altına al.
            EnsurePlatformAudioSession();
            HapticsManager.Prepare();
        }
    }

    /// <summary>
    /// Titreşim ayarını günceller ve kalıcı olarak kaydeder.
    /// </summary>
    public void SetHapticsEnabled(bool enabled)
    {
        IsHapticsEnabled = enabled;
        PlayerPrefs.SetInt(HapticsEnabledPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Ses efektlerini açıp kapatır.
    /// </summary>
    public void ToggleSound()
    {
        SetSoundEnabled(!IsSoundEnabled);
    }

    /// <summary>
    /// Titreşim geri bildirimini açıp kapatır.
    /// </summary>
    public void ToggleHaptics()
    {
        SetHapticsEnabled(!IsHapticsEnabled);
    }

    /// <summary>
    /// Yumuşak, net bir seramik dokunuş/tık sesi çalar.
    /// </summary>
    public void PlayTap()
    {
        PlayClip(sfxSource, tapClip, 0.7f);
    }

    /// <summary>
    /// Köprü hareketi veya blok yerleşimi için hafif yukarı kayan pop sesi çalar.
    /// </summary>
    public void PlayBridgeMove()
    {
        PlayClip(sfxSource, bridgeMoveClip, 0.75f);
    }

    /// <summary>
    /// Veri yok edildiğinde parlak marimba/kristal sesi çalar.
    /// Kombo arttıkça perde (pitch) 1.0 ile 1.45 arasında hafifçe yükselir.
    /// </summary>
    public void PlayDataDestroy(int combo)
    {
        // Ses kapalı olsa bile titreşim açıksa nazik başarı dokunuşu ver.
        if (IsHapticsEnabled)
        {
            HapticsManager.PlaySuccess();
        }

        if (!isInitialized || !IsSoundEnabled || destroySfxSource == null || destroyClip == null)
        {
            return;
        }

        int effectiveCombo = Mathf.Max(0, combo - 1);
        float pitch = Mathf.Clamp(MinDestroyPitch + effectiveCombo * PitchStepPerCombo, MinDestroyPitch, MaxDestroyPitch);
        destroySfxSource.pitch = pitch;
        destroySfxSource.PlayOneShot(destroyClip, masterVolume * 0.9f);
    }

    /// <summary>
    /// Tehlike hücresine çarpıldığında kısa, boğuk seramik vuruş sesi çalar ve hata titreşimi verir.
    /// </summary>
    public void PlayHazardHit()
    {
        PlayClip(sfxSource, hazardClip, 0.95f);
        if (IsHapticsEnabled)
        {
            HapticsManager.PlayError();
        }
    }

    /// <summary>
    /// +10 saniye bonus taşı toplandığında parlak, yükselen çan sesi çalar ve başarı titreşimi verir.
    /// </summary>
    public void PlayTimeBonus()
    {
        PlayClip(sfxSource, timeBonusClip, 0.9f);
        if (IsHapticsEnabled)
        {
            HapticsManager.PlaySuccess();
        }
    }

    /// <summary>
    /// Seviye tamamlandığında neşeli 3 notalı majör akor sesi çalar ve başarı titreşimi verir.
    /// </summary>
    public void PlayLevelComplete()
    {
        PlayClip(sfxSource, levelCompleteClip, 0.95f);
        if (IsHapticsEnabled)
        {
            HapticsManager.PlaySuccess();
        }
    }

    /// <summary>
    /// Oyun bittiğinde yumuşak 2 notalı inen melodi çalar.
    /// </summary>
    public void PlayGameOver()
    {
        PlayClip(sfxSource, gameOverClip, 0.85f);
    }

    /// <summary>
    /// Buzlu/kırılgan porselen çatlaması için kısa ve net çift vurgu sesi çalar ve orta titreşim verir.
    /// </summary>
    public void PlayCrack()
    {
        PlayClip(sfxSource, crackClip, 0.88f);
        if (IsHapticsEnabled)
        {
            HapticsManager.PlayMedium();
        }
    }

    /// <summary>
    /// Portal geçişi için yukarı süzülen parlak cam/prizma tınısı çalar ve başarı titreşimi verir.
    /// </summary>
    public void PlayPortal()
    {
        PlayClip(sfxSource, portalClip, 0.86f);
        if (IsHapticsEnabled)
        {
            HapticsManager.PlaySuccess();
        }
    }

    /// <summary>
    /// Mobil cihazlarda (Android/iOS) titreşim açıksa orta şiddette kısa haptic geri bildirim tetikler.
    /// Editör veya masaüstü ortamında güvenli şekilde yoksayılır.
    /// </summary>
    public void TriggerHaptic()
    {
        if (!IsHapticsEnabled)
        {
            return;
        }

        HapticsManager.PlayMedium();
    }

    /// <summary>
    /// iOS'ta donanım sessiz/mute anahtarını yoksayacak native ses oturumunu güvenli şekilde etkinleştirir.
    /// </summary>
    private static void EnsurePlatformAudioSession()
    {
#if UNITY_IOS && !UNITY_EDITOR
        try
        {
            BoomLock_EnsureAudioSession();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[AudioFeedbackManager] iOS ses oturumu ayarlanamadı: {ex.Message}");
        }
#endif
    }

    private void LoadPreferences()
    {
        IsSoundEnabled = PlayerPrefs.GetInt(SoundEnabledPrefsKey, defaultSoundEnabled ? 1 : 0) == 1;
        IsHapticsEnabled = PlayerPrefs.GetInt(HapticsEnabledPrefsKey, defaultHapticsEnabled ? 1 : 0) == 1;
    }

    private void EnsureAudioSources()
    {
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }

        ConfigureAudioSource(sfxSource);

        // Kombo perde değişiminin diğer sesleri bozmaması için ayrı bir kaynak kullanılır.
        destroySfxSource = gameObject.AddComponent<AudioSource>();
        ConfigureAudioSource(destroySfxSource);
    }

    private static void ConfigureAudioSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.pitch = 1f;
        // Oyun duraklatılsa bile arayüz ve efekt seslerinin kesilmemesini sağlar.
        source.ignoreListenerPause = true;
    }

    private void PlayClip(AudioSource source, AudioClip clip, float volumeScale)
    {
        if (!isInitialized || !IsSoundEnabled || source == null || clip == null)
        {
            return;
        }

        source.PlayOneShot(clip, masterVolume * volumeScale);
    }

    private void GenerateClips()
    {
        tapClip = CreateTapClip();
        bridgeMoveClip = CreateBridgeMoveClip();
        destroyClip = CreateDestroyClip();
        hazardClip = CreateHazardClip();
        timeBonusClip = CreateTimeBonusClip();
        levelCompleteClip = CreateLevelCompleteClip();
        gameOverClip = CreateGameOverClip();
        crackClip = CreateCrackClip();
        portalClip = CreatePortalClip();
    }

    private static void DestroyGeneratedClip(ref AudioClip clip)
    {
        if (clip != null)
        {
            Destroy(clip);
            clip = null;
        }
    }

    private static AudioClip CreateTapClip()
    {
        const float duration = 0.048f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float progress = t / duration;

            float freq = Mathf.Lerp(980f, 440f, progress * progress);
            phase += 2f * Mathf.PI * freq / SampleRate;

            float attack = Mathf.Clamp01(t / 0.003f);
            float decay = Mathf.Exp(-progress * 9.5f);
            float env = attack * decay;

            float body = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.4f) * 0.28f;
            samples[i] = Mathf.Clamp(body * env * 0.65f, -0.95f, 0.95f);
        }

        return BuildClip("BoomLock_Tap", samples);
    }

    private static AudioClip CreateBridgeMoveClip()
    {
        const float duration = 0.095f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float progress = t / duration;

            float smooth = progress * (2f - progress);
            float freq = Mathf.Lerp(340f, 640f, smooth);
            phase += 2f * Mathf.PI * freq / SampleRate;

            float attack = Mathf.Clamp01(t / 0.008f);
            float decay = Mathf.Exp(-progress * 5.2f);
            float env = attack * decay;

            float tone = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f;
            samples[i] = Mathf.Clamp(tone * env * 0.6f, -0.95f, 0.95f);
        }

        return BuildClip("BoomLock_BridgeMove", samples);
    }

    private static AudioClip CreateDestroyClip()
    {
        const float duration = 0.26f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        const float baseFreq = 659.25f; // E5 - parlak marimba/kristal temel ton
        float phase1 = 0f;
        float phase2 = 0f;
        float phase3 = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float progress = t / duration;

            phase1 += 2f * Mathf.PI * baseFreq / SampleRate;
            phase2 += 2f * Mathf.PI * (baseFreq * 2f) / SampleRate;
            phase3 += 2f * Mathf.PI * (baseFreq * 3f) / SampleRate;

            float attack = Mathf.Clamp01(t / 0.004f);
            float env1 = attack * Mathf.Exp(-progress * 6.0f);
            float env2 = attack * Mathf.Exp(-progress * 10.0f);
            float env3 = attack * Mathf.Exp(-progress * 15.0f);

            float value =
                Mathf.Sin(phase1) * env1 * 0.68f +
                Mathf.Sin(phase2) * env2 * 0.26f +
                Mathf.Sin(phase3) * env3 * 0.14f;

            samples[i] = Mathf.Clamp(value * 0.78f, -0.95f, 0.95f);
        }

        return BuildClip("BoomLock_Destroy", samples);
    }

    private static AudioClip CreateHazardClip()
    {
        const float duration = 0.17f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float progress = t / duration;

            float freq = Mathf.Lerp(185f, 68f, Mathf.Sqrt(progress));
            phase += 2f * Mathf.PI * freq / SampleRate;

            float attack = Mathf.Clamp01(t / 0.005f);
            float decay = Mathf.Exp(-progress * 6.5f);
            float env = attack * decay;

            float raw = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 1.9f) * 0.25f;
            float softThud = (float)System.Math.Tanh(raw * 1.3f);
            samples[i] = Mathf.Clamp(softThud * env * 0.8f, -0.95f, 0.95f);
        }

        return BuildClip("BoomLock_Hazard", samples);
    }

    private static AudioClip CreateTimeBonusClip()
    {
        // Parlak, yükselen 3 notalı süre bonusu melodisi: F5 -> A5 -> C6
        float[] frequencies = { 698.46f, 880.00f, 1046.50f };
        float[] startTimes = { 0f, 0.065f, 0.13f };
        const float noteDuration = 0.24f;
        const float totalDuration = 0.40f;

        int sampleCount = Mathf.CeilToInt(SampleRate * totalDuration);
        float[] samples = new float[sampleCount];

        for (int n = 0; n < frequencies.Length; n++)
        {
            float freq = frequencies[n];
            int startSample = Mathf.RoundToInt(startTimes[n] * SampleRate);
            int noteSamples = Mathf.Min(Mathf.CeilToInt(noteDuration * SampleRate), sampleCount - startSample);

            float phase = 0f;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / noteDuration;

                phase += 2f * Mathf.PI * freq / SampleRate;
                float attack = Mathf.Clamp01(t / 0.004f);
                float env = attack * Mathf.Exp(-progress * 6.0f);

                float tone =
                    Mathf.Sin(phase) * 0.72f +
                    Mathf.Sin(phase * 2f) * 0.20f * Mathf.Exp(-progress * 4.5f) +
                    Mathf.Sin(phase * 3f) * 0.08f * Mathf.Exp(-progress * 6.0f);

                samples[startSample + i] += tone * env * 0.45f;
            }
        }

        ClampSamples(samples);
        return BuildClip("BoomLock_TimeBonus", samples);
    }

    private static AudioClip CreateLevelCompleteClip()
    {
        // Neşeli 3 notalı majör akor: C5 -> E5 -> G5
        float[] frequencies = { 523.25f, 659.25f, 783.99f };
        float[] startTimes = { 0f, 0.105f, 0.21f };
        const float noteDuration = 0.34f;
        const float totalDuration = 0.56f;

        int sampleCount = Mathf.CeilToInt(SampleRate * totalDuration);
        float[] samples = new float[sampleCount];

        for (int n = 0; n < frequencies.Length; n++)
        {
            float freq = frequencies[n];
            int startSample = Mathf.RoundToInt(startTimes[n] * SampleRate);
            int noteSamples = Mathf.Min(Mathf.CeilToInt(noteDuration * SampleRate), sampleCount - startSample);

            float phase = 0f;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / noteDuration;

                phase += 2f * Mathf.PI * freq / SampleRate;
                float attack = Mathf.Clamp01(t / 0.006f);
                float env = attack * Mathf.Exp(-progress * 5.2f);

                float tone =
                    Mathf.Sin(phase) * 0.7f +
                    Mathf.Sin(phase * 2f) * 0.22f * Mathf.Exp(-progress * 4f);

                samples[startSample + i] += tone * env * 0.42f;
            }
        }

        ClampSamples(samples);
        return BuildClip("BoomLock_LevelComplete", samples);
    }

    private static AudioClip CreateGameOverClip()
    {
        // Yumuşak 2 notalı inen ton: E4 -> C4
        float[] frequencies = { 329.63f, 261.63f };
        float[] startTimes = { 0f, 0.17f };
        const float noteDuration = 0.30f;
        const float totalDuration = 0.49f;

        int sampleCount = Mathf.CeilToInt(SampleRate * totalDuration);
        float[] samples = new float[sampleCount];

        for (int n = 0; n < frequencies.Length; n++)
        {
            float freq = frequencies[n];
            int startSample = Mathf.RoundToInt(startTimes[n] * SampleRate);
            int noteSamples = Mathf.Min(Mathf.CeilToInt(noteDuration * SampleRate), sampleCount - startSample);

            float phase = 0f;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / noteDuration;

                phase += 2f * Mathf.PI * freq / SampleRate;
                float attack = Mathf.Clamp01(t / 0.01f);
                float env = attack * Mathf.Exp(-progress * 4.8f);

                float tone =
                    Mathf.Sin(phase) * 0.8f +
                    Mathf.Sin(phase * 2f) * 0.18f * Mathf.Exp(-progress * 3f);

                samples[startSample + i] += tone * env * 0.48f;
            }
        }

        ClampSamples(samples);
        return BuildClip("BoomLock_GameOver", samples);
    }

    private static AudioClip CreateCrackClip()
    {
        // Buzlu porselen çatlamasını andıran kısa çift geçici (transient) ses (~0.14s)
        const float duration = 0.14f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        uint rngState = 0x9E3779B9u;
        float phase1A = 0f;
        float phase1B = 0f;
        float phase2A = 0f;
        float phase2B = 0f;
        const float secondStart = 0.036f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float value = 0f;

            // Deterministik beyaz gürültü (çıtırtı dokusu için)
            rngState ^= rngState << 13;
            rngState ^= rngState >> 17;
            rngState ^= rngState << 5;
            float noise = ((rngState & 0xFFFFu) / 32767.5f) - 1f;

            // İlk keskin seramik kırılma vuruşu
            if (t <= 0.07f)
            {
                float f1A = Mathf.Lerp(1920f, 1460f, t / 0.07f);
                float f1B = Mathf.Lerp(3240f, 2680f, t / 0.07f);
                phase1A += 2f * Mathf.PI * f1A / SampleRate;
                phase1B += 2f * Mathf.PI * f1B / SampleRate;

                float attack1 = Mathf.Clamp01(t / 0.0015f);
                float toneEnv1 = attack1 * Mathf.Exp(-t / 0.012f);
                float noiseEnv1 = attack1 * Mathf.Exp(-t / 0.0045f);

                value +=
                    (Mathf.Sin(phase1A) * 0.54f + Mathf.Sin(phase1B) * 0.30f) * toneEnv1 +
                    noise * noiseEnv1 * 0.42f;
            }

            // İkinci ince ve parlak cam/porselen tınlaması
            if (t >= secondStart)
            {
                float dt = t - secondStart;
                float norm2 = dt / (duration - secondStart);
                float f2A = Mathf.Lerp(2480f, 2060f, norm2);
                float f2B = Mathf.Lerp(4080f, 3520f, norm2);
                phase2A += 2f * Mathf.PI * f2A / SampleRate;
                phase2B += 2f * Mathf.PI * f2B / SampleRate;

                float attack2 = Mathf.Clamp01(dt / 0.0015f);
                float toneEnv2 = attack2 * Mathf.Exp(-dt / 0.020f);
                float noiseEnv2 = attack2 * Mathf.Exp(-dt / 0.0038f);

                value +=
                    (Mathf.Sin(phase2A) * 0.46f + Mathf.Sin(phase2B) * 0.24f) * toneEnv2 +
                    noise * noiseEnv2 * 0.26f;
            }

            samples[i] = value * 0.72f;
        }

        ClampSamples(samples);
        return BuildClip("BoomLock_Crack", samples);
    }

    private static AudioClip CreatePortalClip()
    {
        // Yukarı kayan 2 yumuşak harmonik sinüs tonu ile prizma/cam geçiş tınısı (~0.28s)
        const float duration = 0.28f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        const float tone2Delay = 0.035f;
        float phase1 = 0f;
        float phase2 = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / SampleRate;
            float value = 0f;

            // İlk ton: C5 -> C6 yumuşak yükseliş
            float p1 = Mathf.Clamp01(t / duration);
            float ease1 = p1 * (2f - p1);
            float freq1 = Mathf.Lerp(523.25f, 1046.50f, ease1);
            phase1 += 2f * Mathf.PI * freq1 / SampleRate;

            float attack1 = Mathf.Clamp01(t / 0.014f);
            float env1 = attack1 * Mathf.Exp(-p1 * 3.4f) * (1f - p1 * p1 * 0.45f);
            float shimmer1 = 1f + 0.09f * Mathf.Sin(2f * Mathf.PI * 19f * t);
            float body1 = Mathf.Sin(phase1) * 0.76f + Mathf.Sin(phase1 * 2f) * 0.18f;
            value += body1 * env1 * shimmer1 * 0.56f;

            // İkinci ton: G5 -> G6 hafif gecikmeli parlak beşli armoni
            if (t >= tone2Delay)
            {
                float dt = t - tone2Delay;
                float p2 = Mathf.Clamp01(dt / (duration - tone2Delay));
                float ease2 = p2 * (2f - p2);
                float freq2 = Mathf.Lerp(783.99f, 1567.98f, ease2);
                phase2 += 2f * Mathf.PI * freq2 / SampleRate;

                float attack2 = Mathf.Clamp01(dt / 0.016f);
                float env2 = attack2 * Mathf.Exp(-p2 * 3.6f) * (1f - p2 * p2 * 0.5f);
                float shimmer2 = 1f + 0.11f * Mathf.Sin(2f * Mathf.PI * 24f * dt);
                float body2 = Mathf.Sin(phase2) * 0.74f + Mathf.Sin(phase2 * 2f) * 0.20f;
                value += body2 * env2 * shimmer2 * 0.48f;
            }

            float tailFade = Mathf.Clamp01((duration - t) / 0.012f);
            samples[i] = value * tailFade;
        }

        ClampSamples(samples);
        return BuildClip("BoomLock_Portal", samples);
    }

    private static void ClampSamples(float[] samples)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = Mathf.Clamp(samples[i], -0.95f, 0.95f);
        }
    }

    private static AudioClip BuildClip(string clipName, float[] samples)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
