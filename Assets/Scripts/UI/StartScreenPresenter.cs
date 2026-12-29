using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü (StartPanel) ekranını çalışma anında Prizma Atölyesi estetiğiyle
/// modern, dokunsal ve 7 günlük giriş ödülü şeridi / etkileşimli ödül penceresi içeren
/// mobil arayüze dönüştüren sunucu (presenter) bileşeni.
/// </summary>
public class StartScreenPresenter : MonoBehaviour
{
    private const int DefaultCycleLength = 7;
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    // Prizma Atölyesi renk paleti (aydınlık porselen-teal stüdyo estetiği)
    private static readonly Color SlateNavy = new Color(0.09f, 0.17f, 0.29f, 1f);
    private static readonly Color SlateMuted = new Color(0.34f, 0.44f, 0.56f, 1f);
    private static readonly Color GlassDark = new Color(0.08f, 0.19f, 0.30f, 0.88f);
    private static readonly Color GlassDarkBorder = new Color(1.00f, 1.00f, 1.00f, 0.22f);
    private static readonly Color PorcelainWhite = new Color(1.00f, 1.00f, 1.00f, 0.94f);
    private static readonly Color PorcelainSoft = new Color(0.95f, 0.98f, 1.00f, 0.88f);
    private static readonly Color PorcelainBorder = new Color(0.76f, 0.86f, 0.94f, 0.95f);
    private static readonly Color RoyalBlue = new Color(0.11f, 0.44f, 0.90f, 1f);
    private static readonly Color RoyalBlueDeep = new Color(0.06f, 0.23f, 0.56f, 0.85f);
    private static readonly Color EmeraldMain = new Color(0.12f, 0.74f, 0.51f, 1f);
    private static readonly Color EmeraldLip = new Color(0.06f, 0.49f, 0.34f, 1f);
    private static readonly Color EmeraldSoftBg = new Color(0.87f, 0.97f, 0.93f, 1f);
    private static readonly Color EmeraldBorder = new Color(0.24f, 0.78f, 0.57f, 1f);
    private static readonly Color AmberGold = new Color(0.98f, 0.68f, 0.14f, 1f);
    private static readonly Color AmberGoldLip = new Color(0.76f, 0.45f, 0.05f, 1f);
    private static readonly Color AmberCreamBg = new Color(1.00f, 0.97f, 0.88f, 1f);
    private static readonly Color GrandPrizeBg = new Color(1.00f, 0.93f, 0.72f, 1f);
    private static readonly Color CoralAccent = new Color(0.98f, 0.33f, 0.36f, 1f);
    private static readonly Color UpcomingCardBg = new Color(0.92f, 0.95f, 0.98f, 0.96f);
    private static readonly Color UpcomingBorder = new Color(0.80f, 0.86f, 0.92f, 1f);
    private static readonly Color DisabledSlate = new Color(0.68f, 0.74f, 0.81f, 1f);
    private static readonly Color DisabledSlateLip = new Color(0.50f, 0.56f, 0.63f, 1f);
    private static readonly Color ModalScrimColor = new Color(0.06f, 0.12f, 0.22f, 0.58f);
    private static readonly Color TealPillBg = new Color(0.07f, 0.27f, 0.36f, 0.86f);
    private static readonly Color SoftShadowColor = new Color(0.05f, 0.14f, 0.26f, 0.18f);

