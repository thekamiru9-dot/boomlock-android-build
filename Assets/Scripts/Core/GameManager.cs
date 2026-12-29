using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Oyunun genel akış durumlarını tanımlar.
/// </summary>
public enum GameState
{
    Ready,
    LevelMap,
    Playing,
    Paused,
    LevelComplete,
    GameOver
}

/// <summary>
/// Skor, en iyi skor, kombo, süre, seviye ve oyun durumlarını yöneten ana yönetici sınıfı.
/// </summary>
public class GameManager : MonoBehaviour
{
    private const string BestScorePrefsKey = "BoomLock_BestScore";
    private const string BestLevelPrefsKey = "BoomLock_BestLevel";
    private const string PerLevelScoreMigrationKey = "BoomLock_ScoreModel_PerLevel_v1";
    private const int DefaultFallbackTargetFrameRate = 60;
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    [Header("Referanslar")]
    [SerializeField] private BridgePuzzleManager bridgePuzzleManager;
    [SerializeField] private BlockSpawner blockSpawner;

    [Header("Oyun ve Süre Ayarları")]
    [Min(1f)]
    [SerializeField] private float timeBonusPerDestroy = 3.5f;

#pragma warning disable 0414
    [Min(0f)]
    [SerializeField] private float hazardTimePenalty = 5f;
#pragma warning restore 0414

    [Min(0.5f)]
    [SerializeField] private float levelTransitionDelay = 1.25f;

    [Tooltip("Kapalıysa seviye bitince yıldızlar gösterilir ve oyuncu SONRAKİ SEVİYE veya HARİTA seçer.")]
    [SerializeField] private bool autoAdvanceOnLevelComplete = false;

    [Header("Skor ve Kombo Ayarları")]
    [Min(10)]
    [SerializeField] private int pointsPerDataDestroy = 100;

    [Min(0)]
    [SerializeField] private int extendedBridgeBonus = 50;

    [Min(0)]
    [SerializeField] private int levelClearBonus = 250;

    [Min(1f)]
    [SerializeField] private float comboWindowSeconds = 4.5f;

    [Tooltip("True ise sahne açıldığında doğrudan oynanabilir başlar; false ise OYNA ekranı gösterilir.")]
    [SerializeField] private bool autoStartOnPlay = false;

    [Header("Performans Ayarları")]
    [Tooltip("Cihaz yenileme hızı (Hz) okunamazsa kullanılacak sabit FPS değeri.")]
    [Min(30)]
    [SerializeField] private int fallbackTargetFrameRate = 60;

    private GameState currentState = GameState.Ready;
    private GameState previousState = GameState.Ready;
    private int currentScore;
    private int bestScore;
    private int bestLevel = 1;
    private int currentLevel = 1;
    private int currentCombo;
    private bool isNewRecordThisRun;
    private int lastLevelStarsEarned;
    private int lastLevelScoreEarned;
    private int lastLevelCoinsEarned;
    private int lastScoreGained;
    private float comboTimer;
    private float remainingTime;
    private bool hasStartedTimer;
    private int modalFreezeCount;
    public bool IsModalFrozen => modalFreezeCount > 0;
    private float levelTransitionTimer;

    public GameState CurrentState => currentState;
    public bool IsPaused => currentState == GameState.Paused;
    public int CurrentScore => currentScore;
    public int BestScore => LevelProgressionData.GetBestScore(currentLevel);
    public int BestLevel => bestLevel;
    public bool IsNewRecordThisRun => isNewRecordThisRun;
    public int LastLevelStarsEarned => lastLevelStarsEarned;
    public int LastLevelScoreEarned => lastLevelScoreEarned;
    public int LastLevelCoinsEarned => lastLevelCoinsEarned;
    public int LastScoreGained => lastScoreGained;
    public int DailyStreak => LevelProgressionData.GetDailyStreak();
    public int UnlockedLevel => LevelProgressionData.GetUnlockedLevel();
    public int TotalStars => LevelProgressionData.GetTotalStars();
    public int CurrentLevel => currentLevel;
    public int CurrentCombo => currentCombo;
    public float RemainingTime => remainingTime;
    public bool HasStartedTimer => hasStartedTimer;
    public int RemainingDataNodes => bridgePuzzleManager != null ? bridgePuzzleManager.RemainingDataNodeCount : 0;

