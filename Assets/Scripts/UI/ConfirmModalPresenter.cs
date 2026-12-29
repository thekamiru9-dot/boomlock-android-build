using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Onay penceresi görsel stili (satın alım zümrüt, yeniden başlatma kehribar, çıkış mercan).
/// </summary>
public enum ConfirmModalStyle
{
    Purchase,
    Restart,
    Leave
}

/// <summary>
/// Vurgu kapsülünün solunda gösterilecek mevcut 3B ikon türü.
/// </summary>
public enum ConfirmCalloutIcon
{
    None,
    BrokenHeart,
    PrismCoin
}

/// <summary>
/// Ortak "Emin misin?" onay penceresine iletilen istek verisi.
/// </summary>
public sealed class ConfirmModalRequest
{
    public string Title = "EMİN MİSİN?";
    public string Message = string.Empty;
    public string Callout = string.Empty;
    public bool IsWarningCallout;
    public ConfirmCalloutIcon CalloutIcon = ConfirmCalloutIcon.None;
    public string CancelLabel = "VAZGEÇ";
    public string ConfirmLabel = "EVET";
    public ConfirmModalStyle Style = ConfirmModalStyle.Restart;
    public Action OnConfirm;
    public Action OnCancel;
}

/// <summary>
/// Tüm oyun içi yeniden başlatma, haritaya/menüye çıkış ve mağaza satın alımlarında kullanılan
/// ortak BoomLock Güneşli Porselen / Saten-Porselen 3B onay penceresi sunucusu.
/// Kendi overrideSorting=true (sortingOrder=500) Canvas'ı ile tüm diğer modalların üstünde görünür.
/// </summary>
public class ConfirmModalPresenter : MonoBehaviour
{
    private const float ReferenceWidth = 940f;
    private const float ReferenceHeight = 860f;
    private const int TopmostSortingOrder = 500;
    private const float OpenDuration = 0.22f;
    private const float CloseDuration = 0.13f;

    // Güneşli Porselen / Saten-Porselen renk paleti
    private static readonly Color ScrimColor = new Color32(16, 37, 65, 158);
    private static readonly Color CardFallbackFill = new Color32(250, 253, 255, 255);
    private static readonly Color SoftShadowColor = new Color(0.05f, 0.12f, 0.22f, 1.00f);

    private static readonly Color TitleNavy = new Color32(25, 43, 72, 255);
    private static readonly Color BodySlate = new Color32(96, 114, 136, 255);

    private static readonly Color WarningPillFill = new Color32(255, 232, 232, 255);
    private static readonly Color WarningPillBorder = new Color32(246, 158, 165, 255);
    private static readonly Color WarningPillInk = new Color32(198, 42, 62, 255);

    private static readonly Color InfoPillFill = new Color32(234, 244, 252, 255);
    private static readonly Color InfoPillBorder = new Color32(192, 218, 240, 255);
    private static readonly Color InfoPillInk = new Color32(25, 43, 72, 255);

    private static readonly Color EmeraldFallback = new Color32(25, 194, 126, 255);
    private static readonly Color BlueFallback = new Color32(76, 146, 236, 255);
    private static readonly Color AmberFallback = new Color32(245, 162, 34, 255);
    private static readonly Color CoralFallback = new Color32(242, 74, 92, 255);

    private static readonly Color CoralTop = new Color32(255, 116, 128, 255);
    private static readonly Color CoralMid = new Color32(248, 74, 92, 255);
    private static readonly Color CoralBottom = new Color32(208, 42, 64, 255);

    // Zero-GC LitMotion statik delegeleri
    private static readonly Action<float, Image> ApplyImageAlphaAction = ApplyImageAlpha;
    private static readonly Action<float, CanvasGroup> ApplyCanvasGroupAlphaAction = ApplyCanvasGroupAlpha;

    private enum ModalState
    {
        Hidden,
        Opening,
        Open,
        Closing
    }

