using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BoomLock Mobile için sıfır görsel gürültülü, karartma perdesiz 3B akıllı öğretici kontrolcüsü.
/// Seviye 1 (Köprü Sürükle -> Kristale Dokun), Seviye 18 (İlk Kilitli/Kabuklu Kristal) ve
/// Seviye 48 (İlk Portal) için dinamik 3B el animasyonu, beyaz dokunma halkası (ripple),
/// hafif sürükleme izi ve çerçevesiz kısa Türkçe yönlendirme sunar.
/// Tüm görsellerde raycastTarget = false; Update/LateUpdate içinde sıfır GC tahsisi yapar.
/// </summary>
public class TutorialHandController : MonoBehaviour
{
    public const string PrefKeyLevel1Done = "BoomLock_Tutorial_L1_Done";
    public const string PrefKeyLevel18Done = "BoomLock_Tutorial_L18_Done";
    public const string PrefKeyLevel48Done = "BoomLock_Tutorial_L48_Done";

    private const float DragLoopDuration = 1.35f;
    private const float TapLoopDuration = 1.10f;
    private const int TrailDotCount = 4;

    private static readonly Color HandShadowColor = new Color(0.06f, 0.12f, 0.24f, 0.28f);
    private static readonly Vector2 HandShadowOffset = new Vector2(10f, -14f);
    private static readonly Color PromptNavyColor = new Color32(27, 42, 74, 255); // #1B2A4A
    private static readonly Color PromptOutlineColor = new Color(1f, 1f, 1f, 0.96f);
    private static readonly Color PromptUnderlayColor = new Color(0.06f, 0.12f, 0.24f, 0.30f);

    private GameManager gameManager;
    private BridgePuzzleManager puzzleManager;
    private GridManager gridManager;
    private Camera worldCamera;
    private Canvas parentCanvas;
    private TMP_FontAsset sharedFont;

    private Sprite handSprite;
    private Sprite ringSprite;
    private Sprite speechBubbleSprite;
    private Vector2 fingerTipPivot = new Vector2(0.24f, 0.79f);

    // Prosedürel yedek dokular (OnDestroy'da temizlenir)
    private Texture2D fallbackRingTexture;
    private Sprite fallbackRingSprite;
    private Texture2D fallbackDotTexture;
    private Sprite fallbackDotSprite;

    // UI hiyerarşisi (tamamı raycastTarget = false, blocksRaycasts = false)
    private RectTransform overlayRect;
    private CanvasGroup overlayGroup;
    private RectTransform handRect;
    private Image handImage;
    private RectTransform handShadowRect;
    private Image handShadowImage;
    private RectTransform rippleRect;
    private Image rippleImage;
    private RectTransform[] trailRects;
    private Image[] trailImages;
    private RectTransform promptBubbleRect;
    private Image promptBubbleImage;
    private RectTransform promptRect;
    private TextMeshProUGUI promptText;
    private Material promptFontMaterial;
    private RectTransform subHudRect;
    private readonly Vector3[] hudCorners = new Vector3[4];

    private bool isBuilt;
    private bool isTutorialActive;
    private bool completedThisAttempt;
    private bool isStepDirty;
    private bool currentIsTap;
    private int activeTutorialLevel;
    private Vector2Int currentFromCell;
    private Vector2Int currentToCell;
    private string currentPromptString = string.Empty;
    private float animClock;
    private float fadeAlpha;

    public bool IsTutorialVisible => isTutorialActive && fadeAlpha > 0.05f;
    public bool CurrentIsTap => currentIsTap;
    public Vector2Int CurrentFromCell => currentFromCell;
    public Vector2Int CurrentToCell => currentToCell;

