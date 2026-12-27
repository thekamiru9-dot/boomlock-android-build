#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pofuduk (soft/pillowy) 3B saten-porselen UI sprite'larını yapılandırır ve aktif sahnedeki
/// EndScreenPresenter, PauseMenuPresenter, InGameHudPresenter ile GameUIManager'a bağlar.
/// </summary>
public static class BoomLockPuffyUISetupTool
{
    private const string PuffyFolder = "Assets/Sprites/UI/Puffy";
    private const string BtnEmeraldPath = PuffyFolder + "/ui_btn_puffy_emerald.png";
    private const string BtnBluePath = PuffyFolder + "/ui_btn_puffy_blue.png";
    private const string BtnAmberPath = PuffyFolder + "/ui_btn_puffy_amber.png";
    private const string BtnCoralPath = PuffyFolder + "/ui_btn_puffy_coral.png";
    private const string HudPillPath = PuffyFolder + "/ui_hud_pill_puffy.png";
    private const string PauseEmblemPath = PuffyFolder + "/ui_emblem_pause.png";
    private const string ScoreGemPath = PuffyFolder + "/ui_icon_score_gem.png";
    private const string BestTrophyPath = PuffyFolder + "/ui_icon_best_trophy.png";
    private const string TimerClockPath = PuffyFolder + "/ui_icon_timer_clock.png";
    private const string Coin3dPath = PuffyFolder + "/ui_icon_coin_3d.png";
    private const string HeartFullPath = PuffyFolder + "/ui_icon_heart_full.png";
    private const string HeartEmptyPath = PuffyFolder + "/ui_icon_heart_empty.png";
    private const string HeartBrokenPath = PuffyFolder + "/ui_icon_heart_broken.png";
    private const string PlusAmberPath = PuffyFolder + "/ui_btn_plus_amber.png";
    private const string Shop3dPath = PuffyFolder + "/ui_icon_shop_3d.png";
    private const string Gift3dPath = PuffyFolder + "/ui_icon_gift_3d.png";
    private const string Level3dPath = PuffyFolder + "/ui_icon_level_3d.png";
    private const string Check3dPath = PuffyFolder + "/ui_icon_check_3d.png";
    private const string PackCoinsStackPath = PuffyFolder + "/ui_pack_coins_stack.png";
    private const string PackCoinsPouchPath = PuffyFolder + "/ui_pack_coins_pouch.png";
    private const string PackCoinsChestPath = PuffyFolder + "/ui_pack_coins_chest.png";

    private const string PopupCardPath = "Assets/Sprites/UI/EndScreens/ui_popup_card_ceramic.png";
    private const string Star3dPath = "Assets/Sprites/UI/EndScreens/ui_star_filled_3d.png";
    private const string IconSoundOnPath = "Assets/Sprites/UI/icon_sound_on.png";
    private const string IconSoundOffPath = "Assets/Sprites/UI/icon_sound_off.png";
    private const string IconHapticOnPath = "Assets/Sprites/UI/icon_haptic_on.png";
    private const string IconHapticOffPath = "Assets/Sprites/UI/icon_haptic_off.png";

    private const string LandmarksFolder = "Assets/Sprites/Map/Landmarks";
    private static readonly string[] LandmarkPaths =
    {
        LandmarksFolder + "/map_b0_island_bridge.png",
        LandmarksFolder + "/map_b0_garden_tree.png",
        LandmarksFolder + "/map_b1_ice_spire.png",
        LandmarksFolder + "/map_b1_frost_arch.png",
        LandmarksFolder + "/map_b2_marble_pillars.png",
        LandmarksFolder + "/map_b2_sun_gazebo.png",
        LandmarksFolder + "/map_b3_portal_ring.png",
        LandmarksFolder + "/map_b3_arcane_crystal.png",
        LandmarksFolder + "/map_b4_sun_aqueduct.png",
        LandmarksFolder + "/map_b4_amber_beacon.png",
        LandmarksFolder + "/map_b5_turquoise_tower.png",
        LandmarksFolder + "/map_b5_lagoon_island.png",
        LandmarksFolder + "/map_b6_prism_citadel.png",
        LandmarksFolder + "/map_b6_crown_monument.png",
    };

