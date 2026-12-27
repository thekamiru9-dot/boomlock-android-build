#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BoomLock sahnesi için Portrait mobil ayarlarını, 9-slice UI görsellerini, GameManager'ı
/// ve Türkçe TextMeshPro arayüzünü (Ana Menü, Nasıl Oynanır, HUD ve Paneller) tek tıkla kuran araç.
/// </summary>
public static class BoomLockUISetupTool
{
    private const string UiSpritesFolder = "Assets/Sprites/UI/";
    private const string GeneratedSpritesFolder = "Assets/Sprites/Generated/";
    private const string ThemeFontSourcePath = "Assets/Fonts/Baloo2-ExtraBold.ttf";
    private const string ThemeFontAssetPath = "Assets/Fonts/Baloo2-ExtraBold SDF.asset";
    private const string WarmupChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789çğıöşüÇĞİÖŞÜ!?:.,+-|/() ";

    private static TMP_FontAsset activeThemeFont;

    // Pastel seramik tema renk paleti
    private static readonly Color MenuBgColor = new Color(0.937f, 0.957f, 0.988f, 1f);        // #EFF4FC
    private static readonly Color PanelCardColor = new Color(1f, 1f, 1f, 0.98f);
    private static readonly Color OverlayDimColor = new Color(0.110f, 0.161f, 0.251f, 0.48f); // #1C2940 @ 0.48
    private static readonly Color PrimaryButtonColor = new Color(0.16f, 0.78f, 0.56f, 1f);
    private static readonly Color AccentBlueColor = new Color(0.239f, 0.580f, 0.961f, 1f);    // #3D94F5
    private static readonly Color AmberButtonColor = new Color(0.96f, 0.65f, 0.14f, 1f);
    private static readonly Color DangerColor = new Color(0.95f, 0.28f, 0.36f, 1f);
    private static readonly Color DarkTextColor = new Color(0.15f, 0.20f, 0.30f, 1f);
    private static readonly Color MutedTextColor = new Color(0.451f, 0.522f, 0.639f, 1f);     // #7385A3
    private static readonly Color ComboColor = new Color(1.0f, 0.58f, 0.14f, 1f);
    private static readonly Color HudCardFallbackColor = new Color(0.92f, 0.95f, 0.99f, 0.96f);

    private struct UiSpriteSet
    {
        public Sprite BgDaylight;
        public Sprite CardWhite;
        public Sprite HudPill;
        public Sprite BtnEmerald;
        public Sprite BtnBlue;
        public Sprite BtnAmber;
        public Sprite LogoBadge;

        public Sprite GridCellBase;
        public Sprite NodeTarget;
        public Sprite NodeBridge;
        public Sprite NodeData;
        public Sprite NodeHazard;
        public Sprite NodeTimeBonus;
    }

    [MenuItem("BoomLock/Arayüz ve Oyun Yöneticisi Kur")]
    public static void SetupGameAndUI()
    {
        // 1. Mobil Portrait (dikey ekran) ayarını sabitle
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        // 2. UI/düğüm sprite'larını ve temaya uygun yuvarlak Türkçe TMP fontunu hazırla
        UiSpriteSet sprites = ImportAndLoadSprites();
        activeThemeFont = EnsureThemeFontAsset();

        // Kamera arka planını pastel temayla uyumlu yap
        Camera mainCam = Camera.main;
        if (mainCam == null) mainCam = Object.FindFirstObjectByType<Camera>();
        if (mainCam != null)
        {
            mainCam.backgroundColor = MenuBgColor;
            EditorUtility.SetDirty(mainCam);
        }

        // Arka planda yumuşak porselen gün ışığı gradyanı (oynanabilir bloklara dokunmaz)
        BuildBackgroundCanvas(mainCam, sprites.BgDaylight);

        // 3. Sahnede fazladan duran GridCell kök objesini temizle
        GameObject strayGridCell = GameObject.Find("GridCell");
        if (strayGridCell != null && strayGridCell.transform.parent == null)
        {
            Undo.DestroyObjectImmediate(strayGridCell);
        }

        // 4. Yöneticileri bul/oluştur
        BridgePuzzleManager bridgePuzzle = Object.FindFirstObjectByType<BridgePuzzleManager>();
        BlockSpawner blockSpawner = Object.FindFirstObjectByType<BlockSpawner>();

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(gmObj, "GameManager Olustur");
            gameManager = Undo.AddComponent<GameManager>(gmObj);
        }

