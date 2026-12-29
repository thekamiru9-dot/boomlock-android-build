using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tüm Türkçe oyun içi arayüz metinlerini (TextMeshPro), skor/süre/seviye göstergelerini
/// ve OYNA / DURAKLATILDI / BAĞLANTI TAMAM! / TEKRAR DENE panellerini yöneten sınıf.
/// </summary>
public class GameUIManager : MonoBehaviour
{
    public static GameUIManager Instance { get; private set; }
    [Header("Yönetici Referansı")]
    [SerializeField] private GameManager gameManager;

    [Header("Üst Bilgi Alanı (HUD)")]
    [SerializeField] private GameObject topHudRoot;
    [SerializeField] private GameObject subHudRoot;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI bestScoreText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI remainingText;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI statusBannerText;

    [Header("Paneller")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private TextMeshProUGUI startBestScoreText;
    [SerializeField] private TextMeshProUGUI startBestLevelText;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private TextMeshProUGUI levelCompleteText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI gameOverTitleText;
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private TextMeshProUGUI gameOverBestText;

    [Header("Butonlar")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button closeHowToPlayButton;
    [SerializeField] private Button gotItButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button quickRestartButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button soundToggleButton;
    [SerializeField] private TextMeshProUGUI soundToggleLabel;
    [SerializeField] private Button hapticsToggleButton;
    [SerializeField] private TextMeshProUGUI hapticsToggleLabel;

    [Header("Seviye Haritası (Saga Map)")]
    [SerializeField] private GameObject levelMapRoot;
    [SerializeField] private LevelMapController levelMapController;
    [SerializeField] private LevelMapVisualAssets levelMapAssets;
    [SerializeField] private Sprite[] mapBiomeLandmarks;
    [SerializeField] private Sprite[] mapBiomeExtraLandmarks;
    [SerializeField] private Sprite[] mapBiomeBackdrops;
    [SerializeField] private Sprite[] mapBiomeMidgrounds;
    [SerializeField] private PlanetaryMapAssets mapPlanetaryAssets;
    [SerializeField] private Sprite stonePadUnlocked;
    [SerializeField] private Sprite stonePadCompleted;
    [SerializeField] private Sprite stonePadActive;
    [SerializeField] private Sprite stonePadLocked;

    [Header("Seviye Sonu ve Süre Doldu Sunucusu")]
    [SerializeField] private EndScreenPresenter endScreenPresenter;

    [Header("Pofuduk UI Sunucuları")]
    [SerializeField] private PauseMenuPresenter pauseMenuPresenter;
    [SerializeField] private InGameHudPresenter inGameHudPresenter;

    [Header("Giriş Ekranı Pofuduk 3B Sprite'ları")]
    [SerializeField] private Sprite startPuffyEmerald;
    [SerializeField] private Sprite startPuffyBlue;
    [SerializeField] private Sprite startPuffyAmber;
    [SerializeField] private Sprite startPuffyHudPill;
    [SerializeField] private Sprite startIconCoin3d;
    [SerializeField] private Sprite startIconHeartFull;
    [SerializeField] private Sprite startIconHeartEmpty;
    [SerializeField] private Sprite startIconHeartBroken;
    [SerializeField] private Sprite startIconPlusAmber;
    [SerializeField] private Sprite startIconShop3d;
    [SerializeField] private Sprite startIconGift3d;
    [SerializeField] private Sprite startIconLevel3d;
    [SerializeField] private Sprite startIconStar3d;
    [SerializeField] private Sprite startIconCheck3d;
    [SerializeField] private Sprite packCoinsStack;
    [SerializeField] private Sprite packCoinsPouch;
    [SerializeField] private Sprite packCoinsChest;
    [SerializeField] private Sprite startIconClose3d;

    public Sprite PackCoinsStackSprite => packCoinsStack;
    public Sprite PackCoinsPouchSprite => packCoinsPouch;
    public Sprite PackCoinsChestSprite => packCoinsChest;
    public Sprite CloseButton3dSprite => ResolveCloseButton3dSprite();

    /// <summary>
    /// Harita veya oyun üstünde engelleyici bir modal pencere (Bölüm Başlat, Onay, Canlar/Mağaza vb.) açık mı?
    /// </summary>
    public bool IsAnyBlockingModalOpen =>
        (levelStartModal != null && levelStartModal.IsVisible)
        || (confirmModal != null && confirmModal.IsOpen)
        || (outOfLivesModal != null && outOfLivesModal.IsOpen)
        || (gameManager != null && gameManager.IsModalFrozen);

    [Header("3B Öğretici El Varlıkları")]
    [SerializeField] private Sprite tutorialHand3dSprite;
    [SerializeField] private Sprite tutorialTapRingSprite;
    [SerializeField] private Sprite tutorialSpeechBubbleSprite;
    [SerializeField] private TMP_FontAsset tutorialPromptFont;
    [SerializeField] private Vector2 tutorialHandTipUv = new Vector2(0.24f, 0.79f);

    [Header("Süre Renk Ayarları")]
    [SerializeField] private Color normalTimerColor = new Color(0.16f, 0.22f, 0.34f, 1f);
    [SerializeField] private Color warningTimerColor = new Color(0.95f, 0.28f, 0.36f, 1f);
    [SerializeField] private float warningThresholdSeconds = 10f;

    private float bannerHideTimer;
    private int lastDisplayedSecond = -1;
    private int lastProjectedCoins = -1;
    private bool hasTimerColorState;
    private bool lastTimerWarningState;

    private bool levelCompleteExtrasBuilt;

    // Yenilenmiş giriş ekranı, seviye başlangıç onay penceresi, ortak onay ve can sistemi sunucuları
    private bool hintAndStreakBuilt;
    private StartScreenPresenter startScreenPresenter;
    private OutOfLivesModalPresenter outOfLivesModal;
    private LevelStartModalPresenter levelStartModal;
    private ConfirmModalPresenter confirmModal;
    private TutorialHandController tutorialHandController;
    private LevelMapController subscribedLevelMapController;
    private bool isComboActive;

    private void Awake()
    {
        Instance = this;
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.OnGameStateChanged += HandleGameStateChanged;
            gameManager.OnScoreChanged += HandleScoreChanged;
            gameManager.OnComboChanged += HandleComboChanged;
            gameManager.OnLevelChanged += HandleLevelChanged;
            gameManager.OnTimeChanged += HandleTimeChanged;
            gameManager.OnRemainingNodesChanged += HandleRemainingChanged;
            gameManager.OnStatusMessage += HandleStatusMessage;
            gameManager.OnOutOfLives += HandleOutOfLives;
        }

        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
        if (closeHowToPlayButton != null) closeHowToPlayButton.onClick.AddListener(OnCloseHowToPlayClicked);
        if (gotItButton != null) gotItButton.onClick.AddListener(OnCloseHowToPlayClicked);
        if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
        if (quickRestartButton != null) quickRestartButton.onClick.AddListener(OnQuickRestartClicked);
        if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
        if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
        if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(OnPauseRestartClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        if (soundToggleButton != null) soundToggleButton.onClick.AddListener(OnSoundToggleClicked);
        if (hapticsToggleButton != null) hapticsToggleButton.onClick.AddListener(OnHapticsToggleClicked);
        EnsureLevelMapSubscription();
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
            gameManager.OnScoreChanged -= HandleScoreChanged;
            gameManager.OnComboChanged -= HandleComboChanged;
            gameManager.OnLevelChanged -= HandleLevelChanged;
            gameManager.OnTimeChanged -= HandleTimeChanged;
            gameManager.OnRemainingNodesChanged -= HandleRemainingChanged;
            gameManager.OnStatusMessage -= HandleStatusMessage;
            gameManager.OnOutOfLives -= HandleOutOfLives;
        }

        if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
        if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OnHowToPlayClicked);
        if (closeHowToPlayButton != null) closeHowToPlayButton.onClick.RemoveListener(OnCloseHowToPlayClicked);
        if (gotItButton != null) gotItButton.onClick.RemoveListener(OnCloseHowToPlayClicked);
        if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        if (quickRestartButton != null) quickRestartButton.onClick.RemoveListener(OnQuickRestartClicked);
        if (pauseButton != null) pauseButton.onClick.RemoveListener(OnPauseClicked);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
        if (pauseRestartButton != null) pauseRestartButton.onClick.RemoveListener(OnPauseRestartClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
        if (soundToggleButton != null) soundToggleButton.onClick.RemoveListener(OnSoundToggleClicked);
        if (hapticsToggleButton != null) hapticsToggleButton.onClick.RemoveListener(OnHapticsToggleClicked);

        if (subscribedLevelMapController != null)
        {
            subscribedLevelMapController.OnLevelStartRequested -= HandleLevelStartRequested;
            subscribedLevelMapController = null;
        }
    }

    private void Start()
    {
        EnsureLevelMapUI();
        EnsureLevelCompleteAndMapButtons();
        EnsureHintAndStreakUI();

        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }

        if (statusBannerText != null)
        {
            statusBannerText.gameObject.SetActive(false);
        }

        if (comboText != null)
        {
            comboText.gameObject.SetActive(false);
        }

        if (gameManager != null)
        {
            HandleGameStateChanged(gameManager.CurrentState);
            HandleScoreChanged(gameManager.CurrentScore, gameManager.BestScore);
            HandleLevelChanged(gameManager.CurrentLevel);
            HandleTimeChanged(gameManager.RemainingTime);
            HandleRemainingChanged(gameManager.RemainingDataNodes);
        }

        RefreshDailyStreakUI();
        RefreshSettingsLabels();
    }