    public event Action<GameState> OnGameStateChanged;
    /// <summary>
    /// Oyuncu canı 0 iken bölüm başlatmaya çalıştığında tetiklenir.
    /// </summary>
    public event Action OnOutOfLives;
    public event Action<bool> OnPauseStateChanged;
    public event Action<int, int> OnScoreChanged;
    public event Action<int> OnComboChanged;
    public event Action<int> OnLevelChanged;
    public event Action<float> OnTimeChanged;
    public event Action<int> OnRemainingNodesChanged;
    public event Action<string> OnStatusMessage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeFrameRateBeforeSceneLoad()
    {
        // İlk kare çizilmeden önce cihaz yenileme hızını (Hz) veya sabit 60 FPS'i uygula
        ApplyFrameRateForDevice(DefaultFallbackTargetFrameRate);
    }

    private void Awake()
    {
        ApplyTargetFrameRate();

        // Eski sonsuz toplam skor kaydını bir kez sıfırla; artık bölüm bazlı en iyi skor kullanılır
        if (PlayerPrefs.GetInt(PerLevelScoreMigrationKey, 0) == 0)
        {
            bestScore = 0;
            PlayerPrefs.SetInt(BestScorePrefsKey, 0);
            PlayerPrefs.SetInt(PerLevelScoreMigrationKey, 1);
            PlayerPrefs.Save();
        }
        else
        {
            bestScore = 0;
        }

        bestLevel = Mathf.Max(1, PlayerPrefs.GetInt(BestLevelPrefsKey, 1));

        if (bridgePuzzleManager == null)
        {
            bridgePuzzleManager = FindFirstObjectByType<BridgePuzzleManager>();
        }

        if (blockSpawner == null)
        {
            blockSpawner = FindFirstObjectByType<BlockSpawner>();
        }

        // Bölgeye duyarlı atmosfer ve boş karo renk geçişlerini otomatik başlat
        if (FindFirstObjectByType<BiomeThemeController>() == null)
        {
            gameObject.AddComponent<BiomeThemeController>();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            ApplyTargetFrameRate();
        }
    }

    private void ApplyTargetFrameRate()
    {
        ApplyFrameRateForDevice(fallbackTargetFrameRate);
    }

    private static void ApplyFrameRateForDevice(int fallbackFps)
    {
        // Mobilde varsayılan targetFrameRate (-1) 30 FPS'e kilitler; cihaz Hz'ini uygula, okunamazsa sabit 60 FPS kullan.
        QualitySettings.vSyncCount = 0;

        int safeFallback = Mathf.Max(30, fallbackFps);
        RefreshRate ratio = Screen.currentResolution.refreshRateRatio;
        double refreshHz = ratio.denominator > 0 ? ratio.value : 0d;

        int targetFps = (!double.IsNaN(refreshHz) && !double.IsInfinity(refreshHz) && refreshHz >= 30d)
            ? Mathf.RoundToInt((float)refreshHz)
            : safeFallback;

        Application.targetFrameRate = targetFps;
    }

