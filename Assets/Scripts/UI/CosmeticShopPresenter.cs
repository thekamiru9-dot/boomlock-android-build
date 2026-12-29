using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BoomLock kozmetik mağazası. Porselen vitrinlerde gerçek 3B kostüm
/// taşlarını gösterir ve satın alma ile kuşanma işlemlerini yönetir.
/// </summary>
public class CosmeticShopPresenter : MonoBehaviour
{
    [Serializable]
    public struct SkinSpriteEntry
    {
        public string id;
        public Sprite dataNode;
        public Sprite dataLockedNode;
        public Sprite bridgeNode;
        public Sprite targetNode;
        public Sprite portalNode;
    }

    [SerializeField] private SkinSpriteEntry[] skinSpriteEntries;

    [Header("Pofuduk 3B UI Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite puffyEmeraldSprite;
    [SerializeField] private Sprite puffyBlueSprite;
    [SerializeField] private Sprite puffyAmberSprite;
    [SerializeField] private Sprite puffyHudPillSprite;
    [SerializeField] private Sprite iconCoin3dSprite;
    [SerializeField] private Sprite puffyCoralSprite;
    [SerializeField] private Sprite iconShop3dSprite;

    private const float ReferenceWidth = 940f;
    private const float ReferenceHeight = 1280f;
    private const float CardTopAnchorY = 0.925f;
    private const float MaximumWidthRatio = 0.92f;
    private const float MaximumHeightRatio = 0.87f;

    private const float OpenAnimDuration = 0.24f;
    private const float MedallionPulseSpeed = 2.15f;
    private const float MedallionPulseAmplitude = 0.035f;
    private const float TileBobSpeed = 1.95f;
    private const float TileBobAmplitude = 3.8f;
    private const float FeedbackDuration = 3.2f;
    private const float FeedbackFadeDuration = 0.22f;

    private const float ShowcaseCardHeight = 362f;
    private const float ShowcaseCardSpacing = 22f;
    private const float TileSize = 176f;
    private const float TileSpacing = 198f;
    private const int TileCount = 4;

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);

    private static readonly NumberFormatInfo PrismNumberFormat =
        new NumberFormatInfo
        {
            NumberGroupSeparator = ".",
            NumberDecimalSeparator = ",",
            NumberDecimalDigits = 0,
            NumberGroupSizes = new[] { 3 }
        };

    // Ana porselen yüzey ve tipografi.
    private static readonly Color ScrimColor =
        new Color(0.035f, 0.075f, 0.15f, 0.69f);

    private static readonly Color TitleNavy =
        new Color(0.105f, 0.205f, 0.355f, 1f);

    private static readonly Color SecondaryInk =
        new Color(0.30f, 0.405f, 0.535f, 1f);

    private static readonly Color PorcelainSurface =
        new Color(0.938f, 0.956f, 0.978f, 1f);

    private static readonly Color PorcelainSpriteTint =
        new Color(0.985f, 0.987f, 0.998f, 1f);

    private static readonly Color PorcelainRim =
        new Color(0.785f, 0.845f, 0.925f, 1f);

    private static readonly Color SoftHighlight =
        new Color(0.985f, 0.992f, 1f, 0.86f);

    private static readonly Color StudioShadow =
        new Color(0.025f, 0.075f, 0.16f, 0.32f);

    private static readonly Color AmbientShadow =
        new Color(0.045f, 0.105f, 0.205f, 0.14f);

    // Üst madalyon.
    private static readonly Color MedallionRim =
        new Color(0.80f, 0.875f, 0.965f, 1f);

    private static readonly Color MedallionPorcelain =
        new Color(0.965f, 0.982f, 0.998f, 1f);

    private static readonly Color MedallionAzure =
        new Color(0.19f, 0.575f, 0.955f, 1f);

    private static readonly Color MedallionSky =
        new Color(0.48f, 0.825f, 1f, 1f);

    private static readonly Color MedallionGlow =
        new Color(0.27f, 0.72f, 1f, 0.40f);

    // Prizma bakiyesi.
    private static readonly Color BalanceSurface =
        new Color(0.985f, 0.935f, 0.805f, 1f);

    private static readonly Color BalanceSpriteTint =
        new Color(1f, 0.967f, 0.875f, 1f);

    private static readonly Color BalanceRim =
        new Color(0.895f, 0.755f, 0.44f, 1f);

    private static readonly Color BalanceInk =
        new Color(0.485f, 0.30f, 0.065f, 1f);

    // Kostüm kartları.
    private static readonly Color ItemSurface =
        new Color(0.965f, 0.976f, 0.992f, 1f);

    private static readonly Color ItemEquippedSurface =
        new Color(0.825f, 0.98f, 0.905f, 1f);

    private static readonly Color ItemAffordableSurface =
        new Color(1f, 0.951f, 0.815f, 1f);

    private static readonly Color ItemRim =
        new Color(0.795f, 0.855f, 0.935f, 1f);

    private static readonly Color ItemEquippedRim =
        new Color(0.285f, 0.775f, 0.565f, 1f);

    private static readonly Color ItemAffordableRim =
        new Color(0.94f, 0.775f, 0.405f, 1f);

    private static readonly Color ItemShadow =
        new Color(0.075f, 0.155f, 0.27f, 0.19f);

    // Pofuduk işlem düğmeleri.
    private static readonly Color Emerald =
        new Color(0.075f, 0.715f, 0.425f, 1f);

    private static readonly Color EmeraldDepth =
        new Color(0.035f, 0.475f, 0.295f, 1f);

    private static readonly Color Amber =
        new Color(0.985f, 0.625f, 0.095f, 1f);

    private static readonly Color AmberDepth =
        new Color(0.755f, 0.385f, 0.045f, 1f);

    private static readonly Color Blue =
        new Color(0.14f, 0.515f, 0.925f, 1f);

    private static readonly Color BlueDepth =
        new Color(0.075f, 0.31f, 0.69f, 1f);

    private static readonly Color Coral =
        new Color(0.985f, 0.305f, 0.345f, 1f);

    private static readonly Color CoralDepth =
        new Color(0.735f, 0.135f, 0.205f, 1f);

    private static readonly Color EquippedButtonTint =
        new Color(0.89f, 0.975f, 0.935f, 1f);

    private static readonly Color ButtonInk =
        new Color(1f, 1f, 1f, 1f);

    // Sabit geri bildirim alanı.
    private static readonly Color FeedbackIdleSurface =
        new Color(0.86f, 0.905f, 0.965f, 1f);

    private static readonly Color FeedbackIdleInk =
        new Color(0.265f, 0.385f, 0.55f, 1f);

    private static readonly Color FeedbackSuccessSurface =
        new Color(0.79f, 0.955f, 0.875f, 1f);

    private static readonly Color FeedbackSuccessInk =
        new Color(0.055f, 0.395f, 0.255f, 1f);

    private static readonly Color FeedbackWarningSurface =
        new Color(0.995f, 0.885f, 0.825f, 1f);

    private static readonly Color FeedbackWarningInk =
        new Color(0.655f, 0.235f, 0.135f, 1f);

    private static readonly Color[] ClassicPreviewColors =
    {
        new Color(0.24f, 0.60f, 0.98f, 1f),
        new Color(0.98f, 0.74f, 0.22f, 1f),
        new Color(0.18f, 0.82f, 0.64f, 1f),
        new Color(0.66f, 0.44f, 0.98f, 1f)
    };

    private struct StagePalette
    {
        public Color surface;
        public Color rim;
        public Color shadow;
        public Color glow;
    }

    private sealed class SkinCardView
    {
        public string skinId;
        public string skinName;
        public int price;

        public Image border;
        public Image background;
        public Image[] tileImages;
        public RectTransform[] tileRects;
        public RectTransform[] shadowRects;
        public Vector2[] tileBasePositions;

        public Image actionDepth;
        public Image actionImage;
        public Image actionCoin;
        public Image actionGloss;
        public Button actionButton;
        public TextMeshProUGUI actionLabel;
    }

    private readonly List<SkinCardView> cardViews =
        new List<SkinCardView>();

    private readonly List<UnityEngine.Object> generatedAssets =
        new List<UnityEngine.Object>();

    private GameObject modalRoot;
    private RectTransform modalRect;
    private RectTransform responsiveBox;
    private RectTransform cardRect;
    private RectTransform medallionIconRect;
    private RectTransform medallionGlowRect;
    private CanvasGroup modalCanvasGroup;

    private Image cardSurfaceImage;
    private Image cardRimImage;
    private Image cardHighlightImage;
    private Image feedbackBackground;

    private TextMeshProUGUI balanceText;
    private TextMeshProUGUI feedbackText;

    private ScrollRect shopScrollRect;
    private LevelMapVisualAssets visualAssets;

    private Sprite roundedPanelSprite;
    private Sprite roundedTraySprite;
    private Sprite roundedPillSprite;
    private Sprite glossyPillSprite;
    private Sprite glossyTileSprite;
    private Sprite circleSprite;
    private Sprite ceramicCircleSprite;
    private Sprite azureCoreSprite;
    private Sprite softShadowSprite;
    private Sprite studioShadowSprite;
    private Sprite diamondSprite;
    private Sprite popupCardSprite;

    private Vector2 lastCanvasSize;
    private float openAnimElapsed;
    private float animationTime;
    private float feedbackRemaining;

    private Color feedbackStartSurface;
    private Color feedbackStartInk;

    private bool isBuilt;
    private bool isAnimatingOpen;
    private bool isHandlingAction;

    private void Awake()
    {
        RegisterConfiguredSkinSprites();
    }

    private void OnEnable()
    {
        DailyRewardSystem.OnStateChanged += HandleExternalStateChanged;
        CosmeticSkinSystem.OnSkinChanged += HandleExternalStateChanged;

        if (isBuilt && modalRoot != null && modalRoot.activeInHierarchy)
        {
            Refresh();
        }
    }

    private void OnDisable()
    {
        DailyRewardSystem.OnStateChanged -= HandleExternalStateChanged;
        CosmeticSkinSystem.OnSkinChanged -= HandleExternalStateChanged;
    }

    public bool IsOpen => modalRoot != null && modalRoot.activeInHierarchy;

    private void Update()
    {
        if (modalRoot == null || !modalRoot.activeInHierarchy)
        {
            return;
        }

        LevelMapController.ApplyMouseWheelToScrollRect(shopScrollRect, 145f);

        float dt = Time.unscaledDeltaTime;

        if (modalRect != null && modalRect.rect.size != lastCanvasSize)
        {
            ConfigureCenteredBox(responsiveBox, MaximumWidthRatio, MaximumHeightRatio);
        }

        UpdateOpeningAnimation(dt);

        animationTime += dt;

        if (animationTime > 3600f)
        {
            animationTime -= 3600f;
        }

        UpdateMedallionAnimation();
        UpdateTileAnimations();
        UpdateFeedback(dt);
    }

    private void OnDestroy()
    {
        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
            Destroy(modalRoot);
        }

        for (int i = generatedAssets.Count - 1; i >= 0; i--)
        {
            if (generatedAssets[i] != null)
            {
                Destroy(generatedAssets[i]);
            }
        }

        generatedAssets.Clear();
        cardViews.Clear();
    }