    private Sprite popupCardSprite;
    private Sprite emeraldButtonSprite;
    private Sprite blueButtonSprite;
    private Sprite amberButtonSprite;
    private Sprite coralButtonSprite;
    private Sprite brokenHeartSprite;
    private Sprite prismCoinSprite;
    private TMP_FontAsset sharedFont;

    // Prosedürel yedek sprite'lar (OnDestroy'da serbest bırakılır)
    private Texture2D softShadowTex;
    private Sprite softShadowSprite;
    private Texture2D roundedRectTex;
    private Sprite roundedRectSprite;
    private Texture2D warningPillTex;
    private Sprite warningPillSprite;
    private Texture2D infoPillTex;
    private Sprite infoPillSprite;
    private Texture2D coralDiscTex;
    private Sprite coralDiscSprite;

    // UI hiyerarşisi referansları
    private GameObject modalRoot;
    private Canvas overrideCanvas;
    private Image scrimImage;
    private Button scrimButton;
    private RectTransform fittedRect;
    private RectTransform designContainer;
    private RectTransform animContainer;
    private CanvasGroup cardCanvasGroup;

    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private GameObject calloutPillRoot;
    private RectTransform calloutPillRect;
    private Image calloutPillImage;
    private Image calloutIconImage;
    private TextMeshProUGUI calloutPillText;

    private Button closeButton;
    private Button cancelButton;
    private Image cancelBtnImage;
    private TextMeshProUGUI cancelBtnLabel;

    private Button confirmButton;
    private Image confirmBtnImage;
    private TextMeshProUGUI confirmBtnLabel;

    // Durum yönetimi
    private readonly MotionHandle[] activeMotions = new MotionHandle[8];
    private int activeMotionCount;
    private ModalState modalState = ModalState.Hidden;
    private ConfirmModalRequest activeRequest;
    private int transitionVersion;
    private bool isBuilt;
    private float lastDesignScale = -1f;

    public bool IsOpen => modalState != ModalState.Hidden && modalRoot != null && modalRoot.activeSelf;

    private void OnDisable()
    {
        CancelAllMotions();
        DismissImmediate(invokeCancel: true);
    }

    private void OnDestroy()
    {
        CancelAllMotions();
        DismissImmediate(invokeCancel: true);
        RemoveListeners();
        DestroyProceduralAssets();
    }

    private void Update()
    {
        if (modalRoot == null || !modalRoot.activeInHierarchy)
        {
            return;
        }

        UpdateDesignScale();
    }

    /// <summary>
    /// Sunucunun 3B pofuduk sprite ve font referanslarını yapılandırır.
    /// </summary>
    public void Configure(
        Sprite popupCard,
        Sprite emeraldBtn,
        Sprite blueBtn,
        Sprite amberBtn,
        Sprite coralBtn,
        Sprite brokenHeartIcon,
        Sprite prismCoinIcon,
        TMP_FontAsset font)
    {
        popupCardSprite = popupCard;
        emeraldButtonSprite = emeraldBtn;
        blueButtonSprite = blueBtn;
        amberButtonSprite = amberBtn;
        coralButtonSprite = coralBtn;
        brokenHeartSprite = brokenHeartIcon;
        prismCoinSprite = prismCoinIcon;
        sharedFont = font != null ? font : TMP_Settings.defaultFontAsset;
    }

    /// <summary>
    /// Onay penceresini açar. Halihazırda açık veya geçişteyse yeni isteği reddedip false döner.
    /// </summary>
    public bool TryShow(Transform canvasRoot, ConfirmModalRequest request)
    {
        if (canvasRoot == null || request == null)
        {
            return false;
        }

        if (modalState != ModalState.Hidden)
        {
            return false;
        }

        if (!isBuilt || modalRoot == null)
        {
            BuildProceduralAssets();
            BuildModal(canvasRoot);
            isBuilt = true;
        }
        else if (modalRoot.transform.parent != canvasRoot)
        {
            modalRoot.transform.SetParent(canvasRoot, false);
            StretchFull(modalRoot.GetComponent<RectTransform>());
            lastDesignScale = -1f;
        }

        activeRequest = request;
        ApplyRequestContent(request);

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        if (overrideCanvas != null)
        {
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = TopmostSortingOrder;
        }

        Canvas.ForceUpdateCanvases();
        UpdateDesignScale();

        PlayOpenAnimation();

        if (EventSystem.current != null && confirmButton != null)
        {
            EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
        }

        return true;
    }