    /// <summary>
    /// GameUIManager tarafından çağrılır; 3B el sprite'ı, parmak ucu UV pivotu, ripple halkası ve fontu bağlar.
    /// </summary>
    public void ConfigureAndBuild(
        Transform canvasParent,
        GameManager gm,
        BridgePuzzleManager bpm,
        GridManager grid,
        TMP_FontAsset font,
        Sprite hand3dSprite,
        Sprite tapRingSprite,
        Vector2 tipNormalizedUv,
        Sprite speechBubble = null)
    {
        gameManager = gm != null ? gm : FindFirstObjectByType<GameManager>();
        puzzleManager = bpm != null ? bpm : FindFirstObjectByType<BridgePuzzleManager>();
        gridManager = grid != null ? grid : FindFirstObjectByType<GridManager>();
        sharedFont = font != null ? font : TMP_Settings.defaultFontAsset;

        if (hand3dSprite != null)
        {
            handSprite = hand3dSprite;
        }
        if (tapRingSprite != null)
        {
            ringSprite = tapRingSprite;
        }
        if (speechBubble != null)
        {
            speechBubbleSprite = speechBubble;
        }

        fingerTipPivot = new Vector2(
            Mathf.Clamp01(tipNormalizedUv.x),
            Mathf.Clamp01(tipNormalizedUv.y));

        if (!isBuilt && canvasParent != null)
        {
            BuildOverlayHierarchy(canvasParent);
            isBuilt = true;
        }
        else if (isBuilt)
        {
            ApplyVisualReferences();
        }

        UnsubscribeEvents();
        SubscribeEvents();
        RefreshTutorialForCurrentState();
    }

    /// <summary>
    /// Test veya yeni oyuncu profili için öğretici kayıt anahtarlarını sıfırlar.
    /// </summary>
    public static void ResetAllTutorials()
    {
        PlayerPrefs.DeleteKey(PrefKeyLevel1Done);
        PlayerPrefs.DeleteKey(PrefKeyLevel18Done);
        PlayerPrefs.DeleteKey(PrefKeyLevel48Done);
        PlayerPrefs.Save();
    }

    private void OnEnable()
    {
        if (isBuilt)
        {
            SubscribeEvents();
            RefreshTutorialForCurrentState();
        }
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();

        if (fallbackRingSprite != null) Destroy(fallbackRingSprite);
        if (fallbackRingTexture != null) Destroy(fallbackRingTexture);
        if (fallbackDotSprite != null) Destroy(fallbackDotSprite);
        if (fallbackDotTexture != null) Destroy(fallbackDotTexture);
        if (promptFontMaterial != null) Destroy(promptFontMaterial);
    }

    private void SubscribeEvents()
    {
        if (gameManager != null)
        {
            gameManager.OnGameStateChanged += HandleGameStateChanged;
            gameManager.OnLevelChanged += HandleLevelChanged;
        }

        if (puzzleManager != null)
        {
            puzzleManager.OnBridgeMoved += HandleBoardSettled;
            puzzleManager.OnDataNodeDestroyed += HandleDataNodeDestroyed;
            puzzleManager.OnAllDataNodesDelivered += HandleAllDataNodesDelivered;
            puzzleManager.OnLockedDataCracked += HandleLockedDataCracked;
            puzzleManager.OnPortalWarped += HandlePortalWarped;
        }
    }

    private void UnsubscribeEvents()
    {
        if (gameManager != null)
        {
            gameManager.OnGameStateChanged -= HandleGameStateChanged;
            gameManager.OnLevelChanged -= HandleLevelChanged;
        }

        if (puzzleManager != null)
        {
            puzzleManager.OnBridgeMoved -= HandleBoardSettled;
            puzzleManager.OnDataNodeDestroyed -= HandleDataNodeDestroyed;
            puzzleManager.OnAllDataNodesDelivered -= HandleAllDataNodesDelivered;
            puzzleManager.OnLockedDataCracked -= HandleLockedDataCracked;
            puzzleManager.OnPortalWarped -= HandlePortalWarped;
        }
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (state == GameState.Playing)
        {
            if (!completedThisAttempt)
            {
                RefreshTutorialForCurrentState();
            }
        }
        else
        {
            HideImmediately();
        }
    }

    private void HandleLevelChanged(int level)
    {
        completedThisAttempt = false;
        RefreshTutorialForCurrentState();
    }

    private void HandleBoardSettled()
    {
        if (isTutorialActive)
        {
            isStepDirty = true;
        }
    }

    private void HandleDataNodeDestroyed(Vector2Int pos, int remaining, bool usedExtendedBridge)
    {
        if (!isTutorialActive)
        {
            return;
        }

        // Seviye 1'de ilk kristal kırılınca kapanma: tüm kristaller temizlenip bölüm bitene kadar devam et!
        if (activeTutorialLevel == 1)
        {
            if (remaining <= 0)
            {
                CompleteActiveTutorial();
            }
            else
            {
                isStepDirty = true;
            }
            return;
        }

        isStepDirty = true;
    }