    private void Update()
    {
        if (gameManager != null && gameManager.CurrentState == GameState.Paused)
        {
            return;
        }

        if (bannerHideTimer > 0f && statusBannerText != null)
        {
            bannerHideTimer -= Time.deltaTime;
            if (bannerHideTimer <= 0f)
            {
                statusBannerText.gameObject.SetActive(false);
                UpdateComboVisibility();
            }
        }
    }

    private void HandleGameStateChanged(GameState state)
    {
        EnsureLevelMapUI();
        EnsureLevelCompleteAndMapButtons();
        EnsureHintAndStreakUI();

        bool showHud = state != GameState.Ready && state != GameState.LevelMap;
        if (topHudRoot != null) topHudRoot.SetActive(showHud);
        if (subHudRoot != null) subHudRoot.SetActive(showHud);
        inGameHudPresenter?.SetGameplayActive(state == GameState.Playing);

        if (startPanel != null) startPanel.SetActive(state == GameState.Ready);
        if (levelMapRoot != null) levelMapRoot.SetActive(state == GameState.LevelMap);
        if (state != GameState.LevelMap) levelStartModal?.Hide(true);
        if (howToPlayPanel != null && state != GameState.Ready) howToPlayPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
        if (levelCompletePanel != null) levelCompletePanel.SetActive(state == GameState.LevelComplete);
        if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

        if (state == GameState.LevelMap && levelMapController != null)
        {
            levelMapController.ConfigureAssets(levelMapAssets, gameManager);
            levelMapController.ApplyLandmarkSprites(mapBiomeLandmarks);
            levelMapController.ApplyExtraLandmarkSprites(mapBiomeExtraLandmarks);
            levelMapController.ApplyBackdropSprites(mapBiomeBackdrops);
            levelMapController.ApplyMidgroundSprites(mapBiomeMidgrounds);
            levelMapController.ApplyPlanetaryMapAssets(mapPlanetaryAssets);
        levelMapController.ApplyStonePadSprites(stonePadUnlocked, stonePadCompleted, stonePadActive, stonePadLocked);
            levelMapController.BuildOrRefreshMap();
        }

        if (pauseButton != null)
        {
            pauseButton.interactable = state == GameState.Playing;
        }

        if (quickRestartButton != null)
        {
            quickRestartButton.interactable = state == GameState.Playing || state == GameState.Paused;
        }

        if (state == GameState.Ready)
        {
            startScreenPresenter?.Refresh();
        }

        if (state == GameState.Ready || state == GameState.LevelMap || state == GameState.Paused)
        {
            if (statusBannerText != null)
            {
                statusBannerText.gameObject.SetActive(false);
            }
            bannerHideTimer = 0f;
            UpdateComboVisibility();
        }

        if (state == GameState.Paused)
        {
            pauseMenuPresenter?.ShowPause();
        }
        else
        {
            pauseMenuPresenter?.HidePause();
        }

        if (state == GameState.LevelComplete)
        {
            endScreenPresenter?.ShowLevelComplete();
        }
        else if (state == GameState.GameOver)
        {
            endScreenPresenter?.ShowGameOver();
        }
        else
        {
            endScreenPresenter?.HideAll();
            if (state == GameState.Paused)
            {
                RefreshSettingsLabels();
            }
        }
    }

