using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Haritadan herhangi bir açık seviye düğümüne veya alt "OYNA · X" butonuna basıldığında açılan,
/// BoomLock'un Güneşli Porselen / Saten-Porselen 3B görsel diliyle bütünleşik
/// Seviye Başlangıç Onay Pop-up (Pre-Level Confirmation Modal) sunucusu.
/// </summary>
public class LevelStartModalPresenter : MonoBehaviour
{
    private const float ReferenceWidth = 900f;
    private const float ReferenceHeight = 1200f;
    private const float OpenDuration = 0.26f;
    private const float CloseDuration = 0.14f;

    // Güneşli Porselen / Saten-Porselen renk paleti
    private static readonly Color ScrimColor = new Color32(16, 37, 65, 148);
    private static readonly Color CardFallbackFill = new Color32(250, 253, 255, 255);
    private static readonly Color SoftShadowColor = new Color(0.05f, 0.12f, 0.22f, 1.00f);

    private static readonly Color TitleNavy = new Color32(25, 43, 72, 255);
    private static readonly Color SubtitleSlate = new Color32(96, 114, 136, 255);
    private static readonly Color DividerIce = new Color32(217, 232, 243, 215);

    private static readonly Color CapsuleFill = new Color32(237, 245, 251, 255);
    private static readonly Color CapsuleBorder = new Color32(210, 228, 243, 255);

    private static readonly Color EmeraldFallback = new Color32(25, 194, 126, 255);
    private static readonly Color StarEmptyTint = new Color(0.78f, 0.84f, 0.91f, 0.85f);

    // Prosedürel boş güçlendirici yuvası (recessed ceramic socket) renkleri
    private static readonly Color SocketOuterRim = new Color32(205, 223, 237, 255);
    private static readonly Color SocketWellCenter = new Color32(237, 245, 251, 255);
    private static readonly Color SocketUpperShadow = new Color32(194, 215, 233, 255);
    private static readonly Color SocketLowerLight = new Color32(249, 252, 255, 255);

    // Prosedürel 3B mercan kapatma butonu renkleri
    private static readonly Color CoralTop = new Color32(255, 116, 128, 255);
    private static readonly Color CoralMid = new Color32(248, 74, 92, 255);
    private static readonly Color CoralBottom = new Color32(208, 42, 64, 255);

    private static readonly float[] StarTiltsZ = { 10f, 0f, -10f };
    private static readonly float[] StarOffsetsX = { -124f, 0f, 124f };
    private static readonly float[] StarCentersY = { 244f, 232f, 244f };
    private static readonly float[] StarSizes = { 104f, 116f, 104f };
    private static readonly float[] SocketOffsetsX = { -236f, 0f, 236f };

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
    private Sprite starFilledSprite;
    private Sprite starEmptySprite;
    private Sprite crystalIconSprite;
    private TMP_FontAsset sharedFont;
    private Action<int> onConfirmPlay;

    // Prosedürel sprite'lar (OnDestroy'da serbest bırakılır)
    private Texture2D softShadowTex;
    private Sprite softShadowSprite;
    private Texture2D roundedRectTex;
    private Sprite roundedRectSprite;
    private Texture2D capsuleTex;
    private Sprite capsuleSprite;
    private Texture2D socketTex;
    private Sprite socketSprite;
    private Texture2D coralDiscTex;
    private Sprite coralDiscSprite;

    // UI hiyerarşisi referansları
    private GameObject modalRoot;
    private Image scrimImage;
    private Button scrimButton;
    private RectTransform fittedRect;
    private RectTransform designContainer;
    private RectTransform animContainer;
    private CanvasGroup cardCanvasGroup;

    private TextMeshProUGUI titleText;
    private readonly Image[] starImages = new Image[3];
    private Image crystalIconImage;
    private TextMeshProUGUI goalTitleText;
    private TextMeshProUGUI goalFactsText;
    private Button closeButton;
    private Button playButton;

    // Durum ve animasyon yönetimi
    private readonly MotionHandle[] activeMotions = new MotionHandle[8];
    private int activeMotionCount;
    private ModalState modalState = ModalState.Hidden;
    private int selectedLevel = 1;
    private int transitionVersion;
    private bool isBuilt;
    private float lastDesignScale = -1f;

    public bool IsVisible => modalState != ModalState.Hidden && modalRoot != null && modalRoot.activeSelf;

    private void OnDisable()
    {
        CancelAllMotions();
    }

    private void OnDestroy()
    {
        CancelAllMotions();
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
    /// Sunucunun görsel varlıklarını ve onay geri çağrısını yapılandırır.
    /// </summary>
    public void Configure(
        Sprite popupCard,
        Sprite emeraldBtn,
        Sprite starFilled,
        Sprite starEmpty,
        Sprite crystalIcon,
        TMP_FontAsset font,
        Action<int> confirmPlayCallback)
    {
        popupCardSprite = popupCard;
        emeraldButtonSprite = emeraldBtn;
        starFilledSprite = starFilled;
        starEmptySprite = starEmpty;
        crystalIconSprite = crystalIcon;
        sharedFont = font != null ? font : TMP_Settings.defaultFontAsset;
        onConfirmPlay = confirmPlayCallback;

        if (isBuilt && crystalIconImage != null && crystalIconSprite != null)
        {
            crystalIconImage.sprite = crystalIconSprite;
            crystalIconImage.enabled = true;
        }
    }

    /// <summary>
    /// Belirtilen seviye için başlangıç onay penceresini açar.
    /// </summary>
    public void Show(Transform canvasRoot, int level)
    {
        if (canvasRoot == null)
        {
            return;
        }

        if (modalState == ModalState.Opening || modalState == ModalState.Closing)
        {
            return;
        }

        selectedLevel = Mathf.Clamp(level, 1, LevelProgressionData.TotalLevels);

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

        RefreshContent(selectedLevel);

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        Canvas.ForceUpdateCanvases();
        UpdateDesignScale();

        PlayOpenAnimation();

        if (EventSystem.current != null && playButton != null)
        {
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }
    }

    /// <summary>
    /// Pencereyi kapatır (immediate = true ise animasyonsuz anında gizler).
    /// </summary>
    public void Hide(bool immediate = false)
    {
        if (!isBuilt || modalRoot == null)
        {
            modalState = ModalState.Hidden;
            return;
        }

        transitionVersion++;
        CancelAllMotions();

        if (immediate || !modalRoot.activeInHierarchy)
        {
            modalState = ModalState.Hidden;
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = 0f;
                cardCanvasGroup.interactable = false;
                cardCanvasGroup.blocksRaycasts = false;
            }
            modalRoot.SetActive(false);
            return;
        }

        if (modalState == ModalState.Closing || modalState == ModalState.Hidden)
        {
            return;
        }

        PlayCloseAnimation();
    }

    private void RefreshContent(int level)
    {
        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
        int earnedStars = Mathf.Clamp(LevelProgressionData.GetStars(level), 0, 3);
        int totalCrystals = Mathf.Max(1, cfg.dataCount);
        int seconds = Mathf.Max(1, Mathf.RoundToInt(cfg.timeSeconds));

        if (titleText != null)
        {
            titleText.text = $"SEVİYE {level}";
        }

        for (int i = 0; i < 3; i++)
        {
            Image starImg = starImages[i];
            if (starImg == null)
            {
                continue;
            }

            bool isFilled = i < earnedStars;
            Sprite chosen = isFilled ? starFilledSprite : (starEmptySprite != null ? starEmptySprite : starFilledSprite);
            if (chosen != null)
            {
                starImg.sprite = chosen;
                starImg.enabled = true;
                starImg.color = isFilled ? Color.white : (starEmptySprite != null ? Color.white : StarEmptyTint);
            }
            else
            {
                starImg.enabled = false;
            }
        }

        if (crystalIconImage != null)
        {
            crystalIconImage.sprite = crystalIconSprite;
            crystalIconImage.enabled = crystalIconSprite != null;
        }

        if (goalTitleText != null)
        {
            goalTitleText.text = "Tüm kristalleri temizle!";
        }

        if (goalFactsText != null)
        {
            goalFactsText.text = $"{totalCrystals} Kristal  ·  {cfg.gridSize}×{cfg.gridSize}  ·  {seconds} sn";
        }
    }

    private void BuildModal(Transform canvasRoot)
    {
        modalRoot = new GameObject("LevelStartModalRoot", typeof(RectTransform));
        modalRoot.transform.SetParent(canvasRoot, false);
        RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
        StretchFull(rootRt);

        // 1. Arka karartma perdesi (tıklanınca pencereyi kapatır)
        RectTransform scrimRt = CreateRect("Scrim", modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        scrimImage = scrimRt.gameObject.AddComponent<Image>();
        scrimImage.color = ScrimColor;
        scrimImage.raycastTarget = true;

        scrimButton = scrimRt.gameObject.AddComponent<Button>();
        scrimButton.targetGraphic = scrimImage;
        scrimButton.transition = Selectable.Transition.None;
        scrimButton.navigation = NoNavigation();
        scrimButton.onClick.AddListener(OnDismissClicked);

        // 2. Safe Area kapsayıcısı
        RectTransform safeArea = CreateRect("SafeAreaRoot", modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();

        // 3. Responsive ortalama kutusu (900x1200 referans oran, 1080x1920 & 1080x2340 uyumlu)
        fittedRect = CreateRect("FittedRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        ResponsivePanelFitter fitter = fittedRect.gameObject.AddComponent<ResponsivePanelFitter>();
        fitter.ConfigureCenteredBox(0.90f, 0.84f, ReferenceWidth, ReferenceHeight, ReferenceWidth / ReferenceHeight);

        // 4. Sabit 900x1200 tasarım kapsayıcısı (uniform scale ile tüm ekranlara temiz oturur)
        designContainer = CreateRect("DesignContainer", fittedRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ReferenceWidth, ReferenceHeight));

        // 5. Animasyon kapsayıcısı (LitMotion ölçek/opaklık hedefi)
        animContainer = CreateRect("AnimatedCard", designContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        cardCanvasGroup = animContainer.gameObject.AddComponent<CanvasGroup>();

        // Kart yumuşak alt gölgesi
        RectTransform shadowRt = CreateRect("CardShadow", animContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(ReferenceWidth + 76f, ReferenceHeight + 68f));
        Image shadowImg = shadowRt.gameObject.AddComponent<Image>();
        shadowImg.sprite = softShadowSprite;
        shadowImg.color = new Color(SoftShadowColor.r, SoftShadowColor.g, SoftShadowColor.b, 0.30f);
        shadowImg.raycastTarget = false;

        // Kart porselen gövdesi (raycastTarget = true: kart boşluğuna dokununca scrim tetiklenmez)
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

        // --- BÖLÜM 1: ÜST BAŞLIK + 3 YILDIZ + SAĞ ÜST X BUTONU ---
        titleText = CreateText(
            "LevelTitle",
            cardBody,
            "SEVİYE 1",
            82f,
            TitleNavy,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            54f,
            82f);
        PlaceTopCenter(titleText.rectTransform, 0f, 122f, 600f, 112f);

        BuildCloseButton(cardBody);
        BuildStarsRow(cardBody);

        // --- BÖLÜM 2: HEDEF ALANI (MERCAN KRİSTAL + HEDEF YAZISI + DİNAMİK BİLGİ) ---
        BuildGoalCapsule(cardBody);

        // --- BÖLÜM 3: İNCE AYIRICI + GÜÇLENDİRİCİLER BAŞLIĞI + 3 BOŞ YUVARLAK YUVA ---
        RectTransform dividerRt = CreateTopCenterRect("Divider", cardBody, 0f, 586f, 740f, 3f);
        Image dividerImg = dividerRt.gameObject.AddComponent<Image>();
        dividerImg.color = DividerIce;
        dividerImg.raycastTarget = false;

        TextMeshProUGUI boosterHeading = CreateText(
            "BoosterHeading",
            cardBody,
            "GÜÇLENDİRİCİLER",
            36f,
            SubtitleSlate,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            26f,
            36f);
        boosterHeading.characterSpacing = 3f;
        PlaceTopCenter(boosterHeading.rectTransform, 0f, 646f, 760f, 64f);

        BuildEmptyBoosterSockets(cardBody);

        // --- BÖLÜM 4: ANA ZÜMRÜT 3B OYNA BUTONU ---
        BuildPlayButton(cardBody);

        modalRoot.SetActive(false);
    }

    private void BuildCloseButton(Transform parent)
    {
        // Geniş dokunma alanı (112x112 >= 48dp)
        RectTransform hitRt = CreateTopCenterRect("CloseButton", parent, 370f, 88f, 112f, 112f);
        Image hitGraphic = hitRt.gameObject.AddComponent<Image>();
        hitGraphic.color = new Color(1f, 1f, 1f, 0f);
        hitGraphic.raycastTarget = true;

        // Görsel 3B mercan yuvarlak disk (92x92)
        RectTransform discShadowRt = CreateRect("CloseShadow", hitRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(102f, 102f));
        Image discShadowImg = discShadowRt.gameObject.AddComponent<Image>();
        discShadowImg.sprite = softShadowSprite;
        discShadowImg.color = new Color(0.55f, 0.12f, 0.20f, 0.26f);
        discShadowImg.raycastTarget = false;

        RectTransform discRt = CreateRect("CloseDisc", hitRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
        Image discImg = discRt.gameObject.AddComponent<Image>();
        discImg.sprite = coralDiscSprite;
        discImg.color = Color.white;
        discImg.raycastTarget = false;

        TextMeshProUGUI xGlyph = CreateText(
            "CloseGlyph",
            discRt,
            "X",
            52f,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            38f,
            54f);
        StretchFull(xGlyph.rectTransform);
        xGlyph.rectTransform.offsetMin = new Vector2(0f, 4f);
        xGlyph.rectTransform.offsetMax = Vector2.zero;
        BlockBlastButtonLabelStyle.ApplyCrispShadow(xGlyph);

        closeButton = hitRt.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = hitGraphic;
        closeButton.transition = Selectable.Transition.None;
        closeButton.navigation = NoNavigation();
        closeButton.onClick.AddListener(OnDismissClicked);
        hitRt.gameObject.AddComponent<ButtonPressBounce>();
    }

    private void BuildStarsRow(Transform parent)
    {
        for (int i = 0; i < 3; i++)
        {
            float size = StarSizes[i];
            RectTransform starRt = CreateTopCenterRect($"Star_{i + 1}", parent, StarOffsetsX[i], StarCentersY[i], size, size);
            starRt.localRotation = Quaternion.Euler(0f, 0f, StarTiltsZ[i]);

            Image starImg = starRt.gameObject.AddComponent<Image>();
            starImg.preserveAspect = true;
            starImg.raycastTarget = false;
            starImages[i] = starImg;
        }
    }

    private void BuildGoalCapsule(Transform parent)
    {
        RectTransform capsuleRt = CreateTopCenterRect("GoalCapsule", parent, 0f, 434f, 780f, 206f);
        Image capsuleBg = capsuleRt.gameObject.AddComponent<Image>();
        capsuleBg.sprite = capsuleSprite;
        capsuleBg.type = Image.Type.Sliced;
        capsuleBg.pixelsPerUnitMultiplier = 1.0f;
        capsuleBg.color = Color.white;
        capsuleBg.raycastTarget = false;

        // Sol: BoomLock 3B Mercan Kristal ikonu + yumuşak zemin gölgesi
        RectTransform iconShadowRt = CreateRect("CrystalShadow", capsuleRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(106f, -44f), new Vector2(118f, 46f));
        Image iconShadow = iconShadowRt.gameObject.AddComponent<Image>();
        iconShadow.sprite = softShadowSprite;
        iconShadow.color = new Color(0.10f, 0.22f, 0.36f, 0.20f);
        iconShadow.raycastTarget = false;

        RectTransform iconRt = CreateRect("CrystalIcon", capsuleRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(106f, 2f), new Vector2(138f, 138f));
        crystalIconImage = iconRt.gameObject.AddComponent<Image>();
        crystalIconImage.sprite = crystalIconSprite;
        crystalIconImage.preserveAspect = true;
        crystalIconImage.raycastTarget = false;
        crystalIconImage.enabled = crystalIconSprite != null;

        // Sağ üst: Net Türkçe hedef yazısı
        goalTitleText = CreateText(
            "GoalTitle",
            capsuleRt,
            "Tüm kristalleri temizle!",
            44f,
            TitleNavy,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold,
            32f,
            44f);
        goalTitleText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        goalTitleText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        goalTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        goalTitleText.rectTransform.offsetMin = new Vector2(198f, 2f);
        goalTitleText.rectTransform.offsetMax = new Vector2(-34f, 68f);

        // Sağ alt: Seviyenin gerçek dinamik bilgisi (X Kristal · 5×5 · XX sn)
        goalFactsText = CreateText(
            "GoalFacts",
            capsuleRt,
            "2 Kristal  ·  5×5  ·  24 sn",
            33f,
            SubtitleSlate,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold,
            24f,
            34f);
        goalFactsText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        goalFactsText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        goalFactsText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        goalFactsText.rectTransform.offsetMin = new Vector2(198f, -62f);
        goalFactsText.rectTransform.offsetMax = new Vector2(-34f, -4f);
    }

    private void BuildEmptyBoosterSockets(Transform parent)
    {
        for (int i = 0; i < 3; i++)
        {
            RectTransform slotRt = CreateTopCenterRect($"BoosterSlot_{i + 1}", parent, SocketOffsetsX[i], 804f, 180f, 180f);
            Image slotImg = slotRt.gameObject.AddComponent<Image>();
            slotImg.sprite = socketSprite;
            slotImg.color = Color.white;
            slotImg.raycastTarget = false;
        }
    }

    private void BuildPlayButton(Transform parent)
    {
        RectTransform btnRt = CreateTopCenterRect("PlayButton", parent, 0f, 1042f, 650f, 174f);
        Image btnImg = btnRt.gameObject.AddComponent<Image>();
        if (emeraldButtonSprite != null)
        {
            btnImg.sprite = emeraldButtonSprite;
            btnImg.type = emeraldButtonSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            btnImg.pixelsPerUnitMultiplier = 1.48f;
            btnImg.color = Color.white;
        }
        else
        {
            btnImg.sprite = roundedRectSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.pixelsPerUnitMultiplier = 1.0f;
            btnImg.color = EmeraldFallback;
        }
        btnImg.raycastTarget = true;

        playButton = btnRt.gameObject.AddComponent<Button>();
        playButton.targetGraphic = btnImg;
        playButton.transition = Selectable.Transition.None;
        playButton.navigation = NoNavigation();
        playButton.onClick.AddListener(OnPlayConfirmedClicked);
        btnRt.gameObject.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI playLabel = CreateText(
            "Label",
            btnRt,
            "OYNA",
            72f,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            48f,
            74f);
        StretchFull(playLabel.rectTransform);
        // Pofuduk 3B buton alt dudağını telafi ederek optik ortalama
        playLabel.rectTransform.offsetMin = new Vector2(20f, 12f);
        playLabel.rectTransform.offsetMax = new Vector2(-20f, -4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(playLabel);
    }

    private void OnDismissClicked()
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

        Hide(false);
    }

    private void OnPlayConfirmedClicked()
    {
        if (modalState == ModalState.Closing || modalState == ModalState.Hidden)
        {
            return;
        }

        int levelToStart = selectedLevel;
        Hide(true);
        onConfirmPlay?.Invoke(levelToStart);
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
            TrackMotion(LMotion.Create(0f, ScrimColor.a, 0.16f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(scrimImage, ApplyImageAlphaAction));
        }

        if (cardCanvasGroup != null)
        {
            TrackMotion(LMotion.Create(0f, 1f, 0.16f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(cardCanvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (animContainer != null)
        {
            animContainer.localScale = new Vector3(0.88f, 0.88f, 1f);
            animContainer.anchoredPosition = new Vector2(0f, -24f);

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

            TrackMotion(LMotion.Create(new Vector2(0f, -24f), Vector2.zero, OpenDuration)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPosition(animContainer));
        }
        else
        {
            modalState = ModalState.Open;
        }
    }

    private void PlayCloseAnimation()
    {
        int version = transitionVersion;
        modalState = ModalState.Closing;

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.interactable = false;
            cardCanvasGroup.blocksRaycasts = true;
        }

        if (scrimImage != null)
        {
            float startAlpha = scrimImage.color.a;
            TrackMotion(LMotion.Create(startAlpha, 0f, CloseDuration)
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
                    }
                })
                .BindToLocalScale(animContainer));
        }
        else
        {
            modalState = ModalState.Hidden;
            modalRoot.SetActive(false);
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
        if (scrimButton != null) scrimButton.onClick.RemoveListener(OnDismissClicked);
        if (closeButton != null) closeButton.onClick.RemoveListener(OnDismissClicked);
        if (playButton != null) playButton.onClick.RemoveListener(OnPlayConfirmedClicked);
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

        if (capsuleSprite == null)
        {
            capsuleTex = CreateRoundedRectTexture(128, 42, CapsuleFill, CapsuleBorder, 2.5f);
            capsuleSprite = Sprite.Create(capsuleTex, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(46f, 46f, 46f, 46f));
        }

        if (socketSprite == null)
        {
            socketTex = CreateRecessedSocketTexture(256);
            socketSprite = Sprite.Create(socketTex, new Rect(0f, 0f, 256f, 256f), new Vector2(0.5f, 0.5f), 100f);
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
        DestroyAsset(ref capsuleSprite, ref capsuleTex);
        DestroyAsset(ref socketSprite, ref socketTex);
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

    /// <summary>
    /// Boş güçlendirici yuvaları için porselen kart içine oyulmuş gibi duran
    /// yumuşak buz-mavi/porselen iç gölgeli yuvarlak çukur (recessed ceramic socket) üretir.
    /// </summary>
    private static Texture2D CreateRecessedSocketTexture(int size)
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
            float ny = (y + 0.5f) * invHalf - 1f; // +1 üst, -1 alt
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) * invHalf - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);

                float alpha = 1f - SmoothStep(0.955f, 0.985f, r);
                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float rim = SmoothStep(0.875f, 0.960f, r);
                float inner = SmoothStep(0.46f, 0.91f, r);
                float top = Mathf.Clamp01(ny);
                float bottom = Mathf.Clamp01(-ny);

                Color c = Color.Lerp(SocketWellCenter, SocketUpperShadow, inner * top * 0.92f);
                c = Color.Lerp(c, SocketLowerLight, inner * bottom * 0.85f);
                c = Color.Lerp(c, SocketOuterRim, rim * 0.78f);

                // Alt kenarda ince porselen ışık yakalaması
                float lip = Mathf.Exp(-Mathf.Pow((r - 0.935f) / 0.026f, 2f));
                c = Color.Lerp(c, Color.white, lip * bottom * 0.88f);

                c.a = alpha;
                pixels[y * size + x] = (Color32)c;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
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

                // Üst pofuduk parlama
                float specDist = Mathf.Sqrt(nx * nx * 0.72f + Mathf.Pow((ny - 0.42f) * 1.45f, 2f));
                float spec = (1f - SmoothStep(0.18f, 0.62f, specDist)) * 0.34f;
                body = Color.Lerp(body, Color.white, spec);

                // İnce alt 3B dudak gölgesi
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
        float maxAutoSize)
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
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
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