    private void HandleAllDataNodesDelivered()
    {
        if (isTutorialActive)
        {
            CompleteActiveTutorial();
        }
    }

    private void HandleLockedDataCracked(Vector2Int pos)
    {
        if (isTutorialActive && activeTutorialLevel == 18)
        {
            CompleteActiveTutorial();
        }
        else if (isTutorialActive)
        {
            isStepDirty = true;
        }
    }

    private void HandlePortalWarped()
    {
        if (isTutorialActive && activeTutorialLevel == 48)
        {
            CompleteActiveTutorial();
        }
        else if (isTutorialActive)
        {
            isStepDirty = true;
        }
    }

    private void CompleteActiveTutorial()
    {
        // Yalnızca bu bölüm denemesi için öğreticiyi temizce kapat (kalıcı PlayerPrefs kilidi yok;
        // bölüme tekrar girilince veya yeniden başlatılınca öğretici baştan başlar).
        completedThisAttempt = true;
        isTutorialActive = false;
        activeTutorialLevel = 0;
        HideImmediately();
    }

    /// <summary>
    /// Aktif seviye için öğreticinin gösterilmesi gerekip gerekmediğini değerlendirir.
    /// Öğretici bulunan bölümlerde (1, 18, 48) her girişte ve her yeniden başlatmada baştan başlar.
    /// </summary>
    public void RefreshTutorialForCurrentState()
    {
        if (!isBuilt || gameManager == null || puzzleManager == null || gridManager == null)
        {
            HideImmediately();
            return;
        }

        if (gameManager.CurrentState != GameState.Playing)
        {
            isTutorialActive = false;
            activeTutorialLevel = 0;
            HideImmediately();
            return;
        }

        int level = gameManager.CurrentLevel;
        if (!IsTutorialLevel(level))
        {
            isTutorialActive = false;
            activeTutorialLevel = 0;
            HideImmediately();
            return;
        }

        activeTutorialLevel = level;
        isTutorialActive = true;
        isStepDirty = true;
        animClock = 0f;

        RecomputeTutorialStep();
    }

    private static bool IsTutorialLevel(int level)
    {
        return level == 1 || level == 18 || level == 48;
    }

    private void RecomputeTutorialStep()
    {
        isStepDirty = false;
        if (!isTutorialActive || puzzleManager == null)
        {
            return;
        }

        if (!puzzleManager.TryGetTutorialStep(activeTutorialLevel, out bool isTap, out Vector2Int fromCell, out Vector2Int toCell))
        {
            isTutorialActive = false;
            HideImmediately();
            return;
        }

        bool stepChanged = (isTap != currentIsTap) || (fromCell != currentFromCell) || (toCell != currentToCell);
        currentIsTap = isTap;
        currentFromCell = fromCell;
        currentToCell = toCell;

        if (stepChanged)
        {
            animClock = 0f;
        }

        string nextPrompt = ResolvePromptText(activeTutorialLevel, currentIsTap, currentFromCell);
        if (promptText != null && nextPrompt != currentPromptString)
        {
            currentPromptString = nextPrompt;
            promptText.text = nextPrompt;
        }
    }

    private string ResolvePromptText(int level, bool isTap, Vector2Int tapCell)
    {
        if (level == 18)
        {
            return "Kabuğu kırmak için vur!";
        }

        if (level == 48)
        {
            return "Portala sürükle ve ışınlan!";
        }

        if (isTap)
        {
            if (puzzleManager != null)
            {
                puzzleManager.PreviewPullPath(tapCell, out bool reachesTarget, out bool swapWithBridge);
                if (!reachesTarget && swapWithBridge)
                {
                    return "Kristale dokun ve hizaya kaydır!";
                }
            }
            return "Kristale dokun ve fırlat!";
        }

        return "Köprüyü hizaya sürükle!";
    }