    private void OnEnable()
    {
        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.OnPlayerBoardAction += NotifyPlayerFirstMove;
            bridgePuzzleManager.OnDataNodeDestroyed += HandleDataNodeDestroyed;
            bridgePuzzleManager.OnLockedDataCracked += HandleLockedDataCracked;
            bridgePuzzleManager.OnHazardTriggered += HandleHazardTriggered;
            bridgePuzzleManager.OnTimeBonusCollected += HandleTimeBonusCollected;
            bridgePuzzleManager.OnAllDataNodesDelivered += HandleLevelCompleted;
            bridgePuzzleManager.OnHintMessage += HandleHintMessage;
        }
    }

    private void OnDisable()
    {
        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.OnPlayerBoardAction -= NotifyPlayerFirstMove;
            bridgePuzzleManager.OnDataNodeDestroyed -= HandleDataNodeDestroyed;
            bridgePuzzleManager.OnLockedDataCracked -= HandleLockedDataCracked;
            bridgePuzzleManager.OnHazardTriggered -= HandleHazardTriggered;
            bridgePuzzleManager.OnTimeBonusCollected -= HandleTimeBonusCollected;
            bridgePuzzleManager.OnAllDataNodesDelivered -= HandleLevelCompleted;
            bridgePuzzleManager.OnHintMessage -= HandleHintMessage;
        }
    }

    private void Start()
    {
        LevelProgressionData.RegisterPlayToday();

        // İlk seviye yerleşimini sahnede görünür tut
        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(autoStartOnPlay);
            bridgePuzzleManager.SetupLevel(currentLevel);
        }

        hasStartedTimer = false;
        modalFreezeCount = 0;
        remainingTime = GetDurationForLevel(currentLevel);
        NotifyAllUI();

        if (autoStartOnPlay)
        {
            StartNewGame();
        }
        else
        {
            SetState(GameState.Ready);
        }
    }

    private void Update()
    {
        if (currentState == GameState.Playing && modalFreezeCount <= 0)
        {
            float dt = Time.deltaTime;

            // Süre sayacı (oyuncu tahtada ilk hamlesini yapana kadar sabit bekler)
            if (hasStartedTimer && remainingTime > 0f)
            {
                remainingTime = Mathf.Max(0f, remainingTime - dt);
                OnTimeChanged?.Invoke(remainingTime);

                if (remainingTime <= 0f)
                {
                    TriggerGameOver();
                    return;
                }
            }

            // Kombo süresi takibi
            if (currentCombo > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f)
                {
                    currentCombo = 0;
                    OnComboChanged?.Invoke(currentCombo);
                }
            }
        }
        else if (currentState == GameState.LevelComplete && autoAdvanceOnLevelComplete)
        {
            levelTransitionTimer -= Time.deltaTime;
            if (levelTransitionTimer <= 0f)
            {
                StartNextLevel();
            }
        }
    }

    /// <summary>
    /// Oyuncu tahtada ilk hamlesini/hareketini yaptığında geri sayım süresini başlatır (idempotent).
    /// </summary>
    public void NotifyPlayerFirstMove()
    {
        if (currentState != GameState.Playing || hasStartedTimer)
        {
            return;
        }

        hasStartedTimer = true;
        OnTimeChanged?.Invoke(remainingTime);
    }

    /// <summary>
    /// Seviye haritası ekranını açar ve tahta girişini devre dışı bırakır.
    /// </summary>
    public void OpenLevelMap()
    {
        AudioFeedbackManager.Instance?.PlayTap();
        previousState = GameState.LevelMap;
        hasStartedTimer = false;
        modalFreezeCount = 0;
        levelTransitionTimer = 0f;

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
        }

        SetState(GameState.LevelMap);
        NotifyAllUI();
    }

    /// <summary>
    /// Belirtilen seviyeyi (1-100) sıfır skor ve tam süreyle başlatır.
    /// </summary>
    public void StartLevel(int level)
    {
        LivesSystem.RefreshRegen();
        if (!LivesSystem.HasLife())
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayWarning();
            OnOutOfLives?.Invoke();
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();

        int safeLevel = Mathf.Clamp(level, 1, LevelProgressionData.TotalLevels);
        previousState = GameState.Playing;
        currentScore = 0;
        currentLevel = safeLevel;
        currentCombo = 0;
        isNewRecordThisRun = false;
        lastLevelStarsEarned = 0;
        lastLevelScoreEarned = 0;
        lastLevelCoinsEarned = 0;
        lastScoreGained = 0;
        comboTimer = 0f;
        levelTransitionTimer = 0f;
        hasStartedTimer = false;
        modalFreezeCount = 0;
        remainingTime = GetDurationForLevel(currentLevel);

        if (blockSpawner != null && blockSpawner.gameObject.activeInHierarchy)
        {
            blockSpawner.SpawnWave();
        }

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetupLevel(currentLevel);
            bridgePuzzleManager.SetInputEnabled(true);
        }

        SetState(GameState.Playing);
        NotifyAllUI();
        OnStatusMessage?.Invoke(BuildLevelIntroMessage(currentLevel));
    }

    /// <summary>
    /// Oyuncunun kilidi açık en yüksek seviyesinden oyunu başlatır.
    /// </summary>
    public void StartNewGame()
    {
        StartLevel(LevelProgressionData.GetUnlockedLevel());
    }

    /// <summary>
    /// Mevcut seviyeyi yeniden kurar (skor ve süre sıfırlanır, bloklar yenilenir).
    /// </summary>
    public void RestartCurrentLevel()
    {
        StartLevel(currentLevel);
    }

    /// <summary>
    /// Oyun içi onay penceresi açıkken GameState'i Paused yapmadan (PausePanel açmadan)
    /// geri sayımı ve tahta girişini duraklatır; hasStartedTimer durumunu korur.
    /// </summary>
    public void PushModalFreeze()
    {
        modalFreezeCount++;
        if (modalFreezeCount == 1 && currentState == GameState.Playing && bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
        }
    }

    /// <summary>
    /// Oyun içi onay penceresi kapandığında dondurma sayacını düşürür ve gerekirse tahta girişini geri açar.
    /// </summary>
    public void PopModalFreeze()
    {
        if (modalFreezeCount <= 0)
        {
            return;
        }

        modalFreezeCount--;
        if (modalFreezeCount == 0 && currentState == GameState.Playing && bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(true);
        }
    }

    /// <summary>
    /// Oyunu duraklatır; süre/kombo sayacı durur ve tahta girişi kapatılır.
    /// </summary>
    public void PauseGame()
    {
        if (currentState != GameState.Playing && currentState != GameState.LevelComplete)
        {
            return;
        }

        previousState = currentState;
        AudioFeedbackManager.Instance?.PlayTap();

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
        }

        SetState(GameState.Paused);
    }

    /// <summary>
    /// Duraklatılmış oyunu önceki durumundan devam ettirir.
    /// </summary>
    public void ResumeGame()
    {
        if (currentState != GameState.Paused)
        {
            return;
        }

        GameState stateToRestore = previousState == GameState.Paused ? GameState.Playing : previousState;
        AudioFeedbackManager.Instance?.PlayTap();

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(stateToRestore == GameState.Playing);
        }

        SetState(stateToRestore);
    }

    /// <summary>
    /// Oturumu sıfırlayıp ana menü (Ready) durumuna döner.
    /// </summary>
    public void ReturnToMainMenu()
    {
        AudioFeedbackManager.Instance?.PlayTap();

        previousState = GameState.Ready;
        currentScore = 0;
        currentLevel = 1;
        currentCombo = 0;
        isNewRecordThisRun = false;
        lastLevelCoinsEarned = 0;
        lastScoreGained = 0;
        comboTimer = 0f;
        levelTransitionTimer = 0f;
        hasStartedTimer = false;
        modalFreezeCount = 0;
        remainingTime = GetDurationForLevel(currentLevel);

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
            bridgePuzzleManager.SetupLevel(currentLevel);
        }

        SetState(GameState.Ready);
        NotifyAllUI();
        OnStatusMessage?.Invoke(string.Empty);
    }

    /// <summary>
    /// Sonraki seviyeyi başlatır; son seviye tamamlandıysa seviye haritasına döner.
    /// </summary>
    public void StartNextLevel()
    {
        if (currentLevel < LevelProgressionData.TotalLevels)
        {
            StartLevel(currentLevel + 1);
        }
        else
        {
            OpenLevelMap();
        }
    }

    /// <summary>
    /// Kalan süre oranına göre kazanılan yıldız sayısını (1-3) hesaplar.
    /// </summary>
    public static int CalculateStarsForRemainingTime(float remaining, LevelProgressionData.LevelConfig cfg)
    {
        float totalDuration = Mathf.Max(1f, cfg.timeSeconds);
        float remainingRatio = Mathf.Clamp01(remaining / totalDuration);

        if (remainingRatio >= cfg.threeStarRemainingRatio)
        {
            return 3;
        }

        if (remainingRatio >= cfg.twoStarRemainingRatio)
        {
            return 2;
        }

        return 1;
    }

    private string BuildLevelIntroMessage(int level)
    {
        if (level == 1)
        {
            return "BAŞLA!";
        }

        if (level == 4)
        {
            return "SEVİYE 4 - ENGELLERE DİKKAT!";
        }

        if (level == 5)
        {
            return "SEVİYE 5 - ADIM ADIM!";
        }

        if (level == 10)
        {
            return "SEVİYE 10 - 7×7 & +10 SN!";
        }

        if (level == 16)
        {
            return "SEVİYE 16 - BUZUL KRİSTAL · 2 VURUŞ!";
        }

        if (level == 31)
        {
            return "SEVİYE 31 - SERAMİK SÜTUNLAR!";
        }

        if (level == 46)
        {
            return "SEVİYE 46 - SAFİR PORTAL!";
        }

        if (level == LevelProgressionData.TotalLevels)
        {
            return "SEVİYE 100 - BÜYÜK FİNAL!";
        }

        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);

        if (cfg.isMilestone || level == biome.startLevel)
        {
            return $"SEVİYE {level} - {biome.name.ToUpper(TurkishCulture)}!";
        }

        return $"SEVİYE {level}";
    }

    private void HandleDataNodeDestroyed(Vector2Int pos, int remainingCount, bool usedExtendedBridge)
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        currentCombo++;
        comboTimer = comboWindowSeconds;
        AudioFeedbackManager.Instance?.PlayDataDestroy(currentCombo);

        int gained = pointsPerDataDestroy * currentCombo;
        if (usedExtendedBridge)
        {
            gained += extendedBridgeBonus;
        }

        lastScoreGained = gained;
        AddScore(gained);

        // Süre bonusu taşı (+30s üst limit) alındıktan sonra veri imhası (+15s üst limit) süreyi asla düşürmesin
        float maxAllowed = Mathf.Max(remainingTime, GetDurationForLevel(currentLevel) + 15f);
        remainingTime = Mathf.Min(maxAllowed, remainingTime + timeBonusPerDestroy);
        OnComboChanged?.Invoke(currentCombo);
        OnTimeChanged?.Invoke(remainingTime);
        OnRemainingNodesChanged?.Invoke(remainingCount);

        if (usedExtendedBridge)
        {
            OnStatusMessage?.Invoke($"KÖPRÜ BONUSU +{gained}");
        }
        else if (currentCombo > 1)
        {
            OnStatusMessage?.Invoke($"KOMBO x{currentCombo}! +{gained} (+{timeBonusPerDestroy:0.#}s)");
        }
        else
        {
            OnStatusMessage?.Invoke($"+{gained}  +{timeBonusPerDestroy:0.#}s");
        }
    }

    private void HandleLockedDataCracked(Vector2Int pos)
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        AddScore(50);
        float maxAllowed = Mathf.Max(remainingTime, GetDurationForLevel(currentLevel) + 15f);
        remainingTime = Mathf.Min(maxAllowed, remainingTime + 1.5f);
        OnTimeChanged?.Invoke(remainingTime);
        OnStatusMessage?.Invoke("KABUK KIRILDI! +50");
    }

    private void HandleTimeBonusCollected(Vector2Int pos, float bonusSeconds)
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        float previousTime = remainingTime;
        float maxAllowed = GetDurationForLevel(currentLevel) + 30f;
        remainingTime = Mathf.Min(maxAllowed, remainingTime + bonusSeconds);
        int gained = Mathf.RoundToInt(remainingTime - previousTime);

        AudioFeedbackManager.Instance?.PlayTimeBonus();
        OnTimeChanged?.Invoke(remainingTime);
        OnStatusMessage?.Invoke(gained > 0 ? $"+{gained} SN BONUS!" : "SÜRE ZATEN DOLU!");
    }

    private void HandleHintMessage(string message)
    {
        if (currentState != GameState.Playing || string.IsNullOrEmpty(message))
        {
            return;
        }

        OnStatusMessage?.Invoke(message);
    }

    private void HandleHazardTriggered()
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        // Tehlike teması oyuncunun ilk hamlesiyse süreyi başlat
        NotifyPlayerFirstMove();

        currentCombo = 0;
        comboTimer = 0f;

        // Seviye verisinden tehlike cezasını oku
        float penalty = LevelProgressionData.GetConfig(currentLevel).hazardPenalty;
        remainingTime = Mathf.Max(0f, remainingTime - penalty);

        OnComboChanged?.Invoke(currentCombo);
        OnTimeChanged?.Invoke(remainingTime);
        OnStatusMessage?.Invoke($"TEHLİKE! -{penalty:0} SN");

        if (remainingTime <= 0f)
        {
            TriggerGameOver();
            return;
        }
    }

    private void HandleLevelCompleted()
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(currentLevel);
        int earnedStars = CalculateStarsForRemainingTime(remainingTime, cfg);
        int previousBestStars = LevelProgressionData.GetStars(currentLevel);

        int timeBonus = Mathf.RoundToInt(remainingTime) * 10;
        int totalBonus = levelClearBonus + timeBonus;
        AddScore(totalBonus);

        lastLevelStarsEarned = earnedStars;
        lastLevelScoreEarned = currentScore;
        lastLevelCoinsEarned = CalculateLevelClearCoins(currentLevel, earnedStars, previousBestStars);
        if (lastLevelCoinsEarned > 0)
        {
            DailyRewardSystem.AddPrismCoins(lastLevelCoinsEarned);
        }

        LevelProgressionData.RecordLevelResult(currentLevel, earnedStars, currentScore);

        // En yüksek ulaşılan seviyeyi eski anahtarda da güncel tut
        if (currentLevel > bestLevel)
        {
            bestLevel = currentLevel;
            PlayerPrefs.SetInt(BestLevelPrefsKey, bestLevel);
            PlayerPrefs.Save();
        }

        levelTransitionTimer = levelTransitionDelay;
        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
        }

        SetState(GameState.LevelComplete);
        AudioFeedbackManager.Instance?.PlayLevelComplete();
        OnStatusMessage?.Invoke(lastLevelCoinsEarned > 0
            ? $"BAĞLANTI TAMAM! +{lastLevelCoinsEarned} PRİZMA"
            : "BAĞLANTI TAMAM!");
        AdMobManager.RecordWinAndTryShowAd();
    }

    /// <summary>
    /// Kazanılan yıldız sayısına göre bölüm sonu Prizma ödülünü yıldız farkı (delta) kuralıyla hesaplar.
    /// İlk geçişte tam yıldız ödülü (1★: 15, 2★: 30, 3★: 50, Boss ilk geçiş +15),
    /// yıldız yükseltmede yalnızca aradaki farkı verir; aynı veya daha düşük yıldızlı tekrarlarda 0 Prizma verir.
    /// </summary>
    public static int CalculateLevelClearCoins(int level, int earnedStars, int previousBestStars)
    {
        if (earnedStars <= 0 || level < 1 || level > LevelProgressionData.TotalLevels)
        {
            return 0;
        }

        int clampedStars = Mathf.Clamp(earnedStars, 1, 3);
        int prevClamped = Mathf.Clamp(previousBestStars, 0, 3);

        if (clampedStars > prevClamped)
        {
            int newTierCoins = GetStarTierCoins(clampedStars);
            int prevTierCoins = GetStarTierCoins(prevClamped);
            int reward = Mathf.Max(0, newTierCoins - prevTierCoins);

            bool isFirstBossClear = prevClamped == 0 && (level % 15 == 0 || level == LevelProgressionData.TotalLevels);
            if (isFirstBossClear)
            {
                reward += 15;
            }

            return reward;
        }

        // Aynı veya daha düşük yıldızla tekrar geçişlerde Prizma verilmez (anti-farming)
        return 0;
    }

    private static int GetStarTierCoins(int stars)
    {
        switch (stars)
        {
            case 1: return 15;
            case 2: return 30;
            case 3: return 50;
            default: return 0;
        }
    }

    private void TriggerGameOver()
    {
        if (currentState != GameState.Playing)
        {
            return;
        }

        if (bridgePuzzleManager != null)
        {
            bridgePuzzleManager.SetInputEnabled(false);
        }

        LivesSystem.ConsumeLife();
        SetState(GameState.GameOver);
        AudioFeedbackManager.Instance?.PlayGameOver();
        OnStatusMessage?.Invoke("SÜRE DOLDU!");
        AdMobManager.RecordLossAndTryShowAd();
    }

    private void AddScore(int amount)
    {
        currentScore += amount;
        int levelBest = LevelProgressionData.GetBestScore(currentLevel);
        if (currentScore > levelBest)
        {
            isNewRecordThisRun = true;
            levelBest = currentScore;
        }

        bestScore = levelBest;
        OnScoreChanged?.Invoke(currentScore, levelBest);
    }

    private void SetState(GameState newState)
    {
        bool wasPaused = currentState == GameState.Paused;
        currentState = newState;
        bool isNowPaused = currentState == GameState.Paused;

        if (wasPaused != isNowPaused)
        {
            OnPauseStateChanged?.Invoke(isNowPaused);
        }

        OnGameStateChanged?.Invoke(currentState);
    }

    private void NotifyAllUI()
    {
        OnScoreChanged?.Invoke(currentScore, LevelProgressionData.GetBestScore(currentLevel));
        OnComboChanged?.Invoke(currentCombo);
        OnLevelChanged?.Invoke(currentLevel);
        OnTimeChanged?.Invoke(remainingTime);
        OnRemainingNodesChanged?.Invoke(RemainingDataNodes);
    }

    private float GetDurationForLevel(int level)
    {
        return LevelProgressionData.GetConfig(level).timeSeconds;
    }
}