        SerializedObject gmSO = new SerializedObject(gameManager);
        gmSO.FindProperty("bridgePuzzleManager").objectReferenceValue = bridgePuzzle;
        gmSO.FindProperty("blockSpawner").objectReferenceValue = blockSpawner;
        gmSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gameManager);

        // Ses geri bildirim yöneticisinin sahnede olduğundan emin ol
        AudioFeedbackManager audioFeedback = Object.FindFirstObjectByType<AudioFeedbackManager>();
        if (audioFeedback == null)
        {
            GameObject audioObj = new GameObject("AudioFeedbackManager");
            Undo.RegisterCreatedObjectUndo(audioObj, "AudioFeedbackManager Olustur");
            Undo.AddComponent<AudioFeedbackManager>(audioObj);
        }

        // 5. Mevcut Canvas'ı temizleyip sıfırdan düzenli kur
        GameObject oldCanvas = GameObject.Find("GameCanvas");
        if (oldCanvas != null)
        {
            Undo.DestroyObjectImmediate(oldCanvas);
        }

        GameObject canvasObj = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObj, "GameCanvas Olustur");

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = (float)Screen.width / Mathf.Max(1, Screen.height) < (9f / 16f) ? 0f : 1f;

        GameUIManager uiManager = canvasObj.AddComponent<GameUIManager>();

        // 6. Oyun içi HUD SafeArea kökü
        RectTransform safeArea = CreateSafeAreaRoot("SafeArea", canvasObj.transform);

        // 7. Üst HUD çubuğu (sabit oranlı tepe yerleşimi: SKOR, EN İYİ, SÜRE + kare R ve II butonları)
        RectTransform hudBar = CreateRect("TopHUD", safeArea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        hudBar.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureTopBar(0.94f, 1020f, 124f, 16f);

        RectTransform statsArea = CreateRect("StatsArea", hudBar, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-282f, 0f));
        TextMeshProUGUI scoreValue = CreateStatCard(statsArea, "ScoreCard", "SKOR", "0", new Vector2(0f, 0f), new Vector2(0.345f, 1f), AccentBlueColor, sprites.HudPill);
        TextMeshProUGUI bestValue = CreateStatCard(statsArea, "BestCard", "EN İYİ", "0", new Vector2(0.365f, 0f), new Vector2(0.71f, 1f), DarkTextColor, sprites.HudPill);
        TextMeshProUGUI timerValue = CreateStatCard(statsArea, "TimerCard", "SÜRE", "45s", new Vector2(0.73f, 0f), new Vector2(1f, 1f), DarkTextColor, sprites.HudPill);

        RectTransform buttonsArea = CreateRect("ButtonsArea", hudBar, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-264f, 0f), Vector2.zero);
        Button quickRestartBtn = CreateFixedSquareButton("QuickRestartButton", buttonsArea, "R", 0f, 124f, sprites.BtnBlue, AccentBlueColor, 44);
        Button pauseBtn = CreateFixedSquareButton("PauseButton", buttonsArea, "II", 140f, 124f, sprites.BtnAmber, AmberButtonColor, 42);

        // Alt bilgi satırı (SEVİYE / KOMBO / KALAN)
        RectTransform subHud = CreateRect("SubHUD", safeArea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        subHud.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureTopBar(0.92f, 1000f, 54f, 150f);
        TextMeshProUGUI levelText = CreateText("LevelText", subHud, "SEVİYE 1", 34, DarkTextColor, TextAlignmentOptions.Left, FontStyles.Bold, true, 18f, 34f);
        StretchRect(levelText.rectTransform, new Vector2(0f, 0f), new Vector2(0.34f, 1f));

        TextMeshProUGUI comboText = CreateText("ComboText", subHud, "KOMBO x2", 34, ComboColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 18f, 34f);
        StretchRect(comboText.rectTransform, new Vector2(0.32f, 0f), new Vector2(0.68f, 1f));
        comboText.gameObject.SetActive(false);

        TextMeshProUGUI remainingText = CreateText("RemainingText", subHud, "KALAN: 2", 34, DarkTextColor, TextAlignmentOptions.Right, FontStyles.Bold, true, 18f, 34f);
        StretchRect(remainingText.rectTransform, new Vector2(0.66f, 0f), new Vector2(1f, 1f));

        // Geçici durum mesajı (BAŞLA!, KOMBO x2!, TEHLİKE!, +10 SN BONUS!...)
        TextMeshProUGUI statusBanner = CreateText("StatusBannerText", safeArea, "", 44, ComboColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 22f, 44f);
        statusBanner.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureTopBar(0.90f, 980f, 68f, 212f);
        statusBanner.gameObject.SetActive(false);

        // 8. Tam ekran Ana Menü (StartPanel)
        GameObject startPanel = BuildMainMenu(
            canvasObj.transform,
            sprites,
            out TextMeshProUGUI startBestValue,
            out TextMeshProUGUI startBestLevelValue,
            out Button playBtn,
            out Button howToPlayBtn
        );

        // 9. Nasıl Oynanır Paneli (HowToPlayPanel)
        GameObject howToPlayPanel = BuildHowToPlayPanel(
            canvasObj.transform,
            sprites,
            out Button closeHowToPlayBtn,
            out Button gotItBtn
        );
        howToPlayPanel.SetActive(false);

        // 10. Duraklatma Paneli (DURAKLATILDI + Ses/Titreşim)
        GameObject pausePanel = CreateResponsiveOverlayPanel("PausePanel", canvasObj.transform, out RectTransform pauseCard, 0.88f, 0.78f, 860f, 1140f, 0.75f, sprites.CardWhite);
        TextMeshProUGUI pauseTitle = CreateText("PauseTitle", pauseCard, "DURAKLATILDI", 58, DarkTextColor, TextAlignmentOptions.Center, FontStyles.Normal, true, 28f, 58f);
        StretchRect(pauseTitle.rectTransform, new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.94f));

        Button resumeBtn = CreateButton("ResumeButton", pauseCard, "DEVAM ET", new Vector2(0.12f, 0.60f), new Vector2(0.88f, 0.75f), sprites.BtnEmerald, PrimaryButtonColor, 44);
        Button pauseRestartBtn = CreateButton("PauseRestartButton", pauseCard, "YENİDEN BAŞLAT", new Vector2(0.12f, 0.42f), new Vector2(0.88f, 0.57f), sprites.BtnBlue, AccentBlueColor, 38);

        Button soundToggleBtn = CreateButton("SoundToggleButton", pauseCard, "SES: AÇIK", new Vector2(0.12f, 0.25f), new Vector2(0.485f, 0.38f), sprites.BtnBlue, AccentBlueColor, 26);
        TextMeshProUGUI soundToggleLabel = soundToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        Button hapticsToggleBtn = CreateButton("HapticsToggleButton", pauseCard, "TİTREŞİM: AÇIK", new Vector2(0.515f, 0.25f), new Vector2(0.88f, 0.38f), sprites.BtnBlue, AccentBlueColor, 26);
        TextMeshProUGUI hapticsToggleLabel = hapticsToggleBtn.GetComponentInChildren<TextMeshProUGUI>();

        Button mainMenuBtn = CreateButton("MainMenuButton", pauseCard, "ANA MENÜ", new Vector2(0.12f, 0.07f), new Vector2(0.88f, 0.21f), sprites.BtnAmber, AmberButtonColor, 38);
        pausePanel.SetActive(false);

        // 11. Seviye Tamamlandı Paneli
        GameObject levelCompletePanel = CreateResponsiveOverlayPanel("LevelCompletePanel", canvasObj.transform, out RectTransform lcCard, 0.86f, 0.50f, 820f, 680f, 1.20f, sprites.CardWhite);
        CreateSpriteIcon("TargetBadgeIcon", lcCard, sprites.NodeTarget, new Vector2(0.32f, 0.47f), new Vector2(0.68f, 0.89f), 0f, Color.white);
        TextMeshProUGUI lcText = CreateText("LevelCompleteText", lcCard, "BAĞLANTI TAMAM!", 56, PrimaryButtonColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 26f, 56f);
        StretchRect(lcText.rectTransform, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.44f));
        levelCompletePanel.SetActive(false);

        // 12. Oyun Bitti Paneli (TEKRAR DENE)
        GameObject gameOverPanel = CreateResponsiveOverlayPanel("GameOverPanel", canvasObj.transform, out RectTransform goCard, 0.86f, 0.64f, 840f, 960f, 0.88f, sprites.CardWhite);
        TextMeshProUGUI goTitle = CreateText("GameOverTitle", goCard, "SÜRE DOLDU!", 62, DangerColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 32f, 62f);
        StretchRect(goTitle.rectTransform, new Vector2(0.08f, 0.73f), new Vector2(0.92f, 0.92f));

        RectTransform goScorePill = CreateSlicedImagePanel("GameOverScorePill", goCard, new Vector2(0.12f, 0.52f), new Vector2(0.88f, 0.68f), sprites.HudPill, HudCardFallbackColor);
        TextMeshProUGUI goScore = CreateText("GameOverScoreText", goScorePill, "SKOR: 0", 44, DarkTextColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 24f, 44f);
        StretchRect(goScore.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));

        RectTransform goBestPill = CreateSlicedImagePanel("GameOverBestPill", goCard, new Vector2(0.12f, 0.33f), new Vector2(0.88f, 0.49f), sprites.HudPill, HudCardFallbackColor);
        TextMeshProUGUI goBest = CreateText("GameOverBestText", goBestPill, "EN İYİ: 0", 40, MutedTextColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 22f, 40f);
        StretchRect(goBest.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));

        Button retryBtn = CreateButton("RetryButton", goCard, "TEKRAR DENE", new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.26f), sprites.BtnEmerald, PrimaryButtonColor, 44);
        gameOverPanel.SetActive(false);

        // 13. GameUIManager alanlarını bağla
        SerializedObject uiSO = new SerializedObject(uiManager);
        uiSO.FindProperty("gameManager").objectReferenceValue = gameManager;
        uiSO.FindProperty("topHudRoot").objectReferenceValue = hudBar.gameObject;
        uiSO.FindProperty("subHudRoot").objectReferenceValue = subHud.gameObject;
        uiSO.FindProperty("scoreText").objectReferenceValue = scoreValue;
        uiSO.FindProperty("bestScoreText").objectReferenceValue = bestValue;
        uiSO.FindProperty("levelText").objectReferenceValue = levelText;
        uiSO.FindProperty("timerText").objectReferenceValue = timerValue;
        uiSO.FindProperty("remainingText").objectReferenceValue = remainingText;
        uiSO.FindProperty("comboText").objectReferenceValue = comboText;
        uiSO.FindProperty("statusBannerText").objectReferenceValue = statusBanner;
        uiSO.FindProperty("startPanel").objectReferenceValue = startPanel;
        uiSO.FindProperty("startBestScoreText").objectReferenceValue = startBestValue;
        uiSO.FindProperty("startBestLevelText").objectReferenceValue = startBestLevelValue;
        uiSO.FindProperty("howToPlayPanel").objectReferenceValue = howToPlayPanel;
        uiSO.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        uiSO.FindProperty("levelCompletePanel").objectReferenceValue = levelCompletePanel;
        uiSO.FindProperty("levelCompleteText").objectReferenceValue = lcText;
        uiSO.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        uiSO.FindProperty("gameOverTitleText").objectReferenceValue = goTitle;
        uiSO.FindProperty("gameOverScoreText").objectReferenceValue = goScore;
        uiSO.FindProperty("gameOverBestText").objectReferenceValue = goBest;
        uiSO.FindProperty("playButton").objectReferenceValue = playBtn;
        uiSO.FindProperty("howToPlayButton").objectReferenceValue = howToPlayBtn;
        uiSO.FindProperty("closeHowToPlayButton").objectReferenceValue = closeHowToPlayBtn;
        uiSO.FindProperty("gotItButton").objectReferenceValue = gotItBtn;
        uiSO.FindProperty("retryButton").objectReferenceValue = retryBtn;
        uiSO.FindProperty("quickRestartButton").objectReferenceValue = quickRestartBtn;
        uiSO.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
        uiSO.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        uiSO.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
        uiSO.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
        uiSO.FindProperty("soundToggleButton").objectReferenceValue = soundToggleBtn;
        uiSO.FindProperty("soundToggleLabel").objectReferenceValue = soundToggleLabel;
        uiSO.FindProperty("hapticsToggleButton").objectReferenceValue = hapticsToggleBtn;
        uiSO.FindProperty("hapticsToggleLabel").objectReferenceValue = hapticsToggleLabel;
        uiSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(uiManager);

        // 14. Kaydet
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[BoomLock UI Kurulum] Eski klasik tasarım (beyaz HeroBadge, 4 köşe karo, büyük harf yazılar, R/II/X) geri yüklendi!");
    }

    private static void BuildBackgroundCanvas(Camera mainCam, Sprite bgSprite)
    {
        GameObject oldBgCanvas = GameObject.Find("BackgroundCanvas");
        if (oldBgCanvas != null)
        {
            Undo.DestroyObjectImmediate(oldBgCanvas);
        }

        if (mainCam == null || bgSprite == null)
        {
            return;
        }

        GameObject bgCanvasObj = new GameObject("BackgroundCanvas", typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(bgCanvasObj, "BackgroundCanvas Olustur");

        Canvas bgCanvas = bgCanvasObj.GetComponent<Canvas>();
        bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        bgCanvas.worldCamera = mainCam;
        bgCanvas.planeDistance = 20f;
        bgCanvas.sortingOrder = -10;

        CanvasScaler bgScaler = bgCanvasObj.GetComponent<CanvasScaler>();
        bgScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        bgScaler.referenceResolution = new Vector2(1080f, 1920f);
        bgScaler.matchWidthOrHeight = 0.5f;

        RectTransform bgRect = CreateRect("DaylightBackdrop", bgCanvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image bgImg = bgRect.gameObject.AddComponent<Image>();
        bgImg.sprite = bgSprite;
        bgImg.type = Image.Type.Simple;
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;
        bgImg.raycastTarget = false;
    }

    private static UiSpriteSet ImportAndLoadSprites()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        UiSpriteSet set = new UiSpriteSet
        {
            BgDaylight = ConfigureAndLoadUiSprite("spr_bg_soft_daylight.png", Vector4.zero),
            CardWhite = ConfigureAndLoadUiSprite("ui_card_white.png", new Vector4(56f, 56f, 56f, 56f)),
            HudPill = ConfigureAndLoadUiSprite("ui_hud_pill.png", new Vector4(56f, 56f, 56f, 56f)),
            BtnEmerald = ConfigureAndLoadUiSprite("ui_btn_emerald.png", new Vector4(56f, 56f, 56f, 56f)),
            BtnBlue = ConfigureAndLoadUiSprite("ui_btn_blue.png", new Vector4(56f, 56f, 56f, 56f)),
            BtnAmber = ConfigureAndLoadUiSprite("ui_btn_amber.png", new Vector4(56f, 56f, 56f, 56f)),
            LogoBadge = ConfigureAndLoadUiSprite("ui_logo_badge.png", new Vector4(60f, 60f, 60f, 60f)),

            GridCellBase = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_grid_cell_base.png"),
            NodeTarget = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_node_target.png"),
            NodeBridge = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_node_bridge.png"),
            NodeData = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_node_data.png"),
            NodeHazard = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_node_hazard.png"),
            NodeTimeBonus = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritesFolder + "spr_node_time_bonus.png")
        };

        return set;
    }

    private static Sprite ConfigureAndLoadUiSprite(string fileName, Vector4 border)
    {
        string path = UiSpritesFolder + fileName;
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 256f))
            {
                importer.spritePixelsPerUnit = 256f;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
        else
        {
            Debug.LogWarning($"[BoomLock UI Kurulum] UI görseli bulunamadı: {path}");
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject BuildMainMenu(
        Transform canvasTransform,
        UiSpriteSet sprites,
        out TextMeshProUGUI startBestValue,
        out TextMeshProUGUI startBestLevelValue,
        out Button playBtn,
        out Button howToPlayBtn)
    {
        RectTransform startRoot = CreateRect("StartPanel", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image bg = startRoot.gameObject.AddComponent<Image>();
        if (sprites.BgDaylight != null)
        {
            bg.sprite = sprites.BgDaylight;
            bg.type = Image.Type.Simple;
            bg.preserveAspect = false;
            bg.color = Color.white;
        }
        else
        {
            bg.color = MenuBgColor;
        }

        // Köşelerde hafif saydam dekoratif karo süslemeleri (merkez odağını bastırmayan düşük alfa)
        RectTransform decoTopLeft = null;
        RectTransform decoTopRight = null;
        RectTransform decoBottomLeft = null;
        RectTransform decoBottomRight = null;
        if (sprites.GridCellBase != null)
        {
            decoTopLeft = CreateSpriteIcon("DecoTileTopLeft", startRoot, sprites.GridCellBase, new Vector2(-0.08f, 0.84f), new Vector2(0.24f, 1.02f), 16f, new Color(1f, 1f, 1f, 0.24f));
            decoTopRight = CreateSpriteIcon("DecoTileTopRight", startRoot, sprites.GridCellBase, new Vector2(0.78f, 0.82f), new Vector2(1.10f, 1.00f), -18f, new Color(1f, 1f, 1f, 0.22f));
            decoBottomLeft = CreateSpriteIcon("DecoTileBottomLeft", startRoot, sprites.GridCellBase, new Vector2(-0.09f, -0.02f), new Vector2(0.23f, 0.16f), -14f, new Color(1f, 1f, 1f, 0.22f));
            decoBottomRight = CreateSpriteIcon("DecoTileBottomRight", startRoot, sprites.GridCellBase, new Vector2(0.79f, 0.00f), new Vector2(1.11f, 0.18f), 15f, new Color(1f, 1f, 1f, 0.24f));
        }

        // İçerik çentik (SafeArea) içinde sabit telefon oranında ortalanır; arka plan tüm ekranı doldurur
        RectTransform safeRoot = CreateSafeAreaRoot("StartSafeArea", startRoot);
        RectTransform content = CreateRect("StartContentFrame", safeRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        content.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.94f, 0.94f, 980f, 1740f, 9f / 16f);

        // HeroBadge (Beyaz kart üzerinde başlık ve alt başlık)
        RectTransform heroBadge = CreateSlicedImagePanel("HeroBadge", content, new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.90f), sprites.LogoBadge, PanelCardColor);
        TextMeshProUGUI titleText = CreateText("TitleText", heroBadge, "BOOMLOCK", 80, AccentBlueColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 40f, 84f);
        StretchRect(titleText.rectTransform, new Vector2(0.06f, 0.38f), new Vector2(0.94f, 0.88f));

        TextMeshProUGUI subtitleText = CreateText("SubtitleText", heroBadge, "Köprü kur, taşları patlat!", 32, MutedTextColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 18f, 34f);
        StretchRect(subtitleText.rectTransform, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.38f));

        // GemTrio (ortada köprü, solda veri taşı, sağda hedef)
        RectTransform gemTrio = CreateRect("GemTrio", content, new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.66f), Vector2.zero, Vector2.zero);
        RectTransform gemLeft = CreateSpriteIcon("DataGemLeft", gemTrio, sprites.NodeData, new Vector2(0.04f, 0.10f), new Vector2(0.36f, 0.84f), 10f, Color.white);
        RectTransform gemCenter = CreateSpriteIcon("BridgeGemCenter", gemTrio, sprites.NodeBridge, new Vector2(0.29f, 0.02f), new Vector2(0.71f, 0.98f), 0f, Color.white);
        RectTransform gemRight = CreateSpriteIcon("TargetGemRight", gemTrio, sprites.NodeTarget, new Vector2(0.64f, 0.10f), new Vector2(0.96f, 0.84f), -10f, Color.white);

        // En İyi Skor ve Rekor Seviye rozeti
        RectTransform bestPill = CreateSlicedImagePanel("StartBestPill", content, new Vector2(0.20f, 0.305f), new Vector2(0.80f, 0.435f), sprites.HudPill, HudCardFallbackColor);
        TextMeshProUGUI bestLabel = CreateText("Label", bestPill, "EN İYİ SKOR", 22, MutedTextColor, TextAlignmentOptions.Center, FontStyles.Normal, true, 14f, 24f);
        StretchRect(bestLabel.rectTransform, new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.94f));

        startBestValue = CreateText("Value", bestPill, "0", 48, AccentBlueColor, TextAlignmentOptions.Center, FontStyles.Normal, true, 26f, 50f);
        StretchRect(startBestValue.rectTransform, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.70f));

        startBestLevelValue = CreateText("BestLevel", bestPill, "REKOR: SEV. 1", 22, ComboColor, TextAlignmentOptions.Center, FontStyles.Normal, true, 14f, 24f);
        StretchRect(startBestLevelValue.rectTransform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.30f));

        // Ana butonlar
        playBtn = CreateButton("PlayButton", content, "OYNA", new Vector2(0.14f, 0.165f), new Vector2(0.86f, 0.285f), sprites.BtnEmerald, PrimaryButtonColor, 56);
        howToPlayBtn = CreateButton("HowToPlayButton", content, "NASIL OYNANIR?", new Vector2(0.18f, 0.055f), new Vector2(0.82f, 0.138f), sprites.BtnBlue, AccentBlueColor, 34);

        // Ana menü canlı süzülme ve nefes alma efektini ekle ve bağla
        MainMenuFloatEffect floatEffect = startRoot.gameObject.AddComponent<MainMenuFloatEffect>();
        SerializedObject floatSO = new SerializedObject(floatEffect);
        floatSO.FindProperty("logoBadgeRect").objectReferenceValue = heroBadge;
        floatSO.FindProperty("playButtonRect").objectReferenceValue = playBtn.GetComponent<RectTransform>();

        AssignRectArrayProperty(floatSO.FindProperty("floatingGems"), new[] { gemLeft, gemCenter, gemRight });
        AssignRectArrayProperty(floatSO.FindProperty("driftingCornerTiles"), new[] { decoTopLeft, decoTopRight, decoBottomLeft, decoBottomRight });

        floatSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(floatEffect);

        return startRoot.gameObject;
    }

    private static GameObject BuildHowToPlayPanel(
        Transform canvasTransform,
        UiSpriteSet sprites,
        out Button closeBtn,
        out Button gotItBtn)
    {
        RectTransform overlay = CreateRect("HowToPlayPanel", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dim = overlay.gameObject.AddComponent<Image>();
        dim.color = OverlayDimColor;

        RectTransform safeContent = CreateSafeAreaRoot("HowToPlaySafeArea", overlay);
        RectTransform card = CreateSlicedImagePanel("Card", safeContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), sprites.CardWhite, PanelCardColor);
        card.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(0.92f, 0.88f, 920f, 1360f, 0.68f);

        TextMeshProUGUI title = CreateText("TitleText", card, "NASIL OYNANIR?", 50, DarkTextColor, TextAlignmentOptions.Left, FontStyles.Bold, true, 24f, 52f);
        StretchRect(title.rectTransform, new Vector2(0.07f, 0.86f), new Vector2(0.79f, 0.96f));

        // Sabit kare kapatma butonu
        RectTransform closeAnchor = CreateRect("CloseButtonAnchor", card, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        closeAnchor.pivot = new Vector2(1f, 1f);
        closeAnchor.anchoredPosition = new Vector2(-46f, -46f);
        closeAnchor.sizeDelta = new Vector2(96f, 96f);
        closeBtn = CreateFixedSquareButton("CloseHowToPlayButton", closeAnchor, "X", 0f, 96f, sprites.BtnAmber, AmberButtonColor, 40);

        // Satır 1: Köprü sürükleme
        CreateHowToPlaySingleIconRow(
            "Row1_Bridge",
            card,
            sprites.HudPill,
            sprites.NodeBridge,
            "Köprüyü sürükle veya dokunup taşı",
            new Vector2(0.06f, 0.695f),
            new Vector2(0.94f, 0.835f)
        );

        // Satır 2: Veri taşlarını merkeze çekme
        CreateHowToPlayDoubleIconRow(
            "Row2_DataTarget",
            card,
            sprites.HudPill,
            sprites.NodeData,
            sprites.NodeTarget,
            "3'lü hizada merkezden geçir, patlat!",
            new Vector2(0.06f, 0.525f),
            new Vector2(0.94f, 0.665f)
        );

        // Satır 3: Mor tehlike uyarısı
        CreateHowToPlaySingleIconRow(
            "Row3_Hazard",
            card,
            sprites.HudPill,
            sprites.NodeHazard,
            "Mor tehlikeden kaçın, süre kaybetme!",
            new Vector2(0.06f, 0.355f),
            new Vector2(0.94f, 0.495f)
        );

        // Satır 4: Süre bonusu taşı (Seviye 10+)
        CreateHowToPlaySingleIconRow(
            "Row4_TimeBonus",
            card,
            sprites.HudPill,
            sprites.NodeTimeBonus != null ? sprites.NodeTimeBonus : sprites.NodeTarget,
            "Seviye 10+: Süre taşı +10 sn verir!",
            new Vector2(0.06f, 0.185f),
            new Vector2(0.94f, 0.325f)
        );

        gotItBtn = CreateButton("GotItButton", card, "ANLADIM", new Vector2(0.16f, 0.045f), new Vector2(0.84f, 0.145f), sprites.BtnEmerald, PrimaryButtonColor, 44);

        return overlay.gameObject;
    }

    private static void CreateHowToPlaySingleIconRow(
        string name,
        Transform parent,
        Sprite pillSprite,
        Sprite iconSprite,
        string message,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        RectTransform row = CreateSlicedImagePanel(name, parent, anchorMin, anchorMax, pillSprite, HudCardFallbackColor);
        CreateSpriteIcon("Icon", row, iconSprite, new Vector2(0.04f, 0.14f), new Vector2(0.24f, 0.86f), 0f, Color.white);

        TextMeshProUGUI txt = CreateText("Text", row, message, 30, DarkTextColor, TextAlignmentOptions.Left, FontStyles.Bold, true, 18f, 32f);
        StretchRect(txt.rectTransform, new Vector2(0.27f, 0.12f), new Vector2(0.95f, 0.88f));
    }

    private static void CreateHowToPlayDoubleIconRow(
        string name,
        Transform parent,
        Sprite pillSprite,
        Sprite firstIcon,
        Sprite secondIcon,
        string message,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        RectTransform row = CreateSlicedImagePanel(name, parent, anchorMin, anchorMax, pillSprite, HudCardFallbackColor);
        CreateSpriteIcon("IconData", row, firstIcon, new Vector2(0.03f, 0.16f), new Vector2(0.19f, 0.84f), 6f, Color.white);
        CreateSpriteIcon("IconTarget", row, secondIcon, new Vector2(0.17f, 0.16f), new Vector2(0.33f, 0.84f), -6f, Color.white);

        TextMeshProUGUI txt = CreateText("Text", row, message, 30, DarkTextColor, TextAlignmentOptions.Left, FontStyles.Bold, true, 18f, 32f);
        StretchRect(txt.rectTransform, new Vector2(0.35f, 0.12f), new Vector2(0.95f, 0.88f));
    }

    private static RectTransform CreateSafeAreaRoot(string name, Transform parent)
    {
        RectTransform safeArea = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();
        return safeArea;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }

    private static void StretchRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreateSlicedImagePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Sprite sprite, Color fallbackColor)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        ApplySpriteOrFallback(img, sprite, fallbackColor);
        return rt;
    }

    private static void AssignRectArrayProperty(SerializedProperty prop, RectTransform[] items)
    {
        if (prop == null)
        {
            return;
        }

        if (items == null)
        {
            prop.arraySize = 0;
            return;
        }

        prop.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    private static RectTransform CreateSpriteIcon(string name, Transform parent, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, float zRotationDeg, Color tint)
    {
        if (sprite == null)
        {
            return null;
        }

        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        rt.localRotation = Quaternion.Euler(0f, 0f, zRotationDeg);

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = tint;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return rt;
    }

    private static TMP_FontAsset EnsureThemeFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ThemeFontAssetPath);
        if (existing != null)
        {
            existing.TryAddCharacters(WarmupChars, out _);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ThemeFontSourcePath);
        if (sourceFont == null)
        {
            Debug.LogWarning($"[BoomLock UI] Tema fontu bulunamadı: {ThemeFontSourcePath}");
            return null;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            64,
            6,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);

        if (fontAsset == null)
        {
            Debug.LogWarning("[BoomLock UI] TMP_FontAsset oluşturulamadı!");
            return null;
        }

        fontAsset.name = "Baloo2-ExtraBold SDF";
        fontAsset.TryAddCharacters(WarmupChars, out _);

        AssetDatabase.CreateAsset(fontAsset, ThemeFontAssetPath);
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = "Baloo2-ExtraBold Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = "Baloo2-ExtraBold Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment, FontStyles style, bool autoSize = false, float minFontSize = 16f, float maxFontSize = 72f)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (activeThemeFont != null)
        {
            tmp.font = activeThemeFont;
            // Baloo2 ExtraBold zaten dolgun olduğu için yapay Bold uygulanmaz
            tmp.fontStyle = FontStyles.Normal;
        }
        else
        {
            tmp.fontStyle = style;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (autoSize)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minFontSize;
            tmp.fontSizeMax = maxFontSize;
        }
        return tmp;
    }

    private static TextMeshProUGUI CreateStatCard(Transform parent, string name, string label, string value, Vector2 anchorMin, Vector2 anchorMax, Color valueColor, Sprite pillSprite)
    {
        RectTransform card = CreateSlicedImagePanel(name, parent, anchorMin, anchorMax, pillSprite, HudCardFallbackColor);

        TextMeshProUGUI labelTmp = CreateText("Label", card, label, 22, MutedTextColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 12f, 24f);
        StretchRect(labelTmp.rectTransform, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f));

        TextMeshProUGUI valueTmp = CreateText("Value", card, value, 42, valueColor, TextAlignmentOptions.Center, FontStyles.Bold, true, 20f, 44f);
        StretchRect(valueTmp.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.58f));
        return valueTmp;
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Sprite sprite, Color fallbackColor, float fontSize)
    {
        RectTransform rt = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        ApplySpriteOrFallback(img, sprite, fallbackColor);

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = CreateText("Text", rt, label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, true, 14f, fontSize);
        StretchRect(txt.rectTransform, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.93f));
        return btn;
    }

    private static Button CreateFixedSquareButton(string name, Transform parent, string label, float offsetXFromLeft, float size, Sprite sprite, Color fallbackColor, float fontSize)
    {
        RectTransform rt = CreateRect(name, parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(offsetXFromLeft, 0f);
        rt.sizeDelta = new Vector2(size, size);

        Image img = rt.gameObject.AddComponent<Image>();
        ApplySpriteOrFallback(img, sprite, fallbackColor);

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = CreateText("Text", rt, label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Normal, true, 16f, fontSize);
        StretchRect(txt.rectTransform, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.92f));
        return btn;
    }

    private static GameObject CreateResponsiveOverlayPanel(string name, Transform parent, out RectTransform cardRect, float wFrac, float hFrac, float maxW, float maxH, float aspect, Sprite cardSprite)
    {
        RectTransform overlay = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dim = overlay.gameObject.AddComponent<Image>();
        dim.color = OverlayDimColor;

        RectTransform safeContent = CreateSafeAreaRoot(name + "SafeArea", overlay);
        cardRect = CreateSlicedImagePanel("Card", safeContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), cardSprite, PanelCardColor);
        cardRect.gameObject.AddComponent<ResponsivePanelFitter>().ConfigureCenteredBox(wFrac, hFrac, maxW, maxH, aspect);

        return overlay.gameObject;
    }

    private static void ApplySpriteOrFallback(Image img, Sprite sprite, Color fallbackColor)
    {
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.color = fallbackColor;
        }
    }
}
#endif