    private void LateUpdate()
    {
        if (!isBuilt || overlayGroup == null)
        {
            return;
        }

        bool shouldShow = isTutorialActive
            && handSprite != null
            && gameManager != null
            && puzzleManager != null
            && gridManager != null
            && gameManager.CurrentState == GameState.Playing
            && !gameManager.IsModalFrozen
            && !puzzleManager.IsAnimating
            && !puzzleManager.IsDragging;

        if (!shouldShow)
        {
            if (fadeAlpha > 0f || overlayRect.gameObject.activeSelf)
            {
                fadeAlpha = 0f;
                overlayGroup.alpha = 0f;
                overlayRect.gameObject.SetActive(false);
            }
            return;
        }

        if (isStepDirty)
        {
            RecomputeTutorialStep();
            if (!isTutorialActive)
            {
                return;
            }
        }

        if (!overlayRect.gameObject.activeSelf)
        {
            overlayRect.gameObject.SetActive(true);
        }

        if (!TryProjectCellToOverlay(currentFromCell, out Vector2 fromLocal)
            || !TryProjectCellToOverlay(currentToCell, out Vector2 toLocal))
        {
            return;
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        fadeAlpha = Mathf.MoveTowards(fadeAlpha, 1f, dt * 6.5f);
        overlayGroup.alpha = fadeAlpha;

        // El boyutunu hücre ölçeğine orantıla (5x5 ve 7x7'de dengeli boyut)
        float handSize = ComputeAdaptiveHandSize();
        handRect.sizeDelta = new Vector2(handSize, handSize);
        handShadowRect.sizeDelta = new Vector2(handSize, handSize);

        // Kutusuz Türkçe yönlendirme metnini ızgaranın hemen üstüne ferah boşlukla yerleştir
        UpdatePromptPosition();

        if (currentIsTap)
        {
            AnimateTapLoop(dt, fromLocal);
        }
        else
        {
            AnimateDragLoop(dt, fromLocal, toLocal);
        }
    }

    private void AnimateTapLoop(float dt, Vector2 targetLocal)
    {
        animClock = (animClock + dt) % TapLoopDuration;
        float t = animClock / TapLoopDuration;

        // 0.00..0.30 basma (1.0 -> 0.85), 0.30..0.66 kalkış (0.85 -> 1.0), 0.66..1.00 sakin bekleme
        float scale;
        float pressOffsetY;
        if (t < 0.30f)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / 0.30f);
            scale = Mathf.Lerp(1.0f, 0.85f, p);
            pressOffsetY = Mathf.Lerp(10f, 0f, p);
        }
        else if (t < 0.66f)
        {
            float p = Mathf.SmoothStep(0f, 1f, (t - 0.30f) / 0.36f);
            scale = Mathf.Lerp(0.85f, 1.0f, p);
            pressOffsetY = Mathf.Lerp(0f, 10f, p);
        }
        else
        {
            scale = 1.0f;
            pressOffsetY = 10f;
        }

        Vector2 handPos = new Vector2(targetLocal.x, targetLocal.y + pressOffsetY);
        handRect.anchoredPosition = handPos;
        handRect.localScale = new Vector3(scale, scale, 1f);
        handImage.color = Color.white;

        handShadowRect.anchoredPosition = handPos + HandShadowOffset * scale;
        handShadowRect.localScale = new Vector3(scale, scale, 1f);
        handShadowImage.color = HandShadowColor;

        // Basma anında genişleyen ince beyaz ripple halkası (0.18..0.65)
        if (t >= 0.18f && t <= 0.68f)
        {
            float rt = (t - 0.18f) / 0.50f;
            float easedRt = 1f - (1f - rt) * (1f - rt);
            float diameter = Mathf.Lerp(38f, 134f, easedRt);
            rippleRect.anchoredPosition = targetLocal;
            rippleRect.sizeDelta = new Vector2(diameter, diameter);
            rippleImage.color = new Color(1f, 1f, 1f, (1f - rt) * 0.72f);
            if (!rippleRect.gameObject.activeSelf) rippleRect.gameObject.SetActive(true);
        }
        else if (rippleRect.gameObject.activeSelf)
        {
            rippleRect.gameObject.SetActive(false);
        }

