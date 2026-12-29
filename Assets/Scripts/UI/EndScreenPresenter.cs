using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Seviye Tamamlandı (Win) ve Süre Doldu (Loss) açılır ekranlarını Prizma Atölyesi
/// saten-porselen görsel diliyle, aktif biyom temasına uyumlu ve LitMotion v2 (unscaled time,
/// zero-GC) animasyonlarıyla oluşturan ve yöneten sunucu bileşeni.
/// </summary>
public class EndScreenPresenter : MonoBehaviour
{
    // Prizma Atölyesi saten-porselen renk paleti
    private static readonly Color ScrimColor = new Color(0.07f, 0.12f, 0.21f, 0.60f);
    private static readonly Color PorcelainCardFill = new Color(0.99f, 0.995f, 1.00f, 0.98f);
    private static readonly Color PorcelainCardBorder = new Color(0.78f, 0.86f, 0.94f, 1.00f);
    private static readonly Color InsetTileFill = new Color(0.945f, 0.965f, 0.985f, 1.00f);
    private static readonly Color InsetTileBorder = new Color(0.84f, 0.89f, 0.945f, 1.00f);
    private static readonly Color StarTrayFill = new Color(0.945f, 0.961f, 0.980f, 1.00f);
    private static readonly Color StarTrayBorder = new Color(0.85f, 0.90f, 0.955f, 1.00f);

    private static readonly Color TitleNavy = new Color(0.098f, 0.157f, 0.247f, 1.00f);
    private static readonly Color SubtitleSlate = new Color(0.376f, 0.447f, 0.533f, 1.00f); // #607288
    private static readonly Color SoftShadowColor = new Color(0.05f, 0.12f, 0.22f, 1.00f);

    private static readonly Color EmeraldFallback = new Color(0.14f, 0.74f, 0.52f, 1.00f);
    private static readonly Color EmeraldText = new Color(0.08f, 0.58f, 0.40f, 1.00f);
    private static readonly Color EmeraldPillBg = new Color(0.90f, 0.97f, 0.94f, 1.00f);
    private static readonly Color EmeraldPillBorder = new Color(0.68f, 0.89f, 0.81f, 1.00f);

    private static readonly Color BlueFallback = new Color(0.20f, 0.54f, 0.94f, 1.00f);
    private static readonly Color AmberFallback = new Color(0.95f, 0.64f, 0.16f, 1.00f);

    private static readonly Color RecordTitleAmber = new Color(0.886f, 0.533f, 0.086f, 1.00f);
    private static readonly Color RecordPillBg = new Color(1.00f, 0.953f, 0.820f, 1.00f);
    private static readonly Color RecordPillBorder = new Color(0.953f, 0.690f, 0.188f, 1.00f);
    private static readonly Color RecordPillText = new Color(0.580f, 0.320f, 0.020f, 1.00f);

    private static readonly Color TimeoutCoral = new Color(0.875f, 0.290f, 0.275f, 1.00f);
    private static readonly Color TimeoutMessageCoral = new Color(0.660f, 0.260f, 0.245f, 1.00f);

    private static readonly Color StarGoldFallback = new Color(1.00f, 0.78f, 0.16f, 1.00f);
    private static readonly Color StarEmptyFallback = new Color(0.76f, 0.82f, 0.89f, 0.78f);

    private static readonly float[] StarDelays = { 0.14f, 0.30f, 0.46f };
    private static readonly float[] StarTiltsZ = { 10f, 0f, -10f };

    // Zero-GC LitMotion statik bağlama delegeleri
    private static readonly Action<float, Image> ApplyImageAlphaAction = ApplyImageAlpha;
    private static readonly Action<float, CanvasGroup> ApplyCanvasGroupAlphaAction = ApplyCanvasGroupAlpha;
    private static readonly Action<int, TextMeshProUGUI> ApplyIntegerTextAction = ApplyIntegerText;

    [Header("3B Seramik Popup Sprite'ları (BoomLockEndScreensSetupTool ile atanır)")]
    [SerializeField] private Sprite popupCardSprite;
    public Sprite PopupCardSprite => popupCardSprite;
    [SerializeField] private Sprite victoryEmblemSprite;
    [SerializeField] private Sprite timeoutEmblemSprite;
    [SerializeField] private Sprite starFilledSprite;
    [SerializeField] private Sprite starEmptySprite;
    public Sprite StarFilledSprite => starFilledSprite;
    public Sprite StarEmptySprite => starEmptySprite;