    [Header("Pofuduk 3B UI Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite puffyEmeraldSprite;
    [SerializeField] private Sprite puffyBlueSprite;
    [SerializeField] private Sprite puffyAmberSprite;
    [SerializeField] private Sprite puffyHudPillSprite;
    [SerializeField] private Sprite iconCoin3dSprite;
    [SerializeField] private Sprite iconPlusAmberSprite;
    [SerializeField] private Sprite iconShop3dSprite;
    [SerializeField] private Sprite iconGift3dSprite;
    [SerializeField] private Sprite iconLevel3dSprite;
    [SerializeField] private Sprite iconStar3dSprite;

    private sealed class DayCardRefs
    {
        public RectTransform root;
        public Image borderImage;
        public Image faceImage;
        public TextMeshProUGUI dayLabel;
        public TextMeshProUGUI rewardLabel;
        public TextMeshProUGUI subtitleLabel;
        public GameObject prismIconObj;
        public GameObject checkBadgeObj;
        public GameObject statusTagObj;
        public Image statusTagBg;
        public TextMeshProUGUI statusTagText;
        public bool isAvailable;
        public bool isGrandPrize;
        public Vector3 baseScale = Vector3.one;
    }

    private GameObject startPanelRef;
    private LevelMapVisualAssets visualAssets;
    private GameManager gameManagerRef;
    private Button playButtonRef;
    private Button howToPlayButtonRef;
    private TextMeshProUGUI existingBestScoreRef;
    private TextMeshProUGUI existingBestLevelRef;

    private bool isBuilt;
    private bool isSubscribed;

    // Prosedürel dokular ve sprite'lar (OnDestroy'da temizlenir)
    private Texture2D roundedRectTex;
    private Sprite roundedRectSprite;
    private Texture2D circleTex;
    private Sprite circleSprite;
    private Texture2D softShadowTex;
    private Sprite softShadowSprite;

    // Yeniden tasarlanan kökler
    private RectTransform redesignRoot;
    private RectTransform topCoinPillRect;
    private TextMeshProUGUI prismCoinLabel;
    private GameObject boosterMiniPill;
    private TextMeshProUGUI boosterCountLabel;
    private GameObject dailyNotifyDot;
    private RectTransform dailyNotifyDotRect;

    private TextMeshProUGUI bestScoreValueLabel;
    private TextMeshProUGUI bestLevelValueLabel;
    private TextMeshProUGUI starCountValueLabel;

    private GameObject stripReadyBadgeObj;
    private RectTransform stripReadyBadgeRect;
    private Image stripReadyBadgeImage;
    private TextMeshProUGUI stripReadyBadgeText;

    private DayCardRefs[] stripCards;
    private DayCardRefs[] modalCards;

    private RectTransform[] floatingGemRects;
    private Vector2[] floatingGemBasePos;
    private float[] floatingGemBaseRot;
    private RectTransform playButtonRect;
    private Vector3 playButtonBaseScale = Vector3.one;

    // Günlük ödül penceresi (modal)
    private GameObject modalRoot;
    private RectTransform modalCardRect;
    private Button modalClaimButton;
    private Image modalClaimBg;
    private TextMeshProUGUI modalClaimLabel;
    private GameObject modalFeedbackObj;
    private TextMeshProUGUI modalFeedbackText;
    private float modalOpenAnim = 1f;
    private float modalFeedbackTimer;
    private float coinPopTimer;
    private int lastClaimedModalDay = -1;
    private float claimedCardPopTimer;
    private bool hasAutoShownModalThisSession;
    private CosmeticShopPresenter cosmeticShop;
    private Image livesHeartIconImage;
    private TextMeshProUGUI livesHeartCountLabel;
    private TextMeshProUGUI livesPillLabel;
    private Texture2D livesHeartTex;
    private Sprite livesHeartSprite;
    private Sprite heartFullSprite;
    private Sprite closeButton3dSprite;

    public void ApplyCloseButtonSprite(Sprite close3d)
    {
        if (close3d != null)
        {
            closeButton3dSprite = close3d;
        }
        cosmeticShop?.ApplyCloseButtonSprite(closeButton3dSprite);
    }
    private Sprite heartEmptySprite;
    private Sprite heartBrokenSprite;
    [SerializeField] private Sprite iconCheck3dSprite;
    private int lastLivesShown = -1;
    private int lastLivesSecsShown = -1;

    /// <summary>
    /// Ana menüyü güvenli alan (Safe Area) içinde yeniden düzenler ve 7 günlük ödül arayüzünü kurar.
    /// Birden fazla kez çağrılsa bile güvenle günceller.
    /// </summary>
    /// <summary>
    /// GameUIManager tarafından sahnede kayıtlı pofuduk 3B sprite'ları giriş ekranına aktarır.
    /// </summary>
    public void ApplyPuffySprites(
        Sprite emerald,
        Sprite blue,
        Sprite amber,
        Sprite hudPill,
        Sprite coin3d,
        Sprite plusAmber = null)
    {
        if (emerald != null) puffyEmeraldSprite = emerald;
        if (blue != null) puffyBlueSprite = blue;
        if (amber != null) puffyAmberSprite = amber;
        if (hudPill != null) puffyHudPillSprite = hudPill;
        if (coin3d != null) iconCoin3dSprite = coin3d;
        if (plusAmber != null) iconPlusAmberSprite = plusAmber;
    }

    public void ApplyHeartSprites(Sprite full, Sprite empty, Sprite broken)
    {
        if (full != null) heartFullSprite = full;
        if (empty != null) heartEmptySprite = empty;
        if (broken != null) heartBrokenSprite = broken;
    }

    public void ApplyButtonIconSprites(Sprite shop3d, Sprite gift3d, Sprite level3d = null, Sprite star3d = null, Sprite check3d = null)
    {
        if (shop3d != null) iconShop3dSprite = shop3d;
        if (gift3d != null) iconGift3dSprite = gift3d;
        if (level3d != null) iconLevel3dSprite = level3d;
        if (star3d != null) iconStar3dSprite = star3d;
        if (check3d != null) iconCheck3dSprite = check3d;
    }

    public void ConfigureAndBuild(
        GameObject startPanel,
        LevelMapVisualAssets assets,
        GameManager gameManager,
        Button existingPlayButton,
        Button existingHowToPlayButton,
        TextMeshProUGUI existingBestScoreText,
        TextMeshProUGUI existingBestLevelText)
    {
        startPanelRef = startPanel;
        visualAssets = assets;
        gameManagerRef = gameManager;
        playButtonRef = existingPlayButton;
        howToPlayButtonRef = existingHowToPlayButton;
        existingBestScoreRef = existingBestScoreText;
        existingBestLevelRef = existingBestLevelText;

        if (startPanelRef == null)
        {
            return;
        }

        if (!isBuilt)
        {
            BuildProceduralSprites();
            BuildRedesignHierarchy();
            isBuilt = true;
        }

        SubscribeEvents();
        Refresh();

        // Oyuncu oyunu ilk açtığında (oturumda bir kez) günlük ödül varsa otomatik pop-up göster
        if (!hasAutoShownModalThisSession && DailyRewardSystem.CanClaimToday() && startPanelRef.activeInHierarchy)
        {
            hasAutoShownModalThisSession = true;
            OpenDailyModalSilent();
        }
    }

    private void OnEnable()
    {
        if (isBuilt)
        {
            SubscribeEvents();
            Refresh();
        }
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        DestroyProceduralAssets();
    }

    private void Update()
    {
        if (!isBuilt || startPanelRef == null || !startPanelRef.activeInHierarchy)
        {
            return;
        }

        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        // 1. Üçlü 3D seramik kahraman taşlarını hafifçe süzüp eğ
        if (floatingGemRects != null && floatingGemBasePos != null && floatingGemBaseRot != null)
        {
            for (int i = 0; i < floatingGemRects.Length; i++)
            {
                RectTransform gem = floatingGemRects[i];
                if (gem == null)
                {
                    continue;
                }

                float phase = i * 1.15f;
                float bobY = Mathf.Sin(t * 1.75f + phase) * 9f;
                float tiltZ = Mathf.Sin(t * 1.25f + phase + 0.6f) * 3.2f;

                Vector2 basePos = floatingGemBasePos[i];
                gem.anchoredPosition = new Vector2(basePos.x, basePos.y + bobY);
                gem.localEulerAngles = new Vector3(0f, 0f, floatingGemBaseRot[i] + tiltZ);
            }
        }

        // 2. OYNA butonuna hafif canlı nefes alma nabzı
        if (playButtonRect != null)
        {
            float wave = Mathf.Sin(t * 2.15f) * 0.5f + 0.5f;
            float scale = Mathf.Lerp(1.0f, 1.028f, wave);
            playButtonRect.localScale = playButtonBaseScale * scale;
        }

        // 3. Üst bildirim noktası ve "HAZIR!" rozet nabzı
        if (dailyNotifyDot != null && dailyNotifyDot.activeSelf && dailyNotifyDotRect != null)
        {
            float dotScale = 1.0f + Mathf.Sin(t * 5.2f) * 0.16f;
            dailyNotifyDotRect.localScale = new Vector3(dotScale, dotScale, 1f);
        }

        if (stripReadyBadgeObj != null && stripReadyBadgeObj.activeSelf && stripReadyBadgeRect != null && DailyRewardSystem.CanClaimToday())
        {
            float badgeScale = 1.0f + Mathf.Sin(t * 3.6f) * 0.055f;
            stripReadyBadgeRect.localScale = new Vector3(badgeScale, badgeScale, 1f);
        }

        // 4. Bugünün ödül kartlarına yumuşak vurgu nabzı
        float availPulse = 1.0f + (Mathf.Sin(t * 3.4f) * 0.5f + 0.5f) * 0.048f;
        UpdateDayCardPulse(stripCards, availPulse);

        // 5. Prizma coin rozetinde ödül alma sıçraması
        if (coinPopTimer > 0f && topCoinPillRect != null)
        {
            coinPopTimer = Mathf.Max(0f, coinPopTimer - dt);
            float popT = coinPopTimer / 0.32f;
            float popScale = 1f + Mathf.Sin(popT * Mathf.PI) * 0.18f;
            topCoinPillRect.localScale = new Vector3(popScale, popScale, 1f);
            if (coinPopTimer <= 0f)
            {
                topCoinPillRect.localScale = Vector3.one;
            }
        }

        // 5b. Sağ üst Can (Kalp) sayacını saniyede en fazla 1 kez güncelle (zero-GC)
        if (livesPillLabel != null)
        {
            LivesSystem.RefreshRegen();
            int curLives = LivesSystem.GetLives();
            int curSecs = LivesSystem.GetSecondsUntilNextLife();
            if (curLives != lastLivesShown || curSecs != lastLivesSecsShown)
            {
                lastLivesShown = curLives;
                lastLivesSecsShown = curSecs;
                livesPillLabel.text = curLives >= LivesSystem.MaxLives
                    ? "DOLU"
                    : LivesSystem.FormatCountdown(curSecs);
                if (livesHeartCountLabel != null)
                {
                    livesHeartCountLabel.text = curLives.ToString(CultureInfo.InvariantCulture);
                }
                if (livesHeartIconImage != null)
                {
                    if (curLives <= 0 && heartBrokenSprite != null)
                    {
                        livesHeartIconImage.sprite = heartBrokenSprite;
                        livesHeartIconImage.color = Color.white;
                    }
                    else if (heartFullSprite != null)
                    {
                        livesHeartIconImage.sprite = heartFullSprite;
                        livesHeartIconImage.color = Color.white;
                    }
                }
            }
        }

        // 6. Modal açıkken yaylanma ve kart animasyonları
        if (modalRoot != null && modalRoot.activeSelf)
        {
            if (modalOpenAnim < 1f && modalCardRect != null)
            {
                modalOpenAnim = Mathf.Min(1f, modalOpenAnim + dt * 5.2f);
                float ease = 1f - Mathf.Pow(1f - modalOpenAnim, 3f);
                float overshoot = ease + Mathf.Sin(modalOpenAnim * Mathf.PI) * 0.05f * (1f - ease * 0.4f);
                float s = Mathf.Lerp(0.84f, 1.0f, overshoot);
                modalCardRect.localScale = new Vector3(s, s, 1f);
            }

            UpdateDayCardPulse(modalCards, 1.0f + (Mathf.Sin(t * 3.4f) * 0.5f + 0.5f) * 0.032f);

            if (claimedCardPopTimer > 0f && lastClaimedModalDay >= 1 && modalCards != null)
            {
                claimedCardPopTimer = Mathf.Max(0f, claimedCardPopTimer - dt);
                int idx = lastClaimedModalDay - 1;
                if (idx >= 0 && idx < modalCards.Length && modalCards[idx] != null && modalCards[idx].root != null)
                {
                    float popT = claimedCardPopTimer / 0.42f;
                    float popScale = 1f + Mathf.Sin(popT * Mathf.PI) * 0.12f;
                    modalCards[idx].root.localScale = modalCards[idx].baseScale * popScale;
                    if (claimedCardPopTimer <= 0f)
                    {
                        modalCards[idx].root.localScale = modalCards[idx].baseScale;
                    }
                }
            }

            if (modalFeedbackTimer > 0f)
            {
                modalFeedbackTimer = Mathf.Max(0f, modalFeedbackTimer - dt);
                if (modalFeedbackTimer <= 0f && modalFeedbackObj != null)
                {
                    modalFeedbackObj.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Skor, en iyi seviye, prizma bakiyesi, güçlendirici sayısı ve 7 günlük ödül durumlarını yeniler.
    /// </summary>
    public void Refresh()
    {
        if (!isBuilt)
        {
            return;
        }

        // İlerleme kapsülünü güncelle (aktif seviye + kazanılan yıldız)
        int activeLevel = gameManagerRef != null ? gameManagerRef.UnlockedLevel : 1;
        int levelBestScore = LevelProgressionData.GetBestScore(activeLevel);
        int totalStars = LevelProgressionData.GetTotalStars();
        int maxStars = LevelProgressionData.TotalLevels * 3;

        if (bestScoreValueLabel != null)
        {
            bestScoreValueLabel.text = levelBestScore.ToString("N0", TurkishCulture);
        }

        if (bestLevelValueLabel != null)
        {
            bestLevelValueLabel.text = $"SEVİYE {activeLevel}";
        }

        if (starCountValueLabel != null)
        {
            starCountValueLabel.text = $"{totalStars} / {maxStars}";
        }

        // Prizma parası ve süre bonusu güçlendiricisi
        int coins = DailyRewardSystem.GetPrismCoins();
        int boosters = DailyRewardSystem.GetTimeBoosters();
        if (prismCoinLabel != null)
        {
            prismCoinLabel.text = coins.ToString("N0", TurkishCulture);
        }

        lastLivesShown = -1;
        lastLivesSecsShown = -1;

        if (boosterMiniPill != null)
        {
            bool showBoosters = boosters > 0;
            boosterMiniPill.SetActive(showBoosters);
            if (showBoosters && boosterCountLabel != null)
            {
                boosterCountLabel.text = $"x{boosters}";
            }
        }

        // Bildirim noktası ve şerit durum etiketi
        bool canClaim = DailyRewardSystem.CanClaimToday();
        if (dailyNotifyDot != null)
        {
            dailyNotifyDot.SetActive(canClaim);
            if (!canClaim && dailyNotifyDotRect != null)
            {
                dailyNotifyDotRect.localScale = Vector3.one;
            }
        }

        if (stripReadyBadgeImage != null && stripReadyBadgeText != null)
        {
            if (canClaim)
            {
                stripReadyBadgeImage.color = CoralAccent;
                stripReadyBadgeText.text = "HAZIR!";
            }
            else
            {
                stripReadyBadgeImage.color = EmeraldMain;
                stripReadyBadgeText.text = "ALINDI";
                if (stripReadyBadgeRect != null)
                {
                    stripReadyBadgeRect.localScale = Vector3.one;
                }
            }
        }

        // 7 günlük şerit ve modal kartlarını güncelle
        int cycleLength = Mathf.Max(1, DailyRewardSystem.CycleLength);
        RefreshCardCollection(stripCards, cycleLength, true);
        RefreshCardCollection(modalCards, cycleLength, false);

        // Modal alt aksiyon butonu
        if (modalClaimButton != null)
        {
            modalClaimButton.interactable = canClaim;
        }

        if (modalClaimBg != null && modalClaimLabel != null)
        {
            if (canClaim)
            {
                Sprite chosenClaim = puffyEmeraldSprite != null ? puffyEmeraldSprite : visualAssets.btnEmeraldSprite;
                if (chosenClaim != null)
                {
                    modalClaimBg.sprite = chosenClaim;
                    modalClaimBg.type = chosenClaim.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                    modalClaimBg.pixelsPerUnitMultiplier = puffyEmeraldSprite != null ? 1.80f : 1.0f;
                    modalClaimBg.color = Color.white;
                }
                else
                {
                    modalClaimBg.sprite = roundedRectSprite;
                    modalClaimBg.type = Image.Type.Sliced;
                    modalClaimBg.pixelsPerUnitMultiplier = 1.0f;
                    modalClaimBg.color = EmeraldMain;
                }

                modalClaimLabel.text = "ÖDÜLÜ AL";
                BlockBlastButtonLabelStyle.ApplyCrispShadow(modalClaimLabel);
            }
            else
            {
                if (puffyHudPillSprite != null)
                {
                    modalClaimBg.sprite = puffyHudPillSprite;
                    modalClaimBg.type = puffyHudPillSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                    modalClaimBg.pixelsPerUnitMultiplier = 1.65f;
                    modalClaimBg.color = new Color(0.88f, 0.91f, 0.95f, 1.00f);
                }
                else
                {
                    modalClaimBg.sprite = roundedRectSprite;
                    modalClaimBg.type = Image.Type.Sliced;
                    modalClaimBg.pixelsPerUnitMultiplier = 1.0f;
                    modalClaimBg.color = DisabledSlate;
                }

                modalClaimLabel.text = "ALINDI";
                modalClaimLabel.color = puffyHudPillSprite != null ? SlateMuted : new Color(0.95f, 0.97f, 0.99f, 0.92f);
                BlockBlastButtonLabelStyle.ClearShadow(modalClaimLabel);
            }
        }
    }

    private void SubscribeEvents()
    {
        if (isSubscribed)
        {
            return;
        }

        DailyRewardSystem.OnStateChanged += HandleDailyRewardStateChanged;
        CosmeticSkinSystem.OnSkinChanged += HandleDailyRewardStateChanged;
        LivesSystem.OnLivesChanged += HandleDailyRewardStateChanged;
        isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed)
        {
            return;
        }

        DailyRewardSystem.OnStateChanged -= HandleDailyRewardStateChanged;
        CosmeticSkinSystem.OnSkinChanged -= HandleDailyRewardStateChanged;
        LivesSystem.OnLivesChanged -= HandleDailyRewardStateChanged;
        isSubscribed = false;
    }

    private void HandleDailyRewardStateChanged()
    {
        Refresh();
    }

    private void OpenDailyModalSilent()
    {
        if (modalRoot == null)
        {
            return;
        }

        Refresh();
        modalRoot.SetActive(true);
        modalRoot.transform.SetAsLastSibling();
        modalOpenAnim = 0f;
        if (modalCardRect != null)
        {
            modalCardRect.localScale = new Vector3(0.84f, 0.84f, 1f);
        }
    }

    private void OpenDailyModal()
    {
        if (modalRoot == null)
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();

        Refresh();
        modalRoot.SetActive(true);
        modalRoot.transform.SetAsLastSibling();
        modalOpenAnim = 0f;
        if (modalCardRect != null)
        {
            modalCardRect.localScale = new Vector3(0.84f, 0.84f, 1f);
        }
    }

    private void CloseDailyModal()
    {
        if (modalRoot == null)
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
        modalRoot.SetActive(false);
    }

    private void OnClaimRewardClicked()
    {
        if (!DailyRewardSystem.TryClaimToday(out DailyRewardInfo reward))
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTimeBonus();
        HapticsManager.PlaySuccess();

        coinPopTimer = 0.32f;
        lastClaimedModalDay = reward.day;
        claimedCardPopTimer = 0.42f;

        if (modalFeedbackObj != null && modalFeedbackText != null)
        {
            string bonusSuffix = reward.timeBoosters > 0 ? $" + {reward.timeBoosters} SÜRE GÜCÜ" : string.Empty;
            modalFeedbackText.text = $"+{reward.prismReward} PRİZMA{bonusSuffix} KAZANDIN!";
            modalFeedbackObj.SetActive(true);
            modalFeedbackTimer = 2.6f;
        }

        Refresh();
    }

    private void BuildRedesignHierarchy()
    {
        Transform startTf = startPanelRef.transform;

        // Çakışma olmaması için eski MainMenuFloatEffect bileşenini pasifleştir (silmiyoruz)
        MainMenuFloatEffect oldFloat = startPanelRef.GetComponent<MainMenuFloatEffect>();
        if (oldFloat != null)
        {
            oldFloat.enabled = false;
        }

        // Eski düz beyaz kart kutularını ve eski çerçeveyi güvenli biçimde bul
        Transform oldSafeArea = startTf.Find("StartSafeArea");
        Transform oldContentFrame = oldSafeArea != null ? oldSafeArea.Find("StartContentFrame") : null;

        // Eski HeroBadge / LogoCard ve BestScoreCard düz beyaz kutularını sadece gizle (silme)
        DeactivateChildByName(oldContentFrame, "HeroBadge");
        DeactivateChildByName(oldContentFrame, "LogoCard");
        DeactivateChildByName(oldContentFrame, "StartBestPill");
        DeactivateChildByName(oldContentFrame, "BestScoreCard");

        // Mevcut 3D seramik kahraman taş kümesini (GemTrio) bul
        Transform existingGemTrio = oldContentFrame != null ? oldContentFrame.Find("GemTrio") : null;
        if (existingGemTrio == null && oldContentFrame != null)
        {
            existingGemTrio = oldContentFrame.Find("HeroTiles");
        }
        if (existingGemTrio == null && oldContentFrame != null)
        {
            existingGemTrio = oldContentFrame.Find("LogoTiles");
        }

        // Yeni Safe-Area kök konteyneri
        RectTransform safeRoot = CreateRect("StartRedesignSafeArea", startTf, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeRoot.gameObject.AddComponent<SafeAreaFitter>();

        redesignRoot = CreateRect("StartRedesignRoot", safeRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        redesignRoot.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.96f, 0.96f, 980f, 1820f, 9f / 16f);

        // 1. Üst HUD çubuğu (Prizma Coin rozeti + Günlük Ödül butonu)
        BuildTopHudBar(redesignRoot);

        // 2. Yüzen 3 katmanlı BOOMLOCK başlığı + PRİZMA ATÖLYESİ cam rozeti
        BuildHeroTitle(redesignRoot);

        // 3. 3D Seramik kahraman taş kümesi + alt gölgeler
        BuildHeroGemCluster(redesignRoot, existingGemTrio);

        // 4. İnce çift bölmeli rekor rozeti (EN İYİ | REKOR)
        BuildTwinRecordPill(redesignRoot);

        // 5. Sadeleştirilmiş ana menü: orta günlük şerit kaldırıldı; ödüller ilk açılış pop-up'ı ve üst butonda gösterilir.

        // 6. Mevcut OYNA butonunu dinleyicilerini koruyarak yerleştir, NASIL OYNANIR? butonunu gizle.
        SetupPrimaryButtons(redesignRoot);

        // 7. Eski boş SafeArea konteynerini gizle (içinden gerekenler yukarı taşındı)
        if (oldSafeArea != null && oldSafeArea != safeRoot)
        {
            oldSafeArea.gameObject.SetActive(false);
        }

        // 8. Tam ekran 7 günlük ödül penceresi (Modal)
        BuildDailyRewardModal(startTf);

        // 9. Kozmetik Atölyesi mağaza penceresi (Prizma ile kostüm satın alma)
        cosmeticShop = startPanelRef.GetComponent<CosmeticShopPresenter>();
        if (cosmeticShop == null)
        {
            cosmeticShop = startPanelRef.AddComponent<CosmeticShopPresenter>();
        }
        cosmeticShop.ApplyCloseButtonSprite(closeButton3dSprite);
        cosmeticShop.ConfigureAndBuild(startPanelRef, visualAssets);
    }

    private void BuildTopHudBar(RectTransform parent)
    {
        RectTransform bar = CreateRect("TopHudBar", parent, new Vector2(0.045f, 0.910f), new Vector2(0.955f, 0.976f), Vector2.zero, Vector2.zero);

        // Sol: 3B Prizma Para kapsülü (soldan taşan büyük 3B altın yıldız-para + ortada koyu lacivert bakiye + sağda altın '+' butonu)
        if (puffyHudPillSprite != null)
        {
            topCoinPillRect = CreateRect("PrismCoinPill", bar, new Vector2(0.035f, 0.14f), new Vector2(0.425f, 0.86f), Vector2.zero, Vector2.zero);
            Image pillImg = topCoinPillRect.gameObject.AddComponent<Image>();
            pillImg.sprite = puffyHudPillSprite;
            pillImg.type = puffyHudPillSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            pillImg.pixelsPerUnitMultiplier = 2.05f;
            pillImg.color = Color.white;
        }
        else
        {
            topCoinPillRect = CreateRoundedPanel("PrismCoinPill", bar, new Vector2(0.035f, 0.14f), new Vector2(0.425f, 0.86f), PorcelainWhite, PorcelainBorder, 3f, true);
        }

        Button coinPillBtn = topCoinPillRect.gameObject.AddComponent<Button>();
        coinPillBtn.targetGraphic = topCoinPillRect.GetComponent<Image>();
        coinPillBtn.transition = Selectable.Transition.None;
        coinPillBtn.onClick.AddListener(() => OpenLivesAndStoreModal(true));
        topCoinPillRect.gameObject.AddComponent<ButtonPressBounce>();

        if (iconCoin3dSprite != null)
        {
            RectTransform coinIconRt = CreateRect("PrismCoinIcon", topCoinPillRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            coinIconRt.pivot = new Vector2(0.5f, 0.5f);
            coinIconRt.anchoredPosition = new Vector2(12f, 2f);
            coinIconRt.sizeDelta = new Vector2(104f, 104f);
            Image coinImg = coinIconRt.gameObject.AddComponent<Image>();
            coinImg.sprite = iconCoin3dSprite;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;
        }
        else
        {
            BuildDiamondIcon("PrismIcon", topCoinPillRect, new Vector2(-0.06f, 0.08f), new Vector2(0.22f, 0.92f), AmberGold, new Color(1f, 0.93f, 0.62f, 1f));
        }

        prismCoinLabel = CreateText("PrismCount", topCoinPillRect, "0", 36, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 20f, 38f);
        StretchRect(prismCoinLabel.rectTransform, new Vector2(0.22f, 0.16f), new Vector2(0.80f, 0.88f));

        BuildHudPlusButton("CoinPlusButton", topCoinPillRect, () => OpenLivesAndStoreModal(true));

        // Üst bar yalnızca Para ve Can kapsüllerini temiz ve ferah şekilde barındırır.
        boosterMiniPill = null;
        boosterCountLabel = null;

        // Sağ: Block Blast tarzı Can kapsülü (soldan taşan 3B kalp + içinde beyaz gölgeli can sayısı + ortada DOLU/geri sayım + sağda altın '+')
        RectTransform livesPillRt = CreateRect("LivesPill", bar, new Vector2(0.575f, 0.14f), new Vector2(0.965f, 0.86f), Vector2.zero, Vector2.zero);
        Image livesBgImg = livesPillRt.gameObject.AddComponent<Image>();
        if (puffyHudPillSprite != null)
        {
            livesBgImg.sprite = puffyHudPillSprite;
            livesBgImg.type = puffyHudPillSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            livesBgImg.pixelsPerUnitMultiplier = 2.05f;
            livesBgImg.color = Color.white;
        }
        else
        {
            livesBgImg.sprite = roundedRectSprite;
            livesBgImg.type = Image.Type.Sliced;
            livesBgImg.color = PorcelainWhite;
        }

        Button livesBtn = livesPillRt.gameObject.AddComponent<Button>();
        livesBtn.targetGraphic = livesBgImg;
        livesBtn.transition = Selectable.Transition.None;
        livesBtn.onClick.AddListener(() => OpenLivesAndStoreModal(false));
        livesPillRt.gameObject.AddComponent<ButtonPressBounce>();

        RectTransform heartRt = CreateRect("HeartIcon", livesPillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        heartRt.pivot = new Vector2(0.5f, 0.5f);
        heartRt.anchoredPosition = new Vector2(12f, 2f);
        heartRt.sizeDelta = new Vector2(106f, 106f);
        livesHeartIconImage = heartRt.gameObject.AddComponent<Image>();
        if (heartFullSprite != null)
        {
            livesHeartIconImage.sprite = heartFullSprite;
            livesHeartIconImage.color = Color.white;
        }
        else
        {
            if (livesHeartSprite == null)
            {
                livesHeartSprite = OutOfLivesModalPresenter.CreateHeartSprite(96, out livesHeartTex);
            }
            livesHeartIconImage.sprite = livesHeartSprite;
            livesHeartIconImage.color = CoralAccent;
        }
        livesHeartIconImage.preserveAspect = true;
        livesHeartIconImage.raycastTarget = false;

        int initialLives = LivesSystem.GetLives();
        livesHeartCountLabel = CreateText("HeartCount", heartRt, initialLives.ToString(CultureInfo.InvariantCulture), 40, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 24f, 44f);
        StretchRect(livesHeartCountLabel.rectTransform, new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.88f));
        BlockBlastButtonLabelStyle.ApplyCrispShadow(livesHeartCountLabel);

        livesPillLabel = CreateText("LivesCount", livesPillRt, initialLives >= LivesSystem.MaxLives ? "DOLU" : LivesSystem.FormatCountdown(LivesSystem.GetSecondsUntilNextLife()), 34, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 20f, 36f);
        StretchRect(livesPillLabel.rectTransform, new Vector2(0.22f, 0.16f), new Vector2(0.80f, 0.88f));

        BuildHudPlusButton("LivesPlusButton", livesPillRt, () => OpenLivesAndStoreModal(false));

        lastLivesShown = -1;
        lastLivesSecsShown = -1;
    }

    private void BuildHudPlusButton(string name, RectTransform pillParent, Action onClick)
    {
        RectTransform plusRt = CreateRect(name, pillParent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
        plusRt.pivot = new Vector2(0.5f, 0.5f);
        plusRt.anchoredPosition = new Vector2(-6f, 2f);
        plusRt.sizeDelta = new Vector2(76f, 76f);

        Image plusImg = plusRt.gameObject.AddComponent<Image>();
        if (iconPlusAmberSprite != null)
        {
            plusImg.sprite = iconPlusAmberSprite;
            plusImg.preserveAspect = true;
            plusImg.color = Color.white;
        }
        else
        {
            plusImg.sprite = circleSprite;
            plusImg.color = AmberGold;

            RectTransform v = CreateRect("PlusV", plusRt, new Vector2(0.41f, 0.24f), new Vector2(0.59f, 0.76f), Vector2.zero, Vector2.zero);
            Image vImg = v.gameObject.AddComponent<Image>();
            vImg.color = Color.white;
            vImg.raycastTarget = false;

            RectTransform h = CreateRect("PlusH", plusRt, new Vector2(0.24f, 0.41f), new Vector2(0.76f, 0.59f), Vector2.zero, Vector2.zero);
            Image hImg = h.gameObject.AddComponent<Image>();
            hImg.color = Color.white;
            hImg.raycastTarget = false;
        }

        plusImg.raycastTarget = true;

        Button plusBtn = plusRt.gameObject.AddComponent<Button>();
        plusBtn.targetGraphic = plusImg;
        plusBtn.transition = Selectable.Transition.None;
        plusBtn.onClick.AddListener(() => onClick?.Invoke());
        plusRt.gameObject.AddComponent<ButtonPressBounce>();
    }

    private void OpenLivesAndStoreModal(bool focusCoins)
    {
        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
        GameUIManager uiMgr = FindFirstObjectByType<GameUIManager>();
        if (uiMgr == null)
        {
            return;
        }

        OutOfLivesModalPresenter modal = uiMgr.GetComponent<OutOfLivesModalPresenter>();
        if (modal == null)
        {
            modal = uiMgr.gameObject.AddComponent<OutOfLivesModalPresenter>();
        }

        modal.ApplyPuffySprites(puffyEmeraldSprite, puffyBlueSprite, puffyHudPillSprite, puffyAmberSprite);
        modal.ApplyHeartSprites(heartFullSprite, heartEmptySprite, heartBrokenSprite);
        modal.ApplyCoinSprite(iconCoin3dSprite);
        modal.ApplyCoinPackSprites(uiMgr.PackCoinsStackSprite, uiMgr.PackCoinsPouchSprite, uiMgr.PackCoinsChestSprite);
        modal.ApplyCloseButtonSprite(closeButton3dSprite != null ? closeButton3dSprite : uiMgr.CloseButton3dSprite);

        Canvas rootCanvas = uiMgr.GetComponentInParent<Canvas>();
        Transform targetParent = rootCanvas != null ? rootCanvas.transform : uiMgr.transform;
        if (focusCoins)
        {
            modal.ShowCoinsTab(targetParent);
        }
        else
        {
            modal.ShowLivesTab(targetParent);
        }
    }

    private void BuildHeroTitle(RectTransform parent)
    {
        RectTransform heroRoot = CreateRect("HeroTitleRoot", parent, new Vector2(0.03f, 0.764f), new Vector2(0.97f, 0.896f), Vector2.zero, Vector2.zero);

        // Yumuşak derin lacivert alt gölge katmanı
        TextMeshProUGUI titleShadow = CreateText("TitleShadow", heroRoot, "BOOMLOCK", 136, new Color(0.05f, 0.15f, 0.30f, 0.38f), TextAlignmentOptions.Center, FontStyles.Bold, 72f, 152f);
        titleShadow.characterSpacing = 3f;
        StretchRect(titleShadow.rectTransform, new Vector2(0.00f, 0.06f), new Vector2(1.00f, 0.96f), new Vector2(0f, -14f), new Vector2(0f, -14f));

        // Kraliyet mavisi 3B kabartma gövdesi
        TextMeshProUGUI titleExtrude = CreateText("TitleExtrude", heroRoot, "BOOMLOCK", 136, RoyalBlueDeep, TextAlignmentOptions.Center, FontStyles.Bold, 72f, 152f);
        titleExtrude.characterSpacing = 3f;
        StretchRect(titleExtrude.rectTransform, new Vector2(0.00f, 0.06f), new Vector2(1.00f, 0.96f), new Vector2(0f, -7f), new Vector2(0f, -7f));

        // Parlak beyaz büyük ana başlık
        TextMeshProUGUI titleMain = CreateText("TitleMain", heroRoot, "BOOMLOCK", 136, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 72f, 152f);
        titleMain.characterSpacing = 3f;
        StretchRect(titleMain.rectTransform, new Vector2(0.00f, 0.06f), new Vector2(1.00f, 0.96f));
    }

    private void BuildHeroGemCluster(RectTransform parent, Transform existingGemTrio)
    {
        RectTransform clusterRoot = CreateRect("HeroClusterRoot", parent, new Vector2(0.06f, 0.515f), new Vector2(0.94f, 0.752f), Vector2.zero, Vector2.zero);

        // Yumuşak stüdyo zemin gölgeleri
        CreateSoftShadow("ShadowLeft", clusterRoot, new Vector2(0.09f, 0.01f), new Vector2(0.35f, 0.14f), 0.20f);
        CreateSoftShadow("ShadowCenter", clusterRoot, new Vector2(0.33f, -0.02f), new Vector2(0.67f, 0.14f), 0.26f);
        CreateSoftShadow("ShadowRight", clusterRoot, new Vector2(0.65f, 0.01f), new Vector2(0.91f, 0.14f), 0.20f);

        if (existingGemTrio != null)
        {
            existingGemTrio.SetParent(clusterRoot, false);
            RectTransform trioRect = existingGemTrio as RectTransform;
            if (trioRect != null)
            {
                trioRect.anchorMin = Vector2.zero;
                trioRect.anchorMax = Vector2.one;
                trioRect.offsetMin = Vector2.zero;
                trioRect.offsetMax = Vector2.zero;
                trioRect.localScale = Vector3.one;
                trioRect.localRotation = Quaternion.identity;
            }

            int childCount = existingGemTrio.childCount;
            floatingGemRects = new RectTransform[childCount];
            floatingGemBasePos = new Vector2[childCount];
            floatingGemBaseRot = new float[childCount];

            for (int i = 0; i < childCount; i++)
            {
                RectTransform childRect = existingGemTrio.GetChild(i) as RectTransform;
                floatingGemRects[i] = childRect;
                if (childRect != null)
                {
                    floatingGemBasePos[i] = childRect.anchoredPosition;
                    floatingGemBaseRot[i] = childRect.localEulerAngles.z;
                }
            }

            return;
        }

        // Yedek seramik karo üçlüsü (sahnede GemTrio bulunamazsa)
        floatingGemRects = new RectTransform[3];
        floatingGemBasePos = new Vector2[3];
        floatingGemBaseRot = new float[3];

        Sprite sLeft = visualAssets.nodeActiveSprite != null ? visualAssets.nodeActiveSprite : roundedRectSprite;
        Sprite sMid = visualAssets.nodeMilestoneSprite != null ? visualAssets.nodeMilestoneSprite : roundedRectSprite;
        Sprite sRight = visualAssets.nodeCompletedSprite != null ? visualAssets.nodeCompletedSprite : roundedRectSprite;

        floatingGemRects[0] = CreateFallbackHeroTile("FallbackLeft", clusterRoot, sLeft, new Vector2(0.06f, 0.16f), new Vector2(0.36f, 0.84f), 10f);
        floatingGemRects[1] = CreateFallbackHeroTile("FallbackCenter", clusterRoot, sMid, new Vector2(0.30f, 0.10f), new Vector2(0.70f, 0.96f), 0f);
        floatingGemRects[2] = CreateFallbackHeroTile("FallbackRight", clusterRoot, sRight, new Vector2(0.64f, 0.16f), new Vector2(0.94f, 0.84f), -10f);

        for (int i = 0; i < 3; i++)
        {
            floatingGemBasePos[i] = floatingGemRects[i].anchoredPosition;
            floatingGemBaseRot[i] = floatingGemRects[i].localEulerAngles.z;
        }
    }

    private void BuildTwinRecordPill(RectTransform parent)
    {
        RectTransform pill;
        if (puffyHudPillSprite != null)
        {
            pill = CreateRect("TwinRecordPill", parent, new Vector2(0.08f, 0.320f), new Vector2(0.92f, 0.408f), Vector2.zero, Vector2.zero);
            Image pImg = pill.gameObject.AddComponent<Image>();
            pImg.sprite = puffyHudPillSprite;
            pImg.type = puffyHudPillSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            pImg.pixelsPerUnitMultiplier = 1.50f;
            pImg.color = Color.white;
        }
        else
        {
            pill = CreateRoundedPanel("TwinRecordPill", parent, new Vector2(0.08f, 0.320f), new Vector2(0.92f, 0.408f), PorcelainWhite, PorcelainBorder, 3f, true);
        }

        // Sol bölüm: 3B Seviye bayrağı ikonu + SEVİYE {level}
        if (iconLevel3dSprite != null)
        {
            RectTransform flagRt = CreateRect("LevelFlagIcon", pill, new Vector2(0.055f, 0.19f), new Vector2(0.175f, 0.87f), Vector2.zero, Vector2.zero);
            Image flagImg = flagRt.gameObject.AddComponent<Image>();
            flagImg.sprite = iconLevel3dSprite;
            flagImg.preserveAspect = true;
            flagImg.color = Color.white;
            flagImg.raycastTarget = false;
        }
        else
        {
            BuildDiamondIcon("LevelFlagFallback", pill, new Vector2(0.075f, 0.28f), new Vector2(0.155f, 0.78f), RoyalBlue, new Color(0.75f, 0.90f, 1f, 1f));
        }

        bestScoreValueLabel = null;
        bestLevelValueLabel = CreateText("BestLevelVal", pill, "SEVİYE 1", 34, SlateNavy, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 22f, 38f);
        StretchRect(bestLevelValueLabel.rectTransform, new Vector2(0.188f, 0.17f), new Vector2(0.485f, 0.89f));

        // Orta ince porselen ayırıcı
        RectTransform divider = CreateRect("Divider", pill, new Vector2(0.497f, 0.24f), new Vector2(0.503f, 0.78f), Vector2.zero, Vector2.zero);
        Image divImg = divider.gameObject.AddComponent<Image>();
        divImg.color = new Color(0.75f, 0.84f, 0.92f, 0.85f);
        divImg.raycastTarget = false;

        // Sağ bölüm: 3B Altın Yıldız ikonu + {earned} / {max}
        Sprite starSprite = iconStar3dSprite;
        if (starSprite != null)
        {
            RectTransform starRt = CreateRect("StarProgressIcon", pill, new Vector2(0.535f, 0.19f), new Vector2(0.655f, 0.87f), Vector2.zero, Vector2.zero);
            Image starImg = starRt.gameObject.AddComponent<Image>();
            starImg.sprite = starSprite;
            starImg.preserveAspect = true;
            starImg.color = Color.white;
            starImg.raycastTarget = false;
        }
        else
        {
            BuildDiamondIcon("StarFallback", pill, new Vector2(0.555f, 0.28f), new Vector2(0.635f, 0.78f), AmberGold, new Color(1f, 0.95f, 0.72f, 1f));
        }

        starCountValueLabel = CreateText("StarCountVal", pill, "0 / 300", 34, new Color(0.84f, 0.45f, 0.04f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 22f, 38f);
        StretchRect(starCountValueLabel.rectTransform, new Vector2(0.668f, 0.17f), new Vector2(0.955f, 0.89f));
    }

    private void BuildDailyStreakStrip(RectTransform parent)
    {
        RectTransform stripPanel = CreateRoundedPanel("DailyStreakStrip", parent, new Vector2(0.04f, 0.268f), new Vector2(0.96f, 0.408f), PorcelainSoft, PorcelainBorder, 3.5f, true);

        // Tüm şeride dokunulduğunda modal açılsın
        Button stripBtn = stripPanel.gameObject.AddComponent<Button>();
        stripBtn.transition = Selectable.Transition.None;
        stripBtn.onClick.AddListener(OpenDailyModal);
        stripPanel.gameObject.AddComponent<ButtonPressBounce>();

        // Üst başlık satırı
        TextMeshProUGUI stripTitle = CreateText("StripTitle", stripPanel, "GÜNLÜK GİRİŞ SERİSİ", 22, SlateNavy, TextAlignmentOptions.Left, FontStyles.Bold, 14f, 24f);
        StretchRect(stripTitle.rectTransform, new Vector2(0.035f, 0.72f), new Vector2(0.68f, 0.96f));

        RectTransform readyBadge = CreateRoundedPanel("ReadyBadge", stripPanel, new Vector2(0.76f, 0.74f), new Vector2(0.965f, 0.95f), CoralAccent, Color.clear, 0f, false);
        stripReadyBadgeObj = readyBadge.gameObject;
        stripReadyBadgeRect = readyBadge;
        stripReadyBadgeImage = readyBadge.GetComponent<Image>();
        stripReadyBadgeText = CreateText("Text", readyBadge, "HAZIR!", 18, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 12f, 20f);
        StretchRect(stripReadyBadgeText.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));

        // 7 günlük kart sırası (sıfır-GC sabit anchor yerleşimi)
        int count = Mathf.Max(1, DailyRewardSystem.CycleLength);
        stripCards = new DayCardRefs[count];

        const float padX = 0.025f;
        const float gapX = 0.014f;
        float totalGap = gapX * (count - 1);
        float cardW = (1f - padX * 2f - totalGap) / count;

        for (int i = 0; i < count; i++)
        {
            float x0 = padX + i * (cardW + gapX);
            float x1 = x0 + cardW;
            stripCards[i] = BuildCompactStripDayCard(stripPanel, i + 1, new Vector2(x0, 0.08f), new Vector2(x1, 0.69f));
        }
    }

    private DayCardRefs BuildCompactStripDayCard(RectTransform parent, int day, Vector2 aMin, Vector2 aMax)
    {
        RectTransform root = CreateRect($"DayCard_{day}", parent, aMin, aMax, Vector2.zero, Vector2.zero);

        Image borderImg = root.gameObject.AddComponent<Image>();
        borderImg.sprite = roundedRectSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = UpcomingBorder;
        borderImg.raycastTarget = false;

        RectTransform faceRect = CreateRect("Face", root, Vector2.zero, Vector2.one, new Vector2(3.5f, 4.5f), new Vector2(-3.5f, -3.5f));
        Image faceImg = faceRect.gameObject.AddComponent<Image>();
        faceImg.sprite = roundedRectSprite;
        faceImg.type = Image.Type.Sliced;
        faceImg.color = UpcomingCardBg;
        faceImg.raycastTarget = false;

        TextMeshProUGUI dayLbl = CreateText("DayLabel", faceRect, $"G{day}", 18, SlateMuted, TextAlignmentOptions.Center, FontStyles.Bold, 12f, 20f);
        StretchRect(dayLbl.rectTransform, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.96f));

        // Merkez prizma ikonu (Upcoming / Available)
        GameObject prismObj = CreateRect("PrismWrap", faceRect, new Vector2(0.24f, 0.30f), new Vector2(0.76f, 0.72f), Vector2.zero, Vector2.zero).gameObject;
        BuildDiamondIcon("Prism", prismObj.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, AmberGold, new Color(1f, 0.95f, 0.74f, 1f));

        // Alındı onay rozeti (prosedürel 2 çubuklu tik — Unicode □ riski yok!)
        GameObject checkObj = BuildCheckmarkBadge("CheckBadge", faceRect, new Vector2(0.22f, 0.30f), new Vector2(0.78f, 0.72f), EmeraldMain);

        // Alt ödül metni
        TextMeshProUGUI rewardLbl = CreateText("RewardLabel", faceRect, "+100", 17, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 11f, 19f);
        StretchRect(rewardLbl.rectTransform, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.30f));

        // "AL!" küçük rozet (yalnızca Available durumunda görünür)
        RectTransform tagRect = CreateRoundedPanel("StatusTag", faceRect, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.30f), CoralAccent, Color.clear, 0f, false);
        TextMeshProUGUI tagText = CreateText("TagText", tagRect, "AL!", 15, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 10f, 17f);
        StretchRect(tagText.rectTransform, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f));

        return new DayCardRefs
        {
            root = root,
            borderImage = borderImg,
            faceImage = faceImg,
            dayLabel = dayLbl,
            rewardLabel = rewardLbl,
            prismIconObj = prismObj,
            checkBadgeObj = checkObj,
            statusTagObj = tagRect.gameObject,
            statusTagBg = tagRect.GetComponent<Image>(),
            statusTagText = tagText,
            baseScale = Vector3.one
        };
    }

    private void SetupPrimaryButtons(RectTransform parent)
    {
        if (playButtonRef != null)
        {
            playButtonRect = playButtonRef.GetComponent<RectTransform>();
            playButtonRect.SetParent(parent, false);
            // Ergonomik başparmak bölgesi: büyük pofuduk OYNA ana hedefi
            playButtonRect.anchorMin = new Vector2(0.08f, 0.165f);
            playButtonRect.anchorMax = new Vector2(0.92f, 0.295f);
            playButtonRect.offsetMin = Vector2.zero;
            playButtonRect.offsetMax = Vector2.zero;
            playButtonRect.localScale = Vector3.one;
            playButtonBaseScale = Vector3.one;

            Image playImg = playButtonRef.GetComponent<Image>();
            if (playImg != null)
            {
                Sprite chosenPlay = puffyEmeraldSprite != null ? puffyEmeraldSprite : visualAssets.btnEmeraldSprite;
                if (chosenPlay != null)
                {
                    playImg.sprite = chosenPlay;
                    playImg.type = chosenPlay.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                    playImg.pixelsPerUnitMultiplier = puffyEmeraldSprite != null ? 1.50f : 1.0f;
                    playImg.color = Color.white;
                }
                else
                {
                    playImg.sprite = roundedRectSprite;
                    playImg.type = Image.Type.Sliced;
                    playImg.color = EmeraldMain;
                }
            }

            // OYNA yazısını büyük zümrüt Block Blast butonuna tam orantılı, dolgun ve göze çarpan boyutta ortala
            TextMeshProUGUI playLabel = playButtonRef.GetComponentInChildren<TextMeshProUGUI>(true);
            if (playLabel != null)
            {
                playLabel.alignment = TextAlignmentOptions.Center;
                playLabel.fontStyle = FontStyles.Bold;
                playLabel.color = Color.white;
                playLabel.enableAutoSizing = true;
                playLabel.fontSizeMin = 46f;
                playLabel.fontSizeMax = 90f;
                playLabel.fontSize = 84f;
                playLabel.characterSpacing = 6f;
                StretchRect(playLabel.rectTransform, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.88f));
                BlockBlastButtonLabelStyle.ApplyCrispShadow(playLabel);
            }

            if (playButtonRef.GetComponent<ButtonPressBounce>() == null)
            {
                playButtonRef.gameObject.AddComponent<ButtonPressBounce>();
            }
        }

        // İlk aşamaya tutorial ekleneceği için NASIL OYNANIR? butonu ana menüden gizlenir.
        if (howToPlayButtonRef != null)
        {
            howToPlayButtonRef.gameObject.SetActive(false);
        }

        // Alt başparmak dock çubuğu: solda pofuduk MAĞAZA, sağda pofuduk ÖDÜLLER
        RectTransform shopRect = CreateRect("StoreButton", parent, new Vector2(0.08f, 0.046f), new Vector2(0.482f, 0.142f), Vector2.zero, Vector2.zero);
        Image shopImg = shopRect.gameObject.AddComponent<Image>();
        Sprite chosenShop = puffyBlueSprite != null ? puffyBlueSprite : visualAssets.btnBlueSprite;
        if (chosenShop != null)
        {
            shopImg.sprite = chosenShop;
            shopImg.type = chosenShop.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            shopImg.pixelsPerUnitMultiplier = puffyBlueSprite != null ? 1.70f : 1.0f;
            shopImg.color = Color.white;
        }
        else
        {
            shopImg.sprite = roundedRectSprite;
            shopImg.type = Image.Type.Sliced;
            shopImg.color = RoyalBlue;
        }
        Button shopBtn = shopRect.gameObject.AddComponent<Button>();
        shopBtn.targetGraphic = shopImg;
        shopBtn.transition = Selectable.Transition.None;
        shopBtn.onClick.AddListener(() =>
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayLight();
            cosmeticShop?.OpenShop();
        });
        shopRect.gameObject.AddComponent<ButtonPressBounce>();

        if (iconShop3dSprite != null)
        {
            // Buton boyutuna orantılı, göz yormayan büyük 3B butik ikonu (optik dikey merkez y=0.54)
            RectTransform shopIconRt = CreateRect("ShopIcon3D", shopRect, new Vector2(0.06f, 0.20f), new Vector2(0.35f, 0.88f), Vector2.zero, Vector2.zero);
            Image shopIconImg = shopIconRt.gameObject.AddComponent<Image>();
            shopIconImg.sprite = iconShop3dSprite;
            shopIconImg.preserveAspect = true;
            shopIconImg.color = Color.white;
            shopIconImg.raycastTarget = false;
        }
        else
        {
            BuildDiamondIcon("ShopGem", shopRect, new Vector2(0.11f, 0.30f), new Vector2(0.27f, 0.78f), Color.white, new Color(0.75f, 0.92f, 1f, 1f));
        }

        TextMeshProUGUI shopLabel = CreateText("Text", shopRect, "MAĞAZA", 34, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 22f, 36f);
        StretchRect(shopLabel.rectTransform, new Vector2(0.35f, 0.16f), new Vector2(0.94f, 0.92f));
        BlockBlastButtonLabelStyle.ApplyCrispShadow(shopLabel);

        // Sağ alt: ÖDÜLLER (günlük ödül pop-up'ı)
        RectTransform rewardsRect = CreateRect("DailyRewardButton", parent, new Vector2(0.518f, 0.046f), new Vector2(0.92f, 0.142f), Vector2.zero, Vector2.zero);
        Image rewardsImg = rewardsRect.gameObject.AddComponent<Image>();
        Sprite chosenRewards = puffyAmberSprite != null ? puffyAmberSprite : visualAssets.btnAmberSprite;
        if (chosenRewards != null)
        {
            rewardsImg.sprite = chosenRewards;
            rewardsImg.type = chosenRewards.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            rewardsImg.pixelsPerUnitMultiplier = puffyAmberSprite != null ? 1.70f : 1.0f;
            rewardsImg.color = Color.white;
        }
        else
        {
            rewardsImg.sprite = roundedRectSprite;
            rewardsImg.type = Image.Type.Sliced;
            rewardsImg.color = AmberGold;
        }
        Button rewardsBtn = rewardsRect.gameObject.AddComponent<Button>();
        rewardsBtn.targetGraphic = rewardsImg;
        rewardsBtn.transition = Selectable.Transition.None;
        rewardsBtn.onClick.AddListener(OpenDailyModal);
        rewardsRect.gameObject.AddComponent<ButtonPressBounce>();

        if (iconGift3dSprite != null)
        {
            // Buton boyutuna orantılı, göz yormayan büyük 3B hediye ikonu (optik dikey merkez y=0.54)
            RectTransform giftIconRt = CreateRect("GiftIcon3D", rewardsRect, new Vector2(0.06f, 0.20f), new Vector2(0.35f, 0.88f), Vector2.zero, Vector2.zero);
            Image giftIconImg = giftIconRt.gameObject.AddComponent<Image>();
            giftIconImg.sprite = iconGift3dSprite;
            giftIconImg.preserveAspect = true;
            giftIconImg.color = Color.white;
            giftIconImg.raycastTarget = false;
        }
        else
        {
            BuildGiftIcon("GiftIcon", rewardsRect, new Vector2(0.10f, 0.28f), new Vector2(0.27f, 0.80f));
        }

        TextMeshProUGUI rewardsLabel = CreateText("Text", rewardsRect, "ÖDÜLLER", 34, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 22f, 36f);
        StretchRect(rewardsLabel.rectTransform, new Vector2(0.35f, 0.16f), new Vector2(0.94f, 0.92f));
        BlockBlastButtonLabelStyle.ApplyCrispShadow(rewardsLabel);

        // Yanıp sönen mercan bildirim noktası
        RectTransform dotRing = CreateRect("NotifyDot", rewardsRect, new Vector2(0.89f, 0.68f), new Vector2(1.01f, 1.04f), Vector2.zero, Vector2.zero);
        dailyNotifyDot = dotRing.gameObject;
        dailyNotifyDotRect = dotRing;
        Image ringImg = dotRing.gameObject.AddComponent<Image>();
        ringImg.sprite = circleSprite;
        ringImg.color = Color.white;
        ringImg.raycastTarget = false;
        Image innerDot = CreateCircle("Inner", dotRing, new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), CoralAccent);
        innerDot.raycastTarget = false;
    }

    private void BuildDailyRewardModal(Transform startTf)
    {
        const float CardTopAnchorY = 0.925f;

        RectTransform overlay = CreateRect("DailyRewardModal", startTf, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        modalRoot = overlay.gameObject;

        RectTransform scrimRt = CreateRect("ScrimBackdrop", overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image scrimImg = scrimRt.gameObject.AddComponent<Image>();
        scrimImg.color = ModalScrimColor;
        scrimImg.raycastTarget = true;

        Button scrimBtn = scrimRt.gameObject.AddComponent<Button>();
        scrimBtn.targetGraphic = scrimImg;
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.onClick.AddListener(CloseDailyModal);

        RectTransform modalSafe = CreateRect("ModalSafe", overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        modalSafe.gameObject.AddComponent<SafeAreaFitter>();

        RectTransform frame = CreateRect("ModalFrame", modalSafe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        frame.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.92f, 0.87f, 940f, 1280f, 940f / 1280f);
        modalCardRect = frame;

        CreateSoftShadow("CardShadow", frame, new Vector2(-0.035f, -0.035f), new Vector2(1.035f, CardTopAnchorY - 0.012f), 0.30f);

        EndScreenPresenter endScreen = GetComponent<EndScreenPresenter>();
        Sprite popupSprite = endScreen != null ? endScreen.PopupCardSprite : null;

        RectTransform cardBody;

        if (popupSprite != null)
        {
            cardBody = CreateRect("CardBody", frame, Vector2.zero, new Vector2(1f, CardTopAnchorY), Vector2.zero, Vector2.zero);

            Image cardImage = cardBody.gameObject.AddComponent<Image>();
            cardImage.sprite = popupSprite;
            cardImage.type = popupSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            cardImage.color = Color.white;
            cardImage.raycastTarget = true;
        }
        else
        {
            cardBody = CreateRoundedPanel("CardBody", frame, Vector2.zero, new Vector2(1f, CardTopAnchorY), PorcelainWhite, PorcelainBorder, 5f, true);

            Image cardImage = cardBody.GetComponent<Image>();
            if (cardImage != null)
            {
                cardImage.raycastTarget = true;
            }
        }

        RectTransform hero = CreateRect("GiftMedallion", frame, new Vector2(0.375f, 0.81640625f), new Vector2(0.625f, 1f), Vector2.zero, Vector2.zero);

        CreateDailyRewardCircle("HeroHalo", hero, new Vector2(-0.115f, -0.115f), new Vector2(1.115f, 1.115f), new Color(1f, 0.76f, 0.24f, 0.075f));
        CreateDailyRewardCircle("HeroHaloInner", hero, new Vector2(-0.065f, -0.065f), new Vector2(1.065f, 1.065f), new Color(1f, 0.80f, 0.32f, 0.14f));
        CreateDailyRewardCircle("HeroShadow", hero, new Vector2(-0.012f, -0.047f), new Vector2(1.012f, 0.977f), new Color(0.25f, 0.29f, 0.38f, 0.14f));
        CreateDailyRewardCircle("HeroPorcelainLip", hero, new Vector2(0f, -0.024f), new Vector2(1f, 0.976f), PorcelainBorder);

        Image heroRing = CreateDailyRewardCircle("HeroPorcelainRing", hero, Vector2.zero, Vector2.one, PorcelainWhite);
        heroRing.raycastTarget = true;

        CreateDailyRewardCircle("HeroRingHighlight", hero, new Vector2(0.016f, 0.026f), new Vector2(0.984f, 0.994f), Color.white);
        CreateDailyRewardCircle("HeroGoldRim", hero, new Vector2(0.075f, 0.068f), new Vector2(0.925f, 0.918f), new Color(0.94f, 0.65f, 0.22f, 1f));
        CreateDailyRewardCircle("HeroGoldCore", hero, new Vector2(0.082f, 0.087f), new Vector2(0.918f, 0.923f), new Color(1f, 0.84f, 0.46f, 1f));
        CreateDailyRewardCircle("HeroCoreLight", hero, new Vector2(0.103f, 0.134f), new Vector2(0.897f, 0.928f), new Color(1f, 0.92f, 0.68f, 0.72f));

        RectTransform giftWrap = CreateRect("GiftIcon", hero, new Vector2(0.105f, 0.105f), new Vector2(0.895f, 0.895f), Vector2.zero, Vector2.zero);

        if (iconGift3dSprite != null)
        {
            Image giftImage = giftWrap.gameObject.AddComponent<Image>();
            giftImage.sprite = iconGift3dSprite;
            giftImage.type = Image.Type.Simple;
            giftImage.preserveAspect = true;
            giftImage.color = Color.white;
            giftImage.raycastTarget = false;
        }
        else
        {
            BuildGiftIcon("GiftFallback", giftWrap, Vector2.zero, Vector2.one);
        }

        RectTransform closeRect = CreateRect("CloseButton", cardBody, new Vector2(0.840f, 0.880f), new Vector2(0.954f, 0.972f), Vector2.zero, Vector2.zero);

        Sprite close3d = closeButton3dSprite != null
            ? closeButton3dSprite
            : (GameUIManager.Instance != null ? GameUIManager.Instance.CloseButton3dSprite : null);

        Image closeHit = closeRect.gameObject.AddComponent<Image>();
        closeHit.raycastTarget = true;

        if (close3d != null)
        {
            closeHit.sprite = close3d;
            closeHit.type = Image.Type.Simple;
            closeHit.preserveAspect = true;
            closeHit.color = Color.white;
        }
        else
        {
            closeHit.sprite = circleSprite;
            closeHit.color = new Color(0.76f, 0.20f, 0.20f, 1f);
            CreateDailyRewardCircle("CoralLip", closeRect, new Vector2(0f, 0.025f), new Vector2(1f, 1.025f), new Color(0.90f, 0.27f, 0.26f, 1f));
            CreateDailyRewardCircle("CoralFace", closeRect, new Vector2(0.012f, 0.064f), new Vector2(0.988f, 1.04f), CoralAccent);
            CreateDailyRewardCircle("CoralGlow", closeRect, new Vector2(0.075f, 0.48f), new Vector2(0.925f, 0.987f), new Color(1f, 0.78f, 0.72f, 0.19f));
            CreateDailyRewardCircle("GlossHighlight", closeRect, new Vector2(0.19f, 0.795f), new Vector2(0.61f, 0.915f), new Color(1f, 1f, 1f, 0.29f));

            TextMeshProUGUI closeTxt = CreateText("X", closeRect, "X", 47, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 24f, 49f);
            StretchRect(closeTxt.rectTransform, new Vector2(0.08f, 0.105f), new Vector2(0.92f, 0.995f));
            closeTxt.raycastTarget = false;
            BlockBlastButtonLabelStyle.ApplyCrispShadow(closeTxt);
        }

        Button closeBtn = closeRect.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = closeHit;
        closeBtn.transition = Selectable.Transition.None;
        closeBtn.onClick.AddListener(CloseDailyModal);
        closeRect.gameObject.AddComponent<ButtonPressBounce>();

        RectTransform devCoinsRect = CreateRoundedPanel("DevAddCoinsButton", cardBody, new Vector2(0.054f, 0.902f), new Vector2(0.202f, 0.956f), AmberGold, new Color(1f, 0.94f, 0.73f, 0.95f), 2.5f, false);

        Image devCoinsBg = devCoinsRect.GetComponent<Image>();
        if (devCoinsBg != null)
        {
            devCoinsBg.raycastTarget = true;
        }

        Button devCoinsBtn = devCoinsRect.gameObject.AddComponent<Button>();
        devCoinsBtn.targetGraphic = devCoinsBg;
        devCoinsBtn.transition = Selectable.Transition.None;
        devCoinsBtn.onClick.AddListener(() =>
        {
            DailyRewardSystem.AddPrismCoins(500);
            coinPopTimer = 0.32f;
            AudioFeedbackManager.Instance?.PlayTimeBonus();
            HapticsManager.PlayLight();

            if (modalFeedbackObj != null && modalFeedbackText != null)
            {
                modalFeedbackText.text = "+500 PRİZMA (TEST)";
                modalFeedbackObj.SetActive(true);
                modalFeedbackTimer = 1.4f;
            }

            Refresh();
        });
        devCoinsRect.gameObject.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI devCoinsTxt = CreateText("Label", devCoinsRect, "+500", 23, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 14f, 25f);
        StretchRect(devCoinsTxt.rectTransform, new Vector2(0.07f, 0.06f), new Vector2(0.93f, 0.96f));
        devCoinsTxt.raycastTarget = false;

        TextMeshProUGUI headerTitle = CreateText("Title", cardBody, "GÜNLÜK ÖDÜLLER", 49, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 26f, 51f);
        StretchRect(headerTitle.rectTransform, new Vector2(0.065f, 0.815f), new Vector2(0.935f, 0.876f));
        headerTitle.raycastTarget = false;

        Color warmSlate = Color.Lerp(SlateMuted, new Color(0.58f, 0.48f, 0.38f, 1f), 0.18f);
        TextMeshProUGUI headerSub = CreateText("Subtitle", cardBody, "Her gün gir, prizma biriktir!", 27, warmSlate, TextAlignmentOptions.Center, FontStyles.Normal, 16f, 29f);
        StretchRect(headerSub.rectTransform, new Vector2(0.075f, 0.775f), new Vector2(0.925f, 0.816f));
        headerSub.raycastTarget = false;

        int count = Mathf.Max(1, DailyRewardSystem.CycleLength);
        modalCards = new DayCardRefs[count];

        const float gridL = 0.052f;
        const float gridR = 0.948f;
        const float gapX = 0.022f;
        const float colW = (gridR - gridL - gapX * 2f) / 3f;

        for (int i = 0; i < count; i++)
        {
            int day = i + 1;

            if (day <= 6)
            {
                int col = i % 3;
                float x0 = gridL + col * (colW + gapX);
                float y0 = day <= 3 ? 0.548f : 0.332f;
                float y1 = day <= 3 ? 0.747f : 0.531f;

                modalCards[i] = BuildModalDayCard(cardBody, day, new Vector2(x0, y0), new Vector2(x0 + colW, y1), false);
            }
            else
            {
                modalCards[i] = BuildModalDayCard(cardBody, day, new Vector2(gridL, 0.166f), new Vector2(gridR, 0.315f), true);
            }
        }

        CreateSoftShadow("ClaimShadow", cardBody, new Vector2(0.085f, 0.020f), new Vector2(0.915f, 0.134f), 0.20f);

        RectTransform claimBtnRect = CreateRect("ClaimButton", cardBody, new Vector2(0.071f, 0.030f), new Vector2(0.929f, 0.149f), Vector2.zero, Vector2.zero);
        modalClaimBg = claimBtnRect.gameObject.AddComponent<Image>();

        Sprite initialClaimSprite = puffyEmeraldSprite != null ? puffyEmeraldSprite : visualAssets.btnEmeraldSprite;

        if (initialClaimSprite != null)
        {
            modalClaimBg.sprite = initialClaimSprite;
            modalClaimBg.type = initialClaimSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            modalClaimBg.pixelsPerUnitMultiplier = puffyEmeraldSprite != null ? 1.80f : 1f;
            modalClaimBg.color = Color.white;
        }
        else
        {
            modalClaimBg.sprite = roundedRectSprite;
            modalClaimBg.type = Image.Type.Sliced;
            modalClaimBg.color = EmeraldMain;
        }

        modalClaimBg.raycastTarget = true;

        modalClaimButton = claimBtnRect.gameObject.AddComponent<Button>();
        modalClaimButton.targetGraphic = modalClaimBg;
        modalClaimButton.transition = Selectable.Transition.None;
        modalClaimButton.onClick.AddListener(OnClaimRewardClicked);
        claimBtnRect.gameObject.AddComponent<ButtonPressBounce>();

        modalClaimLabel = CreateText("ClaimLabel", claimBtnRect, "ÖDÜLÜ AL", 44, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 24f, 46f);
        modalClaimLabel.rectTransform.anchorMin = Vector2.zero;
        modalClaimLabel.rectTransform.anchorMax = Vector2.one;
        modalClaimLabel.rectTransform.offsetMin = new Vector2(24f, 14f);
        modalClaimLabel.rectTransform.offsetMax = new Vector2(-24f, -5f);
        modalClaimLabel.raycastTarget = false;
        BlockBlastButtonLabelStyle.ApplyCrispShadow(modalClaimLabel);

        RectTransform feedbackRect = CreateRoundedPanel("ClaimFeedback", cardBody, new Vector2(0.105f, 0.763f), new Vector2(0.895f, 0.817f), EmeraldSoftBg, EmeraldBorder, 2.5f, false);
        modalFeedbackObj = feedbackRect.gameObject;

        modalFeedbackText = CreateText("FeedbackText", feedbackRect, "", 24, EmeraldLip, TextAlignmentOptions.Center, FontStyles.Bold, 14f, 26f);
        StretchRect(modalFeedbackText.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
        modalFeedbackText.raycastTarget = false;
        modalFeedbackObj.SetActive(false);

        modalRoot.SetActive(false);
    }

    private DayCardRefs BuildModalDayCard(RectTransform parent, int day, Vector2 aMin, Vector2 aMax, bool isGrandBanner)
    {
        RectTransform root = CreateRect($"ModalDay_{day}", parent, aMin, aMax, Vector2.zero, Vector2.zero);

        Sprite cushionSprite = puffyHudPillSprite != null ? puffyHudPillSprite : roundedRectSprite;
        float cushionMultiplier = puffyHudPillSprite != null ? 1.65f : 1f;

        Image borderImg = root.gameObject.AddComponent<Image>();
        borderImg.sprite = cushionSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.pixelsPerUnitMultiplier = cushionMultiplier;
        borderImg.color = isGrandBanner ? AmberGold : UpcomingBorder;
        borderImg.raycastTarget = false;

        float inset = isGrandBanner ? 5.5f : 4.5f;

        RectTransform faceRect = CreateRect("Face", root, Vector2.zero, Vector2.one, new Vector2(inset, inset + 3f), new Vector2(-inset, -inset));

        Image faceImg = faceRect.gameObject.AddComponent<Image>();
        faceImg.sprite = cushionSprite;
        faceImg.type = Image.Type.Sliced;
        faceImg.pixelsPerUnitMultiplier = cushionMultiplier;
        faceImg.color = isGrandBanner ? GrandPrizeBg : UpcomingCardBg;
        faceImg.raycastTarget = false;

        if (isGrandBanner)
        {
            RectTransform pWrap = CreateRect("GrandPrismWrap", faceRect, new Vector2(0.022f, 0.045f), new Vector2(0.254f, 0.955f), Vector2.zero, Vector2.zero);

            BuildCoinIconOrDiamond("SubCoinL", pWrap, new Vector2(0.005f, 0.065f), new Vector2(0.505f, 0.705f), new Color(0.98f, 0.56f, 0.10f, 1f), new Color(1f, 0.90f, 0.58f, 1f));
            BuildCoinIconOrDiamond("SubCoinR", pWrap, new Vector2(0.495f, 0.065f), new Vector2(0.995f, 0.705f), new Color(0.98f, 0.56f, 0.10f, 1f), new Color(1f, 0.90f, 0.58f, 1f));
            BuildCoinIconOrDiamond("MainCoin", pWrap, new Vector2(0.18f, 0.17f), new Vector2(0.82f, 0.99f), AmberGold, new Color(1f, 0.96f, 0.78f, 1f));

            GameObject checkObj = BuildCheckmarkBadge("CheckBadge", faceRect, new Vector2(0.060f, 0.105f), new Vector2(0.218f, 0.895f), EmeraldMain);

            TextMeshProUGUI dayLbl = CreateText("DayLabel", faceRect, $"{day}. GÜN", 27, new Color(0.68f, 0.36f, 0.02f, 1f), TextAlignmentOptions.Left, FontStyles.Bold, 15f, 29f);
            StretchRect(dayLbl.rectTransform, new Vector2(0.268f, 0.635f), new Vector2(0.735f, 0.925f));
            dayLbl.raycastTarget = false;

            TextMeshProUGUI rewardLbl = CreateText("RewardLabel", faceRect, "+750 PRİZMA", 37, SlateNavy, TextAlignmentOptions.Left, FontStyles.Bold, 19f, 39f);
            StretchRect(rewardLbl.rectTransform, new Vector2(0.268f, 0.285f), new Vector2(0.755f, 0.645f));
            rewardLbl.raycastTarget = false;

            TextMeshProUGUI subLbl = CreateText("SubtitleLabel", faceRect, "Haftalık dev ödül!", 20, new Color(0.52f, 0.34f, 0.10f, 1f), TextAlignmentOptions.Left, FontStyles.Normal, 12f, 22f);
            StretchRect(subLbl.rectTransform, new Vector2(0.268f, 0.065f), new Vector2(0.935f, 0.285f));
            subLbl.raycastTarget = false;

            RectTransform tagRect = CreateRoundedPanel("StatusTag", faceRect, new Vector2(0.755f, 0.555f), new Vector2(0.960f, 0.875f), CoralAccent, Color.clear, 0f, false);

            Image tagBg = tagRect.GetComponent<Image>();
            if (tagBg != null)
            {
                tagBg.raycastTarget = false;
            }

            TextMeshProUGUI tagText = CreateText("TagText", tagRect, "BUGÜN!", 19, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 11f, 21f);
            StretchRect(tagText.rectTransform, new Vector2(0.055f, 0.055f), new Vector2(0.945f, 0.945f));
            tagText.raycastTarget = false;
            BlockBlastButtonLabelStyle.ApplyCrispShadow(tagText);

            return new DayCardRefs
            {
                root = root,
                borderImage = borderImg,
                faceImage = faceImg,
                dayLabel = dayLbl,
                rewardLabel = rewardLbl,
                subtitleLabel = subLbl,
                prismIconObj = pWrap.gameObject,
                checkBadgeObj = checkObj,
                statusTagObj = tagRect.gameObject,
                statusTagBg = tagBg,
                statusTagText = tagText,
                isGrandPrize = true,
                baseScale = Vector3.one
            };
        }

        TextMeshProUGUI stdDayLbl = CreateText("DayLabel", faceRect, $"GÜN {day}", 25, SlateMuted, TextAlignmentOptions.Center, FontStyles.Bold, 14f, 27f);
        StretchRect(stdDayLbl.rectTransform, new Vector2(0.075f, 0.765f), new Vector2(0.925f, 0.955f));
        stdDayLbl.raycastTarget = false;

        RectTransform stdPrismWrap = CreateRect("PrismWrap", faceRect, new Vector2(0.292f, 0.295f), new Vector2(0.708f, 0.765f), Vector2.zero, Vector2.zero);

        BuildCoinIconOrDiamond("PrismCoin", stdPrismWrap, Vector2.zero, Vector2.one, AmberGold, new Color(1f, 0.95f, 0.74f, 1f));

        GameObject stdCheckObj = BuildCheckmarkBadge("CheckBadge", faceRect, new Vector2(0.285f, 0.288f), new Vector2(0.715f, 0.772f), EmeraldMain);

        TextMeshProUGUI stdRewardLbl = CreateText("RewardLabel", faceRect, "+100", 31, SlateNavy, TextAlignmentOptions.Center, FontStyles.Bold, 16f, 33f);
        StretchRect(stdRewardLbl.rectTransform, new Vector2(0.055f, 0.125f), new Vector2(0.945f, 0.31f));
        stdRewardLbl.raycastTarget = false;

        TextMeshProUGUI stdSubLbl = CreateText("SubtitleLabel", faceRect, "", 16, SlateMuted, TextAlignmentOptions.Center, FontStyles.Normal, 10f, 18f);
        StretchRect(stdSubLbl.rectTransform, new Vector2(0.045f, 0.022f), new Vector2(0.955f, 0.135f));
        stdSubLbl.raycastTarget = false;

        RectTransform stdTagRect = CreateRoundedPanel("StatusTag", faceRect, new Vector2(0.135f, 0.765f), new Vector2(0.865f, 0.958f), CoralAccent, Color.clear, 0f, false);

        Image stdTagBg = stdTagRect.GetComponent<Image>();
        if (stdTagBg != null)
        {
            stdTagBg.raycastTarget = false;
        }

        TextMeshProUGUI stdTagText = CreateText("TagText", stdTagRect, "BUGÜN!", 18, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 11f, 20f);
        StretchRect(stdTagText.rectTransform, new Vector2(0.045f, 0.035f), new Vector2(0.955f, 0.975f));
        stdTagText.raycastTarget = false;
        BlockBlastButtonLabelStyle.ApplyCrispShadow(stdTagText);

        return new DayCardRefs
        {
            root = root,
            borderImage = borderImg,
            faceImage = faceImg,
            dayLabel = stdDayLbl,
            rewardLabel = stdRewardLbl,
            subtitleLabel = stdSubLbl,
            prismIconObj = stdPrismWrap.gameObject,
            checkBadgeObj = stdCheckObj,
            statusTagObj = stdTagRect.gameObject,
            statusTagBg = stdTagBg,
            statusTagText = stdTagText,
            isGrandPrize = false,
            baseScale = Vector3.one
        };
    }

    private Image CreateDailyRewardCircle(string objectName, RectTransform parent, Vector2 aMin, Vector2 aMax, Color color)
    {
        RectTransform rect = CreateRect(objectName, parent, aMin, aMax, Vector2.zero, Vector2.zero);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = circleSprite;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void RefreshCardCollection(DayCardRefs[] cards, int cycleLength, bool compact)
    {
        if (cards == null)
        {
            return;
        }

        for (int i = 0; i < cards.Length && i < cycleLength; i++)
        {
            DayCardRefs card = cards[i];
            if (card == null)
            {
                continue;
            }

            int day = i + 1;
            DailyRewardInfo info = DailyRewardSystem.GetRewardInfo(day);
            DailyRewardState state = DailyRewardSystem.GetDayState(day);
            bool isGrand = info.isGrandPrize || card.isGrandPrize;

            card.isAvailable = state == DailyRewardState.Available;
            if (!card.isAvailable && card.root != null)
            {
                card.root.localScale = card.baseScale;
            }

            if (card.dayLabel != null)
            {
                if (compact)
                {
                    card.dayLabel.text = isGrand ? $"G{day}*" : $"G{day}";
                }
                else if (isGrand)
                {
                    card.dayLabel.text = $"{day}. GÜN";
                }
                else
                {
                    card.dayLabel.text = $"{day}. GÜN";
                }
            }

            if (card.rewardLabel != null)
            {
                if (compact)
                {
                    card.rewardLabel.text = $"+{info.prismReward}";
                }
                else if (isGrand)
                {
                    card.rewardLabel.text = info.timeBoosters > 0
                        ? $"+{info.prismReward} PRİZMA · +{info.timeBoosters} GÜÇ"
                        : $"+{info.prismReward} PRİZMA";
                }
                else
                {
                    card.rewardLabel.text = $"+{info.prismReward}";
                }
            }

            if (card.subtitleLabel != null)
            {
                if (!string.IsNullOrEmpty(info.subtitle))
                {
                    card.subtitleLabel.text = info.subtitle;
                }
                else if (info.timeBoosters > 0)
                {
                    card.subtitleLabel.text = $"+{info.timeBoosters} Süre Gücü";
                }
                else
                {
                    card.subtitleLabel.text = isGrand ? "Haftalık dev ödül!" : "Prizma";
                }
            }

            if (state == DailyRewardState.Claimed)
            {
                card.borderImage.color = EmeraldBorder;
                card.faceImage.color = EmeraldSoftBg;
                if (card.prismIconObj != null) card.prismIconObj.SetActive(false);
                if (card.checkBadgeObj != null) card.checkBadgeObj.SetActive(true);
                if (card.statusTagObj != null) card.statusTagObj.SetActive(false);
                if (card.rewardLabel != null)
                {
                    card.rewardLabel.gameObject.SetActive(true);
                    card.rewardLabel.color = EmeraldLip;
                }
                if (card.dayLabel != null)
                {
                    card.dayLabel.gameObject.SetActive(true);
                    card.dayLabel.color = EmeraldLip;
                }
            }
            else if (state == DailyRewardState.Available)
            {
                card.borderImage.color = AmberGold;
                card.faceImage.color = isGrand ? GrandPrizeBg : AmberCreamBg;
                if (card.prismIconObj != null) card.prismIconObj.SetActive(true);
                if (card.checkBadgeObj != null) card.checkBadgeObj.SetActive(false);
                if (card.statusTagObj != null)
                {
                    card.statusTagObj.SetActive(true);
                    if (card.statusTagBg != null) card.statusTagBg.color = CoralAccent;
                    if (card.statusTagText != null) card.statusTagText.text = compact ? "AL!" : "BUGÜN!";
                }
                if (card.rewardLabel != null)
                {
                    card.rewardLabel.gameObject.SetActive(!compact);
                    card.rewardLabel.color = SlateNavy;
                }
                if (card.dayLabel != null)
                {
                    card.dayLabel.gameObject.SetActive(compact || isGrand);
                    card.dayLabel.color = new Color(0.72f, 0.39f, 0.02f, 1f);
                }
            }
            else
            {
                card.borderImage.color = isGrand ? AmberGold : UpcomingBorder;
                card.faceImage.color = isGrand ? GrandPrizeBg : UpcomingCardBg;
                if (card.prismIconObj != null) card.prismIconObj.SetActive(true);
                if (card.checkBadgeObj != null) card.checkBadgeObj.SetActive(false);
                if (card.statusTagObj != null) card.statusTagObj.SetActive(false);
                if (card.rewardLabel != null)
                {
                    card.rewardLabel.gameObject.SetActive(true);
                    card.rewardLabel.color = isGrand ? SlateNavy : SlateMuted;
                }
                if (card.dayLabel != null)
                {
                    card.dayLabel.gameObject.SetActive(true);
                    card.dayLabel.color = isGrand ? new Color(0.68f, 0.36f, 0.02f, 1f) : SlateMuted;
                }
            }
        }
    }

    private static void UpdateDayCardPulse(DayCardRefs[] cards, float pulseScale)
    {
        if (cards == null)
        {
            return;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            DayCardRefs card = cards[i];
            if (card != null && card.isAvailable && card.root != null)
            {
                card.root.localScale = card.baseScale * pulseScale;
            }
        }
    }

    private RectTransform CreateRoundedPanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color fillColor,
        Color borderColor,
        float borderInset,
        bool addShadow)
    {
        if (addShadow)
        {
            CreateSoftShadow($"{name}_Shadow", parent, anchorMin + new Vector2(-0.01f, -0.012f), anchorMax + new Vector2(0.01f, -0.008f), 0.16f);
        }

        RectTransform root = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image outerImg = root.gameObject.AddComponent<Image>();
        outerImg.sprite = roundedRectSprite;
        outerImg.type = Image.Type.Sliced;

        if (borderInset > 0.01f && borderColor.a > 0.01f)
        {
            outerImg.color = borderColor;
            RectTransform inner = CreateRect("Fill", root, Vector2.zero, Vector2.one, new Vector2(borderInset, borderInset), new Vector2(-borderInset, -borderInset));
            Image innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.sprite = roundedRectSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = fillColor;
            innerImg.raycastTarget = false;
        }
        else
        {
            outerImg.color = fillColor;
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

    private Image CreateCircle(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image img = rect.gameObject.AddComponent<Image>();
        img.sprite = circleSprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void BuildCoinIconOrDiamond(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color outerColor, Color innerHighlight)
    {
        if (iconCoin3dSprite != null)
        {
            RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = iconCoin3dSprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return;
        }

        BuildDiamondIcon(name, parent, anchorMin, anchorMax, outerColor, innerHighlight);
    }

    private void BuildDiamondIcon(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color outerColor, Color innerHighlight)
    {
        RectTransform wrap = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        RectTransform outer = CreateRect("Outer", wrap, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero);
        outer.localEulerAngles = new Vector3(0f, 0f, 45f);
        Image outerImg = outer.gameObject.AddComponent<Image>();
        outerImg.sprite = roundedRectSprite;
        outerImg.color = outerColor;
        outerImg.raycastTarget = false;

        RectTransform inner = CreateRect("Inner", outer, new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f), Vector2.zero, Vector2.zero);
        Image innerImg = inner.gameObject.AddComponent<Image>();
        innerImg.sprite = roundedRectSprite;
        innerImg.color = innerHighlight;
        innerImg.raycastTarget = false;
    }

    private void BuildGiftIcon(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform wrap = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);

        // Hediye kutusu gövdesi
        RectTransform boxBody = CreateRect("Body", wrap, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.62f), Vector2.zero, Vector2.zero);
        Image bodyImg = boxBody.gameObject.AddComponent<Image>();
        bodyImg.color = new Color(0.99f, 0.96f, 0.88f, 1f);
        bodyImg.raycastTarget = false;

        // Kutu kapağı
        RectTransform lid = CreateRect("Lid", wrap, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        Image lidImg = lid.gameObject.AddComponent<Image>();
        lidImg.color = Color.white;
        lidImg.raycastTarget = false;

        // Mercan dikey kurdele
        RectTransform ribbonV = CreateRect("RibbonV", wrap, new Vector2(0.41f, 0.08f), new Vector2(0.59f, 0.86f), Vector2.zero, Vector2.zero);
        Image ribImg = ribbonV.gameObject.AddComponent<Image>();
        ribImg.color = CoralAccent;
        ribImg.raycastTarget = false;

        // Kurdele fiyonkları
        RectTransform bowL = CreateRect("BowL", wrap, new Vector2(0.24f, 0.82f), new Vector2(0.48f, 1.00f), Vector2.zero, Vector2.zero);
        bowL.localEulerAngles = new Vector3(0f, 0f, -18f);
        Image bowLImg = bowL.gameObject.AddComponent<Image>();
        bowLImg.color = CoralAccent;
        bowLImg.raycastTarget = false;

        RectTransform bowR = CreateRect("BowR", wrap, new Vector2(0.52f, 0.82f), new Vector2(0.76f, 1.00f), Vector2.zero, Vector2.zero);
        bowR.localEulerAngles = new Vector3(0f, 0f, 18f);
        Image bowRImg = bowR.gameObject.AddComponent<Image>();
        bowRImg.color = CoralAccent;
        bowRImg.raycastTarget = false;
    }

    private GameObject BuildCheckmarkBadge(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color badgeColor)
    {
        if (iconCheck3dSprite != null)
        {
            RectTransform rt3d = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image img3d = rt3d.gameObject.AddComponent<Image>();
            img3d.sprite = iconCheck3dSprite;
            img3d.preserveAspect = true;
            img3d.color = Color.white;
            img3d.raycastTarget = false;
            return rt3d.gameObject;
        }

        Image bg = CreateCircle(name, parent, anchorMin, anchorMax, badgeColor);
        RectTransform rt = bg.rectTransform;

        // Prosedürel iki çubuklu onay işareti (✓ font glyph'i yerine garantili vektör çizim)
        RectTransform shortArm = CreateRect("ShortArm", rt, new Vector2(0.24f, 0.30f), new Vector2(0.44f, 0.44f), Vector2.zero, Vector2.zero);
        shortArm.pivot = new Vector2(0.85f, 0.5f);
        shortArm.localEulerAngles = new Vector3(0f, 0f, -45f);
        Image shortImg = shortArm.gameObject.AddComponent<Image>();
        shortImg.sprite = roundedRectSprite;
        shortImg.color = Color.white;
        shortImg.raycastTarget = false;

        RectTransform longArm = CreateRect("LongArm", rt, new Vector2(0.38f, 0.30f), new Vector2(0.82f, 0.44f), Vector2.zero, Vector2.zero);
        longArm.pivot = new Vector2(0.12f, 0.5f);
        longArm.localEulerAngles = new Vector3(0f, 0f, 45f);
        Image longImg = longArm.gameObject.AddComponent<Image>();
        longImg.sprite = roundedRectSprite;
        longImg.color = Color.white;
        longImg.raycastTarget = false;

        return bg.gameObject;
    }

    private RectTransform CreateFallbackHeroTile(string name, Transform parent, Sprite sprite, Vector2 aMin, Vector2 aMax, float rotZ)
    {
        RectTransform rect = CreateRect(name, parent, aMin, aMax, Vector2.zero, Vector2.zero);
        rect.localEulerAngles = new Vector3(0f, 0f, rotZ);
        Image img = rect.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;
        return rect;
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
        float maxAutoSize)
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
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        if (visualAssets.fontAsset != null)
        {
            tmp.font = visualAssets.fontAsset;
        }

        return tmp;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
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

    private static void StretchRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private static void DeactivateChildByName(Transform parent, string childName)
    {
        if (parent == null)
        {
            return;
        }

        Transform child = parent.Find(childName);
        if (child != null)
        {
            child.gameObject.SetActive(false);
        }
    }

    private void BuildProceduralSprites()
    {
        roundedRectTex = CreateRoundedRectTexture(64, 18f);
        roundedRectSprite = Sprite.Create(roundedRectTex, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(20f, 20f, 20f, 20f));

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
                float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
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