    private void HandleScoreChanged(int score, int bestScore)
    {
        if (scoreText != null) scoreText.text = score.ToString();
        if (startBestScoreText != null) startBestScoreText.text = bestScore.ToString();
        if (startBestLevelText != null && gameManager != null) startBestLevelText.text = $"REKOR: SEV. {gameManager.BestLevel}";
        startScreenPresenter?.Refresh();
    }

    private void HandleComboChanged(int combo)
    {
        isComboActive = combo > 1;
        if (comboText != null && isComboActive)
        {
            comboText.text = $"KOMBO x{combo}";
        }

        UpdateComboVisibility();
    }

    private void UpdateComboVisibility()
    {
        if (comboText == null)
        {
            return;
        }

        bool bannerShowing = statusBannerText != null && statusBannerText.gameObject.activeSelf;
        comboText.gameObject.SetActive(isComboActive && !bannerShowing);
    }

    private void HandleLevelChanged(int level)
    {
        if (levelText != null)
        {
            levelText.text = $"SEVİYE {level}";
        }

        lastProjectedCoins = -1;
        if (gameManager != null)
        {
            UpdateProjectedCoinsHud(gameManager.RemainingTime);
        }
    }

    private void HandleTimeChanged(float seconds)
    {
        if (timerText == null)
        {
            return;
        }

        int displaySec = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        if (displaySec != lastDisplayedSecond)
        {
            lastDisplayedSecond = displaySec;
            timerText.text = $"{displaySec}s";
            UpdateProjectedCoinsHud(seconds);
        }

        bool timerActive = gameManager == null || gameManager.HasStartedTimer;
        inGameHudPresenter?.UpdateTimerUrgency(seconds, warningThresholdSeconds, timerActive);

        bool isWarning = timerActive && seconds > 0f && seconds <= warningThresholdSeconds;
        if (!hasTimerColorState || isWarning != lastTimerWarningState)
        {
            hasTimerColorState = true;
            lastTimerWarningState = isWarning;
            timerText.color = isWarning ? warningTimerColor : normalTimerColor;
            inGameHudPresenter?.SetTimerWarning(isWarning);
        }
    }