    /// <summary>
    /// Verilen Canvas üzerinde kozmetik mağazasını oluşturur.
    /// </summary>
    public void ConfigureAndBuild(GameObject parentCanvas, LevelMapVisualAssets assets)
    {
        if (parentCanvas == null)
        {
            return;
        }

        visualAssets = assets;
        RegisterConfiguredSkinSprites();

        if (isBuilt && modalRoot != null)
        {
            modalRoot.transform.SetParent(parentCanvas.transform, false);
            modalRoot.transform.SetAsLastSibling();

            StretchFull(modalRect);
            ConfigureCenteredBox(responsiveBox, 0.92f, 0.87f);

            ResolvePopupCardSprite();
            ApplyPopupCardAppearance();
            Refresh();
            return;
        }

        isBuilt = false;
        cardViews.Clear();

        EnsureProceduralSprites();
        ResolvePopupCardSprite();
        BuildModal(parentCanvas.transform);

        isBuilt = true;

        Refresh();
        ResetFeedback();

        modalRoot.SetActive(false);
    }

    /// <summary>
    /// Mağazayı açar ve tüm kostüm vitrinlerini günceller.
    /// </summary>
    public void OpenShop()
    {
        if (!isBuilt || modalRoot == null)
        {
            return;
        }

        RegisterConfiguredSkinSprites();

        if (popupCardSprite == null)
        {
            ResolvePopupCardSprite();
            ApplyPopupCardAppearance();
        }

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        ConfigureCenteredBox(responsiveBox, 0.92f, 0.87f);

        Refresh();
        ResetFeedback();

        openAnimElapsed = 0f;
        animationTime = 0f;
        isAnimatingOpen = true;

        modalCanvasGroup.alpha = 0f;
        modalCanvasGroup.interactable = true;
        modalCanvasGroup.blocksRaycasts = true;

        cardRect.localScale = new Vector3(0.90f, 0.90f, 1f);
        cardRect.anchoredPosition = new Vector2(0f, -24f);

        if (medallionIconRect != null)
        {
            medallionIconRect.localScale = Vector3.one;
        }

        if (shopScrollRect != null)
        {
            shopScrollRect.StopMovement();

            if (shopScrollRect.content != null)
            {
                shopScrollRect.content.anchoredPosition = Vector2.zero;
            }

            shopScrollRect.verticalNormalizedPosition = 1f;
        }

        UpdateTileAnimations();

        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
    }

    /// <summary>
    /// Mağazayı kapatır.
    /// </summary>
    public void CloseShop()
    {
        if (modalRoot == null || !modalRoot.activeSelf)
        {
            return;
        }

        isAnimatingOpen = false;

        if (shopScrollRect != null)
        {
            shopScrollRect.StopMovement();
        }

        modalRoot.SetActive(false);

        AudioFeedbackManager.Instance?.PlayTap();
        HapticsManager.PlayLight();
    }

    /// <summary>
    /// Canlı Prizma bakiyesini, kostüm taşlarını ve işlem düğmelerini yeniler.
    /// </summary>
    public void Refresh()
    {
        if (!isBuilt || modalRoot == null)
        {
            return;
        }

        int coins = DailyRewardSystem.GetPrismCoins();
        string activeId = CosmeticSkinSystem.GetActiveSkinId();

        if (balanceText != null)
        {
            balanceText.text = FormatPrisms(coins);
        }

        int count = Mathf.Min(cardViews.Count, CosmeticSkinSystem.SkinCount);

        for (int i = 0; i < count; i++)
        {
            CosmeticSkinInfo info = CosmeticSkinSystem.GetSkin(i);
            SkinCardView view = cardViews[i];

            bool equipped = info.id == activeId;
            bool owned = equipped || CosmeticSkinSystem.IsOwned(info.id);
            bool affordable = !owned && coins >= info.price;

            view.price = info.price;

            view.border.color = equipped
                ? ItemEquippedRim
                : affordable
                    ? ItemAffordableRim
                    : ItemRim;

            view.background.color = equipped
                ? ItemEquippedSurface
                : affordable
                    ? ItemAffordableSurface
                    : ItemSurface;

            ApplyTileSprites(view.tileImages, info);
            ApplyActionAppearance(view, owned, equipped, affordable);
        }
    }

    private void RegisterConfiguredSkinSprites()
    {
        if (skinSpriteEntries == null)
        {
            return;
        }

        for (int i = 0; i < skinSpriteEntries.Length; i++)
        {
            SkinSpriteEntry entry = skinSpriteEntries[i];

            if (string.IsNullOrEmpty(entry.id))
            {
                continue;
            }

            CosmeticSkinSystem.RegisterPack(
                entry.id,
                entry.dataNode,
                entry.bridgeNode,
                entry.targetNode,
                entry.portalNode,
                entry.dataLockedNode);
        }
    }

    private void HandleExternalStateChanged()
    {
        if (!isHandlingAction &&
            isBuilt &&
            modalRoot != null &&
            modalRoot.activeInHierarchy)
        {
            Refresh();
        }
    }

    private void HandleSkinActionClicked(SkinCardView view)
    {
        if (isHandlingAction ||
            view == null ||
            string.IsNullOrEmpty(view.skinId) ||
            modalRoot == null ||
            !modalRoot.activeInHierarchy)
        {
            return;
        }

        string skinId = view.skinId;

        if (CosmeticSkinSystem.GetActiveSkinId() == skinId)
        {
            return;
        }

        isHandlingAction = true;

        try
        {
            if (CosmeticSkinSystem.IsOwned(skinId))
            {
                if (CosmeticSkinSystem.Equip(skinId))
                {
                    AudioFeedbackManager.Instance?.PlayTap();
                    HapticsManager.PlayLight();

                    ShowFeedback(view.skinName + " kuşanıldı.", true);
                }
                else
                {
                    HapticsManager.PlayWarning();
                    ShowFeedback("Kostüm kuşanılamadı. Tekrar dene.", false);
                }

                return;
            }

            int coins = DailyRewardSystem.GetPrismCoins();

            if (coins < view.price)
            {
                int missing = view.price - coins;

                HapticsManager.PlayWarning();

                ShowFeedback(
                    "Bu kostüm için " + FormatPrisms(missing) + " daha gerekli.",
                    false);

                return;
            }

            if (GameUIManager.Instance != null)
            {
                string capturedSkinId = skinId;
                string capturedName = view.skinName;
                int capturedPrice = view.price;
                GameUIManager.Instance.ShowConfirmModal(new ConfirmModalRequest
                {
                    Title = "EMİN MİSİN?",
                    Message = $"\"{capturedName}\" kostümü için\n{FormatPrisms(capturedPrice)} harcamak istiyor musun?",
                    Callout = FormatPrisms(capturedPrice),
                    IsWarningCallout = false,
                    CalloutIcon = ConfirmCalloutIcon.PrismCoin,
                    CancelLabel = "VAZGEÇ",
                    ConfirmLabel = "SATIN AL",
                    Style = ConfirmModalStyle.Purchase,
                    OnConfirm = () => ExecuteSkinPurchase(capturedSkinId, capturedName, capturedPrice)
                });
                return;
            }

            ExecuteSkinPurchase(skinId, view.skinName, view.price);
        }
        finally
        {
            isHandlingAction = false;
            Refresh();
        }
    }

    private void ExecuteSkinPurchase(string skinId, string skinName, int expectedPrice)
    {
        if (CosmeticSkinSystem.IsOwned(skinId))
        {
            Refresh();
            return;
        }

        int coins = DailyRewardSystem.GetPrismCoins();
        if (coins < expectedPrice)
        {
            int missing = expectedPrice - coins;
            HapticsManager.PlayWarning();
            ShowFeedback("Bu kostüm için " + FormatPrisms(missing) + " daha gerekli.", false);
            Refresh();
            return;
        }

        if (CosmeticSkinSystem.TryPurchase(skinId))
        {
            AudioFeedbackManager.Instance?.PlayTimeBonus();
            HapticsManager.PlaySuccess();

            bool equipped = CosmeticSkinSystem.GetActiveSkinId() == skinId;

            ShowFeedback(
                equipped
                    ? skinName + " satın alındı ve kuşanıldı."
                    : skinName + " satın alındı. Şimdi kuşanabilirsin.",
                true);
        }
        else
        {
            HapticsManager.PlayWarning();
            ShowFeedback("Satın alma tamamlanamadı. Tekrar dene.", false);
        }

        Refresh();
    }

    private void UpdateOpeningAnimation(float dt)
    {
        if (!isAnimatingOpen)
        {
            return;
        }

        openAnimElapsed += dt;

        float t = Mathf.Clamp01(openAnimElapsed / OpenAnimDuration);
        float inverse = 1f - t;
        float eased = 1f - inverse * inverse * inverse;
        float scale = Mathf.LerpUnclamped(0.90f, 1f, eased);

        modalCanvasGroup.alpha = Mathf.Clamp01(t * 1.45f);
        cardRect.localScale = new Vector3(scale, scale, 1f);
        cardRect.anchoredPosition = new Vector2(
            0f,
            Mathf.LerpUnclamped(-24f, 0f, eased));

        if (t >= 1f)
        {
            isAnimatingOpen = false;
            modalCanvasGroup.alpha = 1f;
            cardRect.localScale = Vector3.one;
            cardRect.anchoredPosition = Vector2.zero;
        }
    }

