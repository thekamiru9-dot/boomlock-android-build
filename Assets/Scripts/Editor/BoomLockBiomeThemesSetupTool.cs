#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Assets/Sprites/Themes altındaki 6 biyom klasöründeki PNG sprite'larını yapılandırır
/// ve aktif sahnedeki BiomeThemeController bileşeninin biomeSpritePacks dizisine bağlar.
/// </summary>
public static class BoomLockBiomeThemesSetupTool
{
    private const string ThemesRootPath = "Assets/Sprites/Themes";
    private const int BiomePackCount = 7;

    private static readonly Vector4 ButtonSliceBorder = new Vector4(48f, 42f, 48f, 52f);

    private struct BiomeFolderEntry
    {
        public readonly int index;
        public readonly string folderName;

        public BiomeFolderEntry(int index, string folderName)
        {
            this.index = index;
            this.folderName = folderName;
        }
    }

    private static readonly BiomeFolderEntry[] BiomeFolders =
    {
        new BiomeFolderEntry(1, "BuzulGecit"),
        new BiomeFolderEntry(2, "SutunAvlu"),
        new BiomeFolderEntry(3, "PortalOdasi"),
        new BiomeFolderEntry(4, "KemerHatti"),
        new BiomeFolderEntry(5, "TurkuazKule"),
        new BiomeFolderEntry(6, "PrizmaZirve")
    };

    [MenuItem("Tools/BoomLock/Configure & Wire Biome Themes")]
    public static void ConfigureAndWireMenuItem()
    {
        ConfigureAndWire();
    }

    /// <summary>
    /// Biyom tema sprite'larını import ayarlarıyla yapılandırır ve sahnedeki BiomeThemeController'a bağlar.
    /// script eval üzerinden doğrudan çağrılabilir.
    /// </summary>
    public static bool ConfigureAndWire()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        if (!AssetDatabase.IsValidFolder(ThemesRootPath))
        {
            Debug.LogError($"[BoomLockBiomeThemesSetupTool] Klasör bulunamadı: {ThemesRootPath}");
            return false;
        }

        int configuredPngCount = 0;
        int wiredSpriteCount = 0;
        int configuredBiomeCount = 0;

        // 1. Önce tüm biyom PNG'lerinin TextureImporter ayarlarını yapılandır
        for (int i = 0; i < BiomeFolders.Length; i++)
        {
            string folderPath = $"{ThemesRootPath}/{BiomeFolders[i].folderName}";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogWarning($"[BoomLockBiomeThemesSetupTool] Biyom klasörü eksik: {folderPath}");
                continue;
            }

