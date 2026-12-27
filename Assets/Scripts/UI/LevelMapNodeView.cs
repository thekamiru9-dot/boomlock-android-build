using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Haritadaki seviye düğümlerinin kullanacağı sprite referanslarını tek yapıda toplar.
/// Herhangi bir sprite boş bırakılırsa fallbackCircleSprite ile renkli seramik görünüm çizilir.
/// </summary>
public struct LevelMapSprites
{
    public Sprite unlockedSprite;
    public Sprite activeSprite;
    public Sprite completedSprite;
    public Sprite lockedSprite;
    public Sprite milestoneSprite;
    public Sprite lockIconSprite;
    public Sprite starFilledSprite;
    public Sprite starEmptySprite;
    public Sprite fallbackCircleSprite;
}

/// <summary>
/// Seviye haritasındaki tek bir düğüm (level node) görünümü.
/// Kilitli, açık, tamamlanmış (0-3 yıldızlı), aktif (nabız halkalı) ve dönüm noktası durumlarını
/// alt objeleri yeniden oluşturmadan temizce günceller.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class LevelMapNodeView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
{
    private const float BaseTouchTargetSize = 116f;
    private const float ActiveTouchTargetSize = 136f;
    private const float MilestoneTouchTargetSize = 128f;
    private const float DragClickCancelDistanceSq = 18f * 18f;

    // Yedek seramik renk paleti (özel sprite yoksa kullanılır)
    private static readonly Color LockedDiscTint = new Color(0.79f, 0.83f, 0.90f, 1f);
    private static readonly Color UnlockedDiscTint = new Color(0.95f, 0.98f, 1.00f, 1f);
    private static readonly Color CompletedDiscTint = new Color(0.19f, 0.78f, 0.60f, 1f);
    private static readonly Color ActiveDiscTint = new Color(0.08f, 0.73f, 0.52f, 1f);
    private static readonly Color MilestoneDiscTint = new Color(0.56f, 0.36f, 0.86f, 1f);
    private static readonly Color MilestoneCompletedTint = new Color(0.94f, 0.67f, 0.16f, 1f);
    private static readonly Color ActiveHaloTint = new Color(0.12f, 0.84f, 0.62f, 0.45f);
    private static readonly Color MilestoneHaloTint = new Color(0.99f, 0.72f, 0.22f, 0.52f);
    private static readonly Color DarkLabelColor = new Color(0.15f, 0.20f, 0.30f, 1f);
    private static readonly Color LockedLabelColor = new Color(0.41f, 0.46f, 0.56f, 0.92f);
    private static readonly Color LabelShadowColor = new Color(0.09f, 0.14f, 0.24f, 0.42f);
    private static readonly Color EmptyStarTint = new Color(0.20f, 0.26f, 0.38f, 0.42f);
    private static readonly Color FilledStarTint = new Color(1.00f, 0.80f, 0.18f, 1f);
    private static readonly Color ShadowDiscTint = new Color(0.09f, 0.15f, 0.29f, 0.23f);

    private RectTransform rootRect;
    private Image hitAreaImage;
    private RectTransform visualRoot;
    private RectTransform pulseHaloRect;
    private Image pulseHaloImage;
    private Image shadowDiscImage;
    private Image discImage;
    private Image glossRimImage;
    private Image milestonePipImage;
    private Image lockIconImage;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI levelShadowText;
    private RectTransform starsRoot;
    private Image[] starImages;

    private int levelNumber;
    private bool isUnlocked;
    private bool isCurrent;
    private bool isMilestone;
    private Action<int> clickCallback;
    private bool visualBuilt;

    private Vector3 stateBaseScale = Vector3.one;
    private Coroutine bounceRoutine;
    private bool isPressed;
    private Vector2 pointerDownScreenPos;

    public int LevelNumber => levelNumber;
    public bool IsCurrent => isCurrent;

    /// <summary>
    /// Düğümü kurar veya mevcut alt nesneleri yeniden oluşturmadan görünümünü günceller.
    /// </summary>
    public void Setup(
        int level,
        bool unlocked,
        bool current,
        bool milestone,
        int stars,
        LevelMapSprites sprites,
        TMP_FontAsset font,
        Action<int> onClicked)
    {
        EnsureVisualTree(font);

        levelNumber = level;
        isUnlocked = unlocked;
        isCurrent = current;
        isMilestone = milestone;
        clickCallback = onClicked;

        // Dokunma alanı en az 116x116 olmalı
        float touchSize = current
            ? ActiveTouchTargetSize
            : (milestone ? MilestoneTouchTargetSize : BaseTouchTargetSize);
        rootRect.sizeDelta = new Vector2(touchSize, touchSize);

        // Durum bazlı ölçek
        float scale = 1.0f;
        if (current)
        {
            scale = 1.18f;
        }
        else if (milestone)
        {
            scale = 1.12f;
        }
        else if (!unlocked)
        {
            scale = 0.92f;
        }

        stateBaseScale = Vector3.one * scale;
        visualRoot.localScale = stateBaseScale;
        StopActiveBounce();
        isPressed = false;

        // Disk sprite ve rengi
        Sprite fallback = sprites.fallbackCircleSprite;
        Sprite chosenSprite;
        Color chosenTint;
        bool usingCustomSprite;

        if (!unlocked)
        {
            usingCustomSprite = sprites.lockedSprite != null;
            chosenSprite = usingCustomSprite ? sprites.lockedSprite : fallback;
            chosenTint = usingCustomSprite ? Color.white : LockedDiscTint;
        }
        else if (current)
        {
            usingCustomSprite = sprites.activeSprite != null;
            chosenSprite = usingCustomSprite ? sprites.activeSprite : fallback;
            chosenTint = usingCustomSprite ? Color.white : ActiveDiscTint;
        }
        else if (milestone)
        {
            usingCustomSprite = sprites.milestoneSprite != null;
            chosenSprite = usingCustomSprite ? sprites.milestoneSprite : fallback;
            chosenTint = usingCustomSprite ? Color.white : (stars > 0 ? MilestoneCompletedTint : MilestoneDiscTint);
        }
        else if (stars > 0)
        {
            usingCustomSprite = sprites.completedSprite != null;
            chosenSprite = usingCustomSprite ? sprites.completedSprite : fallback;
            chosenTint = usingCustomSprite ? Color.white : CompletedDiscTint;
        }
        else
        {
            usingCustomSprite = sprites.unlockedSprite != null;
            chosenSprite = usingCustomSprite ? sprites.unlockedSprite : fallback;
            chosenTint = usingCustomSprite ? Color.white : UnlockedDiscTint;
        }

        discImage.sprite = chosenSprite;
        discImage.color = chosenTint;
        discImage.preserveAspect = true;

        shadowDiscImage.sprite = fallback;
        shadowDiscImage.color = ShadowDiscTint;

        // Yedek daire kullanıldığında üst porselen parlama vurgusunu göster
        glossRimImage.sprite = fallback;
        glossRimImage.gameObject.SetActive(!usingCustomSprite);
        glossRimImage.color = !unlocked
            ? new Color(1f, 1f, 1f, 0.20f)
            : new Color(1f, 1f, 1f, 0.30f);

        // Nabız halkası yalnızca aktif (current) düğümde görünür
        pulseHaloImage.sprite = fallback;
        pulseHaloImage.color = milestone ? MilestoneHaloTint : ActiveHaloTint;
        pulseHaloRect.gameObject.SetActive(current);
        if (current)
        {
            pulseHaloRect.localScale = Vector3.one * 1.15f;
        }

        // Dönüm noktası üst rozet noktası
        milestonePipImage.sprite = sprites.starFilledSprite != null ? sprites.starFilledSprite : fallback;
        milestonePipImage.color = sprites.starFilledSprite != null ? Color.white : FilledStarTint;
        milestonePipImage.gameObject.SetActive(milestone && unlocked && !current);

        // Font ve seviye numarası
        if (font != null)
        {
            if (levelText.font != font) levelText.font = font;
            if (levelShadowText.font != font) levelShadowText.font = font;
        }

        string labelStr = level.ToString();
        levelText.text = labelStr;
        levelShadowText.text = labelStr;

        if (!unlocked)
        {
            // Kilitli düğümde üstte asma kilit, altında sade küçük numara
            lockIconImage.gameObject.SetActive(true);
            lockIconImage.sprite = sprites.lockIconSprite != null ? sprites.lockIconSprite : fallback;
            lockIconImage.color = new Color(0.46f, 0.54f, 0.67f, 0.96f);
            lockIconImage.preserveAspect = true;

            levelText.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            levelText.fontSize = 21f;
            levelText.color = LockedLabelColor;
            levelShadowText.gameObject.SetActive(false);
        }
        else
        {
            lockIconImage.gameObject.SetActive(false);

            bool useLightText = current || milestone || stars > 0;
            float numberY = stars > 0 && !current ? 8f : 3f;
            float fontSize = current ? 42f : (level >= 100 ? 31f : 36f);

            levelText.rectTransform.anchoredPosition = new Vector2(0f, numberY);
            levelText.fontSize = fontSize;
            levelText.color = useLightText ? Color.white : DarkLabelColor;

            levelShadowText.gameObject.SetActive(useLightText);
            if (useLightText)
            {
                levelShadowText.rectTransform.anchoredPosition = new Vector2(0f, numberY - 3f);
                levelShadowText.fontSize = fontSize;
                levelShadowText.color = LabelShadowColor;
            }
        }

        // Yıldız yuvaları (tamamlanan seviyelerde alt yay şeklinde 3 yıldız)
        bool showStars = unlocked && stars > 0;
        starsRoot.gameObject.SetActive(showStars);
        if (showStars)
        {
            int clampedStars = Mathf.Clamp(stars, 0, 3);
            for (int i = 0; i < 3; i++)
            {
                bool earned = i < clampedStars;
                Image starImg = starImages[i];

                if (earned)
                {
                    starImg.sprite = sprites.starFilledSprite != null ? sprites.starFilledSprite : fallback;
                    starImg.color = sprites.starFilledSprite != null ? Color.white : FilledStarTint;
                }
                else
                {
                    starImg.sprite = sprites.starEmptySprite != null
                        ? sprites.starEmptySprite
                        : (sprites.starFilledSprite != null ? sprites.starFilledSprite : fallback);
                    starImg.color = sprites.starEmptySprite != null ? new Color(1f, 1f, 1f, 0.85f) : EmptyStarTint;
                }

                starImg.preserveAspect = true;
            }
        }
    }

    /// <summary>
    /// Aktif düğümün arkasındaki nabız halkasını tek merkezden (LevelMapController.Update) günceller.
    /// </summary>
    public void SetPulsePhase(float phase)
    {
        if (!isCurrent || pulseHaloRect == null || pulseHaloImage == null)
        {
            return;
        }

        float wave = 0.5f + 0.5f * Mathf.Sin(phase);
        float scale = Mathf.Lerp(1.10f, 1.46f, wave);
        pulseHaloRect.localScale = new Vector3(scale, scale, 1f);

        Color baseCol = isMilestone ? MilestoneHaloTint : ActiveHaloTint;
        baseCol.a = Mathf.Lerp(0.56f, 0.14f, wave);
        pulseHaloImage.color = baseCol;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!visualBuilt)
        {
            return;
        }

        pointerDownScreenPos = eventData.position;
        isPressed = true;

        // Açık düğüme parmak değdiği anda hafif dokunsal titreşim ver.
        if (isUnlocked && (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled))
        {
            HapticsManager.PlayLight();
        }

        float pressedFactor = isUnlocked ? 0.90f : 0.96f;
        StartBounce(PlayScaleRoutine(stateBaseScale * pressedFactor, 0.06f));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed)
        {
            return;
        }

        isPressed = false;
        PlayReleaseBounce();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPressed)
        {
            return;
        }

        isPressed = false;
        PlayReleaseBounce();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // ScrollRect sürükleme hareketi düğüm üzerinde başladıysa yanlışlıkla seviye açma
        if (eventData.dragging)
        {
            return;
        }

        if ((eventData.position - pointerDownScreenPos).sqrMagnitude > DragClickCancelDistanceSq)
        {
            return;
        }

        if (!isUnlocked)
        {
            // Kilitli düğüme dokunulduğunda nazik uyarı titreşimi ver.
            if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
            {
                HapticsManager.PlayWarning();
            }
            return;
        }

        // Ses çiftlenmesin; GameManager.StartLevel zaten PlayTap() çalar
        clickCallback?.Invoke(levelNumber);
    }

    private void OnDisable()
    {
        StopActiveBounce();
        if (visualRoot != null)
        {
            visualRoot.localScale = stateBaseScale;
        }
        isPressed = false;
    }

    private void EnsureVisualTree(TMP_FontAsset font)
    {
        if (visualBuilt)
        {
            return;
        }

        rootRect = GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(BaseTouchTargetSize, BaseTouchTargetSize);

        // Şeffaf dokunma alanı (kaydırma ve tıklama olayları ScrollRect'e düzgün akar)
        hitAreaImage = GetComponent<Image>();
        if (hitAreaImage == null)
        {
            hitAreaImage = gameObject.AddComponent<Image>();
        }
        hitAreaImage.color = new Color(1f, 1f, 1f, 0f);
        hitAreaImage.raycastTarget = true;

        // Nabız halkası (diskin arkasında)
        pulseHaloRect = CreateChildRect("PulseHalo", rootRect);
        pulseHaloRect.sizeDelta = new Vector2(106f, 106f);
        pulseHaloImage = pulseHaloRect.gameObject.AddComponent<Image>();
        pulseHaloImage.raycastTarget = false;
        pulseHaloRect.gameObject.SetActive(false);

        // Alt gölge diski
        RectTransform shadowRect = CreateChildRect("ShadowDisc", rootRect);
        shadowRect.sizeDelta = new Vector2(96f, 92f);
        shadowRect.anchoredPosition = new Vector2(0f, -8f);
        shadowDiscImage = shadowRect.gameObject.AddComponent<Image>();
        shadowDiscImage.raycastTarget = false;

        // Ölçeklenen görsel gövde
        visualRoot = CreateChildRect("VisualRoot", rootRect);
        visualRoot.sizeDelta = new Vector2(104f, 104f);

        // Ana seramik disk
        RectTransform discRect = CreateChildRect("Disc", visualRoot);
        discRect.sizeDelta = new Vector2(100f, 100f);
        discImage = discRect.gameObject.AddComponent<Image>();
        discImage.raycastTarget = false;

        // Yedek daireler için yumuşak parlama vurgusu
        RectTransform glossRect = CreateChildRect("GlossRim", visualRoot);
        glossRect.sizeDelta = new Vector2(64f, 28f);
        glossRect.anchoredPosition = new Vector2(0f, 26f);
        glossRimImage = glossRect.gameObject.AddComponent<Image>();
        glossRimImage.raycastTarget = false;

        // Dönüm noktası üst altın yıldız işareti
        RectTransform pipRect = CreateChildRect("MilestonePip", visualRoot);
        pipRect.sizeDelta = new Vector2(26f, 26f);
        pipRect.anchoredPosition = new Vector2(0f, 48f);
        milestonePipImage = pipRect.gameObject.AddComponent<Image>();
        milestonePipImage.raycastTarget = false;
        pipRect.gameObject.SetActive(false);

        // Kilit simgesi
        RectTransform lockRect = CreateChildRect("LockIcon", visualRoot);
        lockRect.sizeDelta = new Vector2(40f, 40f);
        lockRect.anchoredPosition = new Vector2(0f, 10f);
        lockIconImage = lockRect.gameObject.AddComponent<Image>();
        lockIconImage.raycastTarget = false;
        lockRect.gameObject.SetActive(false);

        // Seviye numarası gölgesi (ek materyal ayırmamak için ikinci hafif metin)
        levelShadowText = CreateLabel("LevelShadow", visualRoot, font);
        levelShadowText.color = LabelShadowColor;

        // Seviye numarası
        levelText = CreateLabel("LevelLabel", visualRoot, font);
        levelText.color = DarkLabelColor;

        // Alt yay yıldız yuvaları (sol - orta - sağ)
        starsRoot = CreateChildRect("StarsRoot", visualRoot);
        starsRoot.sizeDelta = new Vector2(96f, 36f);
        starsRoot.anchoredPosition = new Vector2(0f, -38f);

        starImages = new Image[3];
        Vector2[] starPositions =
        {
            new Vector2(-28f, 4f),
            new Vector2(0f, -3f),
            new Vector2(28f, 4f)
        };
        float[] starSizes = { 26f, 32f, 26f };
        float[] starRotations = { 16f, 0f, -16f };

        for (int i = 0; i < 3; i++)
        {
            RectTransform starRect = CreateChildRect($"Star_{i}", starsRoot);
            starRect.anchoredPosition = starPositions[i];
            starRect.sizeDelta = new Vector2(starSizes[i], starSizes[i]);
            starRect.localRotation = Quaternion.Euler(0f, 0f, starRotations[i]);

            Image img = starRect.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            starImages[i] = img;
        }

        starsRoot.gameObject.SetActive(false);
        visualBuilt = true;
    }

    private void PlayReleaseBounce()
    {
        if (!isActiveAndEnabled)
        {
            if (visualRoot != null)
            {
                visualRoot.localScale = stateBaseScale;
            }
            return;
        }

        float overshoot = isUnlocked ? 1.07f : 1.02f;
        StartBounce(PlayReleaseRoutine(stateBaseScale * overshoot, stateBaseScale));
    }

    private void StartBounce(IEnumerator routine)
    {
        StopActiveBounce();
        if (isActiveAndEnabled)
        {
            bounceRoutine = StartCoroutine(routine);
        }
    }

    private void StopActiveBounce()
    {
        if (bounceRoutine != null)
        {
            StopCoroutine(bounceRoutine);
            bounceRoutine = null;
        }
    }

    private IEnumerator PlayScaleRoutine(Vector3 target, float duration)
    {
        Vector3 start = visualRoot.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);
            visualRoot.localScale = Vector3.LerpUnclamped(start, target, eased);
            yield return null;
        }

        visualRoot.localScale = target;
        bounceRoutine = null;
    }

    private IEnumerator PlayReleaseRoutine(Vector3 peak, Vector3 settled)
    {
        Vector3 start = visualRoot.localScale;
        float elapsed = 0f;
        const float firstDur = 0.08f;
        const float secondDur = 0.09f;

        while (elapsed < firstDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / firstDur);
            float eased = 1f - (1f - t) * (1f - t);
            visualRoot.localScale = Vector3.LerpUnclamped(start, peak, eased);
            yield return null;
        }

        visualRoot.localScale = peak;
        elapsed = 0f;

        while (elapsed < secondDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / secondDur);
            float eased = t * (2f - t);
            visualRoot.localScale = Vector3.LerpUnclamped(peak, settled, eased);
            yield return null;
        }

        visualRoot.localScale = settled;
        bounceRoutine = null;
    }

    private static RectTransform CreateChildRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static TextMeshProUGUI CreateLabel(string name, Transform parent, TMP_FontAsset font)
    {
        RectTransform rt = CreateChildRect(name, parent);
        rt.sizeDelta = new Vector2(96f, 60f);

        TextMeshProUGUI label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            label.font = font;
        }

        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.fontSize = 36f;
        label.raycastTarget = false;
        return label;
    }
}
