using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class OutOfLivesModalPresenter : MonoBehaviour
{
    private const float ReferenceWidth = 940f;
    private const float ReferenceHeight = 1280f;
    private const float CardTopAnchorY = 0.925f;
    private const float OpenAnimDuration = 0.24f;
    private const float ButtonPPU = 1.65f;
    private const float CushionPPU = 1.65f;
    private const float PackRowHeight = 152f;
    private const float PackSpacing = 10f;
    private const float ScrollBottomInset = 34f;
    private const int NoticeSortingOrder = 500;

    private static readonly CultureInfo TurkishCulture =
        CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Color ScrimColor =
        new Color32(15, 29, 53, 164);

    private static readonly Color TitleNavy =
        new Color32(25, 43, 72, 255);

    private static readonly Color InkMuted =
        new Color32(88, 110, 139, 255);

    private static readonly Color EmeraldText =
        new Color32(14, 135, 92, 255);

    private static readonly Color AmberText =
        new Color32(170, 100, 16, 255);

    private static readonly Color HeartCoral =
        new Color32(248, 72, 96, 255);

    private static readonly Color EmptyHeartTint =
        new Color32(194, 209, 229, 255);

    private static readonly Color CardPorcelain =
        new Color32(250, 253, 255, 255);

    private static readonly Color WarmPorcelain =
        new Color32(255, 252, 247, 255);

    private static readonly Color MintPorcelain =
        new Color32(225, 255, 241, 255);

    private static readonly Color GoldPorcelain =
        new Color32(255, 242, 205, 255);

    private static readonly Color TrayPorcelain =
        new Color32(255, 248, 241, 255);

    private static readonly Color CoinBalanceTint =
        new Color32(255, 244, 213, 255);

    private static readonly Color StatusFullTint =
        new Color32(225, 255, 239, 255);

    private static readonly Color StatusRegenTint =
        new Color32(235, 245, 255, 255);

    private static readonly Color StatusEmptyTint =
        new Color32(255, 227, 233, 255);

    private static readonly Color RoseCore =
        new Color32(255, 211, 222, 255);

    private static readonly Color GoldCore =
        new Color32(255, 229, 153, 255);

    private static readonly Color RoseGlow =
        new Color32(255, 126, 158, 160);

    private static readonly Color GoldGlow =
        new Color32(255, 192, 47, 205);

    private static readonly Color BlueFallback =
        new Color32(48, 146, 247, 255);

    private static readonly Color EmeraldFallback =
        new Color32(25, 194, 126, 255);

    private static readonly Color AmberFallback =
        new Color32(255, 167, 31, 255);

    private static readonly Color CoralFallback =
        new Color32(255, 79, 91, 255);

    private static readonly Color DisabledPillTint =
        new Color32(209, 220, 233, 255);

    private static readonly Color DisabledLabelInk =
        new Color32(91, 111, 137, 255);

    private static readonly Color BannerInfoBg =
        new Color32(230, 242, 255, 255);

    private static readonly Color BannerInfoBorder =
        new Color32(142, 190, 246, 255);

    private static readonly Color BannerInfoInk =
        new Color32(30, 83, 151, 255);

    private static readonly Color BannerSuccessBg =
        new Color32(224, 252, 235, 255);

    private static readonly Color BannerSuccessBorder =
        new Color32(93, 207, 155, 255);

    private static readonly Color BannerSuccessInk =
        new Color32(13, 123, 78, 255);

    private static readonly Color BannerWarnBg =
        new Color32(255, 232, 235, 255);

    private static readonly Color BannerWarnBorder =
        new Color32(245, 147, 161, 255);

    private static readonly Color BannerWarnInk =
        new Color32(181, 42, 63, 255);

    private enum PackButtonTheme
    {
        Blue,
        Amber,
        Emerald,
        Coral
    }

    private enum PackCardHighlight
    {
        Neutral,
        Amber,
        Emerald
    }

    private enum PackArtwork
    {
        SingleHeart,
        FullHearts,
        UnlimitedOneHour,
        UnlimitedSixHours,
        SingleCoin,
        DoubleCoin,
        TripleCoin,
        LargeCoinCluster,
        GiantCoinCluster
    }

    private enum GeneratedSurface
    {
        Porcelain,
        Glossy,
        CeramicDisc,
        RecessedDisc,
        GlossyDisc,
        Glow,
        Coin
    }

    private sealed class CushionRef
    {
        public Image image;
        public float pixelsPerUnit;
    }

    private sealed class ButtonVisualRef
    {
        public Image image;
        public PackButtonTheme theme;
        public bool circular;
    }

    private sealed class ArtworkRef
    {
        public Image image;
        public bool usesHeart;
    }

    private readonly List<CushionRef> cushions =
        new List<CushionRef>(20);

    private readonly List<ButtonVisualRef> buttonVisuals =
        new List<ButtonVisualRef>(16);

    private readonly List<ArtworkRef> artworkImages =
        new List<ArtworkRef>(30);

    private readonly Image[] heartSlots =
        new Image[LivesSystem.MaxLives];

    private readonly Image[] heartShadows =
        new Image[LivesSystem.MaxLives];

    private GameObject modalRoot;
    private RectTransform frameRect;
    private RectTransform designContainer;
    private RectTransform animContainer;
    private CanvasGroup canvasGroup;

    private Image heroHaloImage;
    private Image heroCoreImage;
    private Image heroInnerGlow;
    private Image heroBadgeImage;
    private Image heroGroundShadow;
    private TextMeshProUGUI titleText;

    private GameObject coinsViewRoot;
    private ScrollRect coinsScrollRect;
    private TextMeshProUGUI coinsBalanceLabel;

    private GameObject livesViewRoot;
    private ScrollRect livesScrollRect;
    private TextMeshProUGUI livesBalanceLabel;
    private Image statusPillImage;
    private TextMeshProUGUI statusText;

    private Button singleLifeButton;
    private Image singleLifeBtnImage;
    private TextMeshProUGUI singleLifeBtnLabel;

    private Button fullRefillButton;
    private Image fullRefillBtnImage;
    private TextMeshProUGUI fullRefillBtnLabel;

    private GameObject noticeModalRoot;
    private Canvas noticeModalCanvas;
    private RectTransform noticeCardTransform;
    private Image noticeHeroHalo;
    private Image noticeHeroIcon;
    private TextMeshProUGUI noticeTitleText;
    private TextMeshProUGUI noticeBodyText;
    private Button noticeActionBtn;
    private Image noticeActionImg;
    private TextMeshProUGUI noticeActionLabel;
    private bool noticeIsPrismPrompt;

    private Sprite puffyEmeraldSprite;
    private Sprite puffyBlueSprite;
    private Sprite puffyAmberSprite;
    private Sprite puffyCoralSprite;
    private Sprite puffyHudPillSprite;

    private Sprite coin3dSprite;
    private Sprite packCoinsStackSprite;
    private Sprite packCoinsPouchSprite;
    private Sprite packCoinsChestSprite;

    private Image packStackImage;
    private Image packPouchSmallImage;
    private Image packPouchLargeImage;
    private Image packChestImage;
    private Sprite heartFullSprite;
    private Sprite heartEmptySprite;
    private Sprite heartBrokenSprite;
    private Sprite closeButton3dSprite;
    private Image mainCloseImage;
    private GameObject mainCloseGlyphObj;
    private Image noticeCloseImage;
    private GameObject noticeCloseGlyphObj;

    private Texture2D porcelainTex;
    private Sprite porcelainSprite;

    private Texture2D glossyTex;
    private Sprite glossySprite;

    private Texture2D ceramicDiscTex;
    private Sprite ceramicDiscSprite;

    private Texture2D recessedDiscTex;
    private Sprite recessedDiscSprite;

    private Texture2D glossyDiscTex;
    private Sprite glossyDiscSprite;

    private Texture2D softGlowTex;
    private Sprite softGlowSprite;

    private Texture2D fallbackCoinTex;
    private Sprite fallbackCoinSprite;

    private Texture2D heartTex;
    private Sprite fallbackHeartSprite;

    private Texture2D infinityTex;
    private Sprite infinitySprite;

    private bool isBuilt;
    private bool isCoinsMode;
    private bool isAnimatingOpen;
    private bool pendingScrollReset;

    private float openElapsed;
    private float pulseTime;
    private float lastDesignScale = -1f;

    private int lastShownLives = -1;
    private int lastShownSeconds = -1;
    private int lastShownCoins = -1;

    public void ApplyPuffySprites(
        Sprite emerald,
        Sprite blue,
        Sprite hudPill,
        Sprite amber = null,
        Sprite coral = null)
    {
        if (emerald != null)
        {
            puffyEmeraldSprite = emerald;
        }

        if (blue != null)
        {
            puffyBlueSprite = blue;
        }

        if (hudPill != null)
        {
            puffyHudPillSprite = hudPill;
        }

        if (amber != null)
        {
            puffyAmberSprite = amber;
        }

        if (coral != null)
        {
            puffyCoralSprite = coral;
        }

        RefreshAssignedSprites();
    }

    public void ApplyHeartSprites(Sprite full, Sprite empty, Sprite broken)
    {
        if (full != null)
        {
            heartFullSprite = full;
        }

        if (empty != null)
        {
            heartEmptySprite = empty;
        }

        if (broken != null)
        {
            heartBrokenSprite = broken;
        }

        RefreshAssignedSprites();
    }

    public void ApplyCoinSprite(Sprite coin3d)
    {
        if (coin3d != null)
        {
            coin3dSprite = coin3d;
        }

        RefreshAssignedSprites();
    }

    // Prizma mağazası paket görsellerini (deste, çuval, sandık) bağlar.
    public void ApplyCoinPackSprites(Sprite stack, Sprite pouch, Sprite chest)
    {
        if (stack != null) packCoinsStackSprite = stack;
        if (pouch != null) packCoinsPouchSprite = pouch;
        if (chest != null) packCoinsChestSprite = chest;

        RefreshAssignedSprites();
    }

    public void ApplyCloseButtonSprite(Sprite close3d)
    {
        if (close3d != null)
        {
            closeButton3dSprite = close3d;
        }
        ApplyCloseButtonVisual(mainCloseImage, mainCloseGlyphObj);
        ApplyCloseButtonVisual(noticeCloseImage, noticeCloseGlyphObj);
    }

    private Sprite ResolveCloseButton3dSprite()
    {
        if (closeButton3dSprite != null) return closeButton3dSprite;
        if (GameUIManager.Instance != null && GameUIManager.Instance.CloseButton3dSprite != null)
        {
            closeButton3dSprite = GameUIManager.Instance.CloseButton3dSprite;
            return closeButton3dSprite;
        }
        return null;
    }

    private void ApplyCloseButtonVisual(Image img, GameObject fallbackGlyph)
    {
        if (img == null) return;
        Sprite close3d = ResolveCloseButton3dSprite();
        if (close3d != null)
        {
            img.sprite = close3d;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            if (fallbackGlyph != null) fallbackGlyph.SetActive(false);
        }
        else
        {
            ApplyGlossySprite(img, null, CoralFallback, true);
            if (fallbackGlyph != null) fallbackGlyph.SetActive(true);
        }
    }

    public void Show(Transform canvasRoot)
    {
        ShowInternal(canvasRoot, false);
    }

    public void ShowLivesTab(Transform canvasRoot)
    {
        ShowInternal(canvasRoot, false);
    }

    public void ShowCoinsTab(Transform canvasRoot)
    {
        ShowInternal(canvasRoot, true);
    }

    public void Hide()
    {
        isAnimatingOpen = false;
        pendingScrollReset = false;

        HideNoticeBanner();

        if (livesScrollRect != null)
        {
            livesScrollRect.StopMovement();
        }

        if (coinsScrollRect != null)
        {
            coinsScrollRect.StopMovement();
        }

        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
        }
    }

    private void OnEnable()
    {
        LivesSystem.OnLivesChanged += HandleStateChanged;
        DailyRewardSystem.OnStateChanged += HandleStateChanged;

        if (modalRoot != null && modalRoot.activeInHierarchy)
        {
            InvalidateDisplayedState();
            RefreshLabels();
        }
    }

    private void OnDisable()
    {
        LivesSystem.OnLivesChanged -= HandleStateChanged;
        DailyRewardSystem.OnStateChanged -= HandleStateChanged;
    }

    private void OnDestroy()
    {
        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
            Destroy(modalRoot);
            modalRoot = null;
        }

        DestroyUnityObject(ref porcelainSprite);
        DestroyUnityObject(ref porcelainTex);

        DestroyUnityObject(ref glossySprite);
        DestroyUnityObject(ref glossyTex);

        DestroyUnityObject(ref ceramicDiscSprite);
        DestroyUnityObject(ref ceramicDiscTex);

        DestroyUnityObject(ref recessedDiscSprite);
        DestroyUnityObject(ref recessedDiscTex);

        DestroyUnityObject(ref glossyDiscSprite);
        DestroyUnityObject(ref glossyDiscTex);

        DestroyUnityObject(ref softGlowSprite);
        DestroyUnityObject(ref softGlowTex);

        DestroyUnityObject(ref fallbackCoinSprite);
        DestroyUnityObject(ref fallbackCoinTex);

        DestroyUnityObject(ref fallbackHeartSprite);
        DestroyUnityObject(ref heartTex);

        DestroyUnityObject(ref infinitySprite);
        DestroyUnityObject(ref infinityTex);

        cushions.Clear();
        buttonVisuals.Clear();
        artworkImages.Clear();

        isBuilt = false;
    }

    private void ShowInternal(Transform canvasRoot, bool coinsOnly)
    {
        if (canvasRoot == null)
        {
            return;
        }

        isCoinsMode = coinsOnly;

        if (!isBuilt || modalRoot == null)
        {
            EnsureSprites();
            BuildModal(canvasRoot);
            isBuilt = true;
        }
        else if (modalRoot.transform.parent != canvasRoot)
        {
            modalRoot.transform.SetParent(canvasRoot, false);
            StretchFull(modalRoot.GetComponent<RectTransform>());
            lastDesignScale = -1f;
        }

        coinsViewRoot.SetActive(isCoinsMode);
        livesViewRoot.SetActive(!isCoinsMode);

        HideNoticeBanner();

        if (!isCoinsMode)
        {
            LivesSystem.RefreshRegen();
        }

        InvalidateDisplayedState();

        pulseTime = 0f;
        openElapsed = 0f;
        isAnimatingOpen = true;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        animContainer.localScale = new Vector3(0.86f, 0.86f, 1f);
        animContainer.anchoredPosition = new Vector2(0f, -26f);

        heroBadgeImage.rectTransform.localScale = Vector3.one;
        heroHaloImage.rectTransform.localScale = Vector3.one;

        RefreshStaticPackVisuals();
        RefreshLabels();

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        Canvas.ForceUpdateCanvases();

        UpdateDesignScale();
        ResetActiveScrollToTop();

        pendingScrollReset = true;
    }

    private void InvalidateDisplayedState()
    {
        lastShownLives = -1;
        lastShownSeconds = -1;
        lastShownCoins = -1;
    }

    private void RefreshAssignedSprites()
    {
        if (!isBuilt || modalRoot == null)
        {
            return;
        }

        RefreshStaticPackVisuals();
        InvalidateDisplayedState();
        RefreshLabels();
    }

    private void HandleStateChanged()
    {
        if (modalRoot == null || !modalRoot.activeInHierarchy)
        {
            return;
        }

        RefreshLabels();
    }

    public bool IsOpen => modalRoot != null && modalRoot.activeInHierarchy;

    private void Update()
    {
        if (modalRoot == null || !modalRoot.activeInHierarchy)
        {
            return;
        }

        ScrollRect activeWheelScroll = isCoinsMode ? coinsScrollRect : livesScrollRect;
        LevelMapController.ApplyMouseWheelToScrollRect(activeWheelScroll, 145f);

        UpdateDesignScale();

        if (pendingScrollReset)
        {
            pendingScrollReset = false;
            ResetActiveScrollToTop();
        }

        float dt = Time.unscaledDeltaTime;

        if (isAnimatingOpen)
        {
            UpdateOpeningAnimation(dt);
        }

        pulseTime += dt;

        float heroPulse = 1f + Mathf.Sin(pulseTime * 2.65f) * 0.035f;
        float haloPulse = 1f + Mathf.Sin(pulseTime * 2.15f) * 0.055f;

        heroBadgeImage.rectTransform.localScale =
            new Vector3(heroPulse, heroPulse, 1f);

        heroHaloImage.rectTransform.localScale =
            new Vector3(haloPulse, haloPulse, 1f);

        if (!isCoinsMode)
        {
            LivesSystem.RefreshRegen();
        }

        int coins = DailyRewardSystem.GetPrismCoins();

        if (isCoinsMode)
        {
            if (coins != lastShownCoins)
            {
                RefreshLabels();
            }

            return;
        }

        int lives = LivesSystem.GetLives();
        int seconds = LivesSystem.GetSecondsUntilNextLife();

        if (lives != lastShownLives ||
            seconds != lastShownSeconds ||
            coins != lastShownCoins)
        {
            RefreshLabels();
        }

        if (lives >= 0 && lives < heartSlots.Length)
        {
            Image nextHeart = heartSlots[lives];

            if (nextHeart != null)
            {
                float pulse =
                    1f + (Mathf.Sin(pulseTime * 3.5f) * 0.5f + 0.5f) * 0.075f;

                nextHeart.rectTransform.localScale =
                    new Vector3(pulse, pulse, 1f);
            }
        }
    }

    private void UpdateOpeningAnimation(float dt)
    {
        openElapsed += dt;

        float t = Mathf.Clamp01(openElapsed / OpenAnimDuration);
        float inverse = 1f - t;
        float easeOut = 1f - inverse * inverse * inverse;

        float overshoot =
            easeOut + Mathf.Sin(t * Mathf.PI) * 0.12f * easeOut;

        float scale = Mathf.LerpUnclamped(0.86f, 1f, overshoot);

        canvasGroup.alpha = Mathf.Clamp01(t * 1.55f);

        animContainer.localScale =
            new Vector3(scale, scale, 1f);

        animContainer.anchoredPosition =
            new Vector2(0f, Mathf.Lerp(-26f, 0f, easeOut));

        if (t >= 1f)
        {
            isAnimatingOpen = false;
            canvasGroup.alpha = 1f;
            animContainer.localScale = Vector3.one;
            animContainer.anchoredPosition = Vector2.zero;
        }
    }

    private void UpdateDesignScale()
    {
        if (frameRect == null || designContainer == null)
        {
            return;
        }

        Rect frame = frameRect.rect;

        if (frame.width <= 0f || frame.height <= 0f)
        {
            return;
        }

        float scale = Mathf.Min(
            frame.width / ReferenceWidth,
            frame.height / ReferenceHeight);

        if (Mathf.Approximately(lastDesignScale, scale))
        {
            return;
        }

        lastDesignScale = scale;

        designContainer.localScale =
            new Vector3(scale, scale, 1f);

        SyncNoticeCardScale();
    }

    private void ResetActiveScrollToTop()
    {
        ScrollRect activeScroll =
            isCoinsMode ? coinsScrollRect : livesScrollRect;

        if (activeScroll == null || activeScroll.content == null)
        {
            return;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(activeScroll.content);

        activeScroll.StopMovement();
        activeScroll.content.anchoredPosition = Vector2.zero;
        activeScroll.verticalNormalizedPosition = 1f;
    }

    private void RefreshLabels()
    {
        if (modalRoot == null)
        {
            return;
        }

        int coins = DailyRewardSystem.GetPrismCoins();
        bool balanceChanged = coins != lastShownCoins;

        if (balanceChanged)
        {
            string formattedBalance = coins.ToString("N0", TurkishCulture);

            coinsBalanceLabel.text = formattedBalance + " PRİZMA";
            livesBalanceLabel.text = formattedBalance;

            lastShownCoins = coins;
        }

        if (isCoinsMode)
        {
            titleText.text = "PRİZMA MAĞAZASI";

            ApplyCoinArtwork(heroBadgeImage);

            heroCoreImage.color = GoldCore;
            heroHaloImage.color = GoldGlow;
            heroInnerGlow.color = new Color32(255, 247, 189, 240);
            heroGroundShadow.color = new Color32(146, 82, 12, 85);

            return;
        }

        int lives = LivesSystem.GetLives();
        int seconds = LivesSystem.GetSecondsUntilNextLife();

        bool livesChanged = lives != lastShownLives;
        bool countdownChanged = seconds != lastShownSeconds;

        bool isEmpty = lives <= 0;
        bool isFull = lives >= LivesSystem.MaxLives;

        if (livesChanged)
        {
            titleText.text = isEmpty ? "CANIN BİTTİ" : "CANLAR";

            heroCoreImage.color = RoseCore;
            heroHaloImage.color = RoseGlow;
            heroInnerGlow.color = new Color32(255, 239, 241, 240);
            heroGroundShadow.color = new Color32(161, 49, 74, 85);

            if (isEmpty && heartBrokenSprite != null)
            {
                heroBadgeImage.sprite = heartBrokenSprite;
                heroBadgeImage.color = Color.white;
            }
            else
            {
                ApplyHeartArtwork(heroBadgeImage);
            }

            for (int i = 0; i < heartSlots.Length; i++)
            {
                Image slot = heartSlots[i];

                if (slot == null)
                {
                    continue;
                }

                bool filled = i < lives;

                slot.rectTransform.localScale = Vector3.one;

                if (filled)
                {
                    ApplyHeartArtwork(slot);
                }
                else
                {
                    slot.sprite = heartEmptySprite != null
                        ? heartEmptySprite
                        : fallbackHeartSprite;

                    slot.color = heartEmptySprite != null
                        ? Color.white
                        : EmptyHeartTint;
                }

                if (heartShadows[i] != null)
                {
                    heartShadows[i].color = filled
                        ? new Color32(76, 40, 65, 74)
                        : new Color32(47, 69, 101, 42);
                }
            }

            statusPillImage.color = isFull
                ? StatusFullTint
                : isEmpty
                    ? StatusEmptyTint
                    : StatusRegenTint;
        }

        if (livesChanged || countdownChanged)
        {
            string countColor = isFull
                ? "#0E875C"
                : isEmpty
                    ? "#DA3651"
                    : "#E04459";

            string remaining = isFull
                ? "DOLU"
                : LivesSystem.FormatCountdown(seconds);

            statusText.text =
                $"<color={countColor}>{lives}/{LivesSystem.MaxLives}</color>  ·  {remaining}";
        }

        if (livesChanged || balanceChanged)
        {
            UpdateCoinRefillButton(
                singleLifeButton,
                singleLifeBtnImage,
                singleLifeBtnLabel,
                puffyBlueSprite,
                BlueFallback,
                LivesSystem.SingleLifeCostCoins,
                !isFull,
                coins >= LivesSystem.SingleLifeCostCoins,
                isFull);

            UpdateCoinRefillButton(
                fullRefillButton,
                fullRefillBtnImage,
                fullRefillBtnLabel,
                puffyEmeraldSprite,
                EmeraldFallback,
                LivesSystem.RefillCostCoins,
                !isFull,
                coins >= LivesSystem.RefillCostCoins,
                isFull);
        }

        lastShownLives = lives;
        lastShownSeconds = seconds;
    }

    private void UpdateCoinRefillButton(
        Button button,
        Image bgImage,
        TextMeshProUGUI label,
        Sprite activeSprite,
        Color fallbackColor,
        int costCoins,
        bool needsRefill,
        bool canAfford,
        bool isFull)
    {
        if (button == null || bgImage == null || label == null)
        {
            return;
        }

        button.interactable = needsRefill;

        if (isFull)
        {
            ApplyCushionSprite(bgImage, ButtonPPU);

            bgImage.color = DisabledPillTint;
            label.text = "DOLU";

            BlockBlastButtonLabelStyle.ClearShadow(label);
            label.color = DisabledLabelInk;

            return;
        }

        ApplyGlossySprite(bgImage, activeSprite, fallbackColor, false);

        if (!canAfford)
        {
            bgImage.color *= new Color(0.88f, 0.91f, 0.96f, 1f);
        }

        label.text = $"{costCoins} PRİZMA";
        label.color = Color.white;

        BlockBlastButtonLabelStyle.ApplyCrispShadow(label);
    }

    private void RefreshStaticPackVisuals()
    {
        for (int i = 0; i < cushions.Count; i++)
        {
            CushionRef cushion = cushions[i];

            if (cushion.image != null)
            {
                ApplyCushionSprite(
                    cushion.image,
                    cushion.pixelsPerUnit);
            }
        }

        for (int i = 0; i < buttonVisuals.Count; i++)
        {
            ButtonVisualRef visual = buttonVisuals[i];

            if (visual.image != null)
            {
                ApplyPuffyButtonSprite(
                    visual.image,
                    visual.theme,
                    visual.circular);
            }
        }

        for (int i = 0; i < artworkImages.Count; i++)
        {
            ArtworkRef artwork = artworkImages[i];

            if (artwork.image == null)
            {
                continue;
            }

            if (artwork.usesHeart)
            {
                ApplyHeartArtwork(artwork.image);
            }
            else
            {
                ApplyCoinArtwork(artwork.image);
            }
        }

        ApplyCustomPackArtwork(packStackImage, packCoinsStackSprite);
        ApplyCustomPackArtwork(packPouchSmallImage, packCoinsPouchSprite);
        ApplyCustomPackArtwork(packPouchLargeImage, packCoinsPouchSprite);
        ApplyCustomPackArtwork(packChestImage, packCoinsChestSprite);
    }

    private void ApplyCustomPackArtwork(Image target, Sprite customSprite)
    {
        if (target == null)
        {
            return;
        }

        target.sprite = customSprite != null
            ? customSprite
            : (coin3dSprite != null ? coin3dSprite : fallbackCoinSprite);
        target.color = Color.white;
        target.preserveAspect = true;
    }

    private void ApplyCushionSprite(Image image, float pixelsPerUnit)
    {
        Sprite sprite = puffyHudPillSprite != null
            ? puffyHudPillSprite
            : porcelainSprite;

        image.sprite = sprite;

        image.type = sprite != null && sprite.border.sqrMagnitude > 0f
            ? Image.Type.Sliced
            : Image.Type.Simple;

        image.pixelsPerUnitMultiplier =
            puffyHudPillSprite != null ? pixelsPerUnit : 1f;

        image.preserveAspect = false;
    }

    private void ApplyPuffyButtonSprite(
        Image image,
        PackButtonTheme theme,
        bool circular = false)
    {
        Sprite sprite;
        Color fallback;

        switch (theme)
        {
            case PackButtonTheme.Emerald:
                sprite = puffyEmeraldSprite;
                fallback = EmeraldFallback;
                break;

            case PackButtonTheme.Amber:
                sprite = puffyAmberSprite;
                fallback = AmberFallback;
                break;

            case PackButtonTheme.Coral:
                sprite = puffyCoralSprite;
                fallback = CoralFallback;
                break;

            default:
                sprite = puffyBlueSprite;
                fallback = BlueFallback;
                break;
        }

        ApplyGlossySprite(image, sprite, fallback, circular);
    }

    private void ApplyGlossySprite(
        Image image,
        Sprite sprite,
        Color fallback,
        bool circular)
    {
        if (sprite != null)
        {
            image.sprite = sprite;

            image.type = sprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced
                : Image.Type.Simple;

            image.pixelsPerUnitMultiplier = ButtonPPU;
            image.color = Color.white;
        }
        else
        {
            image.sprite = circular ? glossyDiscSprite : glossySprite;
            image.type = circular ? Image.Type.Simple : Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = fallback;
        }

        image.preserveAspect = false;
    }

    private void ApplyHeartArtwork(Image image)
    {
        image.sprite = heartFullSprite != null
            ? heartFullSprite
            : fallbackHeartSprite;

        image.color = heartFullSprite != null
            ? Color.white
            : HeartCoral;

        image.type = Image.Type.Simple;
        image.preserveAspect = true;
    }

    private void ApplyCoinArtwork(Image image)
    {
        image.sprite = coin3dSprite != null
            ? coin3dSprite
            : fallbackCoinSprite;

        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
    }

    private void OnBuySingleLifeClicked()
    {
        if (LivesSystem.GetLives() >= LivesSystem.MaxLives)
        {
            HapticsManager.PlayLight();

            ShowNoticeBanner(
                "Tüm canların zaten dolu!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);

            return;
        }

        if (DailyRewardSystem.GetPrismCoins() < LivesSystem.SingleLifeCostCoins)
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayWarning();

            ShowNoticeBanner(
                $"{LivesSystem.SingleLifeCostCoins} Prizma gerekli.",
                BannerWarnBg,
                BannerWarnBorder,
                BannerWarnInk,
                showPrismAction: true);
            return;
        }

        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.ShowConfirmModal(new ConfirmModalRequest
            {
                Title = "EMİN MİSİN?",
                Message = $"\"+1 CAN\" için {LivesSystem.SingleLifeCostCoins} Prizma\nharcamak istiyor musun?",
                Callout = $"{LivesSystem.SingleLifeCostCoins} PRİZMA",
                IsWarningCallout = false,
                CalloutIcon = ConfirmCalloutIcon.PrismCoin,
                CancelLabel = "VAZGEÇ",
                ConfirmLabel = "SATIN AL",
                Style = ConfirmModalStyle.Purchase,
                OnConfirm = ExecuteBuySingleLife
            });
            return;
        }

        ExecuteBuySingleLife();
    }

    private void ExecuteBuySingleLife()
    {
        if (LivesSystem.GetLives() >= LivesSystem.MaxLives)
        {
            ShowNoticeBanner(
                "Tüm canların zaten dolu!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);
            RefreshLabels();
            return;
        }

        if (LivesSystem.TryBuySingleLifeWithCoins())
        {
            AudioFeedbackManager.Instance?.PlayTimeBonus();
            HapticsManager.PlaySuccess();

            ShowNoticeBanner(
                "+1 CAN EKLENDİ!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);

            RefreshLabels();
        }
        else
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayWarning();

            ShowNoticeBanner(
                $"{LivesSystem.SingleLifeCostCoins} Prizma gerekli.",
                BannerWarnBg,
                BannerWarnBorder,
                BannerWarnInk,
                showPrismAction: true);
        }
    }

    private void OnRefillFullClicked()
    {
        if (LivesSystem.GetLives() >= LivesSystem.MaxLives)
        {
            HapticsManager.PlayLight();

            ShowNoticeBanner(
                "Tüm canların zaten dolu!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);

            return;
        }

        if (DailyRewardSystem.GetPrismCoins() < LivesSystem.RefillCostCoins)
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayWarning();

            ShowNoticeBanner(
                $"{LivesSystem.RefillCostCoins} Prizma gerekli.",
                BannerWarnBg,
                BannerWarnBorder,
                BannerWarnInk,
                showPrismAction: true);
            return;
        }

        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.ShowConfirmModal(new ConfirmModalRequest
            {
                Title = "EMİN MİSİN?",
                Message = $"\"5 CAN (TAM)\" için {LivesSystem.RefillCostCoins} Prizma\nharcamak istiyor musun?",
                Callout = $"{LivesSystem.RefillCostCoins} PRİZMA",
                IsWarningCallout = false,
                CalloutIcon = ConfirmCalloutIcon.PrismCoin,
                CancelLabel = "VAZGEÇ",
                ConfirmLabel = "SATIN AL",
                Style = ConfirmModalStyle.Purchase,
                OnConfirm = ExecuteRefillFull
            });
            return;
        }

        ExecuteRefillFull();
    }

    private void ExecuteRefillFull()
    {
        if (LivesSystem.GetLives() >= LivesSystem.MaxLives)
        {
            ShowNoticeBanner(
                "Tüm canların zaten dolu!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);
            RefreshLabels();
            return;
        }

        if (LivesSystem.TryRefillWithCoins())
        {
            AudioFeedbackManager.Instance?.PlayTimeBonus();
            HapticsManager.PlaySuccess();

            ShowNoticeBanner(
                "5 CAN DOLDU! İyi oyunlar!",
                BannerSuccessBg,
                BannerSuccessBorder,
                BannerSuccessInk);

            RefreshLabels();
        }
        else
        {
            AudioFeedbackManager.Instance?.PlayTap();
            HapticsManager.PlayWarning();

            ShowNoticeBanner(
                $"{LivesSystem.RefillCostCoins} Prizma gerekli.",
                BannerWarnBg,
                BannerWarnBorder,
                BannerWarnInk,
                showPrismAction: true);
        }
    }

    private void OnIapPackClicked(string productId)
    {
        if (string.IsNullOrEmpty(productId))
        {
            return;
        }

        GetIapDisplayMeta(productId, out string packTitle, out string priceLabel);

        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.ShowConfirmModal(new ConfirmModalRequest
            {
                Title = "EMİN MİSİN?",
                Message = $"\"{packTitle}\" paketini\nsatın almak istiyor musun?",
                Callout = priceLabel,
                IsWarningCallout = false,
                CancelLabel = "VAZGEÇ",
                ConfirmLabel = "SATIN AL",
                Style = ConfirmModalStyle.Purchase,
                OnConfirm = () => ExecuteIapPack(productId)
            });
            return;
        }

        ExecuteIapPack(productId);
    }

    private void ExecuteIapPack(string productId)
    {
        if (string.IsNullOrEmpty(productId))
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();

        ShowNoticeBanner(
            "Mağaza ödemesi (IAP) yayın sürümünde açılacak",
            BannerInfoBg,
            BannerInfoBorder,
            BannerInfoInk);
    }

    private static void GetIapDisplayMeta(string productId, out string packTitle, out string priceLabel)
    {
        switch (productId)
        {
            case "boomlock_prism_250":
                packTitle = "250 PRİZMA";
                priceLabel = "19,99 TL";
                break;
            case "boomlock_prism_500":
                packTitle = "500 PRİZMA";
                priceLabel = "29,99 TL";
                break;
            case "boomlock_prism_1200":
                packTitle = "1.200 PRİZMA";
                priceLabel = "59,99 TL";
                break;
            case "boomlock_prism_3000":
                packTitle = "3.000 PRİZMA";
                priceLabel = "129,99 TL";
                break;
            case "boomlock_prism_6500":
                packTitle = "6.500 PRİZMA";
                priceLabel = "249,99 TL";
                break;
            case "boomlock_lives_1h":
                packTitle = "SINIRSIZ CAN · 1 SAAT";
                priceLabel = "39,99 TL";
                break;
            case "boomlock_lives_6h":
                packTitle = "SINIRSIZ CAN · 6 SAAT";
                priceLabel = "89,99 TL";
                break;
            default:
                packTitle = "MAĞAZA PAKETİ";
                priceLabel = string.Empty;
                break;
        }
    }

    private void OnCloseClicked()
    {
        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();

        Hide();
    }

    private void ShowNoticeBanner(
        string message,
        Color fill,
        Color border,
        Color ink,
        bool showPrismAction = false)
    {
        if (noticeModalRoot == null || noticeBodyText == null)
        {
            return;
        }

        bool canShowPrismCta = showPrismAction && !isCoinsMode;
        noticeIsPrismPrompt = canShowPrismCta;

        if (noticeTitleText != null)
        {
            if (canShowPrismCta)
            {
                noticeTitleText.text = "YETERSİZ PRİZMA!";
            }
            else if (ink == BannerSuccessInk)
            {
                noticeTitleText.text = "HAZIR!";
            }
            else
            {
                noticeTitleText.text = "BİLGİ";
            }
        }

        if (noticeHeroIcon != null)
        {
            if (canShowPrismCta || ink == BannerInfoInk)
            {
                ApplyCoinArtwork(noticeHeroIcon);
                if (noticeHeroHalo != null) noticeHeroHalo.color = GoldGlow;
            }
            else
            {
                ApplyHeartArtwork(noticeHeroIcon);
                if (noticeHeroHalo != null) noticeHeroHalo.color = RoseGlow;
            }
        }

        noticeBodyText.text = message;
        noticeBodyText.color = canShowPrismCta ? TitleNavy : InkMuted;

        if (noticeActionLabel != null)
        {
            noticeActionLabel.text = canShowPrismCta ? "PRİZMA AL" : "TAMAM";
        }

        if (noticeActionImg != null)
        {
            ApplyPuffyButtonSprite(
                noticeActionImg,
                canShowPrismCta ? PackButtonTheme.Emerald : PackButtonTheme.Blue,
                false);
        }

        if (noticeModalCanvas != null)
        {
            noticeModalCanvas.overrideSorting = true;
            noticeModalCanvas.sortingOrder = NoticeSortingOrder;
        }

        SyncNoticeCardScale();
        noticeModalRoot.transform.SetAsLastSibling();
        noticeModalRoot.SetActive(true);
    }

    private void HideNoticeBanner()
    {
        if (noticeModalRoot != null)
        {
            noticeModalRoot.SetActive(false);
        }
    }

    private void SyncNoticeCardScale()
    {
        if (noticeCardTransform != null && designContainer != null)
        {
            noticeCardTransform.localScale = designContainer.localScale;
        }
    }

    private void OnNoticeActionClicked()
    {
        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
        bool goToCoins = noticeIsPrismPrompt;
        HideNoticeBanner();

        if (goToCoins)
        {
            Transform parent = modalRoot != null ? modalRoot.transform.parent : transform;
            ShowCoinsTab(parent);
        }
    }

    private void OnNoticeDismissClicked()
    {
        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
        HideNoticeBanner();
    }

    private void BuildModal(Transform parent)
    {
        cushions.Clear();
        buttonVisuals.Clear();
        artworkImages.Clear();

        lastDesignScale = -1f;

        modalRoot = CreateUIObject("OutOfLivesModal", parent);
        modalRoot.SetActive(false);

        StretchFull(modalRoot.GetComponent<RectTransform>());

        canvasGroup = modalRoot.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        // The scrim is a sibling of the entire safe-area hierarchy.
        // Pointer events inside the card cannot bubble to its close button.
        GameObject scrimObj = CreateUIObject(
            "ScrimBackdrop",
            modalRoot.transform);

        StretchFull(scrimObj.GetComponent<RectTransform>());

        Image scrimImage = scrimObj.AddComponent<Image>();
        scrimImage.color = ScrimColor;
        scrimImage.raycastTarget = true;

        Button scrimButton = scrimObj.AddComponent<Button>();
        scrimButton.targetGraphic = scrimImage;
        scrimButton.transition = Selectable.Transition.None;
        scrimButton.navigation = NoNavigation();
        scrimButton.onClick.AddListener(OnCloseClicked);

        GameObject safeObj = CreateUIObject(
            "LivesSafeArea",
            modalRoot.transform);

        StretchFull(safeObj.GetComponent<RectTransform>());
        safeObj.AddComponent<SafeAreaFitter>();

        GameObject frameObj = CreateUIObject(
            "LivesModalRoot",
            safeObj.transform);

        frameRect = frameObj.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = Vector2.zero;
        frameRect.sizeDelta = new Vector2(ReferenceWidth, ReferenceHeight);

        frameObj.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(
            0.92f,
            0.87f,
            ReferenceWidth,
            ReferenceHeight,
            ReferenceWidth / ReferenceHeight);

        GameObject designObj = CreateUIObject(
            "ReferenceLayout",
            frameObj.transform);

        designContainer = designObj.GetComponent<RectTransform>();

        SetCenteredRect(
            designContainer,
            0f,
            0f,
            ReferenceWidth,
            ReferenceHeight);

        GameObject animObj = CreateUIObject(
            "LivesAnimContainer",
            designContainer);

        animContainer = animObj.GetComponent<RectTransform>();
        StretchFull(animContainer);

        CreateSoftShadow(
            "CardAmbientShadow",
            animContainer,
            new Vector2(-0.12f, -0.09f),
            new Vector2(1.12f, CardTopAnchorY + 0.035f),
            0.36f);

        GameObject cardObj = CreateUIObject(
            "LivesCard",
            animContainer);

        RectTransform cardRect = cardObj.GetComponent<RectTransform>();

        SetAnchors(
            cardRect,
            Vector2.zero,
            new Vector2(1f, CardTopAnchorY));

        EndScreenPresenter endScreen = GetComponent<EndScreenPresenter>();

        Sprite cardCeramic = endScreen != null
            ? endScreen.PopupCardSprite
            : null;

        Image cardImage = cardObj.AddComponent<Image>();

        if (cardCeramic != null)
        {
            cardImage.sprite = cardCeramic;

            cardImage.type = cardCeramic.border.sqrMagnitude > 0f
                ? Image.Type.Sliced
                : Image.Type.Simple;

            cardImage.color = Color.white;
        }
        else
        {
            cardImage.sprite = porcelainSprite;
            cardImage.type = Image.Type.Sliced;
            cardImage.pixelsPerUnitMultiplier = 0.58f;
            cardImage.color = CardPorcelain;
        }

        cardImage.raycastTarget = true;

        Shadow cardShadow = cardObj.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0.035f, 0.09f, 0.18f, 0.20f);
        cardShadow.effectDistance = new Vector2(0f, -13f);
        cardShadow.useGraphicAlpha = true;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(
            "Fonts & Materials/Baloo2-ExtraBold SDF");

        if (font == null)
        {
            font = TMP_Settings.defaultFontAsset;
        }

        BuildHeroMedallion();

        titleText = CreateLabel(
            "TitleText",
            cardRect,
            string.Empty,
            font,
            56f,
            TitleNavy,
            FontStyles.Bold);

        ConfigureLabel(titleText, 32f, 56f);

        SetTopRect(
            titleText.rectTransform,
            0f,
            151f,
            700f,
            76f);

        BuildCoinsStoreView(cardRect, font);
        BuildLivesStoreView(cardRect, font);
        BuildNoticeBanner(cardRect, font);
        BuildCloseButton(cardRect, font);

        coinsViewRoot.SetActive(false);
        livesViewRoot.SetActive(false);

        RefreshStaticPackVisuals();
    }

    private void BuildHeroMedallion()
    {
        GameObject medallionObj = CreateUIObject(
            "CeramicMedallion",
            animContainer);

        RectTransform medallion =
            medallionObj.GetComponent<RectTransform>();

        medallion.anchorMin = new Vector2(0.5f, CardTopAnchorY);
        medallion.anchorMax = new Vector2(0.5f, CardTopAnchorY);
        medallion.pivot = new Vector2(0.5f, 0.5f);
        medallion.anchoredPosition = new Vector2(0f, -10f);
        medallion.sizeDelta = new Vector2(212f, 212f);

        CreateCenteredImage(
            "MedallionShadow",
            medallion,
            softGlowSprite,
            new Color32(21, 40, 71, 116),
            0f,
            -31f,
            274f,
            240f);

        heroHaloImage = CreateCenteredImage(
            "HeroHalo",
            medallion,
            softGlowSprite,
            RoseGlow,
            0f,
            0f,
            300f,
            300f);

        Image outerRing = CreateCenteredImage(
            "PorcelainOuterRing",
            medallion,
            ceramicDiscSprite,
            Color.white,
            0f,
            0f,
            212f,
            212f);

        outerRing.raycastTarget = true;

        Shadow ringShadow = outerRing.gameObject.AddComponent<Shadow>();
        ringShadow.effectColor = new Color(0.09f, 0.18f, 0.31f, 0.19f);
        ringShadow.effectDistance = new Vector2(0f, -6f);
        ringShadow.useGraphicAlpha = true;

        CreateCenteredImage(
            "SculptedInnerLip",
            medallion,
            recessedDiscSprite,
            new Color32(239, 245, 255, 255),
            0f,
            2f,
            180f,
            180f);

        heroCoreImage = CreateCenteredImage(
            "SunlitCore",
            medallion,
            recessedDiscSprite,
            RoseCore,
            0f,
            2f,
            168f,
            168f);

        heroInnerGlow = CreateCenteredImage(
            "CoreLight",
            medallion,
            softGlowSprite,
            new Color32(255, 239, 241, 240),
            -6f,
            10f,
            174f,
            174f);

        heroGroundShadow = CreateCenteredImage(
            "HeroGroundShadow",
            medallion,
            softGlowSprite,
            new Color32(161, 49, 74, 85),
            0f,
            -46f,
            126f,
            44f);

        heroBadgeImage = CreateCenteredImage(
            "HeroBadge",
            medallion,
            fallbackHeartSprite,
            HeartCoral,
            0f,
            5f,
            152f,
            152f);

        heroBadgeImage.preserveAspect = true;
    }

    private void BuildCloseButton(Transform bodyParent, TMP_FontAsset font)
    {
        GameObject closeObj = CreateUIObject(
            "CloseButton",
            bodyParent);

        RectTransform closeRect = closeObj.GetComponent<RectTransform>();

        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = new Vector2(0.5f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-87f, -83f);
        closeRect.sizeDelta = new Vector2(108f, 108f);

        Image closeImage = closeObj.AddComponent<Image>();
        closeImage.raycastTarget = true;
        mainCloseImage = closeImage;

        Shadow shadow = closeObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.35f, 0.09f, 0.14f, 0.22f);
        shadow.effectDistance = new Vector2(0f, -5f);
        shadow.useGraphicAlpha = true;

        Button closeButton = closeObj.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.transition = Selectable.Transition.None;
        closeButton.navigation = NoNavigation();
        closeButton.onClick.AddListener(OnCloseClicked);

        closeObj.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI glyph = CreateLabel(
            "CloseGlyph",
            closeRect,
            "X",
            font,
            61f,
            Color.white,
            FontStyles.Bold);

        ConfigureLabel(glyph, 42f, 61f);

        SetCenteredRect(
            glyph.rectTransform,
            0f,
            4f,
            72f,
            81f);

        BlockBlastButtonLabelStyle.ApplyCrispShadow(glyph);
        mainCloseGlyphObj = glyph.gameObject;
        ApplyCloseButtonVisual(mainCloseImage, mainCloseGlyphObj);
    }

    private void BuildCoinsStoreView(
        Transform bodyParent,
        TMP_FontAsset font)
    {
        coinsViewRoot = CreateUIObject(
            "CoinsStoreView",
            bodyParent);

        StretchFull(coinsViewRoot.GetComponent<RectTransform>());

        coinsBalanceLabel = BuildBalancePill(
            coinsViewRoot.transform,
            font,
            "CoinBalancePill",
            0f,
            235f,
            534f,
            86f,
            true);

        RectTransform content = CreateScrollablePackList(
            "CoinsScrollArea",
            coinsViewRoot.transform,
            294f,
            ScrollBottomInset,
            out coinsScrollRect);

        BuildPackRowCore(
            content,
            font,
            "CoinPack_250",
            "250 PRİZMA",
            "Başlangıç paketi",
            string.Empty,
            "19,99 TL",
            PackCardHighlight.Neutral,
            PackArtwork.SingleCoin,
            PackButtonTheme.Blue,
            () => OnIapPackClicked("boomlock_prism_250"),
            out _,
            out _,
            out _);

        BuildPackRowCore(
            content,
            font,
            "CoinPack_500",
            "500 PRİZMA",
            "Küçük deste",
            string.Empty,
            "29,99 TL",
            PackCardHighlight.Neutral,
            PackArtwork.DoubleCoin,
            PackButtonTheme.Blue,
            () => OnIapPackClicked("boomlock_prism_500"),
            out _,
            out _,
            out _);

        BuildPackRowCore(
            content,
            font,
            "CoinPack_1200",
            "1.200 PRİZMA",
            string.Empty,
            "POPÜLER",
            "59,99 TL",
            PackCardHighlight.Amber,
            PackArtwork.TripleCoin,
            PackButtonTheme.Amber,
            () => OnIapPackClicked("boomlock_prism_1200"),
            out _,
            out _,
            out _);

        BuildPackRowCore(
            content,
            font,
            "CoinPack_3000",
            "3.000 PRİZMA",
            string.Empty,
            "EN İYİ",
            "129,99 TL",
            PackCardHighlight.Emerald,
            PackArtwork.LargeCoinCluster,
            PackButtonTheme.Emerald,
            () => OnIapPackClicked("boomlock_prism_3000"),
            out _,
            out _,
            out _);

        BuildPackRowCore(
            content,
            font,
            "CoinPack_6500",
            "6.500 PRİZMA",
            string.Empty,
            "DEV PAKET",
            "249,99 TL",
            PackCardHighlight.Amber,
            PackArtwork.GiantCoinCluster,
            PackButtonTheme.Amber,
            () => OnIapPackClicked("boomlock_prism_6500"),
            out _,
            out _,
            out _);
    }

    private void BuildLivesStoreView(
        Transform bodyParent,
        TMP_FontAsset font)
    {
        livesViewRoot = CreateUIObject(
            "LivesStoreView",
            bodyParent);

        StretchFull(livesViewRoot.GetComponent<RectTransform>());

        statusPillImage = CreateCushion(
            "TimerPill",
            livesViewRoot.transform,
            StatusRegenTint,
            1.95f);

        SetTopRect(
            statusPillImage.rectTransform,
            -199f,
            231f,
            386f,
            78f);

        statusText = CreateLabel(
            "StatusText",
            statusPillImage.transform,
            string.Empty,
            font,
            34f,
            TitleNavy,
            FontStyles.Bold);

        statusText.richText = true;

        ConfigureLabel(statusText, 21f, 34f);

        StretchFull(
            statusText.rectTransform,
            18f,
            18f,
            9f,
            5f);

        livesBalanceLabel = BuildBalancePill(
            livesViewRoot.transform,
            font,
            "LivesCoinBalancePill",
            199f,
            231f,
            386f,
            78f,
            false);

        BuildHeartTray(livesViewRoot.transform);

        RectTransform content = CreateScrollablePackList(
            "LivesScrollArea",
            livesViewRoot.transform,
            442f,
            ScrollBottomInset,
            out livesScrollRect);

        BuildPackRowCore(
            content,
            font,
            "LifePack_Single",
            "+1 CAN",
            "Anında 1 can ekle",
            string.Empty,
            $"{LivesSystem.SingleLifeCostCoins} PRİZMA",
            PackCardHighlight.Neutral,
            PackArtwork.SingleHeart,
            PackButtonTheme.Blue,
            OnBuySingleLifeClicked,
            out singleLifeButton,
            out singleLifeBtnImage,
            out singleLifeBtnLabel);

        BuildPackRowCore(
            content,
            font,
            "LifePack_Full",
            "5 CAN (TAM)",
            "Tüm canları doldur",
            string.Empty,
            $"{LivesSystem.RefillCostCoins} PRİZMA",
            PackCardHighlight.Emerald,
            PackArtwork.FullHearts,
            PackButtonTheme.Emerald,
            OnRefillFullClicked,
            out fullRefillButton,
            out fullRefillBtnImage,
            out fullRefillBtnLabel);

        BuildPackRowCore(
            content,
            font,
            "LifePack_Unlimited1h",
            "SINIRSIZ · 1 SAAT",
            "Kesintisiz oyna",
            string.Empty,
            "39,99 TL",
            PackCardHighlight.Neutral,
            PackArtwork.UnlimitedOneHour,
            PackButtonTheme.Amber,
            () => OnIapPackClicked("boomlock_lives_1h"),
            out _,
            out _,
            out _);

        BuildPackRowCore(
            content,
            font,
            "LifePack_Unlimited6h",
            "SINIRSIZ · 6 SAAT",
            string.Empty,
            "POPÜLER",
            "89,99 TL",
            PackCardHighlight.Amber,
            PackArtwork.UnlimitedSixHours,
            PackButtonTheme.Emerald,
            () => OnIapPackClicked("boomlock_lives_6h"),
            out _,
            out _,
            out _);
    }

    private TextMeshProUGUI BuildBalancePill(
        Transform parent,
        TMP_FontAsset font,
        string objectName,
        float centerX,
        float top,
        float width,
        float height,
        bool includeCurrencyName)
    {
        Image pill = CreateCushion(
            objectName,
            parent,
            CoinBalanceTint,
            1.95f);

        SetTopRect(
            pill.rectTransform,
            centerX,
            top,
            width,
            height);

        float iconSize = includeCurrencyName ? 70f : 64f;
        float iconX = -width * 0.5f + (includeCurrencyName ? 71f : 64f);

        CreateCenteredImage(
            "BalanceCoinShadow",
            pill.transform,
            softGlowSprite,
            new Color32(136, 80, 12, 62),
            iconX,
            -19f,
            iconSize,
            22f);

        CreateArtworkImage(
            "BalanceCoinIcon",
            pill.transform,
            false,
            iconX,
            3f,
            iconSize,
            0f);

        TextMeshProUGUI label = CreateLabel(
            "BalanceText",
            pill.transform,
            string.Empty,
            font,
            includeCurrencyName ? 35f : 37f,
            TitleNavy,
            FontStyles.Bold);

        ConfigureLabel(
            label,
            20f,
            includeCurrencyName ? 35f : 37f);

        StretchFull(
            label.rectTransform,
            includeCurrencyName ? 110f : 100f,
            32f,
            9f,
            5f);

        return label;
    }

    private void BuildHeartTray(Transform bodyParent)
    {
        Image tray = CreateCushion(
            "HeartsRowPill",
            bodyParent,
            TrayPorcelain,
            CushionPPU);

        SetTopRect(
            tray.rectTransform,
            0f,
            355f,
            814f,
            148f);

        const float slotSize = 106f;
        const float spacing = 142f;

        float startX =
            -spacing * (LivesSystem.MaxLives - 1) * 0.5f;

        for (int i = 0; i < LivesSystem.MaxLives; i++)
        {
            float x = startX + i * spacing;

            heartShadows[i] = CreateCenteredImage(
                "HeartShadow_" + i,
                tray.transform,
                softGlowSprite,
                new Color32(76, 40, 65, 74),
                x,
                -35f,
                101f,
                37f);

            Image slot = CreateCenteredImage(
                "HeartSlot_" + i,
                tray.transform,
                fallbackHeartSprite,
                HeartCoral,
                x,
                4f,
                slotSize,
                slotSize);

            slot.preserveAspect = true;
            heartSlots[i] = slot;
        }
    }

    private RectTransform CreateScrollablePackList(
        string objectName,
        Transform parent,
        float topInset,
        float bottomInset,
        out ScrollRect scrollRect)
    {
        GameObject viewportObj = CreateUIObject(
            objectName,
            parent);

        RectTransform viewport =
            viewportObj.GetComponent<RectTransform>();

        StretchFull(
            viewport,
            48f,
            48f,
            bottomInset,
            topInset);

        Image hitArea = viewportObj.AddComponent<Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;

        viewportObj.AddComponent<RectMask2D>();

        scrollRect = viewportObj.AddComponent<ScrollRect>();

        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.1f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 0f;
        scrollRect.viewport = viewport;

        GameObject contentObj = CreateUIObject(
            "Content",
            viewport);

        RectTransform content =
            contentObj.GetComponent<RectTransform>();

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout =
            contentObj.AddComponent<VerticalLayoutGroup>();

        layout.spacing = PackSpacing;
        layout.padding = new RectOffset(5, 5, 4, 18);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            contentObj.AddComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = content;

        return content;
    }

    private void BuildPackRowCore(
        Transform contentParent,
        TMP_FontAsset font,
        string objectName,
        string packTitle,
        string packSubtitle,
        string badgeText,
        string priceText,
        PackCardHighlight highlight,
        PackArtwork artwork,
        PackButtonTheme buttonTheme,
        UnityAction onClick,
        out Button priceButton,
        out Image priceBtnImage,
        out TextMeshProUGUI priceLabel)
    {
        Color rowTint;
        Color subtitleTint;

        switch (highlight)
        {
            case PackCardHighlight.Amber:
                rowTint = GoldPorcelain;
                subtitleTint = AmberText;
                break;

            case PackCardHighlight.Emerald:
                rowTint = MintPorcelain;
                subtitleTint = EmeraldText;
                break;

            default:
                rowTint = WarmPorcelain;
                subtitleTint = InkMuted;
                break;
        }

        Image row = CreateCushion(
            objectName,
            contentParent,
            rowTint,
            CushionPPU);

        RectTransform rowRect = row.rectTransform;
        rowRect.sizeDelta = new Vector2(0f, PackRowHeight);

        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.minHeight = PackRowHeight;
        element.preferredHeight = PackRowHeight;
        element.flexibleHeight = 0f;

        BuildPackArtwork(rowRect, artwork);

        TextMeshProUGUI title = CreateLabel(
            "PackTitle",
            rowRect,
            packTitle,
            font,
            35f,
            TitleNavy,
            FontStyles.Bold);

        ConfigureLabel(title, 23f, 35f);
        title.alignment = TextAlignmentOptions.MidlineLeft;

        SetAnchors(
            title.rectTransform,
            new Vector2(0.219f, 0.472f),
            new Vector2(0.659f, 0.855f));

        if (!string.IsNullOrEmpty(badgeText))
        {
            BuildPackBadge(
                rowRect,
                font,
                badgeText,
                highlight);
        }
        else
        {
            TextMeshProUGUI subtitle = CreateLabel(
                "PackSubtitle",
                rowRect,
                packSubtitle,
                font,
                25f,
                subtitleTint,
                FontStyles.Bold);

            ConfigureLabel(subtitle, 17f, 25f);
            subtitle.alignment = TextAlignmentOptions.MidlineLeft;

            SetAnchors(
                subtitle.rectTransform,
                new Vector2(0.221f, 0.173f),
                new Vector2(0.655f, 0.493f));
        }

        GameObject priceObj = CreateUIObject(
            "PriceButton",
            rowRect);

        RectTransform priceRect =
            priceObj.GetComponent<RectTransform>();

        SetAnchors(
            priceRect,
            new Vector2(0.665f, 0.155f),
            new Vector2(0.971f, 0.845f));

        priceBtnImage = priceObj.AddComponent<Image>();
        priceBtnImage.raycastTarget = true;

        RegisterButtonVisual(
            priceBtnImage,
            buttonTheme,
            false);

        priceButton = priceObj.AddComponent<Button>();
        priceButton.targetGraphic = priceBtnImage;
        priceButton.transition = Selectable.Transition.None;
        priceButton.navigation = NoNavigation();

        if (onClick != null)
        {
            priceButton.onClick.AddListener(onClick);
        }

        priceObj.AddComponent<ButtonPressBounce>();

        priceLabel = CreateLabel(
            "PriceLabel",
            priceRect,
            priceText,
            font,
            31f,
            Color.white,
            FontStyles.Bold);

        ConfigureLabel(priceLabel, 19f, 31f);

        StretchFull(
            priceLabel.rectTransform,
            16f,
            16f,
            14f,
            7f);

        BlockBlastButtonLabelStyle.ApplyCrispShadow(priceLabel);
    }

    private void BuildPackBadge(
        Transform row,
        TMP_FontAsset font,
        string badgeText,
        PackCardHighlight highlight)
    {
        bool bestValue = highlight == PackCardHighlight.Emerald;

        PackButtonTheme badgeTheme = bestValue
            ? PackButtonTheme.Amber
            : PackButtonTheme.Coral;

        float width;

        switch (badgeText)
        {
            case "EN İYİ":
                width = 136f;
                break;

            case "DEV PAKET":
                width = 195f;
                break;

            default:
                width = 174f;
                break;
        }

        GameObject badgeObj = CreateUIObject(
            "PackBadge",
            row);

        RectTransform badge =
            badgeObj.GetComponent<RectTransform>();

        badge.anchorMin = new Vector2(0.219f, 0.325f);
        badge.anchorMax = new Vector2(0.219f, 0.325f);
        badge.pivot = new Vector2(0f, 0.5f);
        badge.anchoredPosition = Vector2.zero;
        badge.sizeDelta = new Vector2(width, 49f);

        Image badgeImage = badgeObj.AddComponent<Image>();
        badgeImage.raycastTarget = false;

        RegisterButtonVisual(
            badgeImage,
            badgeTheme,
            false);

        TextMeshProUGUI badgeLabel = CreateLabel(
            "BadgeLabel",
            badge,
            badgeText,
            font,
            22f,
            Color.white,
            FontStyles.Bold);

        ConfigureLabel(badgeLabel, 15f, 22f);

        StretchFull(
            badgeLabel.rectTransform,
            13f,
            13f,
            6f,
            3f);

        BlockBlastButtonLabelStyle.ApplyCrispShadow(badgeLabel);
    }

    private void BuildPackArtwork(
        Transform row,
        PackArtwork artwork)
    {
        GameObject artworkObj = CreateUIObject(
            "PackArtwork",
            row);

        RectTransform root =
            artworkObj.GetComponent<RectTransform>();

        root.anchorMin = new Vector2(0.112f, 0.5f);
        root.anchorMax = new Vector2(0.112f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = new Vector2(0f, 2f);
        root.sizeDelta = new Vector2(166f, 148f);

        bool heartArtwork =
            artwork == PackArtwork.SingleHeart ||
            artwork == PackArtwork.FullHearts ||
            artwork == PackArtwork.UnlimitedOneHour ||
            artwork == PackArtwork.UnlimitedSixHours;

        CreateCenteredImage(
            "ArtworkGroundShadow",
            root,
            softGlowSprite,
            heartArtwork
                ? new Color32(115, 43, 66, 65)
                : new Color32(135, 77, 13, 76),
            0f,
            -43f,
            143f,
            42f);

        switch (artwork)
        {
            case PackArtwork.SingleHeart:
                CreateArtworkImage(
                    "Heart",
                    root,
                    true,
                    0f,
                    2f,
                    108f,
                    -5f);
                break;

            case PackArtwork.FullHearts:
                CreateArtworkImage(
                    "HeartLeft",
                    root,
                    true,
                    -35f,
                    8f,
                    83f,
                    19f);

                CreateArtworkImage(
                    "HeartRight",
                    root,
                    true,
                    35f,
                    8f,
                    83f,
                    -19f);

                CreateArtworkImage(
                    "HeartCenter",
                    root,
                    true,
                    0f,
                    -7f,
                    104f,
                    0f);
                break;

            case PackArtwork.UnlimitedOneHour:
                BuildGoldenHalo(root, false);

                CreateArtworkImage(
                    "GoldenHeart",
                    root,
                    true,
                    0f,
                    2f,
                    104f,
                    -5f);

                CreateInfinityOverlay(root, 76f, 44f, 0f, 3f, -4f);
                break;

            case PackArtwork.UnlimitedSixHours:
                BuildGoldenHalo(root, true);

                CreateArtworkImage(
                    "GoldenHeart",
                    root,
                    true,
                    0f,
                    2f,
                    112f,
                    5f);

                CreateInfinityOverlay(root, 82f, 48f, 0f, 3f, 4f);
                break;

            case PackArtwork.SingleCoin:
                CreateArtworkImage(
                    "Coin",
                    root,
                    false,
                    0f,
                    2f,
                    104f,
                    -7f);
                break;

            case PackArtwork.DoubleCoin:
                packStackImage = CreateCustomPackArtwork(
                    "CoinStack3D",
                    root,
                    packCoinsStackSprite,
                    0f,
                    2f,
                    166f);
                break;

            case PackArtwork.TripleCoin:
                packPouchSmallImage = CreateCustomPackArtwork(
                    "CoinPouchSmall3D",
                    root,
                    packCoinsPouchSprite,
                    0f,
                    4f,
                    152f);
                break;

            case PackArtwork.LargeCoinCluster:
                CreateCenteredImage(
                    "PouchAura",
                    root,
                    softGlowSprite,
                    new Color32(255, 198, 42, 185),
                    0f,
                    4f,
                    164f,
                    154f);
                packPouchLargeImage = CreateCustomPackArtwork(
                    "CoinPouchLarge3D",
                    root,
                    packCoinsPouchSprite,
                    0f,
                    5f,
                    162f);
                BuildSparkle(root, "PouchSparkleTop", 54f, 48f, 18f);
                break;

            case PackArtwork.GiantCoinCluster:
                CreateCenteredImage(
                    "ChestAura",
                    root,
                    softGlowSprite,
                    new Color32(255, 185, 20, 224),
                    0f,
                    3f,
                    174f,
                    158f);
                packChestImage = CreateCustomPackArtwork(
                    "CoinChest3D",
                    root,
                    packCoinsChestSprite,
                    0f,
                    4f,
                    166f);
                BuildSparkle(root, "ChestSparkleTop", 56f, 50f, 22f);
                BuildSparkle(root, "ChestSparkleLeft", -56f, 36f, 16f);
                break;
        }
    }

    private Image CreateCustomPackArtwork(
        string objectName,
        Transform parent,
        Sprite customSprite,
        float x,
        float y,
        float size)
    {
        Sprite sprite = customSprite != null
            ? customSprite
            : (coin3dSprite != null ? coin3dSprite : fallbackCoinSprite);

        Image img = CreateCenteredImage(
            objectName,
            parent,
            sprite,
            Color.white,
            x,
            y,
            size,
            size);
        img.preserveAspect = true;
        return img;
    }

    private void BuildGoldenHalo(Transform root, bool bright)
    {
        float haloSize = bright ? 163f : 148f;
        float discSize = bright ? 125f : 114f;

        CreateCenteredImage(
            "GoldenAura",
            root,
            softGlowSprite,
            bright
                ? new Color32(255, 178, 11, 245)
                : new Color32(255, 197, 53, 200),
            0f,
            3f,
            haloSize,
            haloSize);

        CreateCenteredImage(
            "GoldenHaloRing",
            root,
            ceramicDiscSprite,
            bright
                ? new Color32(255, 206, 58, 244)
                : new Color32(255, 222, 116, 226),
            0f,
            3f,
            discSize,
            discSize);

        CreateCenteredImage(
            "GoldenHaloLight",
            root,
            softGlowSprite,
            new Color32(255, 252, 197, 235),
            -5f,
            10f,
            discSize,
            discSize);

        BuildSparkle(
            root,
            "SparkleTop",
            48f,
            43f,
            bright ? 23f : 17f);

        if (bright)
        {
            BuildSparkle(
                root,
                "SparkleLeft",
                -53f,
                25f,
                15f);

            BuildSparkle(
                root,
                "SparkleBottom",
                51f,
                -29f,
                13f);
        }
    }

    private void BuildCoinCluster(
        Transform root,
        float backSize,
        float frontSize,
        float spread,
        bool glowing)
    {
        if (glowing)
        {
            CreateCenteredImage(
                "CoinAura",
                root,
                softGlowSprite,
                new Color32(255, 185, 20, 216),
                0f,
                1f,
                168f,
                150f);
        }

        CreateArtworkImage(
            "CoinLeft",
            root,
            false,
            -spread,
            12f,
            backSize,
            17f);

        CreateArtworkImage(
            "CoinRight",
            root,
            false,
            spread,
            12f,
            backSize,
            -17f);

        CreateArtworkImage(
            "CoinCenter",
            root,
            false,
            0f,
            -9f,
            frontSize,
            -3f);

        if (glowing)
        {
            BuildSparkle(root, "CoinSparkleTop", 48f, 48f, 21f);
            BuildSparkle(root, "CoinSparkleLeft", -54f, 34f, 15f);
        }
    }

    private void BuildSparkle(
        Transform parent,
        string objectName,
        float x,
        float y,
        float size)
    {
        GameObject sparkleObj = CreateUIObject(
            objectName,
            parent);

        RectTransform sparkle =
            sparkleObj.GetComponent<RectTransform>();

        SetCenteredRect(sparkle, x, y, size, size);

        CreateCenteredImage(
            "SparkleGlow",
            sparkle,
            softGlowSprite,
            new Color32(255, 207, 51, 220),
            0f,
            0f,
            size * 1.9f,
            size * 1.9f);

        CreateCenteredImage(
            "VerticalLight",
            sparkle,
            softGlowSprite,
            Color.white,
            0f,
            0f,
            size * 0.43f,
            size * 1.55f);

        CreateCenteredImage(
            "HorizontalLight",
            sparkle,
            softGlowSprite,
            Color.white,
            0f,
            0f,
            size * 1.55f,
            size * 0.43f);

        CreateCenteredImage(
            "SparkleCenter",
            sparkle,
            ceramicDiscSprite,
            Color.white,
            0f,
            0f,
            size * 0.35f,
            size * 0.35f);
    }

    private Image CreateArtworkImage(
        string objectName,
        Transform parent,
        bool usesHeart,
        float x,
        float y,
        float size,
        float rotation)
    {
        Image image = CreateCenteredImage(
            objectName,
            parent,
            usesHeart ? fallbackHeartSprite : fallbackCoinSprite,
            Color.white,
            x,
            y,
            size,
            size);

        image.preserveAspect = true;
        image.rectTransform.localRotation =
            Quaternion.Euler(0f, 0f, rotation);

        if (usesHeart)
        {
            ApplyHeartArtwork(image);
        }
        else
        {
            ApplyCoinArtwork(image);
        }

        artworkImages.Add(new ArtworkRef
        {
            image = image,
            usesHeart = usesHeart
        });

        return image;
    }

    private void BuildNoticeBanner(
        Transform bodyParent,
        TMP_FontAsset font)
    {
        // Üst-orta kareye yakın saten-porselen uyarı kartı (sortingOrder=500, CANLAR modalının üstünde)
        noticeModalRoot = CreateUIObject("StoreNoticeModal", modalRoot.transform);
        StretchFull(noticeModalRoot.GetComponent<RectTransform>());

        noticeModalCanvas = noticeModalRoot.AddComponent<Canvas>();
        noticeModalCanvas.overrideSorting = true;
        noticeModalCanvas.sortingOrder = NoticeSortingOrder;
        noticeModalRoot.AddComponent<GraphicRaycaster>();

        // Hafif karartma perdesi — dışına tıklayınca kapanır
        GameObject scrimObj = CreateUIObject("NoticeScrim", noticeModalRoot.transform);
        StretchFull(scrimObj.GetComponent<RectTransform>());
        Image scrimImg = scrimObj.AddComponent<Image>();
        scrimImg.color = new Color32(16, 37, 65, 118);
        scrimImg.raycastTarget = true;

        Button scrimBtn = scrimObj.AddComponent<Button>();
        scrimBtn.targetGraphic = scrimImg;
        scrimBtn.transition = Selectable.Transition.None;
        scrimBtn.navigation = NoNavigation();
        scrimBtn.onClick.AddListener(OnNoticeDismissClicked);

        // Safe Area içinde üst-orta konumlama (anchorY = 0.65 -> hemen göze çarpan üst-orta alan)
        GameObject safeObj = CreateUIObject("NoticeSafeArea", noticeModalRoot.transform);
        StretchFull(safeObj.GetComponent<RectTransform>());
        safeObj.AddComponent<SafeAreaFitter>();

        GameObject cardSlotObj = CreateUIObject("NoticeCardSlot", safeObj.transform);
        noticeCardTransform = cardSlotObj.GetComponent<RectTransform>();
        noticeCardTransform.anchorMin = new Vector2(0.5f, 0.65f);
        noticeCardTransform.anchorMax = new Vector2(0.5f, 0.65f);
        noticeCardTransform.pivot = new Vector2(0.5f, 0.5f);
        noticeCardTransform.anchoredPosition = Vector2.zero;
        noticeCardTransform.sizeDelta = new Vector2(700f, 560f);

        // Güçlü yumuşak alt gölge
        Image shadow = CreateCenteredImage(
            "NoticeCardShadow",
            noticeCardTransform,
            softGlowSprite,
            new Color32(12, 26, 48, 128),
            0f,
            -18f,
            774f,
            634f);
        shadow.raycastTarget = false;

        // Saten-porselen seramik kart gövdesi (boşluğa tıklayınca scrim tetiklenmez)
        GameObject cardObj = CreateUIObject("NoticeCardBody", noticeCardTransform);
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        StretchFull(cardRt);
        Image cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = porcelainSprite;
        cardImg.type = Image.Type.Sliced;
        cardImg.color = CardPorcelain;
        cardImg.raycastTarget = true;

        // Sağ üst 3B mercan yuvarlak X kapatma butonu
        GameObject closeObj = CreateUIObject("NoticeCloseButton", cardRt);
        RectTransform closeRt = closeObj.GetComponent<RectTransform>();
        closeRt.anchorMin = Vector2.one;
        closeRt.anchorMax = Vector2.one;
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-60f, -58f);
        closeRt.sizeDelta = new Vector2(92f, 92f);

        Image closeImg = closeObj.AddComponent<Image>();
        closeImg.raycastTarget = true;
        noticeCloseImage = closeImg;

        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.targetGraphic = closeImg;
        closeBtn.transition = Selectable.Transition.None;
        closeBtn.navigation = NoNavigation();
        closeBtn.onClick.AddListener(OnNoticeDismissClicked);
        closeObj.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI closeGlyph = CreateLabel(
            "CloseGlyph",
            closeRt,
            "X",
            font,
            48f,
            Color.white,
            FontStyles.Bold);
        ConfigureLabel(closeGlyph, 34f, 48f);
        SetCenteredRect(closeGlyph.rectTransform, 0f, 3f, 70f, 70f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(closeGlyph);
        noticeCloseGlyphObj = closeGlyph.gameObject;
        ApplyCloseButtonVisual(noticeCloseImage, noticeCloseGlyphObj);

        // Üst merkez büyük 3B Altın Prizma / Kalp ikonu + yumuşak hale
        noticeHeroHalo = CreateCenteredImage(
            "NoticeHeroHalo",
            cardRt,
            softGlowSprite,
            GoldGlow,
            0f,
            168f,
            164f,
            164f);
        noticeHeroHalo.raycastTarget = false;

        noticeHeroIcon = CreateCenteredImage(
            "NoticeHeroIcon",
            cardRt,
            coin3dSprite != null ? coin3dSprite : fallbackCoinSprite,
            Color.white,
            0f,
            168f,
            122f,
            122f);
        noticeHeroIcon.preserveAspect = true;
        noticeHeroIcon.raycastTarget = false;

        // Başlık: YETERSİZ PRİZMA!
        noticeTitleText = CreateLabel(
            "NoticeTitle",
            cardRt,
            "YETERSİZ PRİZMA!",
            font,
            48f,
            TitleNavy,
            FontStyles.Bold);
        ConfigureLabel(noticeTitleText, 32f, 50f);
        SetCenteredRect(noticeTitleText.rectTransform, 0f, 58f, 560f, 70f);

        // Vurgulu açıklama: 150 Prizma gerekli.
        noticeBodyText = CreateLabel(
            "NoticeBody",
            cardRt,
            string.Empty,
            font,
            38f,
            TitleNavy,
            FontStyles.Bold);
        noticeBodyText.textWrappingMode = TextWrappingModes.Normal;
        noticeBodyText.enableAutoSizing = true;
        noticeBodyText.fontSizeMin = 26f;
        noticeBodyText.fontSizeMax = 40f;
        noticeBodyText.alignment = TextAlignmentOptions.Center;
        SetCenteredRect(noticeBodyText.rectTransform, 0f, -34f, 600f, 108f);

        // Alt pofuduk 3B PRİZMA AL / TAMAM aksiyon butonu
        GameObject ctaObj = CreateUIObject("NoticeActionButton", cardRt);
        RectTransform ctaRt = ctaObj.GetComponent<RectTransform>();
        SetCenteredRect(ctaRt, 0f, -178f, 446f, 118f);

        noticeActionImg = ctaObj.AddComponent<Image>();
        noticeActionImg.raycastTarget = true;
        RegisterButtonVisual(noticeActionImg, PackButtonTheme.Emerald, false);

        noticeActionBtn = ctaObj.AddComponent<Button>();
        noticeActionBtn.targetGraphic = noticeActionImg;
        noticeActionBtn.transition = Selectable.Transition.None;
        noticeActionBtn.navigation = NoNavigation();
        noticeActionBtn.onClick.AddListener(OnNoticeActionClicked);
        ctaObj.AddComponent<ButtonPressBounce>();

        noticeActionLabel = CreateLabel(
            "Label",
            ctaRt,
            "PRİZMA AL",
            font,
            42f,
            Color.white,
            FontStyles.Bold);
        ConfigureLabel(noticeActionLabel, 28f, 44f);
        StretchFull(noticeActionLabel.rectTransform, 18f, 18f, 10f, 4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(noticeActionLabel);

        noticeModalRoot.SetActive(false);
    }

    private Image CreateCushion(
        string objectName,
        Transform parent,
        Color tint,
        float pixelsPerUnit)
    {
        GameObject obj = CreateUIObject(objectName, parent);

        Image image = obj.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = tint;

        ApplyCushionSprite(image, pixelsPerUnit);

        cushions.Add(new CushionRef
        {
            image = image,
            pixelsPerUnit = pixelsPerUnit
        });

        return image;
    }

    private void RegisterButtonVisual(
        Image image,
        PackButtonTheme theme,
        bool circular)
    {
        ApplyPuffyButtonSprite(image, theme, circular);

        buttonVisuals.Add(new ButtonVisualRef
        {
            image = image,
            theme = theme,
            circular = circular
        });
    }

    private static Image CreateCenteredImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color color,
        float x,
        float y,
        float width,
        float height)
    {
        GameObject obj = CreateUIObject(objectName, parent);

        RectTransform rect = obj.GetComponent<RectTransform>();

        SetCenteredRect(rect, x, y, width, height);

        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.type = Image.Type.Simple;

        return image;
    }

    private void CreateSoftShadow(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float alpha)
    {
        GameObject shadowObj = CreateUIObject(name, parent);

        SetAnchors(
            shadowObj.GetComponent<RectTransform>(),
            anchorMin,
            anchorMax);

        Image image = shadowObj.AddComponent<Image>();
        image.sprite = softGlowSprite;
        image.color = new Color(0.035f, 0.085f, 0.17f, alpha);
        image.raycastTarget = false;
    }

    private void EnsureSprites()
    {
        if (porcelainSprite == null)
        {
            porcelainSprite = CreateGeneratedSprite(
                160,
                GeneratedSurface.Porcelain,
                out porcelainTex);
        }

        if (glossySprite == null)
        {
            glossySprite = CreateGeneratedSprite(
                128,
                GeneratedSurface.Glossy,
                out glossyTex);
        }

        if (ceramicDiscSprite == null)
        {
            ceramicDiscSprite = CreateGeneratedSprite(
                256,
                GeneratedSurface.CeramicDisc,
                out ceramicDiscTex);
        }

        if (recessedDiscSprite == null)
        {
            recessedDiscSprite = CreateGeneratedSprite(
                192,
                GeneratedSurface.RecessedDisc,
                out recessedDiscTex);
        }

        if (glossyDiscSprite == null)
        {
            glossyDiscSprite = CreateGeneratedSprite(
                128,
                GeneratedSurface.GlossyDisc,
                out glossyDiscTex);
        }

        if (softGlowSprite == null)
        {
            softGlowSprite = CreateGeneratedSprite(
                128,
                GeneratedSurface.Glow,
                out softGlowTex);
        }

        if (fallbackCoinSprite == null)
        {
            fallbackCoinSprite = CreateGeneratedSprite(
                160,
                GeneratedSurface.Coin,
                out fallbackCoinTex);
        }

        if (fallbackHeartSprite == null)
        {
            fallbackHeartSprite = CreateHeartSprite(
                160,
                out heartTex);
        }

        if (infinitySprite == null)
        {
            infinitySprite = CreateInfinitySprite(
                192,
                112,
                out infinityTex);
        }
    }

    // Sınırsız can kartlarındaki kalplerin üzerine 3B parlak sonsuzluk simgesi yerleştirir.
    private void CreateInfinityOverlay(
        Transform parent,
        float width,
        float height,
        float x,
        float y,
        float rotationZ)
    {
        if (infinitySprite == null)
        {
            return;
        }

        Image badge = CreateCenteredImage(
            "InfinitySymbol",
            parent,
            infinitySprite,
            Color.white,
            x,
            y,
            width,
            height);

        badge.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotationZ);
    }

    // Pürüzsüz, 3B gölgeli ve koyu konturlu sonsuzluk (∞) amblemi üretir (font bağımsız).
    private static Sprite CreateInfinitySprite(
        int width,
        int height,
        out Texture2D texture)
    {
        texture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false)
        {
            name = "BoomLock_InfinityEmblem",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        const int sampleCount = 144;
        Vector2[] curve = new Vector2[sampleCount];
        const float ax = 1.10f;
        const float ay = 0.56f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (i / (float)sampleCount) * Mathf.PI * 2f;
            curve[i] = new Vector2(
                ax * Mathf.Sin(t),
                ay * Mathf.Sin(2f * t));
        }

        Color32[] pixels = new Color32[width * height];
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float invHalfH = 1f / halfH;

        const float tubeRadius = 0.165f;
        const float outlineWidth = 0.068f;
        const float edgeSoft = 0.028f;

        Color topColor = new Color(1f, 0.996f, 0.97f, 1f);
        Color bottomColor = new Color(1f, 0.87f, 0.48f, 1f);
        Color outlineColor = new Color(0.56f, 0.11f, 0.19f, 1f);
        Color shadowColor = new Color(0.32f, 0.05f, 0.12f, 0.62f);

        for (int y = 0; y < height; y++)
        {
            float ny = (y + 0.5f - halfH) * invHalfH;
            float shadowNy = ny + 0.085f;

            for (int x = 0; x < width; x++)
            {
                float nx = (x + 0.5f - halfW) * invHalfH;

                float minDistSq = float.MaxValue;
                float minShadowDistSq = float.MaxValue;
                float nearestY = 0f;

                for (int i = 0; i < sampleCount; i++)
                {
                    Vector2 p = curve[i];
                    float dx = nx - p.x;
                    float dy = ny - p.y;
                    float d2 = dx * dx + dy * dy;

                    if (d2 < minDistSq)
                    {
                        minDistSq = d2;
                        nearestY = dy;
                    }

                    float sdy = shadowNy - p.y;
                    float sd2 = dx * dx + sdy * sdy;
                    if (sd2 < minShadowDistSq)
                    {
                        minShadowDistSq = sd2;
                    }
                }

                float dist = Mathf.Sqrt(minDistSq);
                float shadowDist = Mathf.Sqrt(minShadowDistSq);

                float outerRadius = tubeRadius + outlineWidth;
                float shadowAlpha = Mathf.Clamp01(
                    1f - (shadowDist - outerRadius) / 0.14f) * shadowColor.a;

                float outlineAlpha = Mathf.Clamp01(
                    (outerRadius + edgeSoft - dist) / (edgeSoft * 2f));
                float fillAlpha = Mathf.Clamp01(
                    (tubeRadius + edgeSoft * 0.85f - dist) / (edgeSoft * 1.7f));

                Color outColor = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowAlpha);

                if (outlineAlpha > 0.001f)
                {
                    float gradT = Mathf.Clamp01((ny + ay + tubeRadius) / (2f * (ay + tubeRadius)));
                    Color tubeBase = Color.Lerp(bottomColor, topColor, gradT);

                    float radial = Mathf.Clamp01(dist / tubeRadius);
                    float bulge = Mathf.Sqrt(Mathf.Max(0f, 1f - radial * radial));
                    float upperHighlight = Mathf.Clamp01(nearestY / tubeRadius) * 0.5f + 0.5f;
                    float spec = Mathf.Pow(Mathf.Clamp01(bulge * upperHighlight), 2.2f) * 0.28f;

                    Color fillColor = new Color(
                        Mathf.Clamp01(tubeBase.r * (0.86f + 0.14f * bulge) + spec),
                        Mathf.Clamp01(tubeBase.g * (0.85f + 0.15f * bulge) + spec),
                        Mathf.Clamp01(tubeBase.b * (0.83f + 0.17f * bulge) + spec),
                        1f);

                    Color emblemColor = Color.Lerp(outlineColor, fillColor, fillAlpha);
                    float invA = 1f - outlineAlpha;
                    float finalA = outlineAlpha + outColor.a * invA;

                    if (finalA > 0.0001f)
                    {
                        outColor = new Color(
                            (emblemColor.r * outlineAlpha + outColor.r * outColor.a * invA) / finalA,
                            (emblemColor.g * outlineAlpha + outColor.g * outColor.a * invA) / finalA,
                            (emblemColor.b * outlineAlpha + outColor.b * outColor.a * invA) / finalA,
                            finalA);
                    }
                }

                pixels[y * width + x] = (Color32)outColor;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f);
    }

    private static Sprite CreateGeneratedSprite(
        int size,
        GeneratedSurface surface,
        out Texture2D texture)
    {
        texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false)
        {
            name = "BoomLock_" + surface,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float inverseHalf = 1f / half;

        bool sliced =
            surface == GeneratedSurface.Porcelain ||
            surface == GeneratedSurface.Glossy;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f - half) * inverseHalf;

            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) * inverseHalf;

                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha;
                Color color;

                if (surface == GeneratedSurface.Glow)
                {
                    float falloff = Mathf.Clamp01(1f - radius * radius);
                    falloff *= falloff;
                    falloff *= falloff;

                    pixels[y * size + x] =
                        new Color(1f, 1f, 1f, falloff);

                    continue;
                }

                if (sliced)
                {
                    float cornerRadius =
                        surface == GeneratedSurface.Porcelain
                            ? 0.73f
                            : 0.82f;

                    float axis = 0.975f - cornerRadius;
                    float qx = Mathf.Abs(nx) - axis;
                    float qy = Mathf.Abs(ny) - axis;

                    float dx = Mathf.Max(qx, 0f);
                    float dy = Mathf.Max(qy, 0f);

                    float distance =
                        Mathf.Sqrt(dx * dx + dy * dy) +
                        Mathf.Min(Mathf.Max(qx, qy), 0f) -
                        cornerRadius;

                    alpha = Mathf.Clamp01(0.5f - distance * half);

                    float edgeDepth = Mathf.Clamp01(-distance / 0.19f);

                    float bevel = 1f - edgeDepth;
                    float lowerEdge = Mathf.Clamp01(-ny);
                    float upperEdge = Mathf.Clamp01(ny);

                    if (surface == GeneratedSurface.Porcelain)
                    {
                        float shade =
                            0.985f +
                            ny * 0.018f -
                            bevel * (0.035f + lowerEdge * 0.105f);

                        float rimLight =
                            Mathf.Exp(-Mathf.Pow((distance + 0.085f) / 0.035f, 2f)) *
                            upperEdge *
                            0.055f;

                        color = new Color(
                            Mathf.Clamp01(shade + rimLight),
                            Mathf.Clamp01(shade + 0.009f + rimLight),
                            Mathf.Clamp01(shade + 0.023f + rimLight),
                            alpha);
                    }
                    else
                    {
                        float shine =
                            Mathf.Exp(-Mathf.Pow((ny - 0.49f) / 0.26f, 2f)) *
                            0.13f;

                        float shade =
                            0.92f +
                            ny * 0.08f +
                            shine -
                            bevel * (0.085f + lowerEdge * 0.15f);

                        shade = Mathf.Clamp01(shade);

                        color = new Color(
                            shade,
                            shade,
                            shade,
                            alpha);
                    }

                    pixels[y * size + x] = color;
                    continue;
                }

                alpha = Mathf.Clamp01(
                    (0.982f - radius) * half + 0.5f);

                float radial = Mathf.Clamp01(radius / 0.982f);
                float edge = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.74f, 1f, radial));

                float light = Mathf.Clamp01(
                    0.5f + ny * 0.38f - nx * 0.16f);

                float highlight =
                    Mathf.Exp(
                        -((nx + 0.28f) * (nx + 0.28f) / 0.30f +
                          (ny - 0.48f) * (ny - 0.48f) / 0.12f));

                switch (surface)
                {
                    case GeneratedSurface.CeramicDisc:
                    {
                        float rim =
                            Mathf.Exp(-Mathf.Pow((radial - 0.855f) / 0.055f, 2f));

                        float shade =
                            0.958f +
                            light * 0.045f -
                            edge * (0.15f - light * 0.11f) +
                            rim * (0.025f + light * 0.045f) +
                            highlight * 0.033f;

                        color = new Color(
                            Mathf.Clamp01(shade),
                            Mathf.Clamp01(shade + 0.014f),
                            Mathf.Clamp01(shade + 0.034f),
                            alpha);

                        break;
                    }

                    case GeneratedSurface.RecessedDisc:
                    {
                        float innerRim =
                            Mathf.Exp(-Mathf.Pow((radial - 0.925f) / 0.065f, 2f));

                        float shade =
                            0.992f -
                            innerRim * (0.06f + light * 0.10f) -
                            edge * 0.025f +
                            (1f - light) * 0.016f;

                        shade = Mathf.Clamp01(shade);

                        color = new Color(
                            shade,
                            shade,
                            shade,
                            alpha);

                        break;
                    }

                    case GeneratedSurface.GlossyDisc:
                    {
                        float shade =
                            0.86f +
                            light * 0.18f +
                            highlight * 0.18f -
                            edge * (0.17f - light * 0.11f);

                        shade = Mathf.Clamp01(shade);

                        color = new Color(
                            shade,
                            shade,
                            shade,
                            alpha);

                        break;
                    }

                    case GeneratedSurface.Coin:
                    {
                        float rim =
                            Mathf.Exp(-Mathf.Pow((radial - 0.82f) / 0.065f, 2f));

                        float groove =
                            Mathf.Exp(-Mathf.Pow((radial - 0.69f) / 0.035f, 2f));

                        float illumination =
                            Mathf.Clamp01(
                                0.54f +
                                light * 0.38f +
                                rim * 0.23f -
                                groove * 0.31f -
                                edge * 0.22f +
                                highlight * 0.26f);

                        color = Color.Lerp(
                            new Color32(179, 87, 8, 255),
                            new Color32(255, 222, 70, 255),
                            illumination);

                        float diamond =
                            Mathf.Abs(nx) * 1.24f + Mathf.Abs(ny);

                        float emblem = Mathf.Clamp01(
                            (0.42f - diamond) * half);

                        color = Color.Lerp(
                            color,
                            new Color32(255, 244, 152, 255),
                            emblem * 0.86f);

                        color = Color.Lerp(
                            color,
                            Color.white,
                            highlight * 0.36f);

                        color.a = alpha;
                        break;
                    }

                    default:
                        color = new Color(1f, 1f, 1f, alpha);
                        break;
                }

                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        float borderSize = Mathf.Floor(size * 0.47f);

        Vector4 border = sliced
            ? new Vector4(
                borderSize,
                borderSize,
                borderSize,
                borderSize)
            : Vector4.zero;

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            border);

        sprite.name = "BoomLock_" + surface;

        return sprite;
    }

    private static float DistToSegment(
        Vector2 p,
        Vector2 a,
        Vector2 b)
    {
        Vector2 ab = b - a;

        float t = Mathf.Clamp01(
            Vector2.Dot(p - a, ab) /
            Mathf.Max(0.0001f, ab.sqrMagnitude));

        return Vector2.Distance(p, a + ab * t);
    }

    public static Sprite CreateHeartSprite(int size, out Texture2D tex)
    {
        size = Mathf.Max(2, size);

        tex = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false)
        {
            name = "BoomLock_Heart",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = ((y + 0.5f) / size) * 2.5f - 1.15f;

            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2.6f - 1.3f;

                float a = nx * nx + ny * ny - 1f;
                float f = a * a * a - nx * nx * ny * ny * ny;

                float alpha = Mathf.Clamp01((0.02f - f) * 18f);

                px[y * size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);

        sprite.name = "BoomLock_Heart";

        return sprite;
    }

    private static void DestroyUnityObject<T>(ref T obj)
        where T : Object
    {
        if (obj != null)
        {
            Destroy(obj);
            obj = null;
        }
    }

    private static Navigation NoNavigation()
    {
        return new Navigation
        {
            mode = Navigation.Mode.None
        };
    }

    private static void ConfigureLabel(
        TextMeshProUGUI label,
        float minSize,
        float maxSize)
    {
        label.enableAutoSizing = true;
        label.fontSizeMin = minSize;
        label.fontSizeMax = maxSize;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
    }

    private static TextMeshProUGUI CreateLabel(
        string name,
        Transform parent,
        string text,
        TMP_FontAsset font,
        float size,
        Color color,
        FontStyles style)
    {
        GameObject obj = CreateUIObject(name, parent);

        TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();

        if (font != null)
        {
            label.font = font;
        }

        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return label;
    }

    private static GameObject CreateUIObject(
        string name,
        Transform parent)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform));

        go.transform.SetParent(parent, false);

        if (parent != null)
        {
            go.layer = parent.gameObject.layer;
        }

        return go;
    }

    private static void SetCenteredRect(
        RectTransform rect,
        float x,
        float y,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetTopRect(
        RectTransform rect,
        float centerX,
        float centerFromTop,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(centerX, -centerFromTop);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetAnchors(
        RectTransform rt,
        Vector2 min,
        Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchFull(
        RectTransform rt,
        float l = 0f,
        float r = 0f,
        float b = 0f,
        float t = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}