    private void UpdateMedallionAnimation()
    {
        float wave = Mathf.Sin(animationTime * MedallionPulseSpeed);

        if (medallionIconRect != null)
        {
            float scale = 1f + wave * MedallionPulseAmplitude;

            medallionIconRect.localScale = new Vector3(scale, scale, 1f);
            medallionIconRect.anchoredPosition =
                new Vector2(0f, 3f + wave * 2.4f);
        }

        if (medallionGlowRect != null)
        {
            float scale = 1f + wave * 0.055f;
            medallionGlowRect.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private void UpdateTileAnimations()
    {
        float phase = animationTime * TileBobSpeed;

        for (int c = 0; c < cardViews.Count; c++)
        {
            SkinCardView view = cardViews[c];

            if (view.tileRects == null)
            {
                continue;
            }

            float cardPhase = phase + c * 0.72f;

            for (int i = 0; i < TileCount; i++)
            {
                RectTransform tile = view.tileRects[i];

                if (tile == null)
                {
                    continue;
                }

                float wave = Mathf.Sin(cardPhase + i * 0.92f);
                Vector2 basePosition = view.tileBasePositions[i];

                tile.anchoredPosition = new Vector2(
                    basePosition.x,
                    basePosition.y + wave * TileBobAmplitude);

                RectTransform shadow = view.shadowRects[i];

                if (shadow != null)
                {
                    float scale = 1f - wave * 0.065f;
                    shadow.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }
    }

    private void UpdateFeedback(float dt)
    {
        if (feedbackRemaining <= 0f ||
            feedbackBackground == null ||
            feedbackText == null)
        {
            return;
        }

        feedbackRemaining = Mathf.Max(0f, feedbackRemaining - dt);

        if (feedbackRemaining <= 0f)
        {
            ResetFeedback();
            return;
        }

        if (feedbackRemaining < FeedbackFadeDuration)
        {
            float t = 1f - feedbackRemaining / FeedbackFadeDuration;

            feedbackBackground.color = Color.Lerp(
                feedbackStartSurface,
                FeedbackIdleSurface,
                t);

            feedbackText.color = Color.Lerp(
                feedbackStartInk,
                FeedbackIdleInk,
                t);
        }
    }

    private void ShowFeedback(string message, bool success)
    {
        if (feedbackBackground == null || feedbackText == null)
        {
            return;
        }

        feedbackStartSurface = success
            ? FeedbackSuccessSurface
            : FeedbackWarningSurface;

        feedbackStartInk = success
            ? FeedbackSuccessInk
            : FeedbackWarningInk;

        feedbackBackground.color = feedbackStartSurface;
        feedbackText.color = feedbackStartInk;
        feedbackText.text = message;
        feedbackRemaining = FeedbackDuration;
    }

    private void ResetFeedback()
    {
        feedbackRemaining = 0f;

        if (feedbackBackground != null)
        {
            feedbackBackground.color = FeedbackIdleSurface;
        }

        if (feedbackText != null)
        {
            feedbackText.color = FeedbackIdleInk;
            feedbackText.text = "Kostümünü seç, taşlarına yeni bir görünüm kazandır.";
        }
    }

    private void ConfigureCenteredBox(
        RectTransform box,
        float widthRatio,
        float heightRatio)
    {
        if (box == null || modalRect == null)
        {
            return;
        }

        Vector2 availableSize = modalRect.rect.size;
        lastCanvasSize = availableSize;

        if (availableSize.x <= 0f || availableSize.y <= 0f)
        {
            return;
        }

        float widthScale = availableSize.x * widthRatio / ReferenceWidth;
        float heightScale = availableSize.y * heightRatio / ReferenceHeight;
        float scale = Mathf.Min(widthScale, heightScale);

        box.anchorMin = Center;
        box.anchorMax = Center;
        box.pivot = Center;
        box.sizeDelta = new Vector2(ReferenceWidth, ReferenceHeight);
        box.anchoredPosition = Vector2.zero;
        box.localScale = new Vector3(scale, scale, 1f);
    }

    private void BuildModal(Transform parent)
    {
        modalRoot = CreateUIObject("CosmeticShopModal", parent);
        modalRect = modalRoot.GetComponent<RectTransform>();

        StretchFull(modalRect);

        modalCanvasGroup = modalRoot.AddComponent<CanvasGroup>();
        modalCanvasGroup.alpha = 1f;
        modalCanvasGroup.interactable = true;
        modalCanvasGroup.blocksRaycasts = true;

        // Scrim yalnızca kartın arkasındaki bağımsız kardeş katmandır.
        // Kart ve ScrollRect hiçbir zaman kapatma düğmesinin çocuğu olmaz.
        Image scrim = CreateImage(
            "ScrimBackdrop",
            modalRoot.transform,
            null,
            ScrimColor,
            true);

        StretchFull(scrim.rectTransform);

        Button scrimButton = scrim.gameObject.AddComponent<Button>();
        scrimButton.targetGraphic = scrim;
        scrimButton.transition = Selectable.Transition.None;
        scrimButton.navigation = NoNavigation();
        scrimButton.onClick.AddListener(CloseShop);

        responsiveBox = CreateRect("ResponsiveShopBox", modalRoot.transform);
        ConfigureCenteredBox(responsiveBox, 0.92f, 0.87f);

        cardRect = CreateRect("ShopCard", responsiveBox);
        StretchFull(cardRect);

        RectTransform ceramicCard = CreateRect("CeramicCard", cardRect);
        ceramicCard.anchorMin = Vector2.zero;
        ceramicCard.anchorMax = new Vector2(1f, CardTopAnchorY);
        ceramicCard.offsetMin = Vector2.zero;
        ceramicCard.offsetMax = Vector2.zero;

        BuildCeramicSurface(ceramicCard);
        BuildHeader(ceramicCard);
        BuildSkinScrollFeed(ceramicCard);
        BuildFeedbackBanner(ceramicCard);
        BuildMedallion(ceramicCard);
        BuildCloseButton(ceramicCard);
    }

    private void BuildCeramicSurface(RectTransform parent)
    {
        Image ambient = CreateImage(
            "AmbientStudioShadow",
            parent,
            studioShadowSprite,
            AmbientShadow);

        SetSliced(ambient, studioShadowSprite, 1f);
        StretchFull(ambient.rectTransform, -44f, -44f, -61f, -25f);

        Image shadow = CreateImage(
            "StudioDropShadow",
            parent,
            studioShadowSprite,
            StudioShadow);

        SetSliced(shadow, studioShadowSprite, 1f);
        StretchFull(shadow.rectTransform, -25f, -25f, -43f, -7f);

        cardRimImage = CreateImage(
            "CeramicRim",
            parent,
            roundedPanelSprite,
            PorcelainRim,
            true);

        SetSliced(cardRimImage, roundedPanelSprite, 1f);
        StretchFull(cardRimImage.rectTransform);

        cardSurfaceImage = CreateImage(
            "PorcelainSurface",
            parent,
            roundedPanelSprite,
            PorcelainSurface,
            true);

        StretchFull(cardSurfaceImage.rectTransform, 5f, 5f, 8f, 3f);

        cardHighlightImage = CreateImage(
            "UpperCeramicHighlight",
            parent,
            roundedPillSprite,
            SoftHighlight);

        SetSliced(cardHighlightImage, roundedPillSprite, 1f);

        SetFixedRect(
            cardHighlightImage.rectTransform,
            TopCenter,
            TopCenter,
            new Vector2(0f, -10f),
            new Vector2(760f, 5f));

        ApplyPopupCardAppearance();
    }

    private void ApplyPopupCardAppearance()
    {
        if (cardSurfaceImage == null)
        {
            return;
        }

        bool hasPopupSprite = popupCardSprite != null;

        Sprite surface = hasPopupSprite
            ? popupCardSprite
            : roundedPanelSprite;

        SetSliced(cardSurfaceImage, surface, 1f);

        cardSurfaceImage.color = hasPopupSprite
            ? PorcelainSpriteTint
            : PorcelainSurface;

        if (hasPopupSprite)
        {
            StretchFull(cardSurfaceImage.rectTransform);
        }
        else
        {
            StretchFull(cardSurfaceImage.rectTransform, 5f, 5f, 8f, 3f);
        }

        if (cardRimImage != null)
        {
            cardRimImage.enabled = !hasPopupSprite;
        }

        if (cardHighlightImage != null)
        {
            cardHighlightImage.enabled = !hasPopupSprite;
        }
    }

    private void ResolvePopupCardSprite()
    {
        if (popupCardSprite != null)
        {
            return;
        }

        // PopupCardSprite hem statik hem örnek üyesi olarak tanımlanabilir.
        // Çözümleme yalnızca kurulumda veya sprite henüz hazır değilken yapılır.
        const BindingFlags flags =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Static |
            BindingFlags.Instance |
            BindingFlags.FlattenHierarchy;

        Type presenterType = typeof(EndScreenPresenter);

        PropertyInfo property = presenterType.GetProperty(
            "PopupCardSprite",
            flags);

        if (property != null &&
            property.PropertyType == typeof(Sprite) &&
            property.GetIndexParameters().Length == 0)
        {
            MethodInfo getter = property.GetGetMethod(true);

            if (getter != null)
            {
                object target = getter.IsStatic
                    ? null
                    : UnityEngine.Object.FindFirstObjectByType(
                        presenterType,
                        FindObjectsInactive.Include);

                if (getter.IsStatic || target != null)
                {
                    try
                    {
                        popupCardSprite = property.GetValue(target, null) as Sprite;
                    }
                    catch (TargetInvocationException)
                    {
                        popupCardSprite = null;
                    }
                }
            }
        }

        if (popupCardSprite != null)
        {
            return;
        }

        FieldInfo field = presenterType.GetField("PopupCardSprite", flags);

        if (field == null || field.FieldType != typeof(Sprite))
        {
            return;
        }

        object instance = field.IsStatic
            ? null
            : UnityEngine.Object.FindFirstObjectByType(
                presenterType,
                FindObjectsInactive.Include);

        if (field.IsStatic || instance != null)
        {
            popupCardSprite = field.GetValue(instance) as Sprite;
        }
    }

    private void BuildHeader(RectTransform parent)
    {
        RectTransform header = CreateRect("Header", parent);

        SetTopBand(header, 24f, 24f, 0f, 260f);

        TextMeshProUGUI title = CreateLabel(
            "Title",
            header,
            "MAĞAZA",
            60f,
            FontStyles.Bold,
            TitleNavy,
            TextAlignmentOptions.Center);

        SetFixedRect(
            title.rectTransform,
            TopCenter,
            Center,
            new Vector2(0f, -132f),
            new Vector2(680f, 80f));

        title.characterSpacing = 2.5f;

        ConfigureAutoSize(title, 46f, 60f);

        RectTransform balanceRoot = CreateRect("PrismBalance", header);

        SetFixedRect(
            balanceRoot,
            TopCenter,
            Center,
            new Vector2(0f, -210f),
            new Vector2(422f, 76f));

        Image balanceShadow = CreateImage(
            "BalanceShadow",
            balanceRoot,
            roundedPillSprite,
            new Color(0.32f, 0.235f, 0.115f, 0.15f));

        SetSliced(balanceShadow, roundedPillSprite, 1f);
        StretchFull(balanceShadow.rectTransform, 3f, 3f, -5f, 5f);

        Image balanceBorder = CreateImage(
            "BalanceRim",
            balanceRoot,
            roundedPillSprite,
            BalanceRim);

        SetSliced(balanceBorder, roundedPillSprite, 1f);
        StretchFull(balanceBorder.rectTransform);

        Image balancePill = CreateImage(
            "BalancePill",
            balanceRoot,
            null,
            BalanceSurface);

        SetPuffySurface(
            balancePill,
            puffyHudPillSprite,
            roundedPillSprite,
            BalanceSpriteTint,
            BalanceSurface,
            2.05f);

        StretchFull(balancePill.rectTransform, 3f, 3f, 3f, 3f);

        Image coinIcon = CreateCoinImage("Coin3D", balanceRoot);

        SetFixedRect(
            coinIcon.rectTransform,
            new Vector2(0f, 0.5f),
            Center,
            new Vector2(50f, 2f),
            new Vector2(62f, 62f));

        balanceText = CreateLabel(
            "BalanceText",
            balanceRoot,
            "0 PRİZMA",
            35f,
            FontStyles.Bold,
            BalanceInk,
            TextAlignmentOptions.Center);

        ConfigureAutoSize(balanceText, 22f, 35f);
        StretchFull(balanceText.rectTransform, 83f, 27f, 4f, 2f);
    }

    private void BuildMedallion(RectTransform parent)
    {
        RectTransform medallion = CreateRect("ShopMedallion", parent);

        SetFixedRect(
            medallion,
            TopCenter,
            Center,
            new Vector2(0f, 0f),
            new Vector2(188f, 188f));

        Image medallionShadow = CreateImage(
            "MedallionShadow",
            medallion,
            softShadowSprite,
            new Color(0.035f, 0.105f, 0.22f, 0.42f));

        SetFixedRect(
            medallionShadow.rectTransform,
            Center,
            Center,
            new Vector2(0f, -15f),
            new Vector2(246f, 214f));

        Image glow = CreateImage(
            "AzureAtmosphere",
            medallion,
            softShadowSprite,
            MedallionGlow);

        medallionGlowRect = glow.rectTransform;

        SetFixedRect(
            medallionGlowRect,
            Center,
            Center,
            Vector2.zero,
            new Vector2(260f, 260f));

        Image rim = CreateImage(
            "OuterPorcelainRim",
            medallion,
            circleSprite,
            MedallionRim,
            true);

        StretchFull(rim.rectTransform);

        Image ceramic = CreateImage(
            "CeramicRing",
            medallion,
            ceramicCircleSprite,
            MedallionPorcelain,
            true);

        StretchFull(ceramic.rectTransform, 4f, 4f, 7f, 2f);

        Image innerRim = CreateImage(
            "AzureInsetRim",
            medallion,
            circleSprite,
            MedallionAzure);

        StretchFull(innerRim.rectTransform, 17f, 17f, 18f, 16f);

        Image core = CreateImage(
            "GlowingSkyBlueCore",
            medallion,
            azureCoreSprite,
            Color.white);

        StretchFull(core.rectTransform, 20f, 20f, 21f, 19f);

        Image innerLight = CreateImage(
            "InnerLight",
            medallion,
            softShadowSprite,
            new Color(0.72f, 0.925f, 1f, 0.45f));

        SetFixedRect(
            innerLight.rectTransform,
            Center,
            Center,
            new Vector2(-9f, 12f),
            new Vector2(154f, 150f));

        Image iconShadow = CreateImage(
            "IconContactShadow",
            medallion,
            softShadowSprite,
            new Color(0.025f, 0.145f, 0.355f, 0.48f));

        SetFixedRect(
            iconShadow.rectTransform,
            Center,
            Center,
            new Vector2(0f, -49f),
            new Vector2(116f, 35f));

        Sprite icon = iconShop3dSprite != null
            ? iconShop3dSprite
            : iconCoin3dSprite != null
                ? iconCoin3dSprite
                : diamondSprite;

        Image shopIcon = CreateImage(
            "ShopIcon3D",
            medallion,
            icon,
            Color.white);

        shopIcon.type = Image.Type.Simple;
        shopIcon.preserveAspect = true;

        medallionIconRect = shopIcon.rectTransform;

        float iconSize = iconShop3dSprite != null ? 134f : 119f;

        SetFixedRect(
            medallionIconRect,
            Center,
            Center,
            new Vector2(0f, 3f),
            new Vector2(iconSize, iconSize));
    }

    private Sprite closeButton3dSprite;
    private Image closeButtonFaceImage;
    private GameObject closeButtonFallbackDepth;
    private GameObject closeButtonFallbackLabel;

    public void ApplyCloseButtonSprite(Sprite close3d)
    {
        if (close3d != null)
        {
            closeButton3dSprite = close3d;
        }

        if (closeButtonFaceImage != null && closeButton3dSprite != null)
        {
            closeButtonFaceImage.sprite = closeButton3dSprite;
            closeButtonFaceImage.type = Image.Type.Simple;
            closeButtonFaceImage.preserveAspect = true;
            closeButtonFaceImage.color = Color.white;
            if (closeButtonFallbackDepth != null) closeButtonFallbackDepth.SetActive(false);
            if (closeButtonFallbackLabel != null) closeButtonFallbackLabel.SetActive(false);
        }
    }

    private Sprite ResolveCloseButtonSprite()
    {
        if (closeButton3dSprite != null) return closeButton3dSprite;
        if (GameUIManager.Instance != null && GameUIManager.Instance.CloseButton3dSprite != null)
        {
            closeButton3dSprite = GameUIManager.Instance.CloseButton3dSprite;
            return closeButton3dSprite;
        }
        return null;
    }

    private void BuildCloseButton(RectTransform parent)
    {
        RectTransform root = CreateRect("CloseButton", parent);

        SetFixedRect(
            root,
            TopRight,
            TopRight,
            new Vector2(-24f, -22f),
            new Vector2(104f, 104f));

        Image hitArea = root.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;

        Image shadow = CreateImage(
            "CloseShadow",
            root,
            softShadowSprite,
            new Color(0.30f, 0.065f, 0.115f, 0.28f));

        SetFixedRect(
            shadow.rectTransform,
            Center,
            Center,
            new Vector2(0f, -7f),
            new Vector2(114f, 110f));

        Sprite close3d = ResolveCloseButtonSprite();
        bool has3dClose = close3d != null;

        Image depth = CreateImage(
            "CoralDepth",
            root,
            circleSprite,
            CoralDepth);
        StretchFull(depth.rectTransform, 5f, 5f, 2f, 8f);
        closeButtonFallbackDepth = depth.gameObject;
        closeButtonFallbackDepth.SetActive(!has3dClose);

        Image face = CreateImage(
            "CoralFace",
            root,
            has3dClose ? close3d : ceramicCircleSprite,
            has3dClose ? Color.white : Coral);

        face.type = Image.Type.Simple;
        face.preserveAspect = true;
        StretchFull(face.rectTransform, 2f, 2f, 2f, 2f);
        closeButtonFaceImage = face;

        Button closeButton = root.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = hitArea;
        closeButton.transition = Selectable.Transition.None;
        closeButton.navigation = NoNavigation();
        closeButton.onClick.AddListener(CloseShop);

        root.gameObject.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI closeLabel = CreateLabel(
            "CloseLabel",
            root,
            "X",
            48f,
            FontStyles.Bold,
            ButtonInk,
            TextAlignmentOptions.Center);

        StretchFull(closeLabel.rectTransform, 3f, 3f, 8f, 0f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(closeLabel);
        closeButtonFallbackLabel = closeLabel.gameObject;
        closeButtonFallbackLabel.SetActive(!has3dClose);
    }

    private void BuildSkinScrollFeed(RectTransform parent)
    {
        RectTransform scrollRoot = CreateRect("SkinScrollView", parent);

        StretchFull(scrollRoot, 28f, 28f, 96f, 264f);

        Image hitArea = scrollRoot.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;

        shopScrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
        shopScrollRect.horizontal = false;
        shopScrollRect.vertical = true;
        shopScrollRect.movementType = ScrollRect.MovementType.Elastic;
        shopScrollRect.elasticity = 0.085f;
        shopScrollRect.inertia = true;
        shopScrollRect.decelerationRate = 0.135f;
        shopScrollRect.scrollSensitivity = 0f;

        RectTransform viewport = CreateRect("Viewport", scrollRoot);
        StretchFull(viewport);

        RectMask2D mask = viewport.gameObject.AddComponent<RectMask2D>();
        mask.softness = new Vector2Int(0, 8);

        shopScrollRect.viewport = viewport;

        RectTransform content = CreateRect("Content", viewport);

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = TopCenter;
        content.anchoredPosition = Vector2.zero;

        int count = CosmeticSkinSystem.SkinCount;

        const float topPadding = 10f;
        const float bottomPadding = 24f;

        float contentHeight =
            topPadding +
            bottomPadding +
            count * ShowcaseCardHeight +
            Mathf.Max(0, count - 1) * ShowcaseCardSpacing;

        content.sizeDelta = new Vector2(0f, contentHeight);

        shopScrollRect.content = content;

        cardViews.Clear();

        for (int i = 0; i < count; i++)
        {
            CosmeticSkinInfo info = CosmeticSkinSystem.GetSkin(i);

            float top =
                topPadding +
                i * (ShowcaseCardHeight + ShowcaseCardSpacing);

            SkinCardView view = BuildSkinShowcaseCard(content, info, top);
            cardViews.Add(view);
        }
    }

    private SkinCardView BuildSkinShowcaseCard(
        RectTransform parent,
        CosmeticSkinInfo info,
        float top)
    {
        StagePalette palette = GetStagePalette(info.id);

        SkinCardView view = new SkinCardView
        {
            skinId = info.id,
            skinName = GetSkinName(info),
            price = info.price,
            tileImages = new Image[TileCount],
            tileRects = new RectTransform[TileCount],
            shadowRects = new RectTransform[TileCount],
            tileBasePositions = new Vector2[TileCount]
        };

        RectTransform card = CreateRect(
            "SkinShowcaseCard_" + info.id,
            parent);

        SetTopBand(card, 10f, 10f, top, ShowcaseCardHeight);

        Image shadow = CreateImage(
            "SoftCardShadow",
            card,
            studioShadowSprite,
            ItemShadow);

        SetSliced(shadow, studioShadowSprite, 1.65f);
        StretchFull(shadow.rectTransform, -8f, -8f, -13f, -1f);

        view.border = CreateImage(
            "PorcelainRim",
            card,
            null,
            ItemRim);

        SetPuffySurface(
            view.border,
            puffyHudPillSprite,
            roundedPanelSprite,
            ItemRim,
            ItemRim,
            1.65f);

        StretchFull(view.border.rectTransform);

        view.background = CreateImage(
            "SatinPorcelainCard",
            card,
            null,
            ItemSurface);

        SetPuffySurface(
            view.background,
            puffyHudPillSprite,
            roundedPanelSprite,
            ItemSurface,
            ItemSurface,
            1.65f);

        StretchFull(view.background.rectTransform, 4f, 4f, 6f, 3f);

        RectTransform stage = CreateRect("ShowcaseTray", card);

        SetTopBand(stage, 22f, 22f, 18f, 217f);

        Image trayRim = CreateImage(
            "InsetRim",
            stage,
            roundedTraySprite,
            palette.rim);

        SetSliced(trayRim, roundedTraySprite, 1f);
        StretchFull(trayRim.rectTransform);

        Image traySurface = CreateImage(
            "SunlitPorcelain",
            stage,
            roundedTraySprite,
            palette.surface);

        SetSliced(traySurface, roundedTraySprite, 1f);
        StretchFull(traySurface.rectTransform, 3f, 3f, 3f, 4f);

        Image trayLight = CreateImage(
            "DiffusedStudioLight",
            stage,
            softShadowSprite,
            palette.glow);

        SetFixedRect(
            trayLight.rectTransform,
            Center,
            Center,
            new Vector2(-45f, 12f),
            new Vector2(795f, 202f));

        Image trayHighlight = CreateImage(
            "TopSatinHighlight",
            stage,
            roundedPillSprite,
            new Color(0.98f, 0.993f, 1f, 0.53f));

        SetSliced(trayHighlight, roundedPillSprite, 1f);

        SetFixedRect(
            trayHighlight.rectTransform,
            TopCenter,
            TopCenter,
            new Vector2(0f, -5f),
            new Vector2(746f, 3f));

        for (int i = 0; i < TileCount; i++)
        {
            float x = (i - (TileCount - 1) * 0.5f) * TileSpacing;

            Image contactShadow = CreateImage(
                "TileShadow_" + i,
                stage,
                softShadowSprite,
                palette.shadow);

            SetFixedRect(
                contactShadow.rectTransform,
                Center,
                Center,
                new Vector2(x, -75f),
                new Vector2(158f, 36f));

            view.shadowRects[i] = contactShadow.rectTransform;

            Image tile = CreateImage(
                "Tile3D_" + i,
                stage,
                null,
                Color.white);

            tile.type = Image.Type.Simple;
            tile.preserveAspect = true;

            Vector2 tilePosition = new Vector2(x, 5f);

            SetFixedRect(
                tile.rectTransform,
                Center,
                Center,
                tilePosition,
                new Vector2(TileSize, TileSize));

            view.tileImages[i] = tile;
            view.tileRects[i] = tile.rectTransform;
            view.tileBasePositions[i] = tilePosition;
        }

        RectTransform footer = CreateRect("SkinDetails", card);

        SetBottomBand(footer, 33f, 28f, 19f, 101f);

        TextMeshProUGUI name = CreateLabel(
            "SkinName",
            footer,
            view.skinName,
            37f,
            FontStyles.Bold,
            TitleNavy,
            TextAlignmentOptions.MidlineLeft);

        SetTopBand(name.rectTransform, 2f, 355f, 3f, 51f);
        ConfigureAutoSize(name, 27f, 37f);

        TextMeshProUGUI subtitle = CreateLabel(
            "SkinSubtitle",
            footer,
            GetSkinSubtitle(info),
            25f,
            FontStyles.Normal,
            SecondaryInk,
            TextAlignmentOptions.MidlineLeft);

        SetTopBand(subtitle.rectTransform, 3f, 351f, 53f, 37f);
        ConfigureAutoSize(subtitle, 19f, 25f);

        BuildActionButton(footer, view);

        return view;
    }

    private void BuildActionButton(RectTransform parent, SkinCardView view)
    {
        RectTransform root = CreateRect("ActionButton", parent);

        SetFixedRect(
            root,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(0f, 0f),
            new Vector2(337f, 99f));

        Image hitArea = root.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        hitArea.raycastTarget = true;

        Image buttonShadow = CreateImage(
            "ButtonShadow",
            root,
            softShadowSprite,
            new Color(0.055f, 0.115f, 0.205f, 0.24f));

        SetFixedRect(
            buttonShadow.rectTransform,
            Center,
            Center,
            new Vector2(0f, -15f),
            new Vector2(352f, 113f));

        view.actionDepth = CreateImage(
            "ButtonDepth",
            root,
            roundedPillSprite,
            EmeraldDepth);

        SetSliced(view.actionDepth, roundedPillSprite, 1f);
        StretchFull(view.actionDepth.rectTransform, 3f, 3f, 1f, 7f);

        view.actionImage = CreateImage(
            "PuffyButtonFace",
            root,
            glossyPillSprite,
            Emerald);

        SetSliced(view.actionImage, glossyPillSprite, 1f);
        StretchFull(view.actionImage.rectTransform, 2f, 2f, 6f, 1f);

        view.actionGloss = CreateImage(
            "ButtonGloss",
            root,
            softShadowSprite,
            new Color(1f, 1f, 1f, 0.30f));

        SetFixedRect(
            view.actionGloss.rectTransform,
            TopCenter,
            TopCenter,
            new Vector2(0f, -6f),
            new Vector2(265f, 26f));

        view.actionButton = root.gameObject.AddComponent<Button>();
        view.actionButton.targetGraphic = view.actionImage;
        view.actionButton.transition = Selectable.Transition.None;
        view.actionButton.navigation = NoNavigation();
        view.actionButton.onClick.AddListener(
            () => HandleSkinActionClicked(view));

        root.gameObject.AddComponent<ButtonPressBounce>();

        view.actionCoin = CreateCoinImage("PriceCoin3D", root);

        SetFixedRect(
            view.actionCoin.rectTransform,
            new Vector2(0f, 0.5f),
            Center,
            new Vector2(49f, 4f),
            new Vector2(53f, 53f));

        view.actionLabel = CreateLabel(
            "ActionLabel",
            root,
            "KUŞAN",
            33f,
            FontStyles.Bold,
            ButtonInk,
            TextAlignmentOptions.Center);

        ConfigureAutoSize(view.actionLabel, 22f, 33f);
        StretchFull(view.actionLabel.rectTransform, 13f, 13f, 10f, 3f);

        BlockBlastButtonLabelStyle.ApplyCrispShadow(view.actionLabel);
    }

    private void ApplyActionAppearance(
        SkinCardView view,
        bool owned,
        bool equipped,
        bool affordable)
    {
        Sprite preferredSprite;
        Sprite legacySprite;
        Color fallbackColor;
        Color depthColor;

        if (owned)
        {
            preferredSprite = puffyEmeraldSprite;
            legacySprite = visualAssets.btnEmeraldSprite;
            fallbackColor = Emerald;
            depthColor = EmeraldDepth;

            view.actionLabel.text = equipped ? "KUŞANILDI" : "KUŞAN";

            view.actionCoin.gameObject.SetActive(false);

            StretchFull(
                view.actionLabel.rectTransform,
                13f,
                13f,
                10f,
                3f);

            ConfigureAutoSize(view.actionLabel, 23f, 33f);
        }
        else
        {
            if (affordable)
            {
                preferredSprite = puffyAmberSprite != null
                    ? puffyAmberSprite
                    : puffyBlueSprite;

                legacySprite = visualAssets.btnAmberSprite != null
                    ? visualAssets.btnAmberSprite
                    : visualAssets.btnBlueSprite;

                fallbackColor = Amber;
                depthColor = AmberDepth;
            }
            else
            {
                preferredSprite = puffyBlueSprite != null
                    ? puffyBlueSprite
                    : puffyAmberSprite;

                legacySprite = visualAssets.btnBlueSprite != null
                    ? visualAssets.btnBlueSprite
                    : visualAssets.btnAmberSprite;

                fallbackColor = Blue;
                depthColor = BlueDepth;
            }

            view.actionLabel.text = FormatPrisms(view.price);

            view.actionCoin.gameObject.SetActive(true);

            StretchFull(
                view.actionLabel.rectTransform,
                75f,
                19f,
                10f,
                3f);

            ConfigureAutoSize(view.actionLabel, 21f, 30f);
        }

        Sprite resolvedSprite = preferredSprite != null
            ? preferredSprite
            : legacySprite;

        bool hasButtonSprite = resolvedSprite != null;

        if (hasButtonSprite)
        {
            SetSliced(
                view.actionImage,
                resolvedSprite,
                preferredSprite != null ? 2.25f : 1f);

            view.actionImage.color = equipped
                ? EquippedButtonTint
                : Color.white;
        }
        else
        {
            SetSliced(view.actionImage, glossyPillSprite, 1f);

            view.actionImage.color = equipped
                ? MultiplyColor(fallbackColor, EquippedButtonTint)
                : fallbackColor;
        }

        view.actionDepth.color = depthColor;
        view.actionDepth.enabled = !hasButtonSprite;
        view.actionGloss.enabled = !hasButtonSprite;

        view.actionLabel.color = ButtonInk;

        // Yetersiz bakiyede düğme, gerekli Prizma miktarını gösterebilir.
        // Satın alma yalnızca bakiye doğrulamasından sonra gerçekleştirilir.
        view.actionButton.interactable = !equipped;
    }

    private void BuildFeedbackBanner(RectTransform parent)
    {
        RectTransform banner = CreateRect("InlineFeedbackBanner", parent);

        SetBottomBand(banner, 44f, 44f, 23f, 62f);

        feedbackBackground = CreateImage(
            "FeedbackPorcelain",
            banner,
            roundedPillSprite,
            FeedbackIdleSurface);

        SetSliced(feedbackBackground, roundedPillSprite, 1f);
        StretchFull(feedbackBackground.rectTransform);

        feedbackText = CreateLabel(
            "FeedbackText",
            banner,
            string.Empty,
            25f,
            FontStyles.Bold,
            FeedbackIdleInk,
            TextAlignmentOptions.Center);

        ConfigureAutoSize(feedbackText, 18f, 25f);
        StretchFull(feedbackText.rectTransform, 21f, 21f, 4f, 3f);
    }

    private void ApplyTileSprites(Image[] targetImages, CosmeticSkinInfo info)
    {
        if (targetImages == null || targetImages.Length < TileCount)
        {
            return;
        }

        bool hasSprites = CosmeticSkinSystem.TryGetSkinSprites(
            info.id,
            out SkinSpriteSet set);

        for (int i = 0; i < TileCount; i++)
        {
            Image image = targetImages[i];

            if (image == null)
            {
                continue;
            }

            Sprite sprite = hasSprites ? GetTileSprite(set, i) : null;

            if (sprite == null)
            {
                sprite = GetConfiguredTileSprite(info.id, i);
            }

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.color = Color.white;
                image.pixelsPerUnitMultiplier = 1f;
            }
            else
            {
                image.sprite = glossyTileSprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.color = GetPreviewFallbackColor(info, i);
                image.pixelsPerUnitMultiplier = 1f;
            }

            image.raycastTarget = false;
        }
    }

    private static Sprite GetTileSprite(SkinSpriteSet set, int index)
    {
        switch (index)
        {
            case 0:
                return set.dataNode;

            case 1:
                return set.bridgeNode;

            case 2:
                return set.targetNode;

            case 3:
                return set.portalNode;

            default:
                return null;
        }
    }

    private Sprite GetConfiguredTileSprite(string skinId, int index)
    {
        if (skinSpriteEntries == null)
        {
            return null;
        }

        for (int i = 0; i < skinSpriteEntries.Length; i++)
        {
            SkinSpriteEntry entry = skinSpriteEntries[i];

            if (entry.id != skinId)
            {
                continue;
            }

            switch (index)
            {
                case 0:
                    return entry.dataNode;

                case 1:
                    return entry.bridgeNode;

                case 2:
                    return entry.targetNode;

                case 3:
                    return entry.portalNode;

                default:
                    return null;
            }
        }

        return null;
    }

    private static Color GetPreviewFallbackColor(
        CosmeticSkinInfo info,
        int index)
    {
        Color baseColor = ClassicPreviewColors[index];

        if (info.id == "classic")
        {
            return baseColor;
        }

        Color tint;

        switch (index)
        {
            case 0:
                tint = info.dataTint;
                break;

            case 1:
                tint = info.bridgeTint;
                break;

            case 2:
                tint = info.targetTint;
                break;

            case 3:
                tint = info.portalTint;
                break;

            default:
                tint = Color.white;
                break;
        }

        return MultiplyColor(baseColor, tint);
    }

    private static string GetSkinName(CosmeticSkinInfo info)
    {
        switch (info.id)
        {
            case "classic":
                return "Klasik Porselen";

            case "glacier":
                return "Buzul Kristal";

            case "sapphire":
                return "Safir Gece";

            case "rosegold":
                return "Gül Kuvars";

            default:
                return info.name;
        }
    }

    private static string GetSkinSubtitle(CosmeticSkinInfo info)
    {
        switch (info.id)
        {
            case "classic":
                return "İpeksi, parlak porselen";

            case "glacier":
                return "Buz mavisi kristal ışıltısı";

            case "sapphire":
                return "Gece mavisi ve safir tonları";

            case "rosegold":
                return "Pembe kuvars ve altın dokunuşlar";

            default:
                return info.description ?? string.Empty;
        }
    }

    private static StagePalette GetStagePalette(string skinId)
    {
        switch (skinId)
        {
            case "glacier":
                return new StagePalette
                {
                    surface = new Color(0.805f, 0.915f, 0.975f, 1f),
                    rim = new Color(0.59f, 0.78f, 0.905f, 1f),
                    shadow = new Color(0.075f, 0.30f, 0.50f, 0.32f),
                    glow = new Color(0.925f, 0.985f, 1f, 0.63f)
                };

            case "sapphire":
                return new StagePalette
                {
                    surface = new Color(0.715f, 0.785f, 0.915f, 1f),
                    rim = new Color(0.48f, 0.595f, 0.805f, 1f),
                    shadow = new Color(0.035f, 0.085f, 0.235f, 0.39f),
                    glow = new Color(0.835f, 0.89f, 1f, 0.55f)
                };

            case "rosegold":
                return new StagePalette
                {
                    surface = new Color(0.965f, 0.855f, 0.865f, 1f),
                    rim = new Color(0.86f, 0.665f, 0.705f, 1f),
                    shadow = new Color(0.455f, 0.165f, 0.235f, 0.29f),
                    glow = new Color(1f, 0.935f, 0.90f, 0.63f)
                };

            default:
                return new StagePalette
                {
                    surface = new Color(0.835f, 0.895f, 0.955f, 1f),
                    rim = new Color(0.675f, 0.775f, 0.88f, 1f),
                    shadow = new Color(0.075f, 0.18f, 0.345f, 0.31f),
                    glow = new Color(0.965f, 0.985f, 1f, 0.59f)
                };
        }
    }

    private Image CreateCoinImage(string objectName, Transform parent)
    {
        Image coin = CreateImage(
            objectName,
            parent,
            iconCoin3dSprite != null ? iconCoin3dSprite : diamondSprite,
            Color.white);

        coin.type = Image.Type.Simple;
        coin.preserveAspect = true;

        return coin;
    }

    private TextMeshProUGUI CreateLabel(
        string objectName,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject obj = CreateUIObject(objectName, parent);
        TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();

        if (visualAssets.fontAsset != null)
        {
            label.font = visualAssets.fontAsset;
        }

        label.text = content;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.extraPadding = true;

        return label;
    }

    private static void ConfigureAutoSize(
        TextMeshProUGUI label,
        float minimum,
        float maximum)
    {
        label.fontSizeMin = minimum;
        label.fontSizeMax = maximum;
        label.fontSize = maximum;
        label.enableAutoSizing = true;
    }

    private static string FormatPrisms(int amount)
    {
        return amount.ToString("N0", PrismNumberFormat) + " PRİZMA";
    }

    private static Color MultiplyColor(Color baseColor, Color tint)
    {
        return new Color(
            Mathf.Clamp01(baseColor.r * tint.r),
            Mathf.Clamp01(baseColor.g * tint.g),
            Mathf.Clamp01(baseColor.b * tint.b),
            1f);
    }

    private static Navigation NoNavigation()
    {
        return new Navigation
        {
            mode = Navigation.Mode.None
        };
    }

    private static void SetPuffySurface(
        Image image,
        Sprite preferred,
        Sprite fallback,
        Color preferredTint,
        Color fallbackTint,
        float multiplier)
    {
        bool hasPreferred = preferred != null;

        SetSliced(
            image,
            hasPreferred ? preferred : fallback,
            hasPreferred ? multiplier : 1f);

        image.color = hasPreferred ? preferredTint : fallbackTint;
    }

    private static void SetSliced(
        Image image,
        Sprite sprite,
        float multiplier)
    {
        image.sprite = sprite;
        image.preserveAspect = false;
        image.pixelsPerUnitMultiplier = multiplier;

        image.type = sprite != null && sprite.border.sqrMagnitude > 0f
            ? Image.Type.Sliced
            : Image.Type.Simple;
    }

    private void EnsureProceduralSprites()
    {
        if (roundedPanelSprite == null)
        {
            roundedPanelSprite = CreateRoundedSprite(144, 54f, 57);
        }

        if (roundedTraySprite == null)
        {
            roundedTraySprite = CreateRoundedSprite(96, 32f, 35);
        }

        if (roundedPillSprite == null)
        {
            roundedPillSprite = CreateRoundedSprite(112, 54f, 55);
        }

        if (glossyPillSprite == null)
        {
            glossyPillSprite = CreateGlossyRoundedSprite(112, 53f, 55);
        }

        if (glossyTileSprite == null)
        {
            glossyTileSprite = CreateGlossyRoundedSprite(160, 39f, 42);
        }

        if (circleSprite == null)
        {
            circleSprite = CreateCircleSprite(192, false);
        }

        if (ceramicCircleSprite == null)
        {
            ceramicCircleSprite = CreateCircleSprite(192, true);
        }

        if (azureCoreSprite == null)
        {
            azureCoreSprite = CreateAzureCoreSprite(192);
        }

        if (softShadowSprite == null)
        {
            softShadowSprite = CreateSoftEllipseSprite(128, 128);
        }

        if (studioShadowSprite == null)
        {
            studioShadowSprite = CreateStudioShadowSprite(224, 49f, 28f, 86);
        }

        if (diamondSprite == null)
        {
            diamondSprite = CreateDiamondSprite(128);
        }
    }

    private Sprite CreateRoundedSprite(
        int size,
        float cornerRadius,
        int sliceBorder)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float radius = Mathf.Clamp(cornerRadius, 1f, half - 0.5f);

        for (int y = 0; y < size; y++)
        {
            float py = y + 0.5f - half;

            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;

                float distance = RoundedBoxDistance(
                    px,
                    py,
                    half - 0.5f,
                    half - 0.5f,
                    radius);

                float alpha = Mathf.Clamp01(0.5f - distance);

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        return CreateGeneratedSprite(
            "ShopRoundedPorcelain",
            size,
            size,
            pixels,
            sliceBorder);
    }

    private Sprite CreateGlossyRoundedSprite(
        int size,
        float cornerRadius,
        int sliceBorder)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float py = y + 0.5f - half;
            float vertical = (y + 0.5f) / size;

            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;

                float distance = RoundedBoxDistance(
                    px,
                    py,
                    half - 0.5f,
                    half - 0.5f,
                    cornerRadius);

                float alpha = Mathf.Clamp01(0.5f - distance);
                float edge = Mathf.Clamp01(-distance / 8f);

                float brightness = Mathf.Lerp(0.73f, 1f, vertical);
                brightness *= Mathf.Lerp(0.83f, 1f, edge);

                float glossDistance = (vertical - 0.79f) / 0.145f;

                float gloss =
                    Mathf.Exp(-glossDistance * glossDistance) *
                    0.125f *
                    edge;

                brightness = Mathf.Clamp01(brightness + gloss);

                pixels[y * size + x] = new Color(
                    brightness,
                    brightness,
                    brightness,
                    alpha);
            }
        }

        return CreateGeneratedSprite(
            "ShopGlossyPorcelain",
            size,
            size,
            pixels,
            sliceBorder);
    }

    private Sprite CreateCircleSprite(int size, bool ceramic)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float radius = half - 1f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f - half) / radius;

            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) / radius;

                float distance = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01((1f - distance) * radius + 0.5f);

                float brightness = 1f;

                if (ceramic)
                {
                    float edge = Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.InverseLerp(0.73f, 1f, distance));

                    float directionalLight =
                        0.5f + 0.5f * (ny * 0.82f - nx * 0.28f);

                    brightness = Mathf.Lerp(
                        0.925f,
                        1f,
                        directionalLight);

                    brightness -= edge * Mathf.Lerp(
                        0.17f,
                        0.025f,
                        directionalLight);

                    float hx = (nx + 0.23f) / 0.72f;
                    float hy = (ny - 0.55f) / 0.27f;

                    float highlight = Mathf.Exp(-(hx * hx + hy * hy));

                    brightness = Mathf.Clamp01(
                        brightness + highlight * 0.115f);
                }

                pixels[y * size + x] = new Color(
                    brightness,
                    brightness,
                    brightness,
                    alpha);
            }
        }

        return CreateGeneratedSprite(
            ceramic ? "ShopCeramicCircle" : "ShopCircle",
            size,
            size,
            pixels,
            0);
    }

    private Sprite CreateAzureCoreSprite(int size)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float radius = half - 1f;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f - half) / radius;

            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) / radius;

                float distance = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01((1f - distance) * radius + 0.5f);

                float vertical = Mathf.Clamp01((ny + 1f) * 0.5f);

                Color color = Color.Lerp(
                    MedallionAzure,
                    MedallionSky,
                    vertical);

                float hx = (nx + 0.23f) / 0.68f;
                float hy = (ny - 0.32f) / 0.64f;
                float light = Mathf.Exp(-(hx * hx + hy * hy));

                color = Color.Lerp(
                    color,
                    new Color(0.83f, 0.955f, 1f, 1f),
                    light * 0.65f);

                float rim = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.83f, 1f, distance));

                color = Color.Lerp(
                    color,
                    new Color(0.105f, 0.435f, 0.855f, 1f),
                    rim * 0.53f);

                color.a = alpha;
                pixels[y * size + x] = color;
            }
        }

        return CreateGeneratedSprite(
            "ShopGlowingAzureCore",
            size,
            size,
            pixels,
            0);
    }

    private Sprite CreateSoftEllipseSprite(int width, int height)
    {
        Color32[] pixels = new Color32[width * height];

        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float ny = (y + 0.5f - halfHeight) / halfHeight;

            for (int x = 0; x < width; x++)
            {
                float nx = (x + 0.5f - halfWidth) / halfWidth;

                float squareDistance = nx * nx + ny * ny;
                float falloff = Mathf.Clamp01(1f - squareDistance);
                float alpha = falloff * falloff * falloff;

                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        return CreateGeneratedSprite(
            "ShopSoftEllipse",
            width,
            height,
            pixels,
            0);
    }

    private Sprite CreateStudioShadowSprite(
        int size,
        float cornerRadius,
        float blur,
        int sliceBorder)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float innerHalf = half - blur - 1f;

        for (int y = 0; y < size; y++)
        {
            float py = y + 0.5f - half;

            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;

                float distance = RoundedBoxDistance(
                    px,
                    py,
                    innerHalf,
                    innerHalf,
                    cornerRadius);

                float t = Mathf.InverseLerp(-blur, blur, distance);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, t);

                pixels[y * size + x] = new Color(
                    1f,
                    1f,
                    1f,
                    alpha);
            }
        }

        return CreateGeneratedSprite(
            "ShopStudioShadow",
            size,
            size,
            pixels,
            sliceBorder);
    }

    private Sprite CreateDiamondSprite(int size)
    {
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float radius = size * 0.455f;

        Color goldLight = new Color(1f, 0.935f, 0.53f, 1f);
        Color goldFace = new Color(1f, 0.755f, 0.175f, 1f);
        Color goldSide = new Color(0.965f, 0.53f, 0.055f, 1f);
        Color goldDepth = new Color(0.745f, 0.325f, 0.025f, 1f);
        Color goldHighlight = new Color(1f, 0.985f, 0.785f, 1f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f - half) / radius;

            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) / radius;

                float distance = Mathf.Abs(nx) + Mathf.Abs(ny);
                float alpha = Mathf.Clamp01((1f - distance) * radius + 0.5f);

                Color color;

                if (ny >= 0f)
                {
                    color = nx < 0f ? goldLight : goldFace;
                }
                else
                {
                    color = nx < 0f ? goldSide : goldDepth;
                }

                float innerDistance =
                    Mathf.Abs(nx * 1.45f) +
                    Mathf.Abs((ny - 0.065f) * 1.55f);

                if (innerDistance < 0.72f)
                {
                    color = Color.Lerp(
                        goldFace,
                        goldLight,
                        Mathf.Clamp01(0.5f + ny - nx * 0.3f));
                }

                if (distance > 0.86f)
                {
                    color = Color.Lerp(
                        color,
                        ny > 0f ? goldHighlight : goldSide,
                        0.68f);
                }

                float hx = (nx + 0.17f) / 0.14f;
                float hy = (ny - 0.31f) / 0.15f;

                float highlight = Mathf.Exp(-(hx * hx + hy * hy));

                color = Color.Lerp(color, goldHighlight, highlight);
                color.a = alpha;

                pixels[y * size + x] = color;
            }
        }

        return CreateGeneratedSprite(
            "ShopFacetedPrism",
            size,
            size,
            pixels,
            0);
    }

    private Sprite CreateGeneratedSprite(
        string assetName,
        int width,
        int height,
        Color32[] pixels,
        int sliceBorder)
    {
        Texture2D texture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false)
        {
            name = assetName + "_Texture",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Vector4 border = new Vector4(
            sliceBorder,
            sliceBorder,
            sliceBorder,
            sliceBorder);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            Center,
            100f,
            0,
            SpriteMeshType.FullRect,
            border);

        sprite.name = assetName;
        sprite.hideFlags = HideFlags.DontSave;

        generatedAssets.Add(texture);
        generatedAssets.Add(sprite);

        return sprite;
    }

    private static float RoundedBoxDistance(
        float x,
        float y,
        float halfWidth,
        float halfHeight,
        float radius)
    {
        float dx = Mathf.Abs(x) - halfWidth + radius;
        float dy = Mathf.Abs(y) - halfHeight + radius;

        float outsideX = Mathf.Max(dx, 0f);
        float outsideY = Mathf.Max(dy, 0f);

        return Mathf.Sqrt(
                   outsideX * outsideX +
                   outsideY * outsideY) +
               Mathf.Min(Mathf.Max(dx, dy), 0f) -
               radius;
    }

    private static GameObject CreateUIObject(
        string objectName,
        Transform parent)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform));

        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private static RectTransform CreateRect(
        string objectName,
        Transform parent)
    {
        return CreateUIObject(objectName, parent)
            .GetComponent<RectTransform>();
    }

    private static Image CreateImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color color,
        bool raycastTarget = false)
    {
        GameObject obj = CreateUIObject(objectName, parent);
        Image image = obj.AddComponent<Image>();

        image.sprite = sprite;
        image.color = color;
        image.type = Image.Type.Simple;
        image.raycastTarget = raycastTarget;

        return image;
    }

    private static void SetFixedRect(
        RectTransform rect,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void SetTopBand(
        RectTransform rect,
        float left,
        float right,
        float top,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = TopCenter;
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetBottomBand(
        RectTransform rect,
        float left,
        float right,
        float bottom,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = BottomCenter;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }

    private static void StretchFull(
        RectTransform rect,
        float left = 0f,
        float right = 0f,
        float bottom = 0f,
        float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}