    private const string BackdropsFolder = "Assets/Sprites/Map/Backdrops";
    private static readonly string[] BackdropPaths =
    {
        BackdropsFolder + "/map_bg_biome_0.png",
        BackdropsFolder + "/map_bg_biome_1.png",
        BackdropsFolder + "/map_bg_biome_2.png",
        BackdropsFolder + "/map_bg_biome_3.png",
        BackdropsFolder + "/map_bg_biome_4.png",
        BackdropsFolder + "/map_bg_biome_5.png",
        BackdropsFolder + "/map_bg_biome_6.png",
    };

    private static readonly string[] ExtraLandmarkPaths =
    {
        LandmarksFolder + "/map_b0_sundial_lantern.png",
        LandmarksFolder + "/map_b1_frost_lantern_pines.png",
        null,
        null,
        null,
        null,
        null,
    };

    private const string MidgroundsFolder = "Assets/Sprites/Map/Midgrounds";
    private static readonly string[] MidgroundPaths =
    {
        MidgroundsFolder + "/map_mid_biome_0.png",
        MidgroundsFolder + "/map_mid_biome_1.png",
        MidgroundsFolder + "/map_mid_biome_2.png",
        MidgroundsFolder + "/map_mid_biome_3.png",
        MidgroundsFolder + "/map_mid_biome_4.png",
        MidgroundsFolder + "/map_mid_biome_5.png",
        MidgroundsFolder + "/map_mid_biome_6.png",
    };

    private const string TerrainFolder = "Assets/Sprites/Map/Terrain";
    private const string TerrainB0MeadowPath = TerrainFolder + "/terrain_b0_meadow.png";
    private const string TerrainB0ToB1Path = TerrainFolder + "/terrain_b0_b1_transition.png";
    private const string TerrainB1GlacierPath = TerrainFolder + "/terrain_b1_glacier.png";

    private const string PropsFolder = "Assets/Sprites/Map/Props";
    private const string PropB0BridgePath = PropsFolder + "/prop_b0_stone_wood_bridge.png";
    private const string PropB0TreesPath = PropsFolder + "/prop_b0_meadow_trees.png";
    private const string PropB0RocksPath = PropsFolder + "/prop_b0_river_rocks.png";
    private const string PropB0CottagePath = PropsFolder + "/prop_b0_bridge_cottage.png";
    private const string PropB1MountainsPath = PropsFolder + "/prop_b1_snowy_mountains.png";
    private const string PropB1IceRocksPath = PropsFolder + "/prop_b1_ice_rocks.png";
    private const string PropB1PinesPath = PropsFolder + "/prop_b1_snow_pines.png";
    private const string PropB1PassPath = PropsFolder + "/prop_b1_mountain_pass.png";

    private const string WorldPanelsFolder = "Assets/Sprites/Map/WorldPanels";
    private static readonly string[] WorldPanelPaths =
    {
        WorldPanelsFolder + "/world_panel_0.png",
        WorldPanelsFolder + "/world_panel_1.png",
        WorldPanelsFolder + "/world_panel_2.png",
        WorldPanelsFolder + "/world_panel_3.png",
        WorldPanelsFolder + "/world_panel_4.png",
        WorldPanelsFolder + "/world_panel_5.png",
        WorldPanelsFolder + "/world_panel_6.png",
        WorldPanelsFolder + "/world_panel_7.png",
        WorldPanelsFolder + "/world_panel_8.png",
        WorldPanelsFolder + "/world_panel_9.png",
        WorldPanelsFolder + "/world_panel_10.png",
        WorldPanelsFolder + "/world_panel_11.png",
        WorldPanelsFolder + "/world_panel_12.png",
        WorldPanelsFolder + "/world_panel_13.png",
        WorldPanelsFolder + "/world_panel_14.png",
        WorldPanelsFolder + "/world_panel_15.png",
    };