    private void UpdateProjectedCoinsHud(float remainingSeconds)
    {
        if (bestScoreText == null || gameManager == null)
        {
            return;
        }

        int shownCoins;
        if (gameManager.CurrentState == GameState.LevelComplete)
        {
            shownCoins = gameManager.LastLevelCoinsEarned;
        }
        else
        {
            int level = gameManager.CurrentLevel;
            LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
            int projectedStars = GameManager.CalculateStarsForRemainingTime(remainingSeconds, cfg);
            int prevBestStars = LevelProgressionData.GetStars(level);
            shownCoins = GameManager.CalculateLevelClearCoins(level, projectedStars, prevBestStars);
        }

        if (shownCoins != lastProjectedCoins)
        {
            lastProjectedCoins = shownCoins;
            bestScoreText.text = shownCoins > 0 ? $"+{shownCoins}" : "0";
        }
    }

    private void HandleRemainingChanged(int remaining)
    {
        if (remainingText != null)
        {
            remainingText.text = $"KALAN: {remaining}";
        }
    }

    private void HandleStatusMessage(string message)
    {
        if (statusBannerText == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(message))
        {
            statusBannerText.text = string.Empty;
            statusBannerText.gameObject.SetActive(false);
            bannerHideTimer = 0f;
            UpdateComboVisibility();
            return;
        }

        statusBannerText.text = message;
        statusBannerText.gameObject.SetActive(true);
        bannerHideTimer = 1.6f;
        UpdateComboVisibility();
    }

    private void OnPlayClicked()
    {
        if (gameManager != null)
        {
            gameManager.OpenLevelMap();
        }
    }

    private void OnHowToPlayClicked()
    {
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(true);
        }
    }

    private void OnCloseHowToPlayClicked()
    {
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
        }
    }

    private void OnRetryClicked()
    {
        if (gameManager != null)
        {
            gameManager.StartLevel(gameManager.CurrentLevel);
        }
    }

    private void OnQuickRestartClicked()
    {
        RequestRestartWithConfirm();
    }

    private void OnPauseClicked()
    {
        gameManager?.PauseGame();
    }

    private void OnResumeClicked()
    {
        gameManager?.ResumeGame();
    }

    private void OnPauseRestartClicked()
    {
        RequestRestartWithConfirm();
    }

    private void OnMainMenuClicked()
    {
        RequestLeaveToMainMenuWithConfirm();
    }

    private void OnSoundToggleClicked()
    {
        AudioFeedbackManager.Instance?.ToggleSound();
        RefreshSettingsLabels();
    }

    private void OnHapticsToggleClicked()
    {
        AudioFeedbackManager.Instance?.ToggleHaptics();
        RefreshSettingsLabels();
    }

    private void RefreshSettingsLabels()
    {
        AudioFeedbackManager audio = AudioFeedbackManager.Instance;
        if (soundToggleLabel != null)
        {
            bool soundOn = audio == null || audio.IsSoundEnabled;
            soundToggleLabel.text = soundOn ? "SES: AÇIK" : "SES: KAPALI";
        }

        if (hapticsToggleLabel != null)
        {
            bool hapticsOn = audio == null || audio.IsHapticsEnabled;
            hapticsToggleLabel.text = hapticsOn ? "TİTREŞİM: AÇIK" : "TİTREŞİM: KAPALI";
        }
    }

    /// <summary>
    /// Seviye haritası kök objesi sahnede bağlı değilse çalışma anında bir kez oluşturur.
    /// </summary>
    private void EnsureLevelMapUI()
    {
        if (levelMapController != null && levelMapRoot != null)
        {
            EnsureLevelMapSubscription();
            return;
        }

        if (levelMapRoot == null)
        {
            Transform existing = transform.Find("LevelMapRoot");
            if (existing != null)
            {
                levelMapRoot = existing.gameObject;
                levelMapController = levelMapRoot.GetComponent<LevelMapController>();
            }
        }

        if (levelMapRoot == null)
        {
            levelMapRoot = new GameObject("LevelMapRoot", typeof(RectTransform));
            levelMapRoot.transform.SetParent(transform, false);
            RectTransform rt = levelMapRoot.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Tamamlanma/Duraklatma/Oyun Bitti panellerinin altında, ana menünün önünde dursun
            if (startPanel != null)
            {
                levelMapRoot.transform.SetSiblingIndex(startPanel.transform.GetSiblingIndex() + 1);
            }
        }

        if (levelMapController == null)
        {
            levelMapController = levelMapRoot.GetComponent<LevelMapController>();
            if (levelMapController == null)
            {
                levelMapController = levelMapRoot.AddComponent<LevelMapController>();
            }
        }

        levelMapController.ConfigureAssets(levelMapAssets, gameManager);
        levelMapController.ApplyLandmarkSprites(mapBiomeLandmarks);
        levelMapController.ApplyExtraLandmarkSprites(mapBiomeExtraLandmarks);
        levelMapController.ApplyBackdropSprites(mapBiomeBackdrops);
        levelMapController.ApplyMidgroundSprites(mapBiomeMidgrounds);
        levelMapController.ApplyPlanetaryMapAssets(mapPlanetaryAssets);
        levelMapController.ApplyStonePadSprites(stonePadUnlocked, stonePadCompleted, stonePadActive, stonePadLocked);
        EnsureLevelMapSubscription();
    }

    private void EnsureLevelMapSubscription()
    {
        if (levelMapController == null)
        {
            return;
        }

        if (subscribedLevelMapController != levelMapController)
        {
            if (subscribedLevelMapController != null)
            {
                subscribedLevelMapController.OnLevelStartRequested -= HandleLevelStartRequested;
            }
            subscribedLevelMapController = levelMapController;
            subscribedLevelMapController.OnLevelStartRequested += HandleLevelStartRequested;
        }
    }

    /// <summary>
    /// Seviye Sonu (Win), Süre Doldu (Loss), Duraklatma ve Oyun İçi HUD sunucularını kurar.
    /// </summary>
    private void EnsureLevelCompleteAndMapButtons()
    {
        if (levelCompleteExtrasBuilt)
        {
            return;
        }
        levelCompleteExtrasBuilt = true;

        TMP_FontAsset sharedFont = levelMapAssets.fontAsset != null
            ? levelMapAssets.fontAsset
            : (levelCompleteText != null ? levelCompleteText.font : (scoreText != null ? scoreText.font : null));

        // 1. Yenilenmiş Seviye Tamamlandı & Süre Doldu açılır ekranlarını kur
        EnsureEndScreenPresenter();

        // 2. Pofuduk Duraklatma ekranı sunucusunu kur
        EnsurePauseMenuPresenter();

        // 3. Pofuduk Oyun İçi HUD sunucusunu uygula
        EnsureInGameHudPresenter(sharedFont);

        // 4. 3B Akıllı Öğretici El kontrolcüsünü kur (karartmasız, dokunmayı asla engellemez)
        EnsureTutorialHandController(sharedFont);
    }

    private void EnsureTutorialHandController(TMP_FontAsset sharedFont)
    {
        if (tutorialHandController == null)
        {
            tutorialHandController = GetComponent<TutorialHandController>();
            if (tutorialHandController == null)
            {
                tutorialHandController = gameObject.AddComponent<TutorialHandController>();
            }
        }

        Transform canvasParent = topHudRoot != null ? topHudRoot.transform.parent : transform;
        BridgePuzzleManager bpm = FindFirstObjectByType<BridgePuzzleManager>();
        GridManager grid = FindFirstObjectByType<GridManager>();

        TMP_FontAsset promptFont = tutorialPromptFont != null ? tutorialPromptFont : sharedFont;
#if UNITY_EDITOR
        if (promptFont == sharedFont)
        {
            TMP_FontAsset fredoka = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Fredoka-Bold SDF.asset");
            if (fredoka != null) promptFont = fredoka;
        }
        Sprite bubbleSprite = tutorialSpeechBubbleSprite != null
            ? tutorialSpeechBubbleSprite
            : UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Puffy/ui_tutorial_speech_bubble.png");
#else
        Sprite bubbleSprite = tutorialSpeechBubbleSprite;
#endif

        tutorialHandController.ConfigureAndBuild(
            canvasParent,
            gameManager,
            bpm,
            grid,
            promptFont,
            tutorialHand3dSprite,
            tutorialTapRingSprite,
            tutorialHandTipUv,
            bubbleSprite);
    }

    private void EnsureEndScreenPresenter()
    {
        if (endScreenPresenter == null)
        {
            endScreenPresenter = GetComponent<EndScreenPresenter>();
            if (endScreenPresenter == null)
            {
                endScreenPresenter = gameObject.AddComponent<EndScreenPresenter>();
            }
        }

        endScreenPresenter.ConfigureAndBuild(levelCompletePanel, gameOverPanel, levelMapAssets, gameManager);
    }

    private void EnsurePauseMenuPresenter()
    {
        if (pausePanel == null)
        {
            return;
        }

        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = GetComponent<PauseMenuPresenter>();
            if (pauseMenuPresenter == null)
            {
                pauseMenuPresenter = gameObject.AddComponent<PauseMenuPresenter>();
            }
        }

        pauseMenuPresenter.ConfigureAndBuild(pausePanel, levelMapAssets, gameManager);
    }

    private void EnsureInGameHudPresenter(TMP_FontAsset sharedFont)
    {
        if (inGameHudPresenter == null)
        {
            inGameHudPresenter = GetComponent<InGameHudPresenter>();
            if (inGameHudPresenter == null)
            {
                inGameHudPresenter = gameObject.AddComponent<InGameHudPresenter>();
            }
        }

        inGameHudPresenter.ConfigureAndApply(topHudRoot, subHudRoot, sharedFont, levelText, remainingText);
    }

    /// <summary>
    /// SubHUD kombo alanını temizçe ortalar ve giriş ekranını modern StartScreenPresenter ile yeniler.
    /// </summary>
    private void EnsureHintAndStreakUI()
    {
        if (hintAndStreakBuilt)
        {
            return;
        }
        hintAndStreakBuilt = true;

        // İpucu butonu kaldırıldı: kombo metni SubHUD'ın merkezinde iki porselen kapsül arasında temiz durur
        if (comboText != null)
        {
            RectTransform comboRt = comboText.rectTransform;
            comboRt.anchorMin = new Vector2(0.5f, 0.5f);
            comboRt.anchorMax = new Vector2(0.5f, 0.5f);
            comboRt.pivot = new Vector2(0.5f, 0.5f);
            comboRt.sizeDelta = new Vector2(320f, 58f);
            comboRt.anchoredPosition = Vector2.zero;
            comboText.fontSize = 36f;
            comboText.enableAutoSizing = true;
            comboText.fontSizeMin = 22f;
            comboText.fontSizeMax = 36f;
            comboText.alignment = TextAlignmentOptions.Center;
        }

        // Giriş ekranını (StartPanel) 7 günlük ödül şeridi ve modern düzenle oluştur
        if (startPanel != null && startScreenPresenter == null)
        {
            startScreenPresenter = startPanel.GetComponent<StartScreenPresenter>();
            if (startScreenPresenter == null)
            {
                startScreenPresenter = startPanel.AddComponent<StartScreenPresenter>();
            }

            startScreenPresenter.ApplyPuffySprites(
                startPuffyEmerald,
                startPuffyBlue,
                startPuffyAmber,
                startPuffyHudPill,
                startIconCoin3d,
                startIconPlusAmber);

            startScreenPresenter.ApplyHeartSprites(
                startIconHeartFull,
                startIconHeartEmpty,
                startIconHeartBroken);

            startScreenPresenter.ApplyButtonIconSprites(
                startIconShop3d,
                startIconGift3d,
                startIconLevel3d,
                startIconStar3d,
                startIconCheck3d);

            startScreenPresenter.ApplyCloseButtonSprite(ResolveCloseButton3dSprite());

            startScreenPresenter.ConfigureAndBuild(
                startPanel,
                levelMapAssets,
                gameManager,
                playButton,
                howToPlayButton,
                startBestScoreText,
                startBestLevelText);
        }
    }

    private void HandleOutOfLives()
    {
        if (outOfLivesModal == null)
        {
            outOfLivesModal = GetComponent<OutOfLivesModalPresenter>();
            if (outOfLivesModal == null)
            {
                outOfLivesModal = gameObject.AddComponent<OutOfLivesModalPresenter>();
            }
            outOfLivesModal.ApplyPuffySprites(startPuffyEmerald, startPuffyBlue, startPuffyHudPill, startPuffyAmber);
            outOfLivesModal.ApplyHeartSprites(startIconHeartFull, startIconHeartEmpty, startIconHeartBroken);
            outOfLivesModal.ApplyCoinSprite(startIconCoin3d);
            outOfLivesModal.ApplyCoinPackSprites(packCoinsStack, packCoinsPouch, packCoinsChest);
            outOfLivesModal.ApplyCloseButtonSprite(ResolveCloseButton3dSprite());
        }

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        Transform targetParent = rootCanvas != null ? rootCanvas.transform : transform;
        outOfLivesModal.ShowLivesTab(targetParent);
    }

    private void HandleLevelStartRequested(int level)
    {
        if (gameManager == null || gameManager.CurrentState != GameState.LevelMap)
        {
            return;
        }

        EnsureLevelStartModal();

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        Transform targetParent = rootCanvas != null ? rootCanvas.transform : transform;
        levelStartModal.Show(targetParent, level);
    }

    private void HandleLevelStartConfirmed(int level)
    {
        gameManager?.StartLevel(level);
    }

    private void EnsureLevelStartModal()
    {
        if (levelStartModal == null)
        {
            levelStartModal = GetComponent<LevelStartModalPresenter>();
            if (levelStartModal == null)
            {
                levelStartModal = gameObject.AddComponent<LevelStartModalPresenter>();
            }
        }

        TMP_FontAsset sharedFont = levelMapAssets.fontAsset != null
            ? levelMapAssets.fontAsset
            : (levelCompleteText != null ? levelCompleteText.font : (scoreText != null ? scoreText.font : null));

        Sprite cardSprite = endScreenPresenter != null ? endScreenPresenter.PopupCardSprite : null;
        Sprite emeraldSprite = startPuffyEmerald != null ? startPuffyEmerald : levelMapAssets.btnEmeraldSprite;
        Sprite starFilled = (endScreenPresenter != null && endScreenPresenter.StarFilledSprite != null)
            ? endScreenPresenter.StarFilledSprite
            : levelMapAssets.iconStarFilledSprite;
        Sprite starEmpty = (endScreenPresenter != null && endScreenPresenter.StarEmptySprite != null)
            ? endScreenPresenter.StarEmptySprite
            : levelMapAssets.iconStarEmptySprite;
        Sprite crystalSprite = ResolveCrystalIconSprite();

        levelStartModal.Configure(
            cardSprite,
            emeraldSprite,
            starFilled,
            starEmpty,
            crystalSprite,
            sharedFont,
            HandleLevelStartConfirmed);
    }

    private Sprite ResolveCloseButton3dSprite()
    {
        if (startIconClose3d != null)
        {
            return startIconClose3d;
        }
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Puffy/ui_btn_close_3d.png");
#else
        return null;
#endif
    }

    private Sprite ResolveCrystalIconSprite()
    {
        GridManager grid = FindFirstObjectByType<GridManager>();
        if (grid != null && grid.DataNodeSprite != null)
        {
            return grid.DataNodeSprite;
        }

        if (CosmeticSkinSystem.TryGetSkinSprites("classic", out SkinSpriteSet classicSet) &&
            classicSet.dataNode != null)
        {
            return classicSet.dataNode;
        }

#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_data.png");
#else
        return null;
#endif
    }

    private void RefreshDailyStreakUI()
    {
        startScreenPresenter?.Refresh();
    }

    /// <summary>
    /// Ortak "Emin misin?" onay penceresini tüm diğer modalların üstünde açar.
    /// </summary>
    public bool ShowConfirmModal(ConfirmModalRequest request)
    {
        if (request == null)
        {
            return false;
        }

        EnsureConfirmModal();

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        Transform targetParent = rootCanvas != null ? rootCanvas.transform : transform;
        return confirmModal.TryShow(targetParent, request);
    }

    /// <summary>
    /// Aktif oyundan (HUD R veya Duraklatma TEKRAR) yeniden başlatma onayı ister.
    /// Onaylanırsa tam 1 Can düşülür ve bölüm sıfırlanır.
    /// </summary>
    public void RequestRestartWithConfirm()
    {
        if (gameManager == null)
        {
            return;
        }

        GameState state = gameManager.CurrentState;
        if (state != GameState.Playing && state != GameState.Paused)
        {
            gameManager.RestartCurrentLevel();
            return;
        }

        bool freezeGameplay = state == GameState.Playing;
        bool freezeReleased = false;
        if (freezeGameplay)
        {
            gameManager.PushModalFreeze();
        }

        void ReleaseFreezeOnce()
        {
            if (freezeGameplay && !freezeReleased)
            {
                freezeReleased = true;
                gameManager?.PopModalFreeze();
            }
        }

        bool shown = ShowConfirmModal(new ConfirmModalRequest
        {
            Title = "EMİN MİSİN?",
            Message = "Mevcut bölüm sıfırlanacak.\nYeniden başlatmak istiyor musun?",
            Callout = "1 Can kaybedeceksin!",
            IsWarningCallout = true,
            CalloutIcon = ConfirmCalloutIcon.BrokenHeart,
            CancelLabel = "VAZGEÇ",
            ConfirmLabel = "EVET",
            Style = ConfirmModalStyle.Restart,
            OnCancel = ReleaseFreezeOnce,
            OnConfirm = () =>
            {
                ReleaseFreezeOnce();
                LivesSystem.ConsumeLife();
                gameManager?.RestartCurrentLevel();
            }
        });

        if (!shown)
        {
            ReleaseFreezeOnce();
        }
    }

    /// <summary>
    /// Aktif oyundan (Duraklatma HARİTA) haritaya dönüş onayı ister.
    /// Onaylanırsa tam 1 Can düşülür ve seviye haritasına dönülür.
    /// </summary>
    public void RequestLeaveToMapWithConfirm()
    {
        if (gameManager == null)
        {
            return;
        }

        GameState state = gameManager.CurrentState;
        if (state != GameState.Playing && state != GameState.Paused)
        {
            gameManager.OpenLevelMap();
            return;
        }

        bool freezeGameplay = state == GameState.Playing;
        bool freezeReleased = false;
        if (freezeGameplay)
        {
            gameManager.PushModalFreeze();
        }

        void ReleaseFreezeOnce()
        {
            if (freezeGameplay && !freezeReleased)
            {
                freezeReleased = true;
                gameManager?.PopModalFreeze();
            }
        }

        bool shown = ShowConfirmModal(new ConfirmModalRequest
        {
            Title = "EMİN MİSİN?",
            Message = "Bölümdeki ilerlemen kaybolacak.\nHaritaya dönmek istiyor musun?",
            Callout = "1 Can kaybedeceksin!",
            IsWarningCallout = true,
            CalloutIcon = ConfirmCalloutIcon.BrokenHeart,
            CancelLabel = "VAZGEÇ",
            ConfirmLabel = "EVET",
            Style = ConfirmModalStyle.Leave,
            OnCancel = ReleaseFreezeOnce,
            OnConfirm = () =>
            {
                ReleaseFreezeOnce();
                LivesSystem.ConsumeLife();
                gameManager?.OpenLevelMap();
            }
        });

        if (!shown)
        {
            ReleaseFreezeOnce();
        }
    }

    /// <summary>
    /// Aktif oyundan (Duraklatma MENÜ) ana menüye dönüş onayı ister.
    /// Onaylanırsa tam 1 Can düşülür ve ana menüye dönülür.
    /// </summary>
    public void RequestLeaveToMainMenuWithConfirm()
    {
        if (gameManager == null)
        {
            return;
        }

        GameState state = gameManager.CurrentState;
        if (state != GameState.Playing && state != GameState.Paused)
        {
            gameManager.ReturnToMainMenu();
            return;
        }

        bool freezeGameplay = state == GameState.Playing;
        bool freezeReleased = false;
        if (freezeGameplay)
        {
            gameManager.PushModalFreeze();
        }

        void ReleaseFreezeOnce()
        {
            if (freezeGameplay && !freezeReleased)
            {
                freezeReleased = true;
                gameManager?.PopModalFreeze();
            }
        }

        bool shown = ShowConfirmModal(new ConfirmModalRequest
        {
            Title = "EMİN MİSİN?",
            Message = "Bölümdeki ilerlemen kaybolacak.\nAna menüye dönmek istiyor musun?",
            Callout = "1 Can kaybedeceksin!",
            IsWarningCallout = true,
            CalloutIcon = ConfirmCalloutIcon.BrokenHeart,
            CancelLabel = "VAZGEÇ",
            ConfirmLabel = "EVET",
            Style = ConfirmModalStyle.Leave,
            OnCancel = ReleaseFreezeOnce,
            OnConfirm = () =>
            {
                ReleaseFreezeOnce();
                LivesSystem.ConsumeLife();
                gameManager?.ReturnToMainMenu();
            }
        });

        if (!shown)
        {
            ReleaseFreezeOnce();
        }
    }

    private void EnsureConfirmModal()
    {
        if (confirmModal == null)
        {
            confirmModal = GetComponent<ConfirmModalPresenter>();
            if (confirmModal == null)
            {
                confirmModal = gameObject.AddComponent<ConfirmModalPresenter>();
            }
        }

        TMP_FontAsset sharedFont = levelMapAssets.fontAsset != null
            ? levelMapAssets.fontAsset
            : (levelCompleteText != null ? levelCompleteText.font : (scoreText != null ? scoreText.font : null));

        Sprite cardSprite = endScreenPresenter != null ? endScreenPresenter.PopupCardSprite : null;
        Sprite emeraldSprite = startPuffyEmerald != null
            ? startPuffyEmerald
            : (endScreenPresenter != null && endScreenPresenter.BtnPuffyEmeraldSprite != null
                ? endScreenPresenter.BtnPuffyEmeraldSprite
                : levelMapAssets.btnEmeraldSprite);
        Sprite blueSprite = startPuffyBlue != null
            ? startPuffyBlue
            : (endScreenPresenter != null && endScreenPresenter.BtnPuffyBlueSprite != null
                ? endScreenPresenter.BtnPuffyBlueSprite
                : levelMapAssets.btnBlueSprite);
        Sprite amberSprite = startPuffyAmber != null
            ? startPuffyAmber
            : (endScreenPresenter != null && endScreenPresenter.BtnPuffyAmberSprite != null
                ? endScreenPresenter.BtnPuffyAmberSprite
                : levelMapAssets.btnAmberSprite);
        Sprite coralSprite = endScreenPresenter != null ? endScreenPresenter.BtnPuffyCoralSprite : null;

        confirmModal.Configure(
            cardSprite,
            emeraldSprite,
            blueSprite,
            amberSprite,
            coralSprite,
            startIconHeartBroken,
            startIconCoin3d,
            sharedFont);
    }
}
