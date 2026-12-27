using System;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aktif seviyenin bolgesine (biyomuna) gore arka plan ve bos grid hucresi renk tonlarini
/// LitMotion v2 ile akici ve sifir bellek ayirmali (zero-GC) sekilde gecis yaptiran yonetici.
/// </summary>
public class BiomeThemeController : MonoBehaviour
{
    private const string BackgroundCanvasName = "BackgroundCanvas";
    private const string QuickRestartButtonName = "QuickRestartButton";
    private const string PauseButtonName = "PauseButton";
    private const float DefaultTransitionDuration = 0.35f;

    /// <summary>
    /// Bir bölgeye (biyoma) ait özel hücre, düğüm ve buton sprite paketi.
    /// </summary>
    [Serializable]
    public struct BiomeSpritePack
    {
        public Sprite emptyCell;
        public Sprite targetNode;
        public Sprite bridgeNode;
        public Sprite dataNode;
        public Sprite portalNode;
        public Sprite btnEmerald;
        public Sprite btnBlue;
        public Sprite btnAmber;
    }

    private struct BiomePalette
    {
        public readonly Color backdropTint;
        public readonly Color cellTint;

        public BiomePalette(Color backdropTint, Color cellTint)
        {
            this.backdropTint = backdropTint;
            this.cellTint = cellTint;
        }
    }

    // 0..6 arasi 7 biyom icin belirgin, canli ve ferah renk paletleri
    private static readonly BiomePalette[] Palettes =
    {
        // 0: Ilk Kopru (varsayilan gun isigi)
        new BiomePalette(Color.white, Color.white),
        // 1: Buzul Gecit (buz mavisi)
        new BiomePalette(new Color(0.76f, 0.94f, 1.00f, 1f), new Color(0.91f, 0.97f, 1.00f, 1f)),
        // 2: Sutun Avlu (adacayi-mermer yesili)
        new BiomePalette(new Color(0.84f, 0.97f, 0.90f, 1f), new Color(0.93f, 0.99f, 0.96f, 1f)),
        // 3: Portal Odasi (opal-lavanta)
        new BiomePalette(new Color(0.87f, 0.84f, 1.00f, 1f), new Color(0.94f, 0.93f, 1.00f, 1f)),
        // 4: Kemer Hatti (sicak kum tasi-kehribar)
        new BiomePalette(new Color(1.00f, 0.90f, 0.78f, 1f), new Color(1.00f, 0.97f, 0.92f, 1f)),
        // 5: Turkuaz Kule (canli akuamarin-turkuaz)
        new BiomePalette(new Color(0.76f, 0.95f, 0.97f, 1f), new Color(0.90f, 0.98f, 0.99f, 1f)),
        // 6: Prizma Zirve (inci-gul pembesi)
        new BiomePalette(new Color(1.00f, 0.86f, 0.91f, 1f), new Color(1.00f, 0.96f, 0.97f, 1f))
    };

    // Zero-GC LitMotion baglamalari icin statik delegeler
    private static readonly Action<Color, Image> ApplyBackdropColorAction = ApplyBackdropColor;
    private static readonly Action<Color, BiomeThemeController> ApplyCellTintAction = ApplyCellTint;

    [Header("Referanslar (Bos birakilirsa otomatik bulunur)")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Image backgroundImage;

    [Header("Gecis Ayarlari")]
    [Min(0f)]
    [SerializeField] private float transitionDuration = DefaultTransitionDuration;

    [Header("Biyom Sprite Paketleri (0..6, Opsiyonel)")]
    [SerializeField] private BiomeSpritePack[] biomeSpritePacks;

    private Color currentBackdropTint = Color.white;
    private Color currentCellTint = Color.white;
    private MotionHandle backdropMotionHandle;
    private MotionHandle cellTintMotionHandle;
    private Image quickRestartButtonImage;
    private Image pauseButtonImage;
    private Sprite defaultEmeraldSprite;
    private Sprite defaultBlueSprite;
    private Sprite defaultAmberSprite;
    private bool isInitialized;
    private bool isSubscribed;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();
        SubscribeEvents();
        SyncWithCurrentGameState(true);
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
        CancelActiveMotions();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        CancelActiveMotions();
    }

    /// <summary>
    /// Referanslari bir kez onbellege alir (Update icinde asla cagrilmaz).
    /// </summary>
    public void Initialize()
    {
        if (isInitialized)
        {
            return;
        }

        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
        }

        if (backgroundImage == null)
        {
            backgroundImage = FindBackgroundCanvasImage();
        }

        if (backgroundImage != null)
        {
            currentBackdropTint = backgroundImage.color;
        }

        CacheHudButtonsOnce();