    [Header("Pofuduk 3B UI Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite btnPuffyEmerald;
    [SerializeField] private Sprite btnPuffyBlue;
    [SerializeField] private Sprite btnPuffyAmber;
    [SerializeField] private Sprite btnPuffyCoral;
    public Sprite BtnPuffyEmeraldSprite => btnPuffyEmerald;
    public Sprite BtnPuffyBlueSprite => btnPuffyBlue;
    public Sprite BtnPuffyAmberSprite => btnPuffyAmber;
    public Sprite BtnPuffyCoralSprite => btnPuffyCoral;
    [SerializeField] private Sprite hudPillPuffy;
    [SerializeField] private Sprite iconScoreGem;
    [SerializeField] private Sprite iconBestTrophy;
    [SerializeField] private Sprite iconTimerClock;
    [SerializeField] private Sprite iconHeartFull;
    [SerializeField] private Sprite iconHeartEmpty;
    [SerializeField] private Sprite iconHeartBroken;
    [SerializeField] private Sprite iconCoin3d;

    private Image lossHeartIconImage;
    private TextMeshProUGUI lossLivesText;
    private Image winRewardCoinImage;

    private GameObject levelCompleteRootRef;
    private GameObject gameOverRootRef;
    private LevelMapVisualAssets mapAssets;
    private GameManager gameManager;
    private BiomeThemeController biomeThemeController;
    private TMP_FontAsset sharedFont;
    private bool isBuilt;

    // Prosedürel yedek sprite'lar (OnDestroy'da temizlenir)
    private Texture2D roundedRectTex;
    private Sprite roundedRectSprite;
    private Texture2D circleTex;
    private Sprite circleSprite;
    private Texture2D softShadowTex;
    private Sprite softShadowSprite;

    // Aktif LitMotion tanıtıcıları (sıfır bellek ayırmalı sabit dizi)
    private readonly MotionHandle[] activeMotions = new MotionHandle[24];
    private int activeMotionCount;

    // Seviye Tamamlandı (Win) UI referansları
    private Image winScrimImage;
    private RectTransform winAnimContainer;
    private CanvasGroup winCanvasGroup;
    private RectTransform winEmblemRect;
    private TextMeshProUGUI winBiomeSubtitleText;
    private TextMeshProUGUI winTitleText;
    private readonly RectTransform[] winStarRects = new RectTransform[3];
    private readonly Image[] winStarImages = new Image[3];
    private Image winBadgePillBorder;
    private Image winBadgePillFill;
    private TextMeshProUGUI winBadgePillText;
    private TextMeshProUGUI winScoreValueText;
    private TextMeshProUGUI winBestValueText;
    private TextMeshProUGUI winTimeValueText;
    private Button winPrimaryButton;
    private Image winPrimaryButtonImage;
    private TextMeshProUGUI winPrimaryButtonLabel;
    private Button winRetryButton;
    private Image winRetryButtonImage;
    private Button winMapButton;
    private Image winMapButtonImage;

    // Süre Doldu (Loss) UI referansları
    private Image lossScrimImage;
    private RectTransform lossAnimContainer;
    private CanvasGroup lossCanvasGroup;
    private RectTransform lossEmblemRect;
    private TextMeshProUGUI lossBiomeSubtitleText;
    private TextMeshProUGUI lossTitleText;
    private TextMeshProUGUI lossHintText;
    private TextMeshProUGUI lossScoreValueText;
    private Button lossPrimaryButton;
    private Image lossPrimaryButtonImage;
    private Button lossMapButton;
    private Image lossMapButtonImage;
    private Button lossMenuButton;
    private Image lossMenuButtonImage;

    // Önceden ayrılmış animasyon tamamlama delegeleri (zero-GC)
    private Action[] starSettleCallbacks;
    private Action lossWobbleStep2Callback;
    private Action lossWobbleStep3Callback;

    private void OnDisable()
    {
        CancelAllMotions();
    }

    private void OnDestroy()
    {
        CancelAllMotions();
        RemoveButtonListeners();
        DestroyProceduralAssets();
    }

    /// <summary>
    /// Seviye Tamamlandı ve Süre Doldu panellerini tek seferlik olarak kurar (idempotent).
    /// </summary>
    public void ConfigureAndBuild(
        GameObject levelCompleteRoot,
        GameObject gameOverRoot,
        LevelMapVisualAssets visualAssets,
        GameManager manager)
    {
        levelCompleteRootRef = levelCompleteRoot;
        gameOverRootRef = gameOverRoot;
        mapAssets = visualAssets;
        gameManager = manager;

        if (biomeThemeController == null)
        {
            biomeThemeController = FindFirstObjectByType<BiomeThemeController>(FindObjectsInactive.Include);
        }

        if (isBuilt)
        {
            return;
        }

        isBuilt = true;
        sharedFont = ResolveSharedFont(levelCompleteRoot, gameOverRoot, visualAssets.fontAsset);
        BuildProceduralSprites();
        PrepareCachedCallbacks();

        if (levelCompleteRootRef != null)
        {
            BuildWinModal(levelCompleteRootRef);
        }

        if (gameOverRootRef != null)
        {
            BuildLossModal(gameOverRootRef);
        }
    }

    /// <summary>
    /// Seviye Tamamlandı ekranını güncel biyom, yıldız ve skor verileriyle yeniler ve oynatır.
    /// </summary>
    public void ShowLevelComplete()
    {
        if (!isBuilt || levelCompleteRootRef == null)
        {
            return;
        }

        CancelAllMotions();

        int currentLevel = gameManager != null ? gameManager.CurrentLevel : 1;
        int earnedStars = gameManager != null ? Mathf.Clamp(gameManager.LastLevelStarsEarned, 1, 3) : 1;
        int currentScore = gameManager != null ? Mathf.Max(0, gameManager.CurrentScore) : 0;
        int bestScore = gameManager != null ? Mathf.Max(currentScore, gameManager.BestScore) : currentScore;
        int remainingSeconds = gameManager != null ? Mathf.CeilToInt(Mathf.Max(0f, gameManager.RemainingTime)) : 0;
        bool isNewRecord = gameManager != null && gameManager.IsNewRecordThisRun;
        bool isLastLevel = currentLevel >= LevelProgressionData.TotalLevels;

        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiomeForLevel(currentLevel);
        if (winBiomeSubtitleText != null)
        {
            winBiomeSubtitleText.text = $"{biome.name} · {currentLevel}";
            winBiomeSubtitleText.color = Color.Lerp(SubtitleSlate, biome.pathStripe, 0.12f);
        }

        if (winTitleText != null)
        {
            winTitleText.text = isLastLevel ? "BİTTİ!" : "HARİKA!";
        }

        // Yıldız sprite'larını ayarla
        Sprite filled = ResolveFilledStarSprite();
        Sprite empty = ResolveEmptyStarSprite();
        for (int i = 0; i < 3; i++)
        {
            Image starImg = winStarImages[i];
            if (starImg == null)
            {
                continue;
            }

            bool earned = i < earnedStars;
            if (earned)
            {
                starImg.sprite = filled;
                starImg.color = filled == circleSprite ? StarGoldFallback : Color.white;
            }
            else
            {
                starImg.sprite = empty;
                bool usingRealEmpty = starEmptySprite != null || mapAssets.iconStarEmptySprite != null;
                starImg.color = usingRealEmpty ? new Color(1f, 1f, 1f, 0.92f) : StarEmptyFallback;
            }
        }

        int coinsEarned = gameManager != null ? gameManager.LastLevelCoinsEarned : 0;

        // Rekor / Yıldız durum etiketi (kazanılan Prizma artık doğrudan ortadaki PRİZMA kartında gösterilir)
        if (winBadgePillBorder != null && winBadgePillFill != null && winBadgePillText != null)
        {
            if (winRewardCoinImage != null)
            {
                winRewardCoinImage.gameObject.SetActive(false);
            }

            if (isNewRecord)
            {
                winBadgePillBorder.color = RecordPillBorder;
                winBadgePillFill.color = RecordPillBg;
                winBadgePillText.color = RecordPillText;
                winBadgePillText.text = "YENİ REKOR";
            }
            else
            {
                winBadgePillBorder.color = EmeraldPillBorder;
                winBadgePillFill.color = EmeraldPillBg;
                winBadgePillText.color = EmeraldText;
                winBadgePillText.text = $"{earnedStars} / 3 YILDIZ";
            }
        }

        if (winScoreValueText != null)
        {
            winScoreValueText.SetText("{0}", 0);
        }

        if (winBestValueText != null)
        {
            if (coinsEarned > 0)
            {
                winBestValueText.SetText("+{0}", coinsEarned);
            }
            else
            {
                winBestValueText.SetText("0");
            }
        }

        if (winTimeValueText != null)
        {
            winTimeValueText.SetText("+{0} sn", remainingSeconds);
        }

        if (winPrimaryButtonLabel != null)
        {
            winPrimaryButtonLabel.text = isLastLevel ? "HARİTA" : $"SEVİYE {currentLevel + 1}";
        }

        ApplyBiomeButtonSkins(
            biome.index,
            winPrimaryButtonImage,
            winRetryButtonImage,
            winMapButtonImage,
            primaryIsEmerald: true,
            leftIsAmber: true,
            rightIsBlue: true,
            primaryPpu: 1.48f,
            leftPpu: 1.72f,
            rightPpu: 1.72f);

        PlayWinEntranceAnimations(earnedStars, currentScore);
    }

    /// <summary>
    /// Süre Doldu ekranını güncel biyom, kalan taş yönlendirmesi ve skorla yeniler ve oynatır.
    /// </summary>
    public void ShowGameOver()
    {
        if (!isBuilt || gameOverRootRef == null)
        {
            return;
        }

        CancelAllMotions();

        int currentLevel = gameManager != null ? gameManager.CurrentLevel : 1;
        int currentScore = gameManager != null ? Mathf.Max(0, gameManager.CurrentScore) : 0;
        int bestScore = gameManager != null ? Mathf.Max(currentScore, gameManager.BestScore) : currentScore;
        int remainingNodes = gameManager != null ? gameManager.RemainingDataNodes : 0;
        bool isNewRecord = gameManager != null && gameManager.IsNewRecordThisRun && currentScore > 0;

        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiomeForLevel(currentLevel);
        if (lossBiomeSubtitleText != null)
        {
            lossBiomeSubtitleText.text = $"{biome.name} · {currentLevel}";
            lossBiomeSubtitleText.color = SubtitleSlate;
        }

        if (lossTitleText != null)
        {
            lossTitleText.text = isNewRecord ? "YENİ REKOR" : "SÜRE BİTTİ";
            lossTitleText.color = isNewRecord ? RecordTitleAmber : TimeoutCoral;
        }

        if (lossHintText != null)
        {
            lossHintText.color = isNewRecord ? RecordPillText : TimeoutMessageCoral;

            if (remainingNodes == 1)
            {
                lossHintText.text = "1 taş kaldı";
            }
            else if (remainingNodes > 1)
            {
                lossHintText.text = $"{remainingNodes} taş kaldı";
            }
            else
            {
                lossHintText.text = "Bir daha dene";
            }
        }

        if (lossHeartIconImage != null)
        {
            Sprite hs = iconHeartBroken != null ? iconHeartBroken : iconHeartFull;
            if (hs != null)
            {
                lossHeartIconImage.sprite = hs;
                lossHeartIconImage.color = Color.white;
                lossHeartIconImage.gameObject.SetActive(true);
            }
            else
            {
                lossHeartIconImage.gameObject.SetActive(false);
            }
        }

        if (lossLivesText != null)
        {
            int livesLeft = LivesSystem.GetLives();
            lossLivesText.text = $"-1 CAN  ·  {livesLeft}/{LivesSystem.MaxLives}";
        }

        if (lossScoreValueText != null)
        {
            lossScoreValueText.SetText("{0}", 0);
        }

        ApplyBiomeButtonSkins(
            biome.index,
            lossPrimaryButtonImage,
            lossMapButtonImage,
            lossMenuButtonImage,
            primaryIsEmerald: true,
            leftIsAmber: false,
            rightIsBlue: false,
            primaryPpu: 1.42f,
            leftPpu: 1.65f,
            rightPpu: 1.65f);

        PlayLossEntranceAnimations(currentScore);
    }

    /// <summary>
    /// Aktif tüm açılır ekran animasyonlarını temiz bir şekilde iptal eder.
    /// </summary>
    public void HideAll()
    {
        CancelAllMotions();
    }

    private void BuildWinModal(GameObject rootObj)
    {
        DeactivateExistingChildren(rootObj.transform);
        winScrimImage = EnsureScrimBackdrop(rootObj);

        RectTransform safeArea = CreateRect("EndWinSafeArea", rootObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();

        // 940x1210 dengeli, ferah kapsayıcı: üst taşan 3B arma için güvenli boşluk bırakır
        RectTransform modalRoot = CreateRect("WinModalRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        modalRoot.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.91f, 0.86f, 940f, 1210f, 940f / 1210f);

        winAnimContainer = CreateRect("WinAnimContainer", modalRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        winCanvasGroup = winAnimContainer.gameObject.AddComponent<CanvasGroup>();

        // Seramik kart gölgesi ve gövdesi
        CreateSoftShadow("CardShadow", winAnimContainer, new Vector2(-0.045f, -0.032f), new Vector2(1.045f, 0.905f), 0.30f);
        RectTransform cardBody = CreatePopupCard("WinCardBody", winAnimContainer, new Vector2(0f, 0f), new Vector2(1f, 0.905f));

        // Kartın üst sınırından taşan 3B Zafer Arması
        CreateSoftShadow("EmblemShadow", winAnimContainer, new Vector2(0.340f, 0.784f), new Vector2(0.660f, 0.985f), 0.24f);
        winEmblemRect = CreateRect("VictoryEmblem", winAnimContainer, new Vector2(0.360f, 0.798f), new Vector2(0.640f, 1.000f), Vector2.zero, Vector2.zero);
        ConfigureEmblemImage(winEmblemRect, victoryEmblemSprite, EmeraldFallback, StarGoldFallback);

        // 1. Yumuşak kenarlıksız biyom alt başlığı
        winBiomeSubtitleText = CreateText("BiomeSubtitle", cardBody, "İlk Köprü · 1", 30f, SubtitleSlate, TextAlignmentOptions.Center, FontStyles.Bold, 20f, 32f, false);
        StretchRect(winBiomeSubtitleText.rectTransform, new Vector2(0.08f, 0.818f), new Vector2(0.92f, 0.876f));

        // 2. Ana zafer başlığı
        winTitleText = CreateText("WinTitle", cardBody, "HARİKA!", 58f, TitleNavy, TextAlignmentOptions.Center, FontStyles.Bold, 32f, 62f, false);
        StretchRect(winTitleText.rectTransform, new Vector2(0.05f, 0.734f), new Vector2(0.95f, 0.814f));

        // 3. 3B Yıldız Kemeri tepsisi
        RectTransform starTray = CreateRoundedPanel(
            "StarArchTray",
            cardBody,
            new Vector2(0.065f, 0.548f),
            new Vector2(0.935f, 0.724f),
            StarTrayFill,
            StarTrayBorder,
            3f,
            out _,
            out _);

        // Sol, Orta (daha büyük & yukarıda) ve Sağ yıldız yuvaları
        Vector2[] starMins =
        {
            new Vector2(0.095f, 0.11f),
            new Vector2(0.355f, 0.15f),
            new Vector2(0.665f, 0.11f)
        };
        Vector2[] starMaxs =
        {
            new Vector2(0.335f, 0.79f),
            new Vector2(0.645f, 0.96f),
            new Vector2(0.905f, 0.79f)
        };

        for (int i = 0; i < 3; i++)
        {
            RectTransform starRt = CreateRect($"Star_{i}", starTray, starMins[i], starMaxs[i], Vector2.zero, Vector2.zero);
            starRt.localEulerAngles = new Vector3(0f, 0f, StarTiltsZ[i]);
            Image starImg = starRt.gameObject.AddComponent<Image>();
            starImg.preserveAspect = true;
            starImg.raycastTarget = false;
            winStarRects[i] = starRt;
            winStarImages[i] = starImg;
        }

        // 4. Yıldız bazlı Prizma ödül kapsülü (3B altın para ikonu + kazanılan Prizma)
        RectTransform badgePill = CreateRoundedPanel(
            "RecordOrStarPill",
            cardBody,
            new Vector2(0.10f, 0.470f),
            new Vector2(0.90f, 0.540f),
            RecordPillBg,
            RecordPillBorder,
            2.8f,
            out winBadgePillBorder,
            out winBadgePillFill);

        RectTransform coinIconRt = CreateRect("RewardCoinIcon", badgePill, new Vector2(0.06f, 0.10f), new Vector2(0.20f, 0.90f), Vector2.zero, Vector2.zero);
        winRewardCoinImage = coinIconRt.gameObject.AddComponent<Image>();
        winRewardCoinImage.sprite = iconCoin3d;
        winRewardCoinImage.preserveAspect = true;
        winRewardCoinImage.color = Color.white;
        winRewardCoinImage.raycastTarget = false;
        winRewardCoinImage.gameObject.SetActive(iconCoin3d != null);

        winBadgePillText = CreateText("BadgeLabel", badgePill, "3 / 3 YILDIZ", 30f, EmeraldText, TextAlignmentOptions.Center, FontStyles.Bold, 18f, 34f, false);
        StretchRect(winBadgePillText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));

        // 5. 3 sütunlu pofuduk istatistik yastıkları (SKOR | PRİZMA | SÜRE)
        RectTransform statsRow = CreateRect("StatsRow", cardBody, new Vector2(0.052f, 0.330f), new Vector2(0.948f, 0.458f), Vector2.zero, Vector2.zero);
        Sprite scoreTrophySprite = iconBestTrophy != null ? iconBestTrophy : iconScoreGem;
        winScoreValueText = BuildPuffyStatTile(statsRow, "ScoreTile", "SKOR", "0", TitleNavy, scoreTrophySprite, new Vector2(0.000f, 0f), new Vector2(0.322f, 1f), true);
        winBestValueText = BuildPuffyStatTile(statsRow, "PrismRewardTile", "PRİZMA", "+0", RecordTitleAmber, iconCoin3d != null ? iconCoin3d : iconBestTrophy, new Vector2(0.339f, 0f), new Vector2(0.661f, 1f), true);
        winTimeValueText = BuildPuffyStatTile(statsRow, "TimeTile", "SÜRE", "+0 sn", EmeraldText, iconTimerClock, new Vector2(0.678f, 0f), new Vector2(1.000f, 1f), true);

        // 6. Başparmak bölgesinde ergonomik dolgun pofuduk aksiyon butonları
        winPrimaryButton = CreateActionButton(
            cardBody,
            "NextLevelButton",
            "DEVAM",
            new Vector2(0.058f, 0.178f),
            new Vector2(0.942f, 0.314f),
            btnPuffyEmerald != null ? btnPuffyEmerald : mapAssets.btnEmeraldSprite,
            EmeraldFallback,
            1.48f,
            34f,
            52f,
            out winPrimaryButtonImage,
            out winPrimaryButtonLabel);
        winPrimaryButton.onClick.AddListener(OnWinPrimaryClicked);

        winRetryButton = CreateActionButton(
            cardBody,
            "ReplayButton",
            "TEKRAR",
            new Vector2(0.058f, 0.044f),
            new Vector2(0.485f, 0.160f),
            btnPuffyAmber != null ? btnPuffyAmber : mapAssets.btnAmberSprite,
            AmberFallback,
            1.72f,
            28f,
            42f,
            out winRetryButtonImage,
            out _);
        winRetryButton.onClick.AddListener(OnWinReplayClicked);

        winMapButton = CreateActionButton(
            cardBody,
            "MapButton",
            "HARİTA",
            new Vector2(0.515f, 0.044f),
            new Vector2(0.942f, 0.160f),
            btnPuffyBlue != null ? btnPuffyBlue : mapAssets.btnBlueSprite,
            BlueFallback,
            1.72f,
            28f,
            42f,
            out winMapButtonImage,
            out _);
        winMapButton.onClick.AddListener(OnOpenMapClicked);
    }

    private void BuildLossModal(GameObject rootObj)
    {
        DeactivateExistingChildren(rootObj.transform);
        lossScrimImage = EnsureScrimBackdrop(rootObj);

        RectTransform safeArea = CreateRect("EndLossSafeArea", rootObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();

        // 940x1180 dengeli, ferah kapsayıcı: Win ekranıyla uyumlu, tüm öğeler net okunur
        RectTransform modalRoot = CreateRect("LossModalRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        modalRoot.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.91f, 0.85f, 940f, 1180f, 940f / 1180f);

        lossAnimContainer = CreateRect("LossAnimContainer", modalRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        lossCanvasGroup = lossAnimContainer.gameObject.AddComponent<CanvasGroup>();

        // Seramik kart gölgesi ve gövdesi
        CreateSoftShadow("CardShadow", lossAnimContainer, new Vector2(-0.045f, -0.032f), new Vector2(1.045f, 0.896f), 0.30f);
        RectTransform cardBody = CreatePopupCard("LossCardBody", lossAnimContainer, new Vector2(0f, 0f), new Vector2(1f, 0.896f));

        // Kartın üst sınırından taşan 3B Kum Saati Arması
        CreateSoftShadow("EmblemShadow", lossAnimContainer, new Vector2(0.335f, 0.784f), new Vector2(0.665f, 0.988f), 0.24f);
        lossEmblemRect = CreateRect("TimeoutEmblem", lossAnimContainer, new Vector2(0.355f, 0.798f), new Vector2(0.645f, 1.000f), Vector2.zero, Vector2.zero);
        ConfigureEmblemImage(lossEmblemRect, timeoutEmblemSprite, TimeoutCoral, AmberFallback);

        // 1. Kenarlıksız yumuşak biyom + seviye alt başlığı
        lossBiomeSubtitleText = CreateText("BiomeSubtitle", cardBody, "İlk Köprü · 1", 30f, SubtitleSlate, TextAlignmentOptions.Center, FontStyles.Bold, 20f, 32f, false);
        StretchRect(lossBiomeSubtitleText.rectTransform, new Vector2(0.08f, 0.834f), new Vector2(0.92f, 0.878f));

        // 2. Başlık (SÜRE BİTTİ / YENİ REKOR)
        lossTitleText = CreateText("LossTitle", cardBody, "SÜRE BİTTİ", 68f, TimeoutCoral, TextAlignmentOptions.Center, FontStyles.Bold, 40f, 72f, false);
        StretchRect(lossTitleText.rectTransform, new Vector2(0.05f, 0.742f), new Vector2(0.95f, 0.826f));

        // 3. Kutu karmaşası olmayan sıcak, kısa mesaj
        lossHintText = CreateText("LossHintText", cardBody, "Bir daha dene", 34f, TimeoutMessageCoral, TextAlignmentOptions.Center, FontStyles.Bold, 22f, 36f, false);
        StretchRect(lossHintText.rectTransform, new Vector2(0.08f, 0.684f), new Vector2(0.92f, 0.738f));

        // 4. Dolgun pofuduk -1 CAN kapsülü
        RectTransform lifeLossPill = CreateRect("LifeLossPill", cardBody, new Vector2(0.185f, 0.578f), new Vector2(0.815f, 0.672f), Vector2.zero, Vector2.zero);
        Image lifePillImg = lifeLossPill.gameObject.AddComponent<Image>();
        lifePillImg.sprite = hudPillPuffy != null ? hudPillPuffy : roundedRectSprite;
        lifePillImg.type = Image.Type.Sliced;
        lifePillImg.pixelsPerUnitMultiplier = hudPillPuffy != null ? 1.90f : 1f;
        lifePillImg.color = new Color(1f, 0.90f, 0.92f, 1f);
        lifePillImg.raycastTarget = false;

        RectTransform hIconRt = CreateRect("BrokenHeartIcon", lifeLossPill, new Vector2(0.06f, 0.15f), new Vector2(0.25f, 0.91f), Vector2.zero, Vector2.zero);
        lossHeartIconImage = hIconRt.gameObject.AddComponent<Image>();
        lossHeartIconImage.preserveAspect = true;
        lossHeartIconImage.raycastTarget = false;

        lossLivesText = CreateText("LossLivesText", lifeLossPill, "-1 CAN  ·  4/5", 36f, TimeoutCoral, TextAlignmentOptions.Center, FontStyles.Bold, 22f, 38f, false);
        StretchRect(lossLivesText.rectTransform, new Vector2(0.25f, 0.18f), new Vector2(0.94f, 0.90f));

        // 5. Tekli, ortalanmış ferah pofuduk SKOR yastığı (kupa ikonlu)
        RectTransform statsRow = CreateRect("StatsRow", cardBody, new Vector2(0.058f, 0.392f), new Vector2(0.942f, 0.558f), Vector2.zero, Vector2.zero);
        Sprite lossScoreTrophy = iconBestTrophy != null ? iconBestTrophy : iconScoreGem;
        lossScoreValueText = BuildPuffyStatTile(statsRow, "RunScoreTile", "SKOR", "0", TitleNavy, lossScoreTrophy, new Vector2(0.145f, 0f), new Vector2(0.855f, 1f), false);

        // 6. Başparmak bölgesinde dolgun, pofuduk aksiyon butonları
        lossPrimaryButton = CreateActionButton(
            cardBody,
            "RetryButton",
            "TEKRAR",
            new Vector2(0.058f, 0.208f),
            new Vector2(0.942f, 0.358f),
            btnPuffyEmerald != null ? btnPuffyEmerald : mapAssets.btnEmeraldSprite,
            EmeraldFallback,
            1.42f,
            36f,
            54f,
            out lossPrimaryButtonImage,
            out _);
        lossPrimaryButton.onClick.AddListener(OnLossRetryClicked);

        lossMapButton = CreateActionButton(
            cardBody,
            "LossMapButton",
            "HARİTA",
            new Vector2(0.058f, 0.058f),
            new Vector2(0.485f, 0.186f),
            btnPuffyBlue != null ? btnPuffyBlue : mapAssets.btnBlueSprite,
            BlueFallback,
            1.65f,
            28f,
            44f,
            out lossMapButtonImage,
            out _);
        lossMapButton.onClick.AddListener(OnOpenMapClicked);

        lossMenuButton = CreateActionButton(
            cardBody,
            "LossMenuButton",
            "MENÜ",
            new Vector2(0.515f, 0.058f),
            new Vector2(0.942f, 0.186f),
            btnPuffyCoral != null ? btnPuffyCoral : (btnPuffyAmber != null ? btnPuffyAmber : mapAssets.btnAmberSprite),
            AmberFallback,
            1.65f,
            28f,
            44f,
            out lossMenuButtonImage,
            out _);
        lossMenuButton.onClick.AddListener(OnReturnToMenuClicked);
    }

    private void PlayWinEntranceAnimations(int earnedStars, int targetScore)
    {
        if (winScrimImage != null)
        {
            Color c = ScrimColor;
            c.a = 0f;
            winScrimImage.color = c;
            TrackMotion(LMotion.Create(0f, ScrimColor.a, 0.22f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(winScrimImage, ApplyImageAlphaAction));
        }

        if (winCanvasGroup != null)
        {
            winCanvasGroup.alpha = 0f;
            TrackMotion(LMotion.Create(0f, 1f, 0.22f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(winCanvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (winAnimContainer != null)
        {
            winAnimContainer.localScale = new Vector3(0.84f, 0.84f, 1f);
            winAnimContainer.anchoredPosition = new Vector2(0f, -36f);

            TrackMotion(LMotion.Create(new Vector3(0.84f, 0.84f, 1f), Vector3.one, 0.34f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(winAnimContainer));

            TrackMotion(LMotion.Create(-36f, 0f, 0.34f)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPositionY(winAnimContainer));
        }

        if (winEmblemRect != null)
        {
            winEmblemRect.localScale = new Vector3(0.65f, 0.65f, 1f);
            TrackMotion(LMotion.Create(new Vector3(0.65f, 0.65f, 1f), Vector3.one, 0.38f)
                .WithDelay(0.06f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(winEmblemRect));
        }

        // 3 yıldız sıralı sıçrama (0.14s, 0.30s, 0.46s) + kazanılan her yıldızda hafif titreşim
        for (int i = 0; i < 3; i++)
        {
            RectTransform starRt = winStarRects[i];
            if (starRt == null)
            {
                continue;
            }

            float delay = StarDelays[i];
            if (i < earnedStars)
            {
                starRt.localScale = Vector3.zero;
                TrackMotion(LMotion.Create(Vector3.zero, new Vector3(1.22f, 1.22f, 1f), 0.18f)
                    .WithDelay(delay)
                    .WithEase(Ease.OutBack)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .WithOnComplete(starSettleCallbacks[i])
                    .BindToLocalScale(starRt));
            }
            else
            {
                starRt.localScale = new Vector3(0.72f, 0.72f, 1f);
                TrackMotion(LMotion.Create(new Vector3(0.72f, 0.72f, 1f), Vector3.one, 0.22f)
                    .WithDelay(delay)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                    .BindToLocalScale(starRt));
            }
        }

        // Skor sayacı akıcı artış animasyonu (0 -> CurrentScore)
        if (winScoreValueText != null && targetScore > 0)
        {
            TrackMotion(LMotion.Create(0, targetScore, 0.55f)
                .WithDelay(0.16f)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(winScoreValueText, ApplyIntegerTextAction));
        }
    }

    private void PlayLossEntranceAnimations(int targetScore)
    {
        if (lossScrimImage != null)
        {
            Color c = ScrimColor;
            c.a = 0f;
            lossScrimImage.color = c;
            TrackMotion(LMotion.Create(0f, ScrimColor.a, 0.22f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(lossScrimImage, ApplyImageAlphaAction));
        }

        if (lossCanvasGroup != null)
        {
            lossCanvasGroup.alpha = 0f;
            TrackMotion(LMotion.Create(0f, 1f, 0.22f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(lossCanvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (lossAnimContainer != null)
        {
            lossAnimContainer.localScale = new Vector3(0.88f, 0.88f, 1f);
            lossAnimContainer.anchoredPosition = new Vector2(0f, -28f);

            TrackMotion(LMotion.Create(new Vector3(0.88f, 0.88f, 1f), Vector3.one, 0.30f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(lossAnimContainer));

            TrackMotion(LMotion.Create(-28f, 0f, 0.30f)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPositionY(lossAnimContainer));
        }

        // Kum saati nazik sallanma (+8° -> -6° -> 0°)
        if (lossEmblemRect != null)
        {
            lossEmblemRect.localScale = new Vector3(0.74f, 0.74f, 1f);
            lossEmblemRect.localEulerAngles = Vector3.zero;

            TrackMotion(LMotion.Create(new Vector3(0.74f, 0.74f, 1f), Vector3.one, 0.32f)
                .WithDelay(0.05f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(lossEmblemRect));

            TrackMotion(LMotion.Create(0f, 8f, 0.16f)
                .WithDelay(0.12f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(lossWobbleStep2Callback)
                .BindToLocalEulerAnglesZ(lossEmblemRect));
        }

        if (lossScoreValueText != null && targetScore > 0)
        {
            TrackMotion(LMotion.Create(0, targetScore, 0.42f)
                .WithDelay(0.14f)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(lossScoreValueText, ApplyIntegerTextAction));
        }
    }

    private void PrepareCachedCallbacks()
    {
        starSettleCallbacks = new Action[3];
        for (int i = 0; i < 3; i++)
        {
            int starIndex = i;
            starSettleCallbacks[i] = () => OnStarPopPeakReached(starIndex);
        }

        lossWobbleStep2Callback = OnLossWobbleStep2;
        lossWobbleStep3Callback = OnLossWobbleStep3;
    }

    private void OnStarPopPeakReached(int starIndex)
    {
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }

        RectTransform starRt = winStarRects[starIndex];
        if (starRt == null)
        {
            return;
        }

        TrackMotion(LMotion.Create(new Vector3(1.22f, 1.22f, 1f), Vector3.one, 0.14f)
            .WithEase(Ease.InOutQuad)
            .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
            .BindToLocalScale(starRt));
    }

    private void OnLossWobbleStep2()
    {
        if (lossEmblemRect == null)
        {
            return;
        }

        TrackMotion(LMotion.Create(8f, -6f, 0.22f)
            .WithEase(Ease.InOutSine)
            .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
            .WithOnComplete(lossWobbleStep3Callback)
            .BindToLocalEulerAnglesZ(lossEmblemRect));
    }

    private void OnLossWobbleStep3()
    {
        if (lossEmblemRect == null)
        {
            return;
        }

        TrackMotion(LMotion.Create(-6f, 0f, 0.18f)
            .WithEase(Ease.OutQuad)
            .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
            .BindToLocalEulerAnglesZ(lossEmblemRect));
    }

    private void ApplyBiomeButtonSkins(
        int biomeIndex,
        Image primaryImg,
        Image leftImg,
        Image rightImg,
        bool primaryIsEmerald,
        bool leftIsAmber,
        bool rightIsBlue,
        float primaryPpu,
        float leftPpu,
        float rightPpu)
    {
        Sprite emerald = btnPuffyEmerald != null ? btnPuffyEmerald : mapAssets.btnEmeraldSprite;
        Sprite blue = btnPuffyBlue != null ? btnPuffyBlue : mapAssets.btnBlueSprite;
        Sprite amber = btnPuffyAmber != null ? btnPuffyAmber : mapAssets.btnAmberSprite;

        // Pofuduk 3B sprite'lar atanmamışsa biyom paketini yedek olarak kullan
        bool hasAnyPuffy = btnPuffyEmerald != null || btnPuffyBlue != null || btnPuffyAmber != null || btnPuffyCoral != null;
        if (!hasAnyPuffy && biomeThemeController != null && biomeThemeController.TryGetBiomeSprites(biomeIndex, out BiomeThemeController.BiomeSpritePack pack))
        {
            if (pack.btnEmerald != null) emerald = pack.btnEmerald;
            if (pack.btnBlue != null) blue = pack.btnBlue;
            if (pack.btnAmber != null) amber = pack.btnAmber;
        }

        Sprite primarySprite = primaryIsEmerald ? emerald : blue;
        Color primaryFallback = primaryIsEmerald ? EmeraldFallback : BlueFallback;
        ApplyButtonSprite(primaryImg, primarySprite, primaryFallback, primaryPpu);

        Sprite leftSprite = leftIsAmber ? amber : blue;
        Color leftFallback = leftIsAmber ? AmberFallback : BlueFallback;
        ApplyButtonSprite(leftImg, leftSprite, leftFallback, leftPpu);

        Sprite rightSprite = rightIsBlue ? blue : (btnPuffyCoral != null ? btnPuffyCoral : amber);
        Color rightFallback = rightIsBlue ? BlueFallback : (btnPuffyCoral != null ? TimeoutCoral : AmberFallback);
        ApplyButtonSprite(rightImg, rightSprite, rightFallback, rightPpu);
    }

    private void ApplyButtonSprite(Image img, Sprite sprite, Color fallbackColor, float ppuMultiplier)
    {
        if (img == null)
        {
            return;
        }

        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = Color.white;
        }
        else
        {
            img.sprite = roundedRectSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = fallbackColor;
        }
    }

    private static void ApplyBiomePillStyle(
        Image borderImg,
        Image fillImg,
        TextMeshProUGUI label,
        LevelProgressionData.BiomeTheme biome,
        string text)
    {
        if (fillImg != null)
        {
            Color tintFill = Color.Lerp(biome.skyTop, Color.white, 0.25f);
            tintFill.a = 1f;
            fillImg.color = tintFill;
        }

        if (borderImg != null)
        {
            Color tintBorder = Color.Lerp(biome.pathStripe, biome.pathBorder, 0.35f);
            tintBorder.a = 0.92f;
            borderImg.color = tintBorder;
        }

        if (label != null)
        {
            label.text = text;
            label.color = Color.Lerp(TitleNavy, biome.pathStripe, 0.14f);
        }
    }

    private Sprite ResolveFilledStarSprite()
    {
        if (starFilledSprite != null) return starFilledSprite;
        if (mapAssets.iconStarFilledSprite != null) return mapAssets.iconStarFilledSprite;
        return circleSprite;
    }

    private Sprite ResolveEmptyStarSprite()
    {
        if (starEmptySprite != null) return starEmptySprite;
        if (mapAssets.iconStarEmptySprite != null) return mapAssets.iconStarEmptySprite;
        if (starFilledSprite != null) return starFilledSprite;
        if (mapAssets.iconStarFilledSprite != null) return mapAssets.iconStarFilledSprite;
        return circleSprite;
    }

    private void OnWinPrimaryClicked()
    {
        gameManager?.StartNextLevel();
    }

    private void OnWinReplayClicked()
    {
        gameManager?.RestartCurrentLevel();
    }

    private void OnLossRetryClicked()
    {
        if (gameManager != null)
        {
            gameManager.StartLevel(gameManager.CurrentLevel);
        }
    }

    private void OnOpenMapClicked()
    {
        gameManager?.OpenLevelMap();
    }

    private void OnReturnToMenuClicked()
    {
        gameManager?.ReturnToMainMenu();
    }

    private void RemoveButtonListeners()
    {
        if (winPrimaryButton != null) winPrimaryButton.onClick.RemoveListener(OnWinPrimaryClicked);
        if (winRetryButton != null) winRetryButton.onClick.RemoveListener(OnWinReplayClicked);
        if (winMapButton != null) winMapButton.onClick.RemoveListener(OnOpenMapClicked);
        if (lossPrimaryButton != null) lossPrimaryButton.onClick.RemoveListener(OnLossRetryClicked);
        if (lossMapButton != null) lossMapButton.onClick.RemoveListener(OnOpenMapClicked);
        if (lossMenuButton != null) lossMenuButton.onClick.RemoveListener(OnReturnToMenuClicked);
    }

    private void TrackMotion(MotionHandle handle)
    {
        if (activeMotionCount < activeMotions.Length)
        {
            activeMotions[activeMotionCount++] = handle;
            return;
        }

        // Dizi dolarsa tamamlanmış bir yuvayı yeniden kullan
        for (int i = 0; i < activeMotions.Length; i++)
        {
            if (!activeMotions[i].IsActive())
            {
                activeMotions[i] = handle;
                return;
            }
        }
    }

    private void CancelAllMotions()
    {
        for (int i = 0; i < activeMotionCount; i++)
        {
            if (activeMotions[i].IsActive())
            {
                activeMotions[i].Cancel();
            }
            activeMotions[i] = default;
        }

        activeMotionCount = 0;
    }

    private RectTransform CreatePopupCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        if (popupCardSprite != null)
        {
            RectTransform cardRt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image cardImg = cardRt.gameObject.AddComponent<Image>();
            cardImg.sprite = popupCardSprite;
            cardImg.type = popupCardSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;
            return cardRt;
        }

        return CreateRoundedPanel(name, parent, anchorMin, anchorMax, PorcelainCardFill, PorcelainCardBorder, 4f, out _, out _);
    }

    private void ConfigureEmblemImage(RectTransform emblemRect, Sprite sprite, Color fallbackOuter, Color fallbackInner)
    {
        if (sprite != null)
        {
            Image img = emblemRect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return;
        }

        // Yedek seramik madalyon (sprite henüz atanmamışsa)
        Image outer = emblemRect.gameObject.AddComponent<Image>();
        outer.sprite = circleSprite;
        outer.preserveAspect = true;
        outer.color = PorcelainCardFill;
        outer.raycastTarget = false;

        RectTransform ring = CreateRect("FallbackRing", emblemRect, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
        Image ringImg = ring.gameObject.AddComponent<Image>();
        ringImg.sprite = circleSprite;
        ringImg.preserveAspect = true;
        ringImg.color = fallbackOuter;
        ringImg.raycastTarget = false;

        RectTransform core = CreateRect("FallbackCore", ring, new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f), Vector2.zero, Vector2.zero);
        Image coreImg = core.gameObject.AddComponent<Image>();
        coreImg.sprite = circleSprite;
        coreImg.preserveAspect = true;
        coreImg.color = fallbackInner;
        coreImg.raycastTarget = false;
    }

    private TextMeshProUGUI BuildPuffyStatTile(
        Transform parent,
        string name,
        string caption,
        string initialValue,
        Color valueColor,
        Sprite iconSprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool compactThreeColumn)
    {
        RectTransform tile;
        if (hudPillPuffy != null)
        {
            tile = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image bg = tile.gameObject.AddComponent<Image>();
            bg.sprite = hudPillPuffy;
            bg.type = hudPillPuffy.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            bg.pixelsPerUnitMultiplier = compactThreeColumn ? 1.45f : 1.25f;
            bg.color = Color.white;
            bg.raycastTarget = false;
        }
        else
        {
            tile = CreateRoundedPanel(name, parent, anchorMin, anchorMax, InsetTileFill, InsetTileBorder, 2.5f, out _, out _);
        }

        bool hasIcon = iconSprite != null;
        if (hasIcon)
        {
            RectTransform iconRt = CreateRect(
                "Icon",
                tile,
                compactThreeColumn ? new Vector2(0.055f, 0.14f) : new Vector2(0.065f, 0.14f),
                compactThreeColumn ? new Vector2(0.330f, 0.90f) : new Vector2(0.370f, 0.90f),
                Vector2.zero,
                Vector2.zero);
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;
        }

        float leftAnchor = hasIcon ? (compactThreeColumn ? 0.340f : 0.385f) : 0.06f;
        TextAlignmentOptions align = hasIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;

        TextMeshProUGUI captionTxt = CreateText(
            "Caption",
            tile,
            caption,
            compactThreeColumn ? 24f : 29f,
            SubtitleSlate,
            align,
            FontStyles.Bold,
            compactThreeColumn ? 16f : 20f,
            compactThreeColumn ? 26f : 31f,
            false);
        StretchRect(captionTxt.rectTransform, new Vector2(leftAnchor, 0.57f), new Vector2(0.94f, 0.90f));

        TextMeshProUGUI valueTxt = CreateText(
            "Value",
            tile,
            initialValue,
            compactThreeColumn ? 44f : 58f,
            valueColor,
            align,
            FontStyles.Bold,
            compactThreeColumn ? 26f : 34f,
            compactThreeColumn ? 48f : 62f,
            false);
        StretchRect(valueTxt.rectTransform, new Vector2(leftAnchor, 0.13f), new Vector2(0.94f, 0.61f));

        return valueTxt;
    }

    private Button CreateActionButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Sprite bgSprite,
        Color fallbackColor,
        float ppuMultiplier,
        float minFontSize,
        float maxFontSize,
        out Image buttonImage,
        out TextMeshProUGUI labelText)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        buttonImage = rt.gameObject.AddComponent<Image>();
        ApplyButtonSprite(buttonImage, bgSprite, fallbackColor, ppuMultiplier);

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = buttonImage;
        btn.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<ButtonPressBounce>();

        labelText = CreateText("Label", rt, label, maxFontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, minFontSize, maxFontSize, false);
        RectTransform txtRt = labelText.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        // Block Blast pofuduk butonun ince alt dudağını telafi ederek yazıyı optik ortala ve net gölge uygula
        txtRt.offsetMin = new Vector2(16f, 10f);
        txtRt.offsetMax = new Vector2(-16f, -4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(labelText);

        return btn;
    }

    private RectTransform CreateRoundedPanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color fillColor,
        Color borderColor,
        float borderInset,
        out Image outerImg,
        out Image innerImg)
    {
        RectTransform root = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        outerImg = root.gameObject.AddComponent<Image>();
        outerImg.sprite = roundedRectSprite;
        outerImg.type = Image.Type.Sliced;
        outerImg.raycastTarget = false;

        if (borderInset > 0.01f && borderColor.a > 0.01f)
        {
            outerImg.color = borderColor;
            RectTransform inner = CreateRect(
                "Fill",
                root,
                Vector2.zero,
                Vector2.one,
                new Vector2(borderInset, borderInset),
                new Vector2(-borderInset, -borderInset));
            innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.sprite = roundedRectSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = fillColor;
            innerImg.raycastTarget = false;
        }
        else
        {
            outerImg.color = fillColor;
            innerImg = outerImg;
        }

        return root;
    }

    private void CreateSoftShadow(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float alpha)
    {
        RectTransform shadowRect = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image shadowImg = shadowRect.gameObject.AddComponent<Image>();
        shadowImg.sprite = softShadowSprite;
        shadowImg.color = new Color(SoftShadowColor.r, SoftShadowColor.g, SoftShadowColor.b, alpha);
        shadowImg.raycastTarget = false;
    }

    private TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        FontStyles style,
        float minAutoSize,
        float maxAutoSize,
        bool allowWrapping)
    {
        RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minAutoSize;
        tmp.fontSizeMax = maxAutoSize;
        tmp.textWrappingMode = allowWrapping ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        if (sharedFont != null)
        {
            tmp.font = sharedFont;
        }

        return tmp;
    }

    private static Image EnsureScrimBackdrop(GameObject rootObj)
    {
        Image img = rootObj.GetComponent<Image>();
        if (img == null)
        {
            img = rootObj.AddComponent<Image>();
        }

        img.sprite = null;
        img.color = ScrimColor;
        img.raycastTarget = true;
        return img;
    }

    private static void DeactivateExistingChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child != null)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private static TMP_FontAsset ResolveSharedFont(GameObject winRoot, GameObject lossRoot, TMP_FontAsset preferredFont)
    {
        if (preferredFont != null)
        {
            return preferredFont;
        }

        if (winRoot != null)
        {
            TextMeshProUGUI existing = winRoot.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existing != null && existing.font != null)
            {
                return existing.font;
            }
        }

        if (lossRoot != null)
        {
            TextMeshProUGUI existing = lossRoot.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existing != null && existing.font != null)
            {
                return existing.font;
            }
        }

        return null;
    }

    private static RectTransform CreateRect(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static void StretchRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void ApplyImageAlpha(float alpha, Image target)
    {
        if (target == null)
        {
            return;
        }

        Color c = target.color;
        c.a = alpha;
        target.color = c;
    }

    private static void ApplyCanvasGroupAlpha(float alpha, CanvasGroup target)
    {
        if (target != null)
        {
            target.alpha = alpha;
        }
    }

    private static void ApplyIntegerText(int value, TextMeshProUGUI target)
    {
        if (target != null)
        {
            target.SetText("{0}", value);
        }
    }

    private void BuildProceduralSprites()
    {
        roundedRectTex = CreateRoundedRectTexture(64, 18f);
        roundedRectSprite = Sprite.Create(
            roundedRectTex,
            new Rect(0f, 0f, 64f, 64f),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(20f, 20f, 20f, 20f));

        circleTex = CreateCircleTexture(64);
        circleSprite = Sprite.Create(circleTex, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);

        softShadowTex = CreateSoftShadowTexture(64);
        softShadowSprite = Sprite.Create(softShadowTex, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
    }

    private void DestroyProceduralAssets()
    {
        DestroyUnityObject(ref roundedRectSprite);
        DestroyUnityObject(ref roundedRectTex);
        DestroyUnityObject(ref circleSprite);
        DestroyUnityObject(ref circleTex);
        DestroyUnityObject(ref softShadowSprite);
        DestroyUnityObject(ref softShadowTex);
    }

    private static void DestroyUnityObject<T>(ref T obj) where T : UnityEngine.Object
    {
        if (obj != null)
        {
            Destroy(obj);
            obj = null;
        }
    }

    private static Texture2D CreateRoundedRectTexture(int size, float radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        float innerHalf = half - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - innerHalf;
                float py = Mathf.Abs(y - half) - innerHalf;
                float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                    + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                float alpha = Mathf.Clamp01(0.5f - dist);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D CreateCircleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D CreateSoftShadowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center) / center;
                float ny = (y - center) / center;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha *= alpha;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }
}