        // Dokunma modunda sürükleme izini gizle
        HideTrailDots();
    }

    private void AnimateDragLoop(float dt, Vector2 fromLocal, Vector2 toLocal)
    {
        animClock = (animClock + dt) % DragLoopDuration;
        float t = animClock / DragLoopDuration;

        // 0.00..0.22 basma (1.0 -> 0.92) + ripple
        // 0.22..0.74 EaseInOut kayma + hafif iz
        // 0.74..0.89 hedef üstünde kısa duruş + bırakma (0.92 -> 1.0)
        // 0.89..1.00 yumuşak fade-out -> başa dönüş
        Vector2 pos;
        float scale;
        float alpha = 1f;
        float glideT = -1f;

        if (t < 0.22f)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / 0.22f);
            pos = fromLocal;
            scale = Mathf.Lerp(1.0f, 0.92f, p);
        }
        else if (t < 0.74f)
        {
            glideT = (t - 0.22f) / 0.52f;
            float eased = Mathf.SmoothStep(0f, 1f, glideT);
            pos = Vector2.LerpUnclamped(fromLocal, toLocal, eased);
            scale = 0.92f;
        }
        else if (t < 0.89f)
        {
            float p = Mathf.SmoothStep(0f, 1f, (t - 0.74f) / 0.15f);
            pos = toLocal;
            scale = Mathf.Lerp(0.92f, 1.0f, p);
        }
        else
        {
            float p = (t - 0.89f) / 0.11f;
            pos = toLocal;
            scale = 1.0f;
            alpha = 1f - p;
        }

        handRect.anchoredPosition = pos;
        handRect.localScale = new Vector3(scale, scale, 1f);
        handImage.color = new Color(1f, 1f, 1f, alpha);

        handShadowRect.anchoredPosition = pos + HandShadowOffset * scale;
        handShadowRect.localScale = new Vector3(scale, scale, 1f);
        handShadowImage.color = new Color(HandShadowColor.r, HandShadowColor.g, HandShadowColor.b, HandShadowColor.a * alpha);

        // Başlangıç basma anında ince beyaz ripple (0.06..0.40)
        if (t >= 0.06f && t <= 0.40f)
        {
            float rt = (t - 0.06f) / 0.34f;
            float easedRt = 1f - (1f - rt) * (1f - rt);
            float diameter = Mathf.Lerp(34f, 118f, easedRt);
            rippleRect.anchoredPosition = fromLocal;
            rippleRect.sizeDelta = new Vector2(diameter, diameter);
            rippleImage.color = new Color(1f, 1f, 1f, (1f - rt) * 0.65f);
            if (!rippleRect.gameObject.activeSelf) rippleRect.gameObject.SetActive(true);
        }
        else if (rippleRect.gameObject.activeSelf)
        {
            rippleRect.gameObject.SetActive(false);
        }

        // Kayma sırasında çok hafif yarı saydam hareket izi (4 havuzlanmış nokta, sıfır GC)
        if (glideT > 0.04f && glideT < 0.98f)
        {
            for (int i = 0; i < TrailDotCount; i++)
            {
                float delayedT = glideT - (i + 1) * 0.085f;
                if (delayedT <= 0f)
                {
                    if (trailRects[i].gameObject.activeSelf) trailRects[i].gameObject.SetActive(false);
                    continue;
                }

                float easedDot = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(delayedT));
                trailRects[i].anchoredPosition = Vector2.LerpUnclamped(fromLocal, toLocal, easedDot);
                float dotSize = Mathf.Lerp(26f, 14f, i / (float)(TrailDotCount - 1));
                trailRects[i].sizeDelta = new Vector2(dotSize, dotSize);
                float dotAlpha = Mathf.Lerp(0.24f, 0.07f, i / (float)(TrailDotCount - 1)) * alpha;
                trailImages[i].color = new Color(1f, 1f, 1f, dotAlpha);
                if (!trailRects[i].gameObject.activeSelf) trailRects[i].gameObject.SetActive(true);
            }
        }
        else
        {
            HideTrailDots();
        }
    }

    private void HideTrailDots()
    {
        if (trailRects == null) return;
        for (int i = 0; i < trailRects.Length; i++)
        {
            if (trailRects[i] != null && trailRects[i].gameObject.activeSelf)
            {
                trailRects[i].gameObject.SetActive(false);
            }
        }
    }

    private float ComputeAdaptiveHandSize()
    {
        if (gridManager == null)
        {
            return 168f;
        }

        // 5x5'te ~178px, 7x7'de ~148px olacak şekilde hücre aralığına göre dengeli ölçek
        if (gridManager.Width > 1
            && TryProjectCellToOverlay(new Vector2Int(0, 0), out Vector2 p0)
            && TryProjectCellToOverlay(new Vector2Int(1, 0), out Vector2 p1))
        {
            float cellPx = Mathf.Abs(p1.x - p0.x);
            return Mathf.Clamp(cellPx * 1.18f, 134f, 196f);
        }

        return 168f;
    }

    private void UpdatePromptPosition()
    {
        if (promptBubbleRect == null || gridManager == null || overlayRect == null)
        {
            return;
        }

        // Izgaranın en üst satır merkezini projekte et ve 3B konuşma baloncuğunun kuyruğunu ızgaraya doğru hizala
        int topRow = Mathf.Max(0, gridManager.Height - 1);
        Vector2Int topCenterCell = new Vector2Int(gridManager.Width / 2, topRow);
        if (!TryProjectCellToOverlay(topCenterCell, out Vector2 topLocal))
        {
            return;
        }

        float cellPx = 150f;
        if (gridManager.Height > 1 && TryProjectCellToOverlay(new Vector2Int(gridManager.Width / 2, topRow - 1), out Vector2 belowTopLocal))
        {
            cellPx = Mathf.Abs(topLocal.y - belowTopLocal.y);
        }

        const float baseBubbleHeight = 224f;
        float gridTopY = topLocal.y + cellPx * 0.5f;
        float desiredY = gridTopY + baseBubbleHeight * 0.5f + 8f;

        // Üstteki TopHUD / SubHUD ile asla çakışmayacak güvenli tavan sınırı ve adaptif ölçek
        float halfH = overlayRect.rect.height * 0.5f;
        float hudBottomY = halfH - 310f;

        if (subHudRect != null && subHudRect.gameObject.activeInHierarchy)
        {
            subHudRect.GetWorldCorners(hudCorners);
            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? parentCanvas.worldCamera
                : null;
            Vector2 subBottomScreen = RectTransformUtility.WorldToScreenPoint(uiCam, hudCorners[0]);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, subBottomScreen, uiCam, out Vector2 subBottomLocal))
            {
                hudBottomY = subBottomLocal.y;
            }
        }

        float availableGap = Mathf.Max(120f, hudBottomY - gridTopY - 14f);
        float bubbleScale = Mathf.Clamp(availableGap / baseBubbleHeight, 0.78f, 1.0f);
        promptBubbleRect.localScale = new Vector3(bubbleScale, bubbleScale, 1f);

        float scaledHalfH = (baseBubbleHeight * bubbleScale) * 0.5f;
        float maxY = hudBottomY - scaledHalfH - 10f;
        float minY = gridTopY + scaledHalfH + 4f;
        float promptY = desiredY > maxY ? Mathf.Clamp((gridTopY + hudBottomY) * 0.5f, minY, maxY) : desiredY;

        promptBubbleRect.anchoredPosition = new Vector2(0f, promptY);
    }

    private bool TryProjectCellToOverlay(Vector2Int cell, out Vector2 localPos)
    {
        localPos = Vector2.zero;
        if (gridManager == null || overlayRect == null)
        {
            return false;
        }

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }
        if (worldCamera == null)
        {
            return false;
        }

        Vector3 worldPos = gridManager.GridToWorldPosition(cell);
        Vector3 screenPos = worldCamera.WorldToScreenPoint(worldPos);
        if (screenPos.z < 0f)
        {
            return false;
        }

        Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? parentCanvas.worldCamera
            : null;

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPos, uiCam, out localPos);
    }

    private void HideImmediately()
    {
        fadeAlpha = 0f;
        if (overlayGroup != null)
        {
            overlayGroup.alpha = 0f;
        }
        if (overlayRect != null)
        {
            overlayRect.gameObject.SetActive(false);
        }
    }

    private void BuildOverlayHierarchy(Transform canvasParent)
    {
        parentCanvas = canvasParent.GetComponentInParent<Canvas>();
        EnsureFallbackSprites();

        // Üst HUD alt sınırını sıfır-GC ile takip edebilmek için SubHUD referansını tek seferlik önbelleğe al
        Transform subHudTf = canvasParent.Find("SubHUD");
        if (subHudTf == null && parentCanvas != null)
        {
            subHudTf = parentCanvas.transform.Find("SubHUD");
        }
        subHudRect = subHudTf as RectTransform;

        GameObject rootObj = new GameObject("TutorialOverlay", typeof(RectTransform), typeof(CanvasGroup));
        rootObj.transform.SetParent(canvasParent, false);
        overlayRect = rootObj.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        overlayGroup = rootObj.GetComponent<CanvasGroup>();
        overlayGroup.alpha = 0f;
        overlayGroup.interactable = false;
        overlayGroup.blocksRaycasts = false;

        // 1. Sürükleme izi (4 havuzlanmış yumuşak nokta)
        trailRects = new RectTransform[TrailDotCount];
        trailImages = new Image[TrailDotCount];
        for (int i = 0; i < TrailDotCount; i++)
        {
            GameObject dotObj = new GameObject($"DragTrailDot_{i}", typeof(RectTransform), typeof(Image));
            dotObj.transform.SetParent(overlayRect, false);
            RectTransform dRt = dotObj.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.pivot = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(22f, 22f);

            Image dImg = dotObj.GetComponent<Image>();
            dImg.sprite = fallbackDotSprite;
            dImg.raycastTarget = false;
            dotObj.SetActive(false);

            trailRects[i] = dRt;
            trailImages[i] = dImg;
        }

        // 2. Parmak ucunda ince beyaz dokunma halkası (ripple)
        GameObject rippleObj = new GameObject("TapRipple", typeof(RectTransform), typeof(Image));
        rippleObj.transform.SetParent(overlayRect, false);
        rippleRect = rippleObj.GetComponent<RectTransform>();
        rippleRect.anchorMin = new Vector2(0.5f, 0.5f);
        rippleRect.anchorMax = new Vector2(0.5f, 0.5f);
        rippleRect.pivot = new Vector2(0.5f, 0.5f);
        rippleRect.sizeDelta = new Vector2(40f, 40f);
        rippleImage = rippleObj.GetComponent<Image>();
        rippleImage.preserveAspect = true;
        rippleImage.raycastTarget = false;
        rippleObj.SetActive(false);

        // 3. 3B El yumuşak gölgesi
        GameObject shadowObj = new GameObject("HandShadow", typeof(RectTransform), typeof(Image));
        shadowObj.transform.SetParent(overlayRect, false);
        handShadowRect = shadowObj.GetComponent<RectTransform>();
        handShadowRect.anchorMin = new Vector2(0.5f, 0.5f);
        handShadowRect.anchorMax = new Vector2(0.5f, 0.5f);
        handShadowRect.pivot = fingerTipPivot;
        handShadowRect.sizeDelta = new Vector2(168f, 168f);
        handShadowImage = shadowObj.GetComponent<Image>();
        handShadowImage.preserveAspect = true;
        handShadowImage.color = HandShadowColor;
        handShadowImage.raycastTarget = false;

        // 4. 3B Pofuduk İşaret Eli (parmak ucu pivotu tam hedef taşın merkezine oturur)
        GameObject handObj = new GameObject("Hand3D", typeof(RectTransform), typeof(Image));
        handObj.transform.SetParent(overlayRect, false);
        handRect = handObj.GetComponent<RectTransform>();
        handRect.anchorMin = new Vector2(0.5f, 0.5f);
        handRect.anchorMax = new Vector2(0.5f, 0.5f);
        handRect.pivot = fingerTipPivot;
        handRect.sizeDelta = new Vector2(168f, 168f);
        handImage = handObj.GetComponent<Image>();
        handImage.preserveAspect = true;
        handImage.color = Color.white;
        handImage.raycastTarget = false;

        // 5. 3B Saten-Porselen Konuşma Baloncuğu (kuyruğu ızgaraya bakar, raycastTarget = false)
        GameObject bubbleObj = new GameObject("PromptSpeechBubble", typeof(RectTransform), typeof(Image));
        bubbleObj.transform.SetParent(overlayRect, false);
        promptBubbleRect = bubbleObj.GetComponent<RectTransform>();
        promptBubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
        promptBubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptBubbleRect.pivot = new Vector2(0.5f, 0.5f);
        promptBubbleRect.sizeDelta = new Vector2(840f, 224f);
        promptBubbleRect.anchoredPosition = new Vector2(0f, 440f);

        promptBubbleImage = bubbleObj.GetComponent<Image>();
        promptBubbleImage.type = Image.Type.Simple;
        promptBubbleImage.preserveAspect = true;
        promptBubbleImage.color = Color.white;
        promptBubbleImage.raycastTarget = false;

        // 6. Konuşma baloncuğunun içine tam ortalı, iri ve yumuşak yuvarlak Türkçe yönlendirme metni (Fredoka-Bold SDF)
        GameObject promptObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        promptObj.transform.SetParent(promptBubbleRect, false);
        promptRect = promptObj.GetComponent<RectTransform>();
        promptRect.anchorMin = Vector2.zero;
        promptRect.anchorMax = Vector2.one;
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        // Baloncuğun alt konuşma kuyruğunu telafi ederek beyaz porselen gövde içine optik ortalama
        promptRect.offsetMin = new Vector2(92f, 54f);
        promptRect.offsetMax = new Vector2(-92f, -34f);

        promptText = promptObj.GetComponent<TextMeshProUGUI>();
        promptText.font = sharedFont;
        promptText.fontSize = 46f;
        promptText.enableAutoSizing = true;
        promptText.fontSizeMin = 30f;
        promptText.fontSizeMax = 48f;
        promptText.textWrappingMode = TextWrappingModes.NoWrap;
        promptText.fontStyle = FontStyles.Bold;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = PromptNavyColor;
        promptText.raycastTarget = false;
        promptText.text = string.Empty;

        ApplyPromptSdfStyle();

        ApplyVisualReferences();
        rootObj.SetActive(false);
    }

    private void ApplyPromptSdfStyle()
    {
        if (promptText == null)
        {
            return;
        }

        // Temiz 3B beyaz porselen konuşma baloncuğu üstünde derin lacivert net gövde + hafif sıcak derinlik
        Material baseMat = promptText.font != null ? promptText.font.material : promptText.fontSharedMaterial;
        if (baseMat == null)
        {
            return;
        }

        if (promptFontMaterial != null)
        {
            Destroy(promptFontMaterial);
        }

        promptFontMaterial = new Material(baseMat)
        {
            name = baseMat.name + "_TutorialBubbleText",
            hideFlags = HideFlags.DontSave
        };

        bool hasBubble = speechBubbleSprite != null;
        if (!hasBubble &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_OutlineColor) &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            promptFontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            promptFontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, PromptOutlineColor);
            promptFontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
        }

        if (promptFontMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor) &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_UnderlayOffsetX) &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_UnderlayOffsetY) &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_UnderlayDilate) &&
            promptFontMaterial.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            promptFontMaterial.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            promptFontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, hasBubble ? new Color(0.10f, 0.20f, 0.36f, 0.14f) : PromptUnderlayColor);
            promptFontMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.0f);
            promptFontMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.35f);
            promptFontMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.05f);
            promptFontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.24f);
        }

        promptText.fontSharedMaterial = promptFontMaterial;
    }

    private void ApplyVisualReferences()
    {
        if (handImage != null)
        {
            handImage.sprite = handSprite;
        }
        if (handShadowImage != null)
        {
            handShadowImage.sprite = handSprite;
        }
        if (handRect != null)
        {
            handRect.pivot = fingerTipPivot;
        }
        if (handShadowRect != null)
        {
            handShadowRect.pivot = fingerTipPivot;
        }
        if (rippleImage != null)
        {
            rippleImage.sprite = ringSprite != null ? ringSprite : fallbackRingSprite;
        }
        if (promptBubbleImage != null)
        {
            promptBubbleImage.sprite = speechBubbleSprite;
            promptBubbleImage.enabled = speechBubbleSprite != null;
        }
        if (promptText != null && sharedFont != null)
        {
            promptText.font = sharedFont;
            ApplyPromptSdfStyle();
        }
    }

    private void EnsureFallbackSprites()
    {
        if (fallbackRingSprite == null)
        {
            const int size = 96;
            fallbackRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TutorialFallbackRingTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float outerR = half - 2f;
            float innerR = outerR - 5.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerA = Mathf.Clamp01(outerR - d + 1.2f);
                    float innerA = Mathf.Clamp01(d - innerR + 1.2f);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Min(outerA, innerA) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            fallbackRingTexture.SetPixels32(pixels);
            fallbackRingTexture.Apply(false, true);
            fallbackRingSprite = Sprite.Create(fallbackRingTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        if (fallbackDotSprite == null)
        {
            const int size = 48;
            fallbackDotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TutorialFallbackDotTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float normD = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    float a01 = Mathf.Clamp01(1f - normD);
                    byte a = (byte)Mathf.RoundToInt(a01 * a01 * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            fallbackDotTexture.SetPixels32(pixels);
            fallbackDotTexture.Apply(false, true);
            fallbackDotSprite = Sprite.Create(fallbackDotTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