    private const string StonePadUnlockedPath = PuffyFolder + "/ui_map_stone_unlocked.png";
    private const string StonePadCompletedPath = PuffyFolder + "/ui_map_stone_completed.png";
    private const string StonePadActivePath = PuffyFolder + "/ui_map_stone_active.png";
    private const string StonePadLockedPath = PuffyFolder + "/ui_map_stone_locked.png";

    private static readonly Vector4 ButtonSliceBorder = new Vector4(64f, 56f, 64f, 56f);
    private static readonly Vector4 HudPillSliceBorder = new Vector4(56f, 48f, 56f, 48f);

    [MenuItem("Tools/BoomLock/Configure & Wire Puffy UI")]
    public static void ConfigureAndWireMenuItem()
    {
        ConfigureAndWire();
    }

    /// <summary>
    /// Tüm 17 pofuduk PNG sprite'ının import ayarlarını yapılandırır ve aktif sahneye bağlar.
    /// </summary>
    public static bool ConfigureAndWire()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int configuredCount = 0;
        if (ConfigureSpriteImporter(BtnEmeraldPath, ButtonSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(BtnBluePath, ButtonSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(BtnAmberPath, ButtonSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(BtnCoralPath, ButtonSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(HudPillPath, HudPillSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(PauseEmblemPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(ScoreGemPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(BestTrophyPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(TimerClockPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(Coin3dPath, Vector4.zero, true, 512, true)) configuredCount++;
        if (ConfigureSpriteImporter(HeartFullPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(HeartEmptyPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(HeartBrokenPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(PlusAmberPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(Shop3dPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(Gift3dPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(Level3dPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(Check3dPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(PackCoinsStackPath, Vector4.zero, true, 512, true)) configuredCount++;
        if (ConfigureSpriteImporter(PackCoinsPouchPath, Vector4.zero, true, 512, true)) configuredCount++;
        if (ConfigureSpriteImporter(PackCoinsChestPath, Vector4.zero, true, 512, true)) configuredCount++;

        int landmarkConfiguredCount = 0;
        for (int i = 0; i < LandmarkPaths.Length; i++)
        {
            if (ConfigureSpriteImporter(LandmarkPaths[i], Vector4.zero, true))
            {
                landmarkConfiguredCount++;
            }
        }

        int backdropConfiguredCount = 0;
        for (int i = 0; i < BackdropPaths.Length; i++)
        {
            if (ConfigureSpriteImporter(BackdropPaths[i], Vector4.zero, true, 1024))
            {
                backdropConfiguredCount++;
            }
        }

        int extraLandmarkConfiguredCount = 0;
        for (int i = 0; i < ExtraLandmarkPaths.Length; i++)
        {
            if (!string.IsNullOrEmpty(ExtraLandmarkPaths[i]) && System.IO.File.Exists(ExtraLandmarkPaths[i]))
            {
                if (ConfigureSpriteImporter(ExtraLandmarkPaths[i], Vector4.zero, true))
                {
                    extraLandmarkConfiguredCount++;
                }
            }
        }

        int midgroundConfiguredCount = 0;
        for (int i = 0; i < MidgroundPaths.Length; i++)
        {
            if (!string.IsNullOrEmpty(MidgroundPaths[i]) && System.IO.File.Exists(MidgroundPaths[i]))
            {
                if (ConfigureSpriteImporter(MidgroundPaths[i], Vector4.zero, true, 1024))
                {
                    midgroundConfiguredCount++;
                }
            }
        }

        int planetaryTerrainCount = 0;
        if (ConfigureSpriteImporter(TerrainB0MeadowPath, Vector4.zero, true, 2048, true)) planetaryTerrainCount++;
        if (ConfigureSpriteImporter(TerrainB0ToB1Path, Vector4.zero, true, 2048, true)) planetaryTerrainCount++;
        if (ConfigureSpriteImporter(TerrainB1GlacierPath, Vector4.zero, true, 2048, true)) planetaryTerrainCount++;

        int planetaryPropsCount = 0;
        if (ConfigureSpriteImporter(PropB0BridgePath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB0TreesPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB0RocksPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB0CottagePath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB1MountainsPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB1IceRocksPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB1PinesPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;
        if (ConfigureSpriteImporter(PropB1PassPath, Vector4.zero, true, 512, true)) planetaryPropsCount++;

        int worldPanelCount = 0;
        for (int i = 0; i < WorldPanelPaths.Length; i++)
        {
            if (ConfigureSpriteImporter(WorldPanelPaths[i], Vector4.zero, true, 2048, true))
            {
                worldPanelCount++;
            }
        }

        int stonePadCount = 0;
        if (ConfigureSpriteImporter(StonePadUnlockedPath, Vector4.zero, true, 512, true)) stonePadCount++;
        if (ConfigureSpriteImporter(StonePadCompletedPath, Vector4.zero, true, 512, true)) stonePadCount++;
        if (ConfigureSpriteImporter(StonePadActivePath, Vector4.zero, true, 512, true)) stonePadCount++;
        if (ConfigureSpriteImporter(StonePadLockedPath, Vector4.zero, true, 512, true)) stonePadCount++;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        GameUIManager uiManager = Object.FindFirstObjectByType<GameUIManager>(FindObjectsInactive.Include);
        if (uiManager == null)
        {
            Debug.LogError("[BoomLockPuffyUISetupTool] Aktif sahnede GameUIManager bulunamadı.");
            return false;
        }

        EndScreenPresenter endPresenter = GetOrAddComponent<EndScreenPresenter>(uiManager.gameObject);
        PauseMenuPresenter pausePresenter = GetOrAddComponent<PauseMenuPresenter>(uiManager.gameObject);
        InGameHudPresenter hudPresenter = GetOrAddComponent<InGameHudPresenter>(uiManager.gameObject);

        int wiredCount = 0;

        // 1. EndScreenPresenter
        SerializedObject endSo = new SerializedObject(endPresenter);
        wiredCount += AssignSpriteProperty(endSo, "btnPuffyEmerald", BtnEmeraldPath);
        wiredCount += AssignSpriteProperty(endSo, "btnPuffyBlue", BtnBluePath);
        wiredCount += AssignSpriteProperty(endSo, "btnPuffyAmber", BtnAmberPath);
        wiredCount += AssignSpriteProperty(endSo, "btnPuffyCoral", BtnCoralPath);
        wiredCount += AssignSpriteProperty(endSo, "hudPillPuffy", HudPillPath);
        wiredCount += AssignSpriteProperty(endSo, "iconScoreGem", ScoreGemPath);
        wiredCount += AssignSpriteProperty(endSo, "iconBestTrophy", BestTrophyPath);
        wiredCount += AssignSpriteProperty(endSo, "iconTimerClock", TimerClockPath);
        wiredCount += AssignSpriteProperty(endSo, "iconHeartFull", HeartFullPath);
        wiredCount += AssignSpriteProperty(endSo, "iconHeartEmpty", HeartEmptyPath);
        wiredCount += AssignSpriteProperty(endSo, "iconHeartBroken", HeartBrokenPath);
        wiredCount += AssignSpriteProperty(endSo, "iconCoin3d", Coin3dPath);
        endSo.ApplyModifiedProperties();

        // 2. PauseMenuPresenter
        SerializedObject pauseSo = new SerializedObject(pausePresenter);
        wiredCount += AssignSpriteProperty(pauseSo, "popupCardSprite", PopupCardPath);
        wiredCount += AssignSpriteProperty(pauseSo, "pauseEmblemSprite", PauseEmblemPath);
        wiredCount += AssignSpriteProperty(pauseSo, "hudPillPuffy", HudPillPath);
        wiredCount += AssignSpriteProperty(pauseSo, "btnPuffyEmerald", BtnEmeraldPath);
        wiredCount += AssignSpriteProperty(pauseSo, "btnPuffyBlue", BtnBluePath);
        wiredCount += AssignSpriteProperty(pauseSo, "btnPuffyAmber", BtnAmberPath);
        wiredCount += AssignSpriteProperty(pauseSo, "btnPuffyCoral", BtnCoralPath);
        wiredCount += AssignSpriteProperty(pauseSo, "iconSoundOn", IconSoundOnPath);
        wiredCount += AssignSpriteProperty(pauseSo, "iconSoundOff", IconSoundOffPath);
        wiredCount += AssignSpriteProperty(pauseSo, "iconHapticOn", IconHapticOnPath);
        wiredCount += AssignSpriteProperty(pauseSo, "iconHapticOff", IconHapticOffPath);
        pauseSo.ApplyModifiedProperties();

        // 3. InGameHudPresenter
        SerializedObject hudSo = new SerializedObject(hudPresenter);
        wiredCount += AssignSpriteProperty(hudSo, "hudPillPuffy", HudPillPath);
        wiredCount += AssignSpriteProperty(hudSo, "btnPuffyBlue", BtnBluePath);
        wiredCount += AssignSpriteProperty(hudSo, "btnPuffyAmber", BtnAmberPath);
        wiredCount += AssignSpriteProperty(hudSo, "iconScoreGem", ScoreGemPath);
        wiredCount += AssignSpriteProperty(hudSo, "iconBestTrophy", BestTrophyPath);
        wiredCount += AssignSpriteProperty(hudSo, "iconTimerClock", TimerClockPath);
        wiredCount += AssignSpriteProperty(hudSo, "iconCoin3d", Coin3dPath);
        hudSo.ApplyModifiedProperties();

        // 4. GameUIManager presenter referansları ve giriş ekranı pofuduk 3B sprite'ları
        SerializedObject uiSo = new SerializedObject(uiManager);
        AssignObjectProperty(uiSo, "endScreenPresenter", endPresenter);
        AssignObjectProperty(uiSo, "pauseMenuPresenter", pausePresenter);
        AssignObjectProperty(uiSo, "inGameHudPresenter", hudPresenter);
        wiredCount += AssignSpriteProperty(uiSo, "startPuffyEmerald", BtnEmeraldPath);
        wiredCount += AssignSpriteProperty(uiSo, "startPuffyBlue", BtnBluePath);
        wiredCount += AssignSpriteProperty(uiSo, "startPuffyAmber", BtnAmberPath);
        wiredCount += AssignSpriteProperty(uiSo, "startPuffyHudPill", HudPillPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconCoin3d", Coin3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconHeartFull", HeartFullPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconHeartEmpty", HeartEmptyPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconHeartBroken", HeartBrokenPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconPlusAmber", PlusAmberPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconShop3d", Shop3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconGift3d", Gift3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconLevel3d", Level3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconStar3d", Star3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "startIconCheck3d", Check3dPath);
        wiredCount += AssignSpriteProperty(uiSo, "packCoinsStack", PackCoinsStackPath);
        wiredCount += AssignSpriteProperty(uiSo, "packCoinsPouch", PackCoinsPouchPath);
        wiredCount += AssignSpriteProperty(uiSo, "packCoinsChest", PackCoinsChestPath);
        wiredCount += AssignSpriteArrayProperty(uiSo, "mapBiomeLandmarks", LandmarkPaths);
        wiredCount += AssignSpriteArrayProperty(uiSo, "mapBiomeExtraLandmarks", ExtraLandmarkPaths, true);
        wiredCount += AssignSpriteArrayProperty(uiSo, "mapBiomeBackdrops", BackdropPaths);
        wiredCount += AssignSpriteArrayProperty(uiSo, "mapBiomeMidgrounds", MidgroundPaths, true);
        wiredCount += AssignPlanetaryMapAssets(uiSo, "mapPlanetaryAssets");
        wiredCount += AssignSpriteProperty(uiSo, "stonePadUnlocked", StonePadUnlockedPath);
        wiredCount += AssignSpriteProperty(uiSo, "stonePadCompleted", StonePadCompletedPath);
        wiredCount += AssignSpriteProperty(uiSo, "stonePadActive", StonePadActivePath);
        wiredCount += AssignSpriteProperty(uiSo, "stonePadLocked", StonePadLockedPath);
        uiSo.ApplyModifiedProperties();

        // 5. LevelMapController (varsa)
        LevelMapController mapCtrl = Object.FindFirstObjectByType<LevelMapController>(FindObjectsInactive.Include);
        if (mapCtrl != null)
        {
            SerializedObject mapSo = new SerializedObject(mapCtrl);
            wiredCount += AssignSpriteProperty(mapSo, "puffyEmeraldSprite", BtnEmeraldPath);
            wiredCount += AssignSpriteProperty(mapSo, "puffyBlueSprite", BtnBluePath);
            wiredCount += AssignSpriteProperty(mapSo, "puffyAmberSprite", BtnAmberPath);
            wiredCount += AssignSpriteProperty(mapSo, "puffyHudPillSprite", HudPillPath);
            wiredCount += AssignSpriteArrayProperty(mapSo, "biomeLandmarkSprites", LandmarkPaths);
            wiredCount += AssignSpriteArrayProperty(mapSo, "biomeExtraLandmarkSprites", ExtraLandmarkPaths, true);
            wiredCount += AssignSpriteArrayProperty(mapSo, "biomeBackdropSprites", BackdropPaths);
            wiredCount += AssignSpriteArrayProperty(mapSo, "biomeMidgroundSprites", MidgroundPaths, true);
            wiredCount += AssignPlanetaryMapAssets(mapSo, "planetaryMapAssets");
            wiredCount += AssignSpriteProperty(mapSo, "stonePadUnlockedSprite", StonePadUnlockedPath);
            wiredCount += AssignSpriteProperty(mapSo, "stonePadCompletedSprite", StonePadCompletedPath);
            wiredCount += AssignSpriteProperty(mapSo, "stonePadActiveSprite", StonePadActivePath);
            wiredCount += AssignSpriteProperty(mapSo, "stonePadLockedSprite", StonePadLockedPath);
            mapSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(mapCtrl);
        }

        // 6. StartScreenPresenter (varsa)
        StartScreenPresenter startPresenter = Object.FindFirstObjectByType<StartScreenPresenter>(FindObjectsInactive.Include);
        if (startPresenter != null)
        {
            SerializedObject startSo = new SerializedObject(startPresenter);
            wiredCount += AssignSpriteProperty(startSo, "puffyEmeraldSprite", BtnEmeraldPath);
            wiredCount += AssignSpriteProperty(startSo, "puffyBlueSprite", BtnBluePath);
            wiredCount += AssignSpriteProperty(startSo, "puffyAmberSprite", BtnAmberPath);
            wiredCount += AssignSpriteProperty(startSo, "puffyHudPillSprite", HudPillPath);
            wiredCount += AssignSpriteProperty(startSo, "iconCoin3dSprite", Coin3dPath);
            wiredCount += AssignSpriteProperty(startSo, "iconPlusAmberSprite", PlusAmberPath);
            wiredCount += AssignSpriteProperty(startSo, "iconShop3dSprite", Shop3dPath);
            wiredCount += AssignSpriteProperty(startSo, "iconGift3dSprite", Gift3dPath);
            wiredCount += AssignSpriteProperty(startSo, "iconLevel3dSprite", Level3dPath);
            wiredCount += AssignSpriteProperty(startSo, "iconStar3dSprite", Star3dPath);
            wiredCount += AssignSpriteProperty(startSo, "iconCheck3dSprite", Check3dPath);
            startSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(startPresenter);
        }

        // 7. CosmeticShopPresenter (varsa)
        CosmeticShopPresenter shopPresenter = Object.FindFirstObjectByType<CosmeticShopPresenter>(FindObjectsInactive.Include);
        if (shopPresenter != null)
        {
            SerializedObject shopSo = new SerializedObject(shopPresenter);
            wiredCount += AssignSpriteProperty(shopSo, "puffyEmeraldSprite", BtnEmeraldPath);
            wiredCount += AssignSpriteProperty(shopSo, "puffyBlueSprite", BtnBluePath);
            wiredCount += AssignSpriteProperty(shopSo, "puffyAmberSprite", BtnAmberPath);
            wiredCount += AssignSpriteProperty(shopSo, "puffyCoralSprite", BtnCoralPath);
            wiredCount += AssignSpriteProperty(shopSo, "puffyHudPillSprite", HudPillPath);
            wiredCount += AssignSpriteProperty(shopSo, "iconCoin3dSprite", Coin3dPath);
            wiredCount += AssignSpriteProperty(shopSo, "iconShop3dSprite", Shop3dPath);
            shopSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(shopPresenter);
        }

        EditorUtility.SetDirty(endPresenter);
        EditorUtility.SetDirty(pausePresenter);
        EditorUtility.SetDirty(hudPresenter);
        EditorUtility.SetDirty(uiManager);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log(
            $"[BoomLockPuffyUISetupTool] Tamamlandı. Yapılandırılan UI PNG: {configuredCount}/21, " +
            $"Biyom Manzarası PNG: {landmarkConfiguredCount}/{LandmarkPaths.Length}, " +
            $"Ekstra Manzara PNG: {extraLandmarkConfiguredCount}/{ExtraLandmarkPaths.Length}, " +
            $"Biyom Arka Planı PNG: {backdropConfiguredCount}/{BackdropPaths.Length}, " +
            $"Orta Plan Silüeti PNG: {midgroundConfiguredCount}/{MidgroundPaths.Length}, " +
            $"Gezegen Zemini PNG: {planetaryTerrainCount}/3, " +
            $"Gezegen 2.5D Prop PNG: {planetaryPropsCount}/8, " +
            $"3B Dünya Paneli PNG: {worldPanelCount}/{WorldPanelPaths.Length}, " +
            $"Yuvarlak Taş Platform PNG: {stonePadCount}/4, " +
            $"Bağlanan sprite: {wiredCount}. Sahne kirli (dirty) olarak işaretlendi.");

        return true;
    }

    private static int AssignPlanetaryMapAssets(SerializedObject so, string structPropName)
    {
        SerializedProperty root = so.FindProperty(structPropName);
        if (root == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Struct alanı bulunamadı: {so.targetObject.name}.{structPropName}");
            return 0;
        }

        int count = 0;
        count += AssignChildSprite(root, "terrainB0Meadow", TerrainB0MeadowPath);
        count += AssignChildSprite(root, "terrainB0ToB1Transition", TerrainB0ToB1Path);
        count += AssignChildSprite(root, "terrainB1Glacier", TerrainB1GlacierPath);
        count += AssignChildSprite(root, "propB0Bridge", PropB0BridgePath);
        count += AssignChildSprite(root, "propB0Trees", PropB0TreesPath);
        count += AssignChildSprite(root, "propB0Rocks", PropB0RocksPath);
        count += AssignChildSprite(root, "propB0Cottage", PropB0CottagePath);
        count += AssignChildSprite(root, "propB1Mountains", PropB1MountainsPath);
        count += AssignChildSprite(root, "propB1IceRocks", PropB1IceRocksPath);
        count += AssignChildSprite(root, "propB1Pines", PropB1PinesPath);
        count += AssignChildSprite(root, "propB1PassStructure", PropB1PassPath);

        SerializedProperty panelsProp = root.FindPropertyRelative("worldPanels");
        if (panelsProp != null && panelsProp.isArray)
        {
            panelsProp.arraySize = WorldPanelPaths.Length;
            for (int i = 0; i < WorldPanelPaths.Length; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(WorldPanelPaths[i]);
                if (sp != null)
                {
                    panelsProp.GetArrayElementAtIndex(i).objectReferenceValue = sp;
                    count++;
                }
            }
        }

        return count;
    }

    private static int AssignChildSprite(SerializedProperty parentProp, string childName, string assetPath)
    {
        SerializedProperty prop = parentProp.FindPropertyRelative(childName);
        if (prop == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Alt alan bulunamadı: {parentProp.propertyPath}.{childName}");
            return 0;
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Sprite yüklenemedi: {assetPath}");
            return 0;
        }

        prop.objectReferenceValue = sprite;
        return 1;
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        T existing = target.GetComponent<T>();
        return existing != null ? existing : target.AddComponent<T>();
    }

    private static bool ConfigureSpriteImporter(string assetPath, Vector4 border, bool applyBorder, int maxTextureSize = 512, bool highQualityMipmapped = false)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Sprite bulunamadı veya içe aktarılamadı: {assetPath}");
            return false;
        }

        bool dirty = false;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            dirty = true;
        }

        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            dirty = true;
        }

        if (importer.mipmapEnabled != highQualityMipmapped)
        {
            importer.mipmapEnabled = highQualityMipmapped;
            dirty = true;
        }

        if (highQualityMipmapped)
        {
            if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
            {
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                dirty = true;
            }

            if (importer.filterMode != FilterMode.Trilinear)
            {
                importer.filterMode = FilterMode.Trilinear;
                dirty = true;
            }

            if (importer.anisoLevel != 4)
            {
                importer.anisoLevel = 4;
                dirty = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
        }

        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            dirty = true;
        }

        if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f))
        {
            importer.spritePixelsPerUnit = 100f;
            dirty = true;
        }

        if (importer.maxTextureSize != maxTextureSize)
        {
            importer.maxTextureSize = maxTextureSize;
            dirty = true;
        }

        if (applyBorder && importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            dirty = true;
        }

        // 9-slice olmayan sprite'larda mobil GPU overdraw'ı azaltmak için Tight mesh kullan
        bool isNineSlice = applyBorder && border != Vector4.zero;
        if (!isNineSlice)
        {
            TextureImporterSettings texSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(texSettings);
            if (texSettings.spriteMeshType != SpriteMeshType.Tight)
            {
                texSettings.spriteMeshType = SpriteMeshType.Tight;
                importer.SetTextureSettings(texSettings);
                dirty = true;
            }
        }

        if (dirty)
        {
            importer.SaveAndReimport();
        }

        return true;
    }

    private static int AssignSpriteProperty(SerializedObject so, string propertyName, string assetPath)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Alan bulunamadı: {propertyName}");
            return 0;
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Sprite yüklenemedi: {assetPath}");
            return 0;
        }

        prop.objectReferenceValue = sprite;
        return 1;
    }

    private static int AssignSpriteArrayProperty(SerializedObject so, string propertyName, string[] assetPaths, bool allowMissing = false)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null || !prop.isArray)
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] Dizi alanı bulunamadı: {propertyName}");
            return 0;
        }

        prop.arraySize = assetPaths.Length;
        int assigned = 0;
        for (int i = 0; i < assetPaths.Length; i++)
        {
            string path = assetPaths[i];
            Sprite sprite = (!string.IsNullOrEmpty(path) && (!allowMissing || System.IO.File.Exists(path)))
                ? AssetDatabase.LoadAssetAtPath<Sprite>(path)
                : null;
            SerializedProperty element = prop.GetArrayElementAtIndex(i);
            element.objectReferenceValue = sprite;
            if (sprite != null)
            {
                assigned++;
            }
            else if (!allowMissing)
            {
                Debug.LogWarning($"[BoomLockPuffyUISetupTool] Manzara sprite'ı yüklenemedi: {path}");
            }
        }

        return assigned;
    }

    private static void AssignObjectProperty(SerializedObject so, string propertyName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning($"[BoomLockPuffyUISetupTool] GameUIManager üzerinde '{propertyName}' alanı bulunamadı.");
        }
    }
}
#endif
