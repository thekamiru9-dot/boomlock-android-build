using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Oyun içi TopHUD (ScoreCard, BestCard, TimerCard) ve SubHUD rozetlerini
/// tahribatsız (non-destructive) olarak pofuduk 3B saten-porselen görsel dile taşır.
/// </summary>
public class InGameHudPresenter : MonoBehaviour
{
    private static readonly Color ValueNavy = new Color(0.098f, 0.157f, 0.247f, 1.00f);       // #19283F
    private static readonly Color ScoreLabelAccent = new Color(0.24f, 0.36f, 0.66f, 1.00f);   // kraliyet safir-lacivert (3B taç uyumu)
    private static readonly Color BestLabelAccent = new Color(0.58f, 0.43f, 0.22f, 1.00f);    // sıcak kehribar-arduvaz
    private static readonly Color TimerLabelAccent = new Color(0.28f, 0.44f, 0.58f, 1.00f);   // gök-arduvaz
    private static readonly Color TimerWarningTint = new Color(1.00f, 0.90f, 0.89f, 1.00f);   // yumuşak mercan-allık

    [Header("Pofuduk 3B HUD Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite hudPillPuffy;
    [SerializeField] private Sprite btnPuffyBlue;
    [SerializeField] private Sprite btnPuffyAmber;
    [SerializeField] private Sprite iconScoreGem;
    [SerializeField] private Sprite iconBestTrophy;
    [SerializeField] private Sprite iconTimerClock;
    [SerializeField] private Sprite iconCoin3d;

    private bool isApplied;
    private Image timerCardImage;
    private RectTransform timerIconRect;
    private bool isTimerWarningActive;
    private MotionHandle timerPulseHandle;

    // Düşük süre kırmızı kalp atışı kenar parıltısı (vignette)
    private Image lowTimeVignetteImage;
    private Texture2D lowTimeVignetteTexture;
    private Sprite lowTimeVignetteSprite;
    private bool isGameplayActive;
    private float currentRemainingSeconds = 99f;
    private bool isTimerRunning;
    private float currentWarningThreshold = 10f;
    private float heartbeatEnvelope;
    private float heartbeatPhase;

    private void OnDisable()
    {
        StopTimerPulse();
        ResetLowTimeVignetteImmediate();
    }

    private void OnDestroy()
    {
        StopTimerPulse();

        if (lowTimeVignetteSprite != null)
        {
            Destroy(lowTimeVignetteSprite);
            lowTimeVignetteSprite = null;
        }

        if (lowTimeVignetteTexture != null)
        {
            Destroy(lowTimeVignetteTexture);
            lowTimeVignetteTexture = null;
        }
    }

    private void Update()
    {
        if (lowTimeVignetteImage == null)
        {
            return;
        }

        bool shouldPulse = isGameplayActive && isTimerRunning && isTimerWarningActive && currentRemainingSeconds > 0f;
        float targetEnvelope = shouldPulse ? 1f : 0f;

        if (!shouldPulse && heartbeatEnvelope <= 0.001f)
        {
            if (lowTimeVignetteImage.gameObject.activeSelf)
            {
                lowTimeVignetteImage.gameObject.SetActive(false);
            }
            return;
        }

        if (!lowTimeVignetteImage.gameObject.activeSelf)
        {
            lowTimeVignetteImage.gameObject.SetActive(true);
        }

        float dt = Time.deltaTime;
        float fadeSpeed = shouldPulse ? 4.5f : 5.5f;
        heartbeatEnvelope = Mathf.MoveTowards(heartbeatEnvelope, targetEnvelope, dt * fadeSpeed);

        float safeThreshold = Mathf.Max(1f, currentWarningThreshold);
        float urgency = Mathf.Clamp01((safeThreshold - currentRemainingSeconds) / safeThreshold);

        // Süre azaldıkça hafifçe derinleşen sakin, yavaş nefes alıp veren kalp atışı ritmi
        float beatsPerSecond = Mathf.Lerp(0.55f, 0.85f, urgency);
        heartbeatPhase = (heartbeatPhase + dt * beatsPerSecond) % 1f;

        float wave = EvaluateHeartbeatWave(heartbeatPhase);
        float baseGlow = Mathf.Lerp(0.12f, 0.24f, urgency);
        float peakGlow = Mathf.Lerp(0.46f, 0.76f, urgency);
        float finalAlpha = Mathf.Lerp(baseGlow, peakGlow, wave) * heartbeatEnvelope;

        Color c = lowTimeVignetteImage.color;
        c.a = finalAlpha;
        lowTimeVignetteImage.color = c;
    }

    /// <summary>
    /// TopHUD kartlarını, aksiyon butonlarını ve SubHUD rozetlerini tüm seviyelerde (1-100)
    /// orantılı biçimde büyütüp pofuduk saten-porselen görsel dile yükseltir (idempotent).
    /// </summary>
    public void ConfigureAndApply(
        GameObject topHudRoot,
        GameObject subHudRoot,
        TMP_FontAsset fallbackFont,
        TextMeshProUGUI levelText = null,
        TextMeshProUGUI remainingText = null)
    {
        if (isApplied)
        {
            return;
        }

        isApplied = true;

        if (topHudRoot != null)
        {
            // Üst HUD çubuğunu güvenli alan içinde ferah yüksekliğe (148px) çıkar
            ResponsivePanelFitter topFitter = topHudRoot.GetComponent<ResponsivePanelFitter>();
            if (topFitter != null)
            {
                topFitter.ConfigureTopBar(0.96f, 1040f, 148f, 14f);
            }

            // İstatistik ve buton bölgelerini orantılı genişlet
            RectTransform statsArea = topHudRoot.transform.Find("StatsArea") as RectTransform;
            if (statsArea != null)
            {
                statsArea.anchorMin = Vector2.zero;
                statsArea.anchorMax = Vector2.one;
                statsArea.offsetMin = Vector2.zero;
                statsArea.offsetMax = new Vector2(-312f, 0f);
            }

            RectTransform buttonsArea = topHudRoot.transform.Find("ButtonsArea") as RectTransform;
            if (buttonsArea != null)
            {
                buttonsArea.anchorMin = new Vector2(1f, 0f);
                buttonsArea.anchorMax = new Vector2(1f, 1f);
                buttonsArea.offsetMin = new Vector2(-296f, 0f);
                buttonsArea.offsetMax = Vector2.zero;
            }

            Transform scoreCard = FindCard(topHudRoot.transform, "StatsArea/ScoreCard", "ScoreCard");
            Transform bestCard = FindCard(topHudRoot.transform, "StatsArea/BestCard", "BestCard");
            Transform timerCard = FindCard(topHudRoot.transform, "StatsArea/TimerCard", "TimerCard");

            SetCardHorizontalAnchors(scoreCard, 0.000f, 0.338f);
            SetCardHorizontalAnchors(bestCard, 0.354f, 0.692f);
            SetCardHorizontalAnchors(timerCard, 0.708f, 1.000f);

            StyleHudCard(scoreCard, "ScoreGemIcon", iconBestTrophy != null ? iconBestTrophy : iconScoreGem, ScoreLabelAccent, fallbackFont, out _, out _);
            StyleHudCard(bestCard, "BestTrophyIcon", iconCoin3d != null ? iconCoin3d : iconBestTrophy, BestLabelAccent, fallbackFont, out _, out _);
            if (bestCard != null)
            {
                TextMeshProUGUI rewardCaption = FindChildText(bestCard, "Label", "Caption", "Title");
                if (rewardCaption != null)
                {
                    rewardCaption.text = "PRİZMA";
                }

                TextMeshProUGUI rewardValue = FindChildText(bestCard, "Value", "Count", "Text");
                if (rewardValue != null)
                {
                    rewardValue.color = new Color(0.80f, 0.43f, 0.03f, 1f);
                }
            }
            StyleHudCard(timerCard, "TimerClockIcon", iconTimerClock, TimerLabelAccent, fallbackFont, out timerCardImage, out timerIconRect);

            Transform quickRestartBtn = FindCard(topHudRoot.transform, "ButtonsArea/QuickRestartButton", "QuickRestartButton");
            Transform pauseBtn = FindCard(topHudRoot.transform, "ButtonsArea/PauseButton", "PauseButton");
            StyleHudActionButton(quickRestartBtn, btnPuffyBlue, fallbackFont, 0f, 140f, 56f);
            StyleHudActionButton(pauseBtn, btnPuffyAmber, fallbackFont, 156f, 140f, 54f);
        }

        if (subHudRoot != null)
        {
            // SubHUD satırını büyüt ve TopHUD'ın hemen altında temiz boşlukla hizala
            ResponsivePanelFitter subFitter = subHudRoot.GetComponent<ResponsivePanelFitter>();
            if (subFitter != null)
            {
                subFitter.ConfigureTopBar(0.96f, 1040f, 74f, 174f);
            }

            // Durum mesajı (StatusBannerText) varsa büyüyen SubHUD'ın altına kaydır
            if (subHudRoot.transform.parent != null)
            {
                Transform bannerTf = subHudRoot.transform.parent.Find("StatusBannerText");
                if (bannerTf != null)
                {
                    ResponsivePanelFitter bannerFitter = bannerTf.GetComponent<ResponsivePanelFitter>();
                    if (bannerFitter != null)
                    {
                        bannerFitter.ConfigureTopBar(0.90f, 980f, 68f, 258f);
                    }
                }
            }

            TextMeshProUGUI resolvedLevel = levelText != null
                ? levelText
                : subHudRoot.transform.Find("LevelText")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI resolvedRemaining = remainingText != null
                ? remainingText
                : subHudRoot.transform.Find("RemainingText")?.GetComponent<TextMeshProUGUI>();

            EnsureAndStyleSubHudPill(subHudRoot.transform, "LevelBadge", resolvedLevel, 0.000f, 0.335f, fallbackFont);
            EnsureAndStyleSubHudPill(subHudRoot.transform, "RemainingBadge", resolvedRemaining, 0.665f, 1.000f, fallbackFont);
        }

        EnsureLowTimeVignette(topHudRoot != null ? topHudRoot.transform : transform);
    }

    /// <summary>
    /// Oyun aktif değilken (duraklatma, menü, kazanma/kaybetme) kenar nabız parıltısını yumuşakça kapatır.
    /// </summary>
    public void SetGameplayActive(bool active)
    {
        isGameplayActive = active;
        if (!active)
        {
            ResetLowTimeVignetteImmediate();
        }
    }

    /// <summary>
    /// Kalan saniyeye göre kenar kırmızı kalp atışı yoğunluğunu ve hızını besler.
    /// Süre henüz ilk hamleyle başlamadıysa kenar uyarısı sessizce kapalı kalır.
    /// </summary>
    public void UpdateTimerUrgency(float remainingSeconds, float warningThreshold, bool timerRunning = true)
    {
        currentRemainingSeconds = Mathf.Max(0f, remainingSeconds);
        currentWarningThreshold = Mathf.Max(1f, warningThreshold);
        isTimerRunning = timerRunning;
        if (!isTimerRunning)
        {
            ResetLowTimeVignetteImmediate();
        }
    }

    /// <summary>
    /// Süre azaldığında süre kartına yumuşak mercan-allık tonu ve hafif saat nabzı uygular.
    /// </summary>
    public void SetTimerWarning(bool isWarning)
    {
        if (isTimerWarningActive == isWarning)
        {
            return;
        }

        isTimerWarningActive = isWarning;

        if (timerCardImage != null)
        {
            timerCardImage.color = isWarning ? TimerWarningTint : Color.white;
        }

        if (isWarning && timerIconRect != null)
        {
            StopTimerPulse();
            timerIconRect.localScale = Vector3.one;
            timerPulseHandle = LMotion.Create(Vector3.one, new Vector3(1.12f, 1.12f, 1f), 0.72f)
                .WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(timerIconRect);
        }
        else
        {
            StopTimerPulse();
        }
    }

    private void StopTimerPulse()
    {
        if (timerPulseHandle.IsActive())
        {
            timerPulseHandle.Cancel();
        }
        timerPulseHandle = default;

        if (timerIconRect != null)
        {
            timerIconRect.localScale = Vector3.one;
        }
    }

    private void ResetLowTimeVignetteImmediate()
    {
        heartbeatEnvelope = 0f;
        heartbeatPhase = 0f;
        if (lowTimeVignetteImage != null)
        {
            Color c = lowTimeVignetteImage.color;
            c.a = 0f;
            lowTimeVignetteImage.color = c;
            lowTimeVignetteImage.gameObject.SetActive(false);
        }
    }

    private void EnsureLowTimeVignette(Transform referenceTransform)
    {
        if (lowTimeVignetteImage != null)
        {
            return;
        }

        Canvas rootCanvas = referenceTransform != null ? referenceTransform.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
        if (rootCanvas == null)
        {
            return;
        }

        Transform canvasTf = rootCanvas.rootCanvas != null ? rootCanvas.rootCanvas.transform : rootCanvas.transform;
        Transform existing = canvasTf.Find("LowTimeHeartbeatVignette");
        GameObject vignetteObj;
        if (existing != null)
        {
            vignetteObj = existing.gameObject;
        }
        else
        {
            vignetteObj = new GameObject("LowTimeHeartbeatVignette", typeof(RectTransform), typeof(Image));
            vignetteObj.transform.SetParent(canvasTf, false);
        }

        // HUD ve pop-up panellerinin hemen arkasında, tahtanın kenarlarında parlayan yarı saydam ışık katmanı
        if (referenceTransform != null && referenceTransform.parent == canvasTf)
        {
            vignetteObj.transform.SetSiblingIndex(Mathf.Max(0, referenceTransform.GetSiblingIndex()));
        }

        RectTransform rt = vignetteObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        lowTimeVignetteSprite = CreateLowTimeEdgeGlowSprite(out lowTimeVignetteTexture);
        lowTimeVignetteImage = vignetteObj.GetComponent<Image>();
        lowTimeVignetteImage.sprite = lowTimeVignetteSprite;
        lowTimeVignetteImage.type = Image.Type.Simple;
        lowTimeVignetteImage.preserveAspect = false;
        lowTimeVignetteImage.raycastTarget = false;
        lowTimeVignetteImage.color = new Color(1f, 1f, 1f, 0f);
        vignetteObj.SetActive(false);
    }

    /// <summary>
    /// Yavaşça yükselip yumuşakça sönen, sakin ve derin kalp atışı dalga formu üretir (0..1).
    /// </summary>
    private static float EvaluateHeartbeatWave(float phase)
    {
        // Yavaş ve dolgun ana nabız yükselmesi
        float d1 = (phase - 0.24f) / 0.145f;
        float beat1 = Mathf.Exp(-d1 * d1);

        // Yumuşak ikinci yankı ve uzun, sakin çekilme
        float d2 = (phase - 0.50f) / 0.165f;
        float beat2 = 0.55f * Mathf.Exp(-d2 * d2);

        return Mathf.Clamp01(Mathf.Max(beat1, beat2));
    }

    /// <summary>
    /// Ekranın ortasını tamamen temiz bırakan, özellikle sağ/sol yanlardan ve köşelerden içeri yumuşakça süzülen
    /// kırmızı yarı saydam ışık dokusu üretir.
    /// </summary>
    private static Sprite CreateLowTimeEdgeGlowSprite(out Texture2D createdTexture)
    {
        const int w = 128;
        const int h = 256;
        createdTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "LowTimeHeartbeatVignetteTex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = (y / (float)(h - 1)) * 2f - 1f; // -1..1
            float ay = Mathf.Abs(ny);

            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f; // -1..1
                float ax = Mathf.Abs(nx);

                // Yan kenarlara öncelik veren yumuşak eliptik ışık geçişi: orta %62 alan tamamen şeffaf
                float sideGlow = Mathf.InverseLerp(0.56f, 1.00f, ax);
                sideGlow = sideGlow * sideGlow * (3f - 2f * sideGlow); // smoothstep

                float topBottomGlow = Mathf.InverseLerp(0.76f, 1.00f, ay);
                topBottomGlow = topBottomGlow * topBottomGlow * (3f - 2f * topBottomGlow);

                // Köşelerde doğal birleşim, yanlarda baskın kırmızı ışık perdesi
                float combined = Mathf.Clamp01(sideGlow * 0.92f + topBottomGlow * 0.48f - (sideGlow * topBottomGlow * 0.25f));
                float alpha = Mathf.Pow(combined, 1.35f) * 0.88f;

                // En dış kenarda canlı yakut-kırmızı, içeri doğru süzülürken sıcak ışık kırmızısı
                float rimT = Mathf.Clamp01(combined);
                byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(255f, 244f, rimT));
                byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(78f, 28f, rimT));
                byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(88f, 44f, rimT));
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);

                pixels[y * w + x] = new Color32(r, g, b, a);
            }
        }

        createdTexture.SetPixels32(pixels);
        createdTexture.Apply(false, false);

        return Sprite.Create(createdTexture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private void StyleHudCard(
        Transform cardTransform,
        string iconObjectName,
        Sprite iconSprite,
        Color labelAccentColor,
        TMP_FontAsset fallbackFont,
        out Image cardImage,
        out RectTransform iconRect)
    {
        cardImage = null;
        iconRect = null;

        if (cardTransform == null)
        {
            return;
        }

        cardImage = cardTransform.GetComponent<Image>();
        if (cardImage != null && hudPillPuffy != null)
        {
            cardImage.sprite = hudPillPuffy;
            cardImage.type = hudPillPuffy.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            cardImage.pixelsPerUnitMultiplier = 1.40f;
            cardImage.color = Color.white;
        }

        bool hasIcon = iconSprite != null;
        if (hasIcon)
        {
            Transform existingIcon = cardTransform.Find(iconObjectName);
            GameObject iconObj;
            if (existingIcon != null)
            {
                iconObj = existingIcon.gameObject;
                iconRect = iconObj.GetComponent<RectTransform>();
            }
            else
            {
                iconObj = new GameObject(iconObjectName, typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(cardTransform, false);
                iconRect = iconObj.GetComponent<RectTransform>();
            }

            // İkonu kapsül yüksekliğinin ~%76'sını dolduracak biçimde cömertçe büyüt
            iconRect.anchorMin = new Vector2(0.055f, 0.14f);
            iconRect.anchorMax = new Vector2(0.370f, 0.90f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            iconRect.localScale = Vector3.one;

            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.color = Color.white;
        }

        // Etiket ve değer metinlerini ikonun sağında büyük, dolgun ve net biçimde hizala
        float leftAnchor = hasIcon ? 0.380f : 0.08f;
        TextMeshProUGUI labelTxt = FindChildText(cardTransform, "Label", "Caption", "Title");
        if (labelTxt != null)
        {
            RectTransform rt = labelTxt.rectTransform;
            rt.anchorMin = new Vector2(leftAnchor, 0.58f);
            rt.anchorMax = new Vector2(0.94f, 0.91f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (labelTxt.font == null && fallbackFont != null) labelTxt.font = fallbackFont;
            labelTxt.color = labelAccentColor;
            labelTxt.fontStyle = FontStyles.Bold;
            labelTxt.alignment = hasIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            labelTxt.enableAutoSizing = true;
            labelTxt.fontSizeMin = 16f;
            labelTxt.fontSizeMax = 28f;
            labelTxt.textWrappingMode = TextWrappingModes.NoWrap;
            labelTxt.raycastTarget = false;
        }

        TextMeshProUGUI valueTxt = FindChildText(cardTransform, "Value", "Count", "Text");
        if (valueTxt != null)
        {
            RectTransform rt = valueTxt.rectTransform;
            rt.anchorMin = new Vector2(leftAnchor, 0.12f);
            rt.anchorMax = new Vector2(0.94f, 0.62f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (valueTxt.font == null && fallbackFont != null) valueTxt.font = fallbackFont;
            valueTxt.color = ValueNavy;
            valueTxt.fontStyle = FontStyles.Bold;
            valueTxt.alignment = hasIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            valueTxt.enableAutoSizing = true;
            valueTxt.fontSizeMin = 28f;
            valueTxt.fontSizeMax = 54f;
            valueTxt.textWrappingMode = TextWrappingModes.NoWrap;
            valueTxt.raycastTarget = false;
        }
    }

    private static void SetCardHorizontalAnchors(Transform cardTransform, float xMin, float xMax)
    {
        if (cardTransform is RectTransform rt)
        {
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    private void EnsureAndStyleSubHudPill(
        Transform subHudTransform,
        string badgeName,
        TextMeshProUGUI targetText,
        float xMin,
        float xMax,
        TMP_FontAsset fallbackFont)
    {
        if (subHudTransform == null)
        {
            return;
        }

        Transform badgeTf = subHudTransform.Find(badgeName);
        if (badgeTf == null)
        {
            GameObject badgeObj = new GameObject(badgeName, typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(subHudTransform, false);
            badgeTf = badgeObj.transform;
        }

        RectTransform badgeRt = badgeTf as RectTransform;
        if (badgeRt != null)
        {
            badgeRt.anchorMin = new Vector2(xMin, 0f);
            badgeRt.anchorMax = new Vector2(xMax, 1f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;
            badgeRt.localScale = Vector3.one;
        }

        Image badgeImg = badgeTf.GetComponent<Image>();
        if (badgeImg == null)
        {
            badgeImg = badgeTf.gameObject.AddComponent<Image>();
        }

        if (hudPillPuffy != null)
        {
            badgeImg.sprite = hudPillPuffy;
            badgeImg.type = hudPillPuffy.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            badgeImg.pixelsPerUnitMultiplier = 2.05f;
            badgeImg.color = Color.white;
        }
        else
        {
            badgeImg.color = new Color(0.97f, 0.99f, 1.00f, 0.94f);
        }
        badgeImg.raycastTarget = false;

        if (targetText != null)
        {
            targetText.transform.SetParent(badgeTf, false);
            RectTransform textRt = targetText.rectTransform;
            textRt.anchorMin = new Vector2(0.08f, 0.14f);
            textRt.anchorMax = new Vector2(0.92f, 0.90f);
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            textRt.localScale = Vector3.one;

            if (targetText.font == null && fallbackFont != null) targetText.font = fallbackFont;
            targetText.color = ValueNavy;
            targetText.fontStyle = FontStyles.Bold;
            targetText.alignment = TextAlignmentOptions.Center;
            targetText.enableAutoSizing = true;
            targetText.fontSizeMin = 24f;
            targetText.fontSizeMax = 38f;
            targetText.textWrappingMode = TextWrappingModes.NoWrap;
            targetText.raycastTarget = false;
        }
    }

    private static void StyleHudActionButton(
        Transform btnTransform,
        Sprite puffySprite,
        TMP_FontAsset fallbackFont,
        float anchoredX,
        float buttonSize,
        float maxFontSize)
    {
        if (btnTransform == null)
        {
            return;
        }

        if (btnTransform is RectTransform btnRt)
        {
            btnRt.anchorMin = new Vector2(0f, 0.5f);
            btnRt.anchorMax = new Vector2(0f, 0.5f);
            btnRt.pivot = new Vector2(0f, 0.5f);
            btnRt.anchoredPosition = new Vector2(anchoredX, 0f);
            btnRt.sizeDelta = new Vector2(buttonSize, buttonSize);
        }

        Image img = btnTransform.GetComponent<Image>();
        if (img != null && puffySprite != null)
        {
            img.sprite = puffySprite;
            img.type = puffySprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            // 140x140 kare HUD butonunda 9-slice kenarlarını ezmeden keskin Block Blast köşeleri koru
            img.pixelsPerUnitMultiplier = 1.75f;
            img.color = Color.white;
        }

        TextMeshProUGUI label = btnTransform.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            if (label.font == null && fallbackFont != null)
            {
                label.font = fallbackFont;
            }

            RectTransform rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 10f);
            rt.offsetMax = new Vector2(-8f, -4f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 30f;
            label.fontSizeMax = maxFontSize;
            label.alignment = TextAlignmentOptions.Center;
            BlockBlastButtonLabelStyle.ApplyCrispShadow(label);
        }
    }

    private static Transform FindCard(Transform root, string primaryPath, string fallbackName)
    {
        Transform found = root.Find(primaryPath);
        if (found != null)
        {
            return found;
        }

        return root.Find(fallbackName);
    }

    private static TextMeshProUGUI FindChildText(Transform parent, string nameA, string nameB, string nameC)
    {
        Transform t = parent.Find(nameA);
        if (t == null) t = parent.Find(nameB);
        if (t == null) t = parent.Find(nameC);
        return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
    }
}