        isInitialized = true;
    }

    /// <summary>
    /// Verilen seviyenin biyom temasini arka plana, bos grid hucrelerine ve HUD butonlarina uygular.
    /// </summary>
    public void ApplyBiomeForLevel(int level, bool immediate = false)
    {
        Initialize();

        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiomeForLevel(level);
        BiomePalette palette = GetPaletteByBiomeIndex(biome.index);
        ApplyBiomeSprites(biome.index);
        // Ozel Blender bos hucre sprite'i zaten renkli oldugundan cift tonlama ile sonuklesmesini onle
        Color targetCellTint = HasCustomEmptyCellSprite(biome.index) ? Color.white : palette.cellTint;
        TransitionToColors(palette.backdropTint, targetCellTint, immediate);
    }

    /// <summary>
    /// Verilen biyom indeksine ait sprite paketini salt-okunur olarak döndürür.
    /// </summary>
    public bool TryGetBiomeSprites(int biomeIndex, out BiomeSpritePack pack)
    {
        if (biomeSpritePacks != null && biomeIndex >= 0 && biomeIndex < biomeSpritePacks.Length)
        {
            pack = biomeSpritePacks[biomeIndex];
            return true;
        }

        pack = default;
        return false;
    }

    private bool HasCustomEmptyCellSprite(int biomeIndex)
    {
        return biomeSpritePacks != null
            && biomeIndex >= 0
            && biomeIndex < biomeSpritePacks.Length
            && biomeSpritePacks[biomeIndex].emptyCell != null;
    }

    /// <summary>
    /// Arka plan, bos hucre ve buton gorunumlerini temiz gun isigi varsayilanina dondurur.
    /// </summary>
    public void ResetToDefaultTheme(bool immediate = false)
    {
        Initialize();
        RestoreDefaultSprites();
        TransitionToColors(Color.white, Color.white, immediate);
    }

    private void SubscribeEvents()
    {
        if (isSubscribed || gameManager == null)
        {
            return;
        }

        gameManager.OnLevelChanged += HandleLevelChanged;
        gameManager.OnGameStateChanged += HandleGameStateChanged;
        isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed || gameManager == null)
        {
            return;
        }

        gameManager.OnLevelChanged -= HandleLevelChanged;
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
        isSubscribed = false;
    }

    private void HandleLevelChanged(int newLevel)
    {
        if (gameManager == null)
        {
            return;
        }

        if (ShouldUseLevelBiome(gameManager.CurrentState))
        {
            ApplyBiomeForLevel(newLevel, false);
        }
    }

    private void HandleGameStateChanged(GameState newState)
    {
        SyncState(newState, false);
    }

    private void SyncWithCurrentGameState(bool immediate)
    {
        if (gameManager == null)
        {
            ResetToDefaultTheme(immediate);
            return;
        }

        SyncState(gameManager.CurrentState, immediate);
    }

    private void SyncState(GameState state, bool immediate)
    {
        if (ShouldUseLevelBiome(state))
        {
            int level = gameManager != null ? gameManager.CurrentLevel : 1;
            ApplyBiomeForLevel(level, immediate);
        }
        else
        {
            ResetToDefaultTheme(immediate);
        }
    }

    private static bool ShouldUseLevelBiome(GameState state)
    {
        return state == GameState.Playing
            || state == GameState.Paused
            || state == GameState.LevelComplete
            || state == GameState.GameOver;
    }

    private static BiomePalette GetPaletteByBiomeIndex(int biomeIndex)
    {
        if (biomeIndex < 0 || biomeIndex >= Palettes.Length)
        {
            return Palettes[0];
        }

        return Palettes[biomeIndex];
    }

    private void TransitionToColors(Color targetBackdrop, Color targetCellTint, bool immediate)
    {
        CancelActiveMotions();

        if (immediate || transitionDuration <= 0.001f || !Application.isPlaying)
        {
            currentBackdropTint = targetBackdrop;
            currentCellTint = targetCellTint;

            if (backgroundImage != null)
            {
                backgroundImage.color = targetBackdrop;
            }

            if (gridManager != null)
            {
                gridManager.SetEmptyCellBiomeTint(targetCellTint);
            }

            return;
        }

        if (backgroundImage != null)
        {
            Color fromBackdrop = backgroundImage.color;
            currentBackdropTint = fromBackdrop;
            if (!ColorsApproximatelyEqual(fromBackdrop, targetBackdrop))
            {
                backdropMotionHandle = LMotion.Create(fromBackdrop, targetBackdrop, transitionDuration)
                    .WithEase(Ease.OutQuad)
                    .Bind(backgroundImage, ApplyBackdropColorAction);
            }
            else
            {
                backgroundImage.color = targetBackdrop;
                currentBackdropTint = targetBackdrop;
            }
        }

        if (gridManager != null)
        {
            Color fromCellTint = currentCellTint;
            if (!ColorsApproximatelyEqual(fromCellTint, targetCellTint))
            {
                cellTintMotionHandle = LMotion.Create(fromCellTint, targetCellTint, transitionDuration)
                    .WithEase(Ease.OutQuad)
                    .Bind(this, ApplyCellTintAction);
            }
            else
            {
                gridManager.SetEmptyCellBiomeTint(targetCellTint);
                currentCellTint = targetCellTint;
            }
        }
    }

    private void CacheHudButtonsOnce()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (btn == null)
            {
                continue;
            }

            if (btn.name == QuickRestartButtonName)
            {
                quickRestartButtonImage = btn.image;
                if (quickRestartButtonImage != null && defaultBlueSprite == null)
                {
                    defaultBlueSprite = quickRestartButtonImage.sprite;
                }
            }
            else if (btn.name == PauseButtonName)
            {
                pauseButtonImage = btn.image;
                if (pauseButtonImage != null && defaultAmberSprite == null)
                {
                    defaultAmberSprite = pauseButtonImage.sprite;
                }
            }
            else if (defaultEmeraldSprite == null && btn.name == "PlayButton" && btn.image != null)
            {
                defaultEmeraldSprite = btn.image.sprite;
            }
        }
    }

    private void ApplyBiomeSprites(int biomeIndex)
    {
        if (biomeSpritePacks == null || biomeSpritePacks.Length == 0)
        {
            return;
        }

        if (biomeIndex < 0 || biomeIndex >= biomeSpritePacks.Length)
        {
            RestoreDefaultSprites();
            return;
        }

        BiomeSpritePack pack = biomeSpritePacks[biomeIndex];

        if (gridManager != null)
        {
            gridManager.ApplyBiomeSpriteOverrides(
                pack.emptyCell,
                pack.targetNode,
                pack.bridgeNode,
                pack.dataNode);
            gridManager.SetPortalSpriteOverride(pack.portalNode);
        }

        if (quickRestartButtonImage != null && !BlockBlastButtonLabelStyle.IsPuffyButtonSprite(quickRestartButtonImage.sprite))
        {
            Sprite targetBlue = pack.btnBlue != null ? pack.btnBlue : defaultBlueSprite;
            if (targetBlue != null)
            {
                quickRestartButtonImage.sprite = targetBlue;
                quickRestartButtonImage.type = targetBlue.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                // Kare R butonunda genis 512x192 buton kosesinin sekizgene donmesini onle
                quickRestartButtonImage.pixelsPerUnitMultiplier = pack.btnBlue != null ? 2.4f : 1f;
            }
        }

        if (pauseButtonImage != null && !BlockBlastButtonLabelStyle.IsPuffyButtonSprite(pauseButtonImage.sprite))
        {
            Sprite targetAmber = pack.btnAmber != null ? pack.btnAmber : defaultAmberSprite;
            if (targetAmber != null)
            {
                pauseButtonImage.sprite = targetAmber;
                pauseButtonImage.type = targetAmber.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                // Kare II butonunda genis 512x192 buton kosesinin sekizgene donmesini onle
                pauseButtonImage.pixelsPerUnitMultiplier = pack.btnAmber != null ? 2.4f : 1f;
            }
        }
    }

    private void RestoreDefaultSprites()
    {
        if (biomeSpritePacks == null || biomeSpritePacks.Length == 0)
        {
            return;
        }

        if (gridManager != null)
        {
            gridManager.ClearBiomeSpriteOverrides();
            gridManager.SetPortalSpriteOverride(null);
        }

        if (quickRestartButtonImage != null && defaultBlueSprite != null && !BlockBlastButtonLabelStyle.IsPuffyButtonSprite(quickRestartButtonImage.sprite))
        {
            quickRestartButtonImage.sprite = defaultBlueSprite;
            quickRestartButtonImage.pixelsPerUnitMultiplier = 1f;
        }

        if (pauseButtonImage != null && defaultAmberSprite != null && !BlockBlastButtonLabelStyle.IsPuffyButtonSprite(pauseButtonImage.sprite))
        {
            pauseButtonImage.sprite = defaultAmberSprite;
            pauseButtonImage.pixelsPerUnitMultiplier = 1f;
        }
    }

    private void CancelActiveMotions()
    {
        if (backdropMotionHandle.IsActive())
        {
            backdropMotionHandle.Cancel();
        }

        if (cellTintMotionHandle.IsActive())
        {
            cellTintMotionHandle.Cancel();
        }
    }

    private static Image FindBackgroundCanvasImage()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas != null && canvas.name == BackgroundCanvasName)
            {
                return canvas.GetComponentInChildren<Image>(true);
            }
        }

        return null;
    }

    private static void ApplyBackdropColor(Color color, Image targetImage)
    {
        if (targetImage != null)
        {
            targetImage.color = color;
        }
    }

    private static void ApplyCellTint(Color color, BiomeThemeController controller)
    {
        if (controller == null)
        {
            return;
        }

        controller.currentCellTint = color;
        if (controller.gridManager != null)
        {
            controller.gridManager.SetEmptyCellBiomeTint(color);
        }
    }

    private static bool ColorsApproximatelyEqual(Color a, Color b)
    {
        const float epsilon = 0.001f;
        return Mathf.Abs(a.r - b.r) < epsilon
            && Mathf.Abs(a.g - b.g) < epsilon
            && Mathf.Abs(a.b - b.b) < epsilon
            && Mathf.Abs(a.a - b.a) < epsilon;
    }
}
