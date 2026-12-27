#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Seviye Tamamlandı (Win) ve Süre Doldu (Loss) ekranlarına ait 3B seramik sprite'ları
/// yapılandırır ve aktif sahnedeki EndScreenPresenter ile GameUIManager'a bağlar.
/// </summary>
public static class BoomLockEndScreensSetupTool
{
    private const string EndScreensFolder = "Assets/Sprites/UI/EndScreens";
    private const string PopupCardPath = EndScreensFolder + "/ui_popup_card_ceramic.png";
    private const string VictoryEmblemPath = EndScreensFolder + "/ui_emblem_victory.png";
    private const string TimeoutEmblemPath = EndScreensFolder + "/ui_emblem_timeout.png";
    private const string StarFilledPath = EndScreensFolder + "/ui_star_filled_3d.png";
    private const string StarEmptyPath = EndScreensFolder + "/ui_star_empty_3d.png";

    private const string MapStarFilledPath = "Assets/Sprites/Map/map_icon_star_filled.png";
    private const string MapStarEmptyPath = "Assets/Sprites/Map/map_icon_star_empty.png";

    private static readonly Vector4 PopupCardSliceBorder = new Vector4(72f, 72f, 72f, 72f);

    [MenuItem("Tools/BoomLock/Configure & Wire End Screens")]
    public static void ConfigureAndWireMenuItem()
    {
        ConfigureAndWire();
    }

    /// <summary>
    /// EndScreen sprite'larının import ayarlarını yapılandırır ve sahnedeki EndScreenPresenter'a bağlar.
    /// </summary>
    public static bool ConfigureAndWire()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int configuredCount = 0;
        if (ConfigureSpriteImporter(PopupCardPath, PopupCardSliceBorder, true)) configuredCount++;
        if (ConfigureSpriteImporter(VictoryEmblemPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(TimeoutEmblemPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(StarFilledPath, Vector4.zero, true)) configuredCount++;
        if (ConfigureSpriteImporter(StarEmptyPath, Vector4.zero, true)) configuredCount++;

        // Yedek olarak kullanılan harita yıldız sprite'larını da kontrol et
        ConfigureSpriteImporter(MapStarFilledPath, Vector4.zero, false);
        ConfigureSpriteImporter(MapStarEmptyPath, Vector4.zero, false);

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        GameUIManager uiManager = Object.FindFirstObjectByType<GameUIManager>(FindObjectsInactive.Include);
        if (uiManager == null)
        {
            Debug.LogError("[BoomLockEndScreensSetupTool] Aktif sahnede GameUIManager bulunamadı.");
            return false;
        }

        EndScreenPresenter presenter = uiManager.GetComponent<EndScreenPresenter>();
        if (presenter == null)
        {
            presenter = uiManager.gameObject.AddComponent<EndScreenPresenter>();
        }

        SerializedObject presenterSo = new SerializedObject(presenter);
        int wiredCount = 0;
        wiredCount += AssignSpriteProperty(presenterSo, "popupCardSprite", PopupCardPath);
        wiredCount += AssignSpriteProperty(presenterSo, "victoryEmblemSprite", VictoryEmblemPath);
        wiredCount += AssignSpriteProperty(presenterSo, "timeoutEmblemSprite", TimeoutEmblemPath);
        wiredCount += AssignSpriteProperty(presenterSo, "starFilledSprite", StarFilledPath);
        wiredCount += AssignSpriteProperty(presenterSo, "starEmptySprite", StarEmptyPath);
        presenterSo.ApplyModifiedProperties();

        SerializedObject uiSo = new SerializedObject(uiManager);
        SerializedProperty presenterProp = uiSo.FindProperty("endScreenPresenter");
        if (presenterProp != null)
        {
            presenterProp.objectReferenceValue = presenter;
            uiSo.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning("[BoomLockEndScreensSetupTool] GameUIManager üzerinde 'endScreenPresenter' alanı bulunamadı.");
        }

        EditorUtility.SetDirty(presenter);
        EditorUtility.SetDirty(uiManager);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log(
            $"[BoomLockEndScreensSetupTool] Tamamlandı. Yapılandırılan PNG: {configuredCount}/5, " +
            $"Bağlanan sprite: {wiredCount}/5. Sahne kirli (dirty) olarak işaretlendi.");

        return true;
    }

    private static bool ConfigureSpriteImporter(string assetPath, Vector4 border, bool applyBorder)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[BoomLockEndScreensSetupTool] Sprite bulunamadı veya içe aktarılamadı: {assetPath}");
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

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            dirty = true;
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

        if (importer.maxTextureSize != 512)
        {
            importer.maxTextureSize = 512;
            dirty = true;
        }

        if (applyBorder && importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            dirty = true;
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
            Debug.LogWarning($"[BoomLockEndScreensSetupTool] Alan bulunamadı: {propertyName}");
            return 0;
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            Debug.LogWarning($"[BoomLockEndScreensSetupTool] Sprite yüklenemedi: {assetPath}");
            return 0;
        }

        prop.objectReferenceValue = sprite;
        return 1;
    }
}
#endif