            string[] pngFiles = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly);
            for (int f = 0; f < pngFiles.Length; f++)
            {
                string assetPath = pngFiles[f].Replace('\\', '/');
                if (ConfigureTextureImporter(assetPath))
                {
                    configuredPngCount++;
                }
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 2. Aktif sahnede BiomeThemeController bileşenini bul veya GameManager'a ekle
        BiomeThemeController controller = Object.FindFirstObjectByType<BiomeThemeController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gameManager == null)
            {
                Debug.LogError("[BoomLockBiomeThemesSetupTool] Sahnede GameManager veya BiomeThemeController bulunamadı.");
                return false;
            }

            controller = gameManager.gameObject.AddComponent<BiomeThemeController>();
        }

        // 3. SerializedObject ile biomeSpritePacks dizisini (uzunluk 7) doldur
        SerializedObject so = new SerializedObject(controller);
        SerializedProperty packsProp = so.FindProperty("biomeSpritePacks");
        if (packsProp == null)
        {
            Debug.LogError("[BoomLockBiomeThemesSetupTool] BiomeThemeController üzerinde 'biomeSpritePacks' alanı bulunamadı.");
            return false;
        }

        packsProp.arraySize = BiomePackCount;

        // İndeks 0 (İlk Köprü - varsayılan tema) boş bırakılır; varsayılan sprite'lara düşer
        ClearPack(packsProp.GetArrayElementAtIndex(0));

        for (int i = 0; i < BiomeFolders.Length; i++)
        {
            BiomeFolderEntry entry = BiomeFolders[i];
            string folderPath = $"{ThemesRootPath}/{entry.folderName}";
            SerializedProperty element = packsProp.GetArrayElementAtIndex(entry.index);
            ClearPack(element);

            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                continue;
            }

            int packSprites = 0;
            packSprites += AssignSprite(element, "emptyCell", $"{folderPath}/cell_empty.png");
            packSprites += AssignSprite(element, "targetNode", $"{folderPath}/node_target.png");
            packSprites += AssignSprite(element, "bridgeNode", $"{folderPath}/node_bridge.png");
            packSprites += AssignSprite(element, "dataNode", $"{folderPath}/node_data.png");
            packSprites += AssignSprite(element, "portalNode", $"{folderPath}/node_portal.png");
            packSprites += AssignSprite(element, "btnEmerald", $"{folderPath}/btn_emerald.png");
            packSprites += AssignSprite(element, "btnBlue", $"{folderPath}/btn_blue.png");
            packSprites += AssignSprite(element, "btnAmber", $"{folderPath}/btn_amber.png");

            if (packSprites > 0)
            {
                configuredBiomeCount++;
                wiredSpriteCount += packSprites;
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log(
            $"[BoomLockBiomeThemesSetupTool] Tamamlandı. Yapılandırılan PNG: {configuredPngCount}, " +
            $"Biyom paketi: {configuredBiomeCount}/{BiomeFolders.Length}, Bağlanan sprite: {wiredSpriteCount}. " +
            "Sahne kirli (dirty) olarak işaretlendi.");

        return true;
    }

    private static bool ConfigureTextureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return false;
        }

        string fileName = Path.GetFileName(assetPath).ToLowerInvariant();
        bool isButton = fileName.StartsWith("btn_");
        bool isCellOrNode = fileName == "cell_empty.png" || fileName.StartsWith("node_");

        if (!isButton && !isCellOrNode)
        {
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

        float targetPpu = isButton ? 100f : 256f;
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, targetPpu))
        {
            importer.spritePixelsPerUnit = targetPpu;
            dirty = true;
        }

        if (importer.maxTextureSize != 512)
        {
            importer.maxTextureSize = 512;
            dirty = true;
        }

        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            dirty = true;
        }

        if (isButton && importer.spriteBorder != ButtonSliceBorder)
        {
            importer.spriteBorder = ButtonSliceBorder;
            dirty = true;
        }

        if (dirty)
        {
            importer.SaveAndReimport();
        }

        return true;
    }

    private static void ClearPack(SerializedProperty packProp)
    {
        if (packProp == null)
        {
            return;
        }

        packProp.FindPropertyRelative("emptyCell").objectReferenceValue = null;
        packProp.FindPropertyRelative("targetNode").objectReferenceValue = null;
        packProp.FindPropertyRelative("bridgeNode").objectReferenceValue = null;
        packProp.FindPropertyRelative("dataNode").objectReferenceValue = null;
        SerializedProperty portalProp = packProp.FindPropertyRelative("portalNode");
        if (portalProp != null) portalProp.objectReferenceValue = null;
        packProp.FindPropertyRelative("btnEmerald").objectReferenceValue = null;
        packProp.FindPropertyRelative("btnBlue").objectReferenceValue = null;
        packProp.FindPropertyRelative("btnAmber").objectReferenceValue = null;
    }

    private static int AssignSprite(SerializedProperty packProp, string propertyName, string assetPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            return 0;
        }

        SerializedProperty prop = packProp.FindPropertyRelative(propertyName);
        if (prop == null)
        {
            return 0;
        }

        prop.objectReferenceValue = sprite;
        return 1;
    }
}
#endif
