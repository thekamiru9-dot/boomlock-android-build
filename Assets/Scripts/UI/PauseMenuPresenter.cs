using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Duraklatma (Pause) ekranını pofuduk (soft/pillowy) saten-porselen görsel diliyle,
/// aktif biyom temasına uyumlu ve LitMotion v2 (unscaled time, zero-GC) animasyonlarıyla
/// oluşturan ve yöneten sunucu bileşeni.
/// </summary>
public class PauseMenuPresenter : MonoBehaviour
{
    // Pofuduk saten-porselen renk paleti
    private static readonly Color ScrimColor = new Color(0.07f, 0.12f, 0.21f, 0.56f);
    private static readonly Color PorcelainCardFill = new Color(0.99f, 0.995f, 1.00f, 0.98f);
    private static readonly Color PorcelainCardBorder = new Color(0.80f, 0.87f, 0.95f, 1.00f);
    private static readonly Color InsetPillFallback = new Color(0.95f, 0.97f, 0.99f, 1.00f);
    private static readonly Color SoftShadowColor = new Color(0.05f, 0.12f, 0.22f, 1.00f);

    private static readonly Color TitleNavy = new Color(0.098f, 0.157f, 0.247f, 1.00f);
    private static readonly Color SubtitleSlate = new Color(0.376f, 0.447f, 0.533f, 1.00f); // #607288

    private static readonly Color EmeraldFallback = new Color(0.14f, 0.74f, 0.52f, 1.00f);
    private static readonly Color EmeraldStateText = new Color(0.08f, 0.58f, 0.40f, 1.00f);
    private static readonly Color BlueFallback = new Color(0.20f, 0.54f, 0.94f, 1.00f);
    private static readonly Color AmberFallback = new Color(0.95f, 0.64f, 0.16f, 1.00f);
    private static readonly Color CoralFallback = new Color(0.90f, 0.36f, 0.34f, 1.00f);
    private static readonly Color MutedStateText = new Color(0.45f, 0.52f, 0.61f, 1.00f);
    private static readonly Color ToggleOffTint = new Color(0.92f, 0.94f, 0.97f, 1.00f);

    // Zero-GC LitMotion statik bağlama delegeleri
    private static readonly Action<float, Image> ApplyImageAlphaAction = ApplyImageAlpha;
    private static readonly Action<float, CanvasGroup> ApplyCanvasGroupAlphaAction = ApplyCanvasGroupAlpha;

    [Header("Pofuduk 3B UI Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite popupCardSprite;
    [SerializeField] private Sprite pauseEmblemSprite;
    [SerializeField] private Sprite hudPillPuffy;
    [SerializeField] private Sprite btnPuffyEmerald;
    [SerializeField] private Sprite btnPuffyBlue;
    [SerializeField] private Sprite btnPuffyAmber;
    [SerializeField] private Sprite btnPuffyCoral;

    [Header("Ses ve Titreşim İkonları")]
    [SerializeField] private Sprite iconSoundOn;
    [SerializeField] private Sprite iconSoundOff;
    [SerializeField] private Sprite iconHapticOn;
    [SerializeField] private Sprite iconHapticOff;

    private GameObject pausePanelRootRef;
    private LevelMapVisualAssets mapAssets;
    private GameManager gameManager;
    private TMP_FontAsset sharedFont;
    private bool isBuilt;

    // Prosedürel yedek sprite'lar (OnDestroy'da temizlenir)
    private Texture2D roundedRectTex;
    private Sprite roundedRectSprite;
    private Texture2D circleTex;
    private Sprite circleSprite;
    private Texture2D softShadowTex;
    private Sprite softShadowSprite;

    // Aktif LitMotion tanıtıcıları (zero-GC sabit dizi)
    private readonly MotionHandle[] activeMotions = new MotionHandle[12];
    private int activeMotionCount;

    // UI referansları
    private Image scrimImage;
    private RectTransform animContainer;
    private CanvasGroup canvasGroup;
    private RectTransform emblemRect;
    private TextMeshProUGUI subtitleText;

    private Button soundToggleButton;
    private Image soundToggleBg;
    private Image soundIconImage;
    private TextMeshProUGUI soundStateText;

    private Button hapticToggleButton;
    private Image hapticToggleBg;
    private Image hapticIconImage;
    private TextMeshProUGUI hapticStateText;

    private Button resumeButton;
    private Button restartButton;
    private Button mapButton;
    private Button mainMenuButton;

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
    /// Duraklatma panelini pofuduk saten-porselen tasarımla tek seferlik olarak kurar (idempotent).
    /// </summary>
    public void ConfigureAndBuild(GameObject pausePanelRoot, LevelMapVisualAssets visualAssets, GameManager manager)
    {
        pausePanelRootRef = pausePanelRoot;
        mapAssets = visualAssets;
        gameManager = manager;

        if (isBuilt || pausePanelRootRef == null)
        {
            return;
        }

        isBuilt = true;
        sharedFont = ResolveSharedFont(pausePanelRootRef, visualAssets.fontAsset);
        BuildProceduralSprites();
        BuildPauseModal(pausePanelRootRef);
        RefreshToggleVisuals();
    }

    /// <summary>
    /// Duraklatma ekranını güncel biyom/seviye alt başlığı ve ses/titreşim durumuyla açar ve animasyonu oynatır.
    /// </summary>
    public void ShowPause()
    {
        if (!isBuilt || pausePanelRootRef == null)
        {
            return;
        }

        CancelAllMotions();

        int currentLevel = gameManager != null ? gameManager.CurrentLevel : 1;
        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiomeForLevel(currentLevel);
        if (subtitleText != null)
        {
            subtitleText.text = $"{biome.name} · {currentLevel}";
        }

        RefreshToggleVisuals();
        PlayEntranceAnimations();
    }

    /// <summary>
    /// Aktif tüm duraklatma ekranı animasyonlarını temiz biçimde iptal eder.
    /// </summary>
    public void HidePause()
    {
        CancelAllMotions();
    }

    /// <summary>
    /// Ses ve titreşim yastık butonlarının ikon ve durum yazılarını günceller.
    /// </summary>
    public void RefreshToggleVisuals()
    {
        AudioFeedbackManager audio = AudioFeedbackManager.Instance;
        bool soundOn = audio == null || audio.IsSoundEnabled;
        bool hapticsOn = audio == null || audio.IsHapticsEnabled;

        ApplyToggleState(soundToggleBg, soundIconImage, soundStateText, soundOn, iconSoundOn, iconSoundOff);
        ApplyToggleState(hapticToggleBg, hapticIconImage, hapticStateText, hapticsOn, iconHapticOn, iconHapticOff);
    }

    private void ApplyToggleState(
        Image bg,
        Image iconImg,
        TextMeshProUGUI stateTxt,
        bool isOn,
        Sprite onSprite,
        Sprite offSprite)
    {
        if (bg != null)
        {
            if (hudPillPuffy != null)
            {
                bg.color = isOn ? Color.white : ToggleOffTint;
            }
            else
            {
                bg.color = isOn ? InsetPillFallback : ToggleOffTint;
            }
        }

        if (iconImg != null)
        {
            Sprite chosen = isOn ? onSprite : offSprite;
            if (chosen != null)
            {
                iconImg.sprite = chosen;
                iconImg.enabled = true;
                // Beyaz porselen zemin üzerinde yüksek kontrast: AÇIK zümrüt yeşili, KAPALI net arduvaz gri
                iconImg.color = isOn ? EmeraldStateText : MutedStateText;
            }
            else
            {
                iconImg.enabled = false;
            }
        }

        if (stateTxt != null)
        {
            stateTxt.text = isOn ? "AÇIK" : "KAPALI";
            stateTxt.color = isOn ? EmeraldStateText : MutedStateText;
        }
    }

    private void BuildPauseModal(GameObject rootObj)
    {
        DeactivateExistingChildren(rootObj.transform);
        scrimImage = EnsureScrimBackdrop(rootObj);

        RectTransform safeArea = CreateRect("PauseSafeArea", rootObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();

        // 940x1180 dengeli ve ergonomik kapsayıcı (kazanma/kaybetme pencereleriyle aynı görsel ölçek)
        RectTransform modalRoot = CreateRect("PauseModalRoot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        modalRoot.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.91f, 0.85f, 940f, 1180f, 940f / 1180f);

        animContainer = CreateRect("PauseAnimContainer", modalRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        canvasGroup = animContainer.gameObject.AddComponent<CanvasGroup>();

        // Seramik kart gölgesi ve gövdesi
        CreateSoftShadow("CardShadow", animContainer, new Vector2(-0.045f, -0.030f), new Vector2(1.045f, 0.900f), 0.28f);
        RectTransform cardBody = CreatePopupCard("PauseCardBody", animContainer, new Vector2(0f, 0f), new Vector2(1f, 0.900f));

        // Kartın üst sınırından taşan 3B Duraklatma Madalyonu
        CreateSoftShadow("EmblemShadow", animContainer, new Vector2(0.345f, 0.786f), new Vector2(0.655f, 0.988f), 0.24f);
        emblemRect = CreateRect("PauseEmblem", animContainer, new Vector2(0.360f, 0.798f), new Vector2(0.640f, 1.000f), Vector2.zero, Vector2.zero);
        ConfigureEmblemImage(emblemRect, pauseEmblemSprite);

        // 1. Başlık ve kenarlıksız yumuşak biyom/seviye alt başlığı
        TextMeshProUGUI titleText = CreateText("PauseTitle", cardBody, "DURAKLADI", 64f, TitleNavy, TextAlignmentOptions.Center, FontStyles.Bold, 36f, 66f, false);
        StretchRect(titleText.rectTransform, new Vector2(0.06f, 0.785f), new Vector2(0.94f, 0.878f));

        subtitleText = CreateText("PauseSubtitle", cardBody, "İlk Köprü · 1", 32f, SubtitleSlate, TextAlignmentOptions.Center, FontStyles.Bold, 20f, 34f, false);
        StretchRect(subtitleText.rectTransform, new Vector2(0.08f, 0.725f), new Vector2(0.92f, 0.784f));

        // 2. İkili büyük pofuduk Ses / Titreşim yastık anahtarları
        soundToggleButton = CreateToggleCushion(
            cardBody,
            "SoundToggleCushion",
            "SES",
            new Vector2(0.056f, 0.538f),
            new Vector2(0.486f, 0.700f),
            iconSoundOn,
            out soundToggleBg,
            out soundIconImage,
            out soundStateText);
        soundToggleButton.onClick.AddListener(OnSoundToggleClicked);

        hapticToggleButton = CreateToggleCushion(
            cardBody,
            "HapticToggleCushion",
            "TİTREŞİM",
            new Vector2(0.514f, 0.538f),
            new Vector2(0.944f, 0.700f),
            iconHapticOn,
            out hapticToggleBg,
            out hapticIconImage,
            out hapticStateText);
        hapticToggleButton.onClick.AddListener(OnHapticsToggleClicked);

        // 3. Ergonomik büyük aksiyon buton yığını
        resumeButton = CreatePuffyButton(
            cardBody,
            "ResumeButton",
            "DEVAM ET",
            new Vector2(0.056f, 0.360f),
            new Vector2(0.944f, 0.504f),
            btnPuffyEmerald != null ? btnPuffyEmerald : mapAssets.btnEmeraldSprite,
            EmeraldFallback,
            1.48f,
            36f,
            54f);
        resumeButton.onClick.AddListener(OnResumeClicked);

        restartButton = CreatePuffyButton(
            cardBody,
            "RestartButton",
            "TEKRAR",
            new Vector2(0.056f, 0.202f),
            new Vector2(0.486f, 0.332f),
            btnPuffyAmber != null ? btnPuffyAmber : mapAssets.btnAmberSprite,
            AmberFallback,
            1.70f,
            28f,
            44f);
        restartButton.onClick.AddListener(OnRestartClicked);

        mapButton = CreatePuffyButton(
            cardBody,
            "MapButton",
            "HARİTA",
            new Vector2(0.514f, 0.202f),
            new Vector2(0.944f, 0.332f),
            btnPuffyBlue != null ? btnPuffyBlue : mapAssets.btnBlueSprite,
            BlueFallback,
            1.70f,
            28f,
            44f);
        mapButton.onClick.AddListener(OnMapClicked);

        // Ortalanmış dengeli alt MENÜ butonu
        mainMenuButton = CreatePuffyButton(
            cardBody,
            "MainMenuButton",
            "MENÜ",
            new Vector2(0.120f, 0.056f),
            new Vector2(0.880f, 0.178f),
            btnPuffyCoral != null ? btnPuffyCoral : mapAssets.btnAmberSprite,
            CoralFallback,
            1.72f,
            28f,
            42f);
        mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    private Button CreateToggleCushion(
        Transform parent,
        string name,
        string titleLabel,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Sprite initialIcon,
        out Image bgImage,
        out Image iconImg,
        out TextMeshProUGUI stateTxt)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        bgImage = rt.gameObject.AddComponent<Image>();
        if (hudPillPuffy != null)
        {
            bgImage.sprite = hudPillPuffy;
            bgImage.type = hudPillPuffy.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            bgImage.pixelsPerUnitMultiplier = 1.35f;
            bgImage.color = Color.white;
        }
        else
        {
            bgImage.sprite = roundedRectSprite;
            bgImage.type = Image.Type.Sliced;
            bgImage.pixelsPerUnitMultiplier = 1.0f;
            bgImage.color = InsetPillFallback;
        }

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bgImage;
        btn.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<ButtonPressBounce>();

        // Sol büyük iç ikon (beyaz zemin üstünde yüksek kontrast)
        RectTransform iconRt = CreateRect("Icon", rt, new Vector2(0.07f, 0.16f), new Vector2(0.35f, 0.86f), Vector2.zero, Vector2.zero);
        iconImg = iconRt.gameObject.AddComponent<Image>();
        iconImg.sprite = initialIcon;
        iconImg.preserveAspect = true;
        iconImg.color = EmeraldStateText;
        iconImg.raycastTarget = false;
        iconImg.enabled = initialIcon != null;

        // Sağda büyütülmüş başlık ve AÇIK/KAPALI durumu
        TextMeshProUGUI titleTxt = CreateText("Title", rt, titleLabel, 30f, TitleNavy, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 20f, 32f, false);
        StretchRect(titleTxt.rectTransform, new Vector2(0.37f, 0.50f), new Vector2(0.94f, 0.86f));

        stateTxt = CreateText("State", rt, "AÇIK", 28f, EmeraldStateText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, 18f, 30f, false);
        StretchRect(stateTxt.rectTransform, new Vector2(0.37f, 0.14f), new Vector2(0.94f, 0.52f));

        return btn;
    }

    private Button CreatePuffyButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Sprite bgSprite,
        Color fallbackColor,
        float ppuMultiplier,
        float minFontSize,
        float maxFontSize)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        if (bgSprite != null)
        {
            img.sprite = bgSprite;
            img.type = bgSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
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

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<ButtonPressBounce>();

        TextMeshProUGUI labelText = CreateText("Label", rt, label, maxFontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, minFontSize, maxFontSize, false);
        RectTransform txtRt = labelText.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        // Block Blast pofuduk butonun ince alt dudağını telafi ederek yazıyı optik ortala ve net gölge uygula
        txtRt.offsetMin = new Vector2(16f, 10f);
        txtRt.offsetMax = new Vector2(-16f, -4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(labelText);

        return btn;
    }

    private void PlayEntranceAnimations()
    {
        if (scrimImage != null)
        {
            Color c = ScrimColor;
            c.a = 0f;
            scrimImage.color = c;
            TrackMotion(LMotion.Create(0f, ScrimColor.a, 0.20f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(scrimImage, ApplyImageAlphaAction));
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            TrackMotion(LMotion.Create(0f, 1f, 0.20f)
                .WithEase(Ease.OutQuad)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(canvasGroup, ApplyCanvasGroupAlphaAction));
        }

        if (animContainer != null)
        {
            animContainer.localScale = new Vector3(0.86f, 0.86f, 1f);
            animContainer.anchoredPosition = new Vector2(0f, -26f);

            TrackMotion(LMotion.Create(new Vector3(0.86f, 0.86f, 1f), Vector3.one, 0.30f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(animContainer));

            TrackMotion(LMotion.Create(-26f, 0f, 0.30f)
                .WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAnchoredPositionY(animContainer));
        }

        if (emblemRect != null)
        {
            emblemRect.localScale = new Vector3(0.68f, 0.68f, 1f);
            TrackMotion(LMotion.Create(new Vector3(0.68f, 0.68f, 1f), Vector3.one, 0.34f)
                .WithDelay(0.05f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(emblemRect));
        }
    }

    private void OnSoundToggleClicked()
    {
        AudioFeedbackManager.Instance?.ToggleSound();
        PlayLightHapticIfEnabled();
        RefreshToggleVisuals();
    }

    private void OnHapticsToggleClicked()
    {
        AudioFeedbackManager.Instance?.ToggleHaptics();
        PlayLightHapticIfEnabled();
        RefreshToggleVisuals();
    }

    private void OnResumeClicked()
    {
        gameManager?.ResumeGame();
    }

    private void OnRestartClicked()
    {
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.RequestRestartWithConfirm();
        }
        else
        {
            gameManager?.RestartCurrentLevel();
        }
    }

    private void OnMapClicked()
    {
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.RequestLeaveToMapWithConfirm();
        }
        else
        {
            gameManager?.OpenLevelMap();
        }
    }

    private void OnMainMenuClicked()
    {
        if (GameUIManager.Instance != null)
        {
            GameUIManager.Instance.RequestLeaveToMainMenuWithConfirm();
        }
        else
        {
            gameManager?.ReturnToMainMenu();
        }
    }

    private static void PlayLightHapticIfEnabled()
    {
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }
    }

    private void RemoveButtonListeners()
    {
        if (soundToggleButton != null) soundToggleButton.onClick.RemoveListener(OnSoundToggleClicked);
        if (hapticToggleButton != null) hapticToggleButton.onClick.RemoveListener(OnHapticsToggleClicked);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
        if (restartButton != null) restartButton.onClick.RemoveListener(OnRestartClicked);
        if (mapButton != null) mapButton.onClick.RemoveListener(OnMapClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    private RectTransform CreatePopupCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform cardRt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image cardImg = cardRt.gameObject.AddComponent<Image>();
        if (popupCardSprite != null)
        {
            cardImg.sprite = popupCardSprite;
            cardImg.type = popupCardSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;
            return cardRt;
        }

        cardImg.sprite = roundedRectSprite;
        cardImg.type = Image.Type.Sliced;
        cardImg.color = PorcelainCardBorder;
        cardImg.raycastTarget = true;

        RectTransform fillRt = CreateRect("Fill", cardRt, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
        Image fillImg = fillRt.gameObject.AddComponent<Image>();
        fillImg.sprite = roundedRectSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = PorcelainCardFill;
        fillImg.raycastTarget = false;
        return cardRt;
    }

    private void ConfigureEmblemImage(RectTransform target, Sprite sprite)
    {
        if (sprite != null)
        {
            Image img = target.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return;
        }

        // Yedek pofuduk duraklatma madalyonu (sprite henüz atanmamışsa)
        Image outer = target.gameObject.AddComponent<Image>();
        outer.sprite = circleSprite;
        outer.preserveAspect = true;
        outer.color = PorcelainCardFill;
        outer.raycastTarget = false;

        RectTransform ring = CreateRect("FallbackRing", target, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);
        Image ringImg = ring.gameObject.AddComponent<Image>();
        ringImg.sprite = circleSprite;
        ringImg.preserveAspect = true;
        ringImg.color = BlueFallback;
        ringImg.raycastTarget = false;

        RectTransform leftBar = CreateRect("BarL", ring, new Vector2(0.30f, 0.28f), new Vector2(0.45f, 0.72f), Vector2.zero, Vector2.zero);
        Image leftBarImg = leftBar.gameObject.AddComponent<Image>();
        leftBarImg.sprite = roundedRectSprite;
        leftBarImg.type = Image.Type.Sliced;
        leftBarImg.color = Color.white;
        leftBarImg.raycastTarget = false;

        RectTransform rightBar = CreateRect("BarR", ring, new Vector2(0.55f, 0.28f), new Vector2(0.70f, 0.72f), Vector2.zero, Vector2.zero);
        Image rightBarImg = rightBar.gameObject.AddComponent<Image>();
        rightBarImg.sprite = roundedRectSprite;
        rightBarImg.type = Image.Type.Sliced;
        rightBarImg.color = Color.white;
        rightBarImg.raycastTarget = false;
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

    private void TrackMotion(MotionHandle handle)
    {
        if (activeMotionCount < activeMotions.Length)
        {
            activeMotions[activeMotionCount++] = handle;
            return;
        }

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

    private static TMP_FontAsset ResolveSharedFont(GameObject root, TMP_FontAsset preferredFont)
    {
        if (preferredFont != null)
        {
            return preferredFont;
        }

        if (root != null)
        {
            TextMeshProUGUI existing = root.GetComponentInChildren<TextMeshProUGUI>(true);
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