    /// <summary>
    /// Pencereyi animasyonsuz anında kapatır.
    /// </summary>
    public void DismissImmediate(bool invokeCancel = false)
    {
        ConfirmModalRequest pending = activeRequest;
        activeRequest = null;
        transitionVersion++;
        CancelAllMotions();
        modalState = ModalState.Hidden;

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.alpha = 0f;
            cardCanvasGroup.interactable = false;
            cardCanvasGroup.blocksRaycasts = false;
        }

        if (modalRoot != null && modalRoot.activeSelf)
        {
            modalRoot.SetActive(false);
        }

        if (invokeCancel && pending != null)
        {
            pending.OnCancel?.Invoke();
        }
    }

    private void ApplyRequestContent(ConfirmModalRequest req)
    {
        if (titleText != null)
        {
            titleText.text = string.IsNullOrEmpty(req.Title) ? "EMİN MİSİN?" : req.Title;
        }

        bool hasCallout = !string.IsNullOrEmpty(req.Callout);

        if (bodyText != null)
        {
            bodyText.text = req.Message ?? string.Empty;
            // Uyarı/fiyat kapsülü yoksa açıklama metnini dikey ortala
            float bodyCenterY = hasCallout ? 286f : 356f;
            float bodyHeight = hasCallout ? 168f : 240f;
            PlaceTopCenter(bodyText.rectTransform, 0f, bodyCenterY, 812f, bodyHeight);
        }

        if (calloutPillRoot != null)
        {
            calloutPillRoot.SetActive(hasCallout);
            if (hasCallout)
            {
                if (calloutPillImage != null)
                {
                    calloutPillImage.sprite = req.IsWarningCallout ? warningPillSprite : infoPillSprite;
                    calloutPillImage.type = Image.Type.Sliced;
                    calloutPillImage.color = Color.white;
                }

                Sprite iconSprite = ResolveCalloutIcon(req.CalloutIcon);
                bool showIcon = iconSprite != null;
                if (calloutIconImage != null)
                {
                    calloutIconImage.gameObject.SetActive(showIcon);
                    if (showIcon)
                    {
                        calloutIconImage.sprite = iconSprite;
                        calloutIconImage.color = Color.white;
                    }
                }

                if (calloutPillText != null)
                {
                    calloutPillText.text = req.Callout;
                    calloutPillText.color = req.IsWarningCallout ? WarningPillInk : InfoPillInk;
                    float maxTextW = showIcon ? 560f : 670f;
                    Vector2 pref = calloutPillText.GetPreferredValues(req.Callout);
                    float targetW = Mathf.Clamp(pref.x + 14f, 96f, maxTextW);
                    calloutPillText.rectTransform.sizeDelta = new Vector2(targetW, 86f);
                }

                if (calloutPillRect != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(calloutPillRect);
                }
            }
        }

        if (cancelBtnLabel != null)
        {
            cancelBtnLabel.text = string.IsNullOrEmpty(req.CancelLabel) ? "VAZGEÇ" : req.CancelLabel;
        }

        if (confirmBtnLabel != null)
        {
            confirmBtnLabel.text = string.IsNullOrEmpty(req.ConfirmLabel) ? "EVET" : req.ConfirmLabel;
        }

        ApplyButtonVisual(cancelBtnImage, blueButtonSprite, BlueFallback);

        switch (req.Style)
        {
            case ConfirmModalStyle.Purchase:
                ApplyButtonVisual(confirmBtnImage, emeraldButtonSprite, EmeraldFallback);
                break;
            case ConfirmModalStyle.Leave:
                ApplyButtonVisual(confirmBtnImage, coralButtonSprite, CoralFallback);
                break;
            default:
                ApplyButtonVisual(confirmBtnImage, amberButtonSprite, AmberFallback);
                break;
        }
    }

    private Sprite ResolveCalloutIcon(ConfirmCalloutIcon iconType)
    {
        switch (iconType)
        {
            case ConfirmCalloutIcon.BrokenHeart:
                return brokenHeartSprite;
            case ConfirmCalloutIcon.PrismCoin:
                return prismCoinSprite;
            default:
                return null;
        }
    }

    private void ApplyButtonVisual(Image target, Sprite puffySprite, Color fallbackColor)
    {
        if (target == null)
        {
            return;
        }

        if (puffySprite != null)
        {
            target.sprite = puffySprite;
            target.type = puffySprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            target.pixelsPerUnitMultiplier = 1.62f;
            target.color = Color.white;
        }
        else
        {
            target.sprite = roundedRectSprite;
            target.type = Image.Type.Sliced;
            target.pixelsPerUnitMultiplier = 1.0f;
            target.color = fallbackColor;
        }
    }

    private void BuildModal(Transform canvasRoot)
    {
        modalRoot = new GameObject("ConfirmModalRoot", typeof(RectTransform));
        modalRoot.transform.SetParent(canvasRoot, false);
        RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
        StretchFull(rootRt);

        // En üst katman garantisi (PausePanel, ShopModal, OutOfLivesModal, LevelStartModal üstünde)
        overrideCanvas = modalRoot.AddComponent<Canvas>();
        overrideCanvas.overrideSorting = true;
        overrideCanvas.sortingOrder = TopmostSortingOrder;
        modalRoot.AddComponent<GraphicRaycaster>();

        // 1. Arka karartma perdesi
        RectTransform scrimRt = CreateRect("Scrim", modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        scrimImage = scrimRt.gameObject.AddComponent<Image>();
        scrimImage.color = ScrimColor;
        scrimImage.raycastTarget = true;

        scrimButton = scrimRt.gameObject.AddComponent<Button>();
        scrimButton.targetGraphic = scrimImage;
        scrimButton.transition = Selectable.Transition.None;
        scrimButton.navigation = NoNavigation();
        scrimButton.onClick.AddListener(OnCancelClicked);

        // 2. Safe Area + Responsive ortalama kutusu (940x860)
        RectTransform safeArea = CreateRect("SafeAreaRoot", modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();

        fittedRect = CreateRect("FittedRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ResponsivePanelFitter fitter = fittedRect.gameObject.AddComponent<ResponsivePanelFitter>();
        fitter.ConfigureCenteredBox(0.92f, 0.72f, ReferenceWidth, ReferenceHeight, ReferenceWidth / ReferenceHeight);

        designContainer = CreateRect("DesignContainer", fittedRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ReferenceWidth, ReferenceHeight));

        animContainer = CreateRect("AnimatedCard", designContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        cardCanvasGroup = animContainer.gameObject.AddComponent<CanvasGroup>();

        // Kart gölgesi
        RectTransform shadowRt = CreateRect("CardShadow", animContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(ReferenceWidth + 72f, ReferenceHeight + 64f));
        Image shadowImg = shadowRt.gameObject.AddComponent<Image>();
        shadowImg.sprite = softShadowSprite;
        shadowImg.color = new Color(SoftShadowColor.r, SoftShadowColor.g, SoftShadowColor.b, 0.34f);
        shadowImg.raycastTarget = false;

        // Porselen kart gövdesi (boşluğa tıklayınca scrim tetiklenmesin)
        RectTransform cardBody = CreateRect("CardBody", animContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image cardBg = cardBody.gameObject.AddComponent<Image>();
        if (popupCardSprite != null)
        {
            cardBg.sprite = popupCardSprite;
            cardBg.type = popupCardSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            cardBg.pixelsPerUnitMultiplier = 1.0f;
            cardBg.color = Color.white;
        }
        else
        {
            cardBg.sprite = roundedRectSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.pixelsPerUnitMultiplier = 1.0f;
            cardBg.color = CardFallbackFill;
        }
        cardBg.raycastTarget = true;

        // 1. Başlık + Sağ Üst 3B Mercan X Kapatma Butonu
        titleText = CreateText("Title", cardBody, "EMİN MİSİN?", 76f, TitleNavy, TextAlignmentOptions.Center, FontStyles.Bold, 48f, 76f, false);
        PlaceTopCenter(titleText.rectTransform, 0f, 128f, 660f, 108f);

        BuildCloseButton(cardBody);

        // 2. Açıklama Metni
        bodyText = CreateText("Body", cardBody, string.Empty, 46f, BodySlate, TextAlignmentOptions.Center, FontStyles.Bold, 32f, 46f, true);
        bodyText.lineSpacing = 10f;
        PlaceTopCenter(bodyText.rectTransform, 0f, 286f, 812f, 168f);

        // 3. Uyarı / Fiyat Vurgu Kapsülü (ortalanmış 3B ikon + metin)
        RectTransform pillRt = CreateTopCenterRect("CalloutPill", cardBody, 0f, 474f, 748f, 116f);
        calloutPillRoot = pillRt.gameObject;
        calloutPillRect = pillRt;
        calloutPillImage = pillRt.gameObject.AddComponent<Image>();
        calloutPillImage.sprite = warningPillSprite;
        calloutPillImage.type = Image.Type.Sliced;
        calloutPillImage.raycastTarget = false;

        HorizontalLayoutGroup pillLayout = pillRt.gameObject.AddComponent<HorizontalLayoutGroup>();
        pillLayout.childAlignment = TextAnchor.MiddleCenter;
        pillLayout.spacing = 20f;
        pillLayout.padding = new RectOffset(32, 32, 8, 8);
        pillLayout.childControlWidth = false;
        pillLayout.childControlHeight = false;
        pillLayout.childForceExpandWidth = false;
        pillLayout.childForceExpandHeight = false;

        RectTransform iconRt = CreateRect("CalloutIcon", pillRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f));
        calloutIconImage = iconRt.gameObject.AddComponent<Image>();
        calloutIconImage.preserveAspect = true;
        calloutIconImage.raycastTarget = false;
        calloutIconImage.gameObject.SetActive(false);

        calloutPillText = CreateText("CalloutLabel", pillRt, string.Empty, 44f, WarningPillInk, TextAlignmentOptions.Center, FontStyles.Bold, 32f, 46f, false);
        calloutPillText.rectTransform.sizeDelta = new Vector2(520f, 86f);

        // 4. Alt Yan Yana Pofuduk 3B Butonlar: VAZGEÇ (Sol) & ONAY (Sağ)
        cancelButton = CreateActionButton(cardBody, "CancelButton", "VAZGEÇ", -208f, 696f, 390f, 162f, out cancelBtnImage, out cancelBtnLabel);
        cancelButton.onClick.AddListener(OnCancelClicked);

        confirmButton = CreateActionButton(cardBody, "ConfirmButton", "EVET", 208f, 696f, 390f, 162f, out confirmBtnImage, out confirmBtnLabel);
        confirmButton.onClick.AddListener(OnConfirmClicked);

        modalRoot.SetActive(false);
    }

    private void BuildCloseButton(Transform parent)
    {
        RectTransform hitRt = CreateTopCenterRect("CloseButton", parent, 392f, 88f, 118f, 118f);
        Image hitGraphic = hitRt.gameObject.AddComponent<Image>();
        hitGraphic.color = new Color(1f, 1f, 1f, 0f);
        hitGraphic.raycastTarget = true;

        RectTransform discShadowRt = CreateRect("CloseShadow", hitRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(106f, 106f));
        Image discShadowImg = discShadowRt.gameObject.AddComponent<Image>();
        discShadowImg.sprite = softShadowSprite;
        discShadowImg.color = new Color(0.55f, 0.12f, 0.20f, 0.26f);
        discShadowImg.raycastTarget = false;

        RectTransform discRt = CreateRect("CloseDisc", hitRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
        Image discImg = discRt.gameObject.AddComponent<Image>();
        discImg.sprite = coralDiscSprite;
        discImg.color = Color.white;
        discImg.raycastTarget = false;

        TextMeshProUGUI xGlyph = CreateText("CloseGlyph", discRt, "X", 52f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 38f, 54f, false);
        StretchFull(xGlyph.rectTransform);
        xGlyph.rectTransform.offsetMin = new Vector2(0f, 4f);
        xGlyph.rectTransform.offsetMax = Vector2.zero;
        BlockBlastButtonLabelStyle.ApplyCrispShadow(xGlyph);

        closeButton = hitRt.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = hitGraphic;
        closeButton.transition = Selectable.Transition.None;
        closeButton.navigation = NoNavigation();
        closeButton.onClick.AddListener(OnCancelClicked);
        hitRt.gameObject.AddComponent<ButtonPressBounce>();
    }

    private Button CreateActionButton(
        Transform parent,
        string name,
        string label,
        float x,
        float centerY,
        float width,
        float height,
        out Image bgImage,
        out TextMeshProUGUI labelText)
    {
        RectTransform rt = CreateTopCenterRect(name, parent, x, centerY, width, height);
        bgImage = rt.gameObject.AddComponent<Image>();
        bgImage.raycastTarget = true;

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bgImage;
        btn.transition = Selectable.Transition.None;
        btn.navigation = NoNavigation();
        rt.gameObject.AddComponent<ButtonPressBounce>();

        labelText = CreateText("Label", rt, label, 52f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, 34f, 54f, false);
        StretchFull(labelText.rectTransform);
        labelText.rectTransform.offsetMin = new Vector2(16f, 10f);
        labelText.rectTransform.offsetMax = new Vector2(-16f, -4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(labelText);

        return btn;
    }

    private void OnCancelClicked()
    {
        if (modalState == ModalState.Closing || modalState == ModalState.Hidden)
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }

        ConfirmModalRequest req = activeRequest;
        activeRequest = null;

        PlayCloseAnimation(() =>
        {
            req?.OnCancel?.Invoke();
        });
    }

    private void OnConfirmClicked()
    {
        if (modalState == ModalState.Closing || modalState == ModalState.Hidden)
        {
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }

        ConfirmModalRequest req = activeRequest;
        DismissImmediate(invokeCancel: false);
        req?.OnConfirm?.Invoke();
    }

    private void PlayOpenAnimation()
    {
        transitionVersion++;
        int version = transitionVersion;
        CancelAllMotions();

        modalState = ModalState.Opening;

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.alpha = 0f;
            cardCanvasGroup.interactable = true;
            cardCanvasGroup.blocksRaycasts = true;
        }

        if (scrimImage != null)
        {
            Color c = ScrimColor;
            c.a = 0f;
            scrimImage.color = c;
            TrackMotion(LMotion.Create(0f, ScrimColor.a, 0.14f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(scrimImage, ApplyImageAlphaAction));
        }

        if (cardCanvasGroup != null)
        {
            TrackMotion(LMotion.Create(0f, 1f, 0.14f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(cardCanvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (animContainer != null)
        {
            animContainer.localScale = new Vector3(0.88f, 0.88f, 1f);
            animContainer.anchoredPosition = new Vector2(0f, -18f);

            TrackMotion(LMotion.Create(new Vector3(0.88f, 0.88f, 1f), Vector3.one, OpenDuration)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (transitionVersion == version)
                    {
                        modalState = ModalState.Open;
                    }
                })
                .BindToLocalScale(animContainer));

            TrackMotion(LMotion.Create(new Vector2(0f, -18f), Vector2.zero, OpenDuration)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPosition(animContainer));
        }
        else
        {
            modalState = ModalState.Open;
        }
    }

    private void PlayCloseAnimation(Action onClosed)
    {
        transitionVersion++;
        int version = transitionVersion;
        CancelAllMotions();

        modalState = ModalState.Closing;

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.interactable = false;
            cardCanvasGroup.blocksRaycasts = true;
        }

        if (scrimImage != null)
        {
            TrackMotion(LMotion.Create(scrimImage.color.a, 0f, CloseDuration)
                .WithEase(Ease.InQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(scrimImage, ApplyImageAlphaAction));
        }

        if (cardCanvasGroup != null)
        {
            TrackMotion(LMotion.Create(cardCanvasGroup.alpha, 0f, CloseDuration)
                .WithEase(Ease.InQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(cardCanvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (animContainer != null)
        {
            TrackMotion(LMotion.Create(animContainer.localScale, new Vector3(0.93f, 0.93f, 1f), CloseDuration)
                .WithEase(Ease.InQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() =>
                {
                    if (transitionVersion == version)
                    {
                        modalState = ModalState.Hidden;
                        if (modalRoot != null)
                        {
                            modalRoot.SetActive(false);
                        }
                        onClosed?.Invoke();
                    }
                })
                .BindToLocalScale(animContainer));
        }
        else
        {
            modalState = ModalState.Hidden;
            modalRoot.SetActive(false);
            onClosed?.Invoke();
        }
    }

    private void UpdateDesignScale()
    {
        if (fittedRect == null || designContainer == null)
        {
            return;
        }

        float w = fittedRect.rect.width;
        float h = fittedRect.rect.height;
        if (w <= 1f || h <= 1f)
        {
            return;
        }

        float scale = Mathf.Min(w / ReferenceWidth, h / ReferenceHeight);
        if (Mathf.Abs(scale - lastDesignScale) > 0.0005f)
        {
            lastDesignScale = scale;
            designContainer.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private void TrackMotion(MotionHandle handle)
    {
        if (activeMotionCount < activeMotions.Length)
        {
            activeMotions[activeMotionCount++] = handle;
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
        }
        activeMotionCount = 0;
    }

    private void RemoveListeners()
    {
        if (scrimButton != null) scrimButton.onClick.RemoveListener(OnCancelClicked);
        if (closeButton != null) closeButton.onClick.RemoveListener(OnCancelClicked);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(OnCancelClicked);
        if (confirmButton != null) confirmButton.onClick.RemoveListener(OnConfirmClicked);
    }

    // --- Prosedürel Görsel Üreticiler ---

    private void BuildProceduralAssets()
    {
        if (softShadowSprite == null)
        {
            softShadowTex = CreateRadialSoftShadowTexture(128);
            softShadowSprite = Sprite.Create(softShadowTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f);
        }

        if (roundedRectSprite == null)
        {
            roundedRectTex = CreateRoundedRectTexture(128, 36, CardFallbackFill, new Color32(204, 222, 240, 255), 3f);
            roundedRectSprite = Sprite.Create(roundedRectTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(40f, 40f, 40f, 40f));
        }

        if (warningPillSprite == null)
        {
            warningPillTex = CreateRoundedRectTexture(128, 42, WarningPillFill, WarningPillBorder, 2.5f);
            warningPillSprite = Sprite.Create(warningPillTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(46f, 46f, 46f, 46f));
        }

        if (infoPillSprite == null)
        {
            infoPillTex = CreateRoundedRectTexture(128, 42, InfoPillFill, InfoPillBorder, 2.5f);
            infoPillSprite = Sprite.Create(infoPillTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(46f, 46f, 46f, 46f));
        }

        if (coralDiscSprite == null)
        {
            coralDiscTex = CreateGlossyCoralDiscTexture(128);
            coralDiscSprite = Sprite.Create(coralDiscTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    private void DestroyProceduralAssets()
    {
        DestroyAsset(ref softShadowSprite, ref softShadowTex);
        DestroyAsset(ref roundedRectSprite, ref roundedRectTex);
        DestroyAsset(ref warningPillSprite, ref warningPillTex);
        DestroyAsset(ref infoPillSprite, ref infoPillTex);
        DestroyAsset(ref coralDiscSprite, ref coralDiscTex);
    }

    private static void DestroyAsset(ref Sprite sprite, ref Texture2D tex)
    {
        if (sprite != null)
        {
            Destroy(sprite);
            sprite = null;
        }
        if (tex != null)
        {
            Destroy(tex);
            tex = null;
        }
    }

    private static Texture2D CreateGlossyCoralDiscTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[size * size];
        float invHalf = 2f / size;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) * invHalf - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) * invHalf - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = 1f - SmoothStep(0.94f, 0.985f, r);
                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float vGrad = Mathf.Clamp01((ny + 1f) * 0.5f);
                Color body = vGrad > 0.5f
                    ? Color.Lerp(CoralMid, CoralTop, (vGrad - 0.5f) * 2f)
                    : Color.Lerp(CoralBottom, CoralMid, vGrad * 2f);

                float specDist = Mathf.Sqrt(nx * nx * 0.72f + Mathf.Pow((ny - 0.42f) * 1.45f, 2f));
                float spec = (1f - SmoothStep(0.18f, 0.62f, specDist)) * 0.34f;
                body = Color.Lerp(body, Color.white, spec);

                float rimShade = SmoothStep(0.76f, 0.95f, r) * Mathf.Clamp01(-ny) * 0.25f;
                body = Color.Lerp(body, CoralBottom, rimShade);

                body.a = alpha;
                pixels[y * size + x] = (Color32)body;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D CreateRoundedRectTexture(int size, float radius, Color fill, Color border, float borderThickness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        float innerHalf = half - radius - 1f;

        for (int y = 0; y < size; y++)
        {
            float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                float qx = Mathf.Max(px, 0f);
                float qy = Mathf.Max(py, 0f);
                float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                float alpha = 1f - SmoothStep(-0.75f, 0.75f, dist);
                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float borderFactor = SmoothStep(-borderThickness - 0.75f, -borderThickness + 0.75f, dist);
                Color c = Color.Lerp(fill, border, borderFactor);
                c.a = alpha;
                pixels[y * size + x] = (Color32)c;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D CreateRadialSoftShadowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[size * size];
        float invHalf = 2f / size;

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) * invHalf - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) * invHalf - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - SmoothStep(0.18f, 1.0f, r));
                a *= a;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.InverseLerp(edge0, edge1, x);
        return t * t * (3f - 2f * t);
    }

    // --- UI Yardımcıları ---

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
        bool wrap)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (sharedFont != null)
        {
            tmp.font = sharedFont;
        }
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minAutoSize;
        tmp.fontSizeMax = maxAutoSize;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static RectTransform CreateRect(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return rt;
    }

    private static RectTransform CreateTopCenterRect(string name, Transform parent, float x, float centerYFromTop, float width, float height)
    {
        return CreateRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -centerYFromTop), new Vector2(width, height));
    }

    private static void PlaceTopCenter(RectTransform rt, float x, float centerYFromTop, float width, float height)
    {
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -centerYFromTop);
        rt.sizeDelta = new Vector2(width, height);
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Navigation NoNavigation()
    {
        return new Navigation { mode = Navigation.Mode.None };
    }

    private static void ApplyImageAlpha(float alpha, Image target)
    {
        if (target == null) return;
        Color c = target.color;
        c.a = alpha;
        target.color = c;
    }

    private static void ApplyCanvasGroupAlpha(float alpha, CanvasGroup target)
    {
        if (target == null) return;
        target.alpha = alpha;
    }
}
