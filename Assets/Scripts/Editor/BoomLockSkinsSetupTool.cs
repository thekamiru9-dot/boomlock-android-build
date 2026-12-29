#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Assets/Sprites/Skins altındaki kozmetik tema sprite'larını yapılandırır ve
/// aktif sahnedeki CosmeticShopPresenter bileşenine bağlar.
/// </summary>
public static class BoomLockSkinsSetupTool
{
    private const string SkinsRootPath = "Assets/Sprites/Skins";

    private const string ClassicDataPath = "Assets/Sprites/Generated/spr_node_data.png";
    private const string ClassicDataLockedPath = "Assets/Sprites/Generated/spr_node_data_locked.png";
    private const string ClassicBridgePath = "Assets/Sprites/Generated/spr_node_bridge.png";
    private const string ClassicTargetPath = "Assets/Sprites/Generated/spr_node_target.png";
    private const string ClassicPortalPath = "Assets/Sprites/Generated/spr_node_portal.png";

    private struct SkinFolderMap
    {
        public readonly string skinId;
        public readonly string folderName;

        public SkinFolderMap(string skinId, string folderName)
        {
            this.skinId = skinId;
            this.folderName = folderName;
        }
    }

    private static readonly SkinFolderMap[] SkinFolders =
    {
        new SkinFolderMap("glacier", "Glacier"),
        new SkinFolderMap("sapphire", "Sapphire"),
        new SkinFolderMap("rosegold", "RoseGold")
    };

    [MenuItem("Tools/BoomLock/Configure & Wire Cosmetic Skins")]
    public static void ConfigureAndWireMenuItem()
    {
        ConfigureAndWire();
    }

    /// <summary>
    /// Kozmetik tema PNG dosyalarını import ayarlarıyla yapılandırır ve
    /// StartPanel üzerindeki CosmeticShopPresenter bileşenine bağlar.
    /// </summary>
    public static bool ConfigureAndWire()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int configuredPngCount = 0;

        // 1. Skin klasörlerindeki tüm PNG'leri Sprite (Single, PPU=256, max=512, mipmap kapalı) yap
        for (int i = 0; i < SkinFolders.Length; i++)
        {
            string folderPath = $"{SkinsRootPath}/{SkinFolders[i].folderName}";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogWarning($"[BoomLockSkinsSetupTool] Klasör henüz mevcut değil: {folderPath}");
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

        // 2. Sahnede CosmeticShopPresenter veya StartPanel bul / ekle
        CosmeticShopPresenter presenter = Object.FindFirstObjectByType<CosmeticShopPresenter>(FindObjectsInactive.Include);
        if (presenter == null)
        {
            GameObject startPanel = FindStartPanelObject();
            if (startPanel == null)
            {
                Debug.LogError("[BoomLockSkinsSetupTool] Sahnede 'StartPanel' veya 'CosmeticShopPresenter' bulunamadı.");
                return false;
            }

            presenter = startPanel.AddComponent<CosmeticShopPresenter>();
        }

        // 3. SerializedObject ile skinSpriteEntries dizisini doldur (classic + 3 skin)
        SerializedObject so = new SerializedObject(presenter);
        SerializedProperty entriesProp = so.FindProperty("skinSpriteEntries");
        if (entriesProp == null)
        {
            Debug.LogError("[BoomLockSkinsSetupTool] CosmeticShopPresenter üzerinde 'skinSpriteEntries' alanı bulunamadı.");
            return false;
        }

        int totalEntries = 1 + SkinFolders.Length;
        entriesProp.arraySize = totalEntries;

        int wiredSpriteCount = 0;

        // İndeks 0: Classic Porselen
        SerializedProperty classicElem = entriesProp.GetArrayElementAtIndex(0);
        classicElem.FindPropertyRelative("id").stringValue = "classic";
        wiredSpriteCount += AssignSprite(classicElem, "dataNode", ClassicDataPath);
        wiredSpriteCount += AssignSprite(classicElem, "dataLockedNode", ClassicDataLockedPath);
        wiredSpriteCount += AssignSprite(classicElem, "bridgeNode", ClassicBridgePath);
        wiredSpriteCount += AssignSprite(classicElem, "targetNode", ClassicTargetPath);
        wiredSpriteCount += AssignSprite(classicElem, "portalNode", ClassicPortalPath);

        // İndeks 1..3: Glacier, Sapphire, RoseGold
        for (int i = 0; i < SkinFolders.Length; i++)
        {
            SkinFolderMap map = SkinFolders[i];
            string folderPath = $"{SkinsRootPath}/{map.folderName}";

            SerializedProperty elem = entriesProp.GetArrayElementAtIndex(i + 1);
            elem.FindPropertyRelative("id").stringValue = map.skinId;

            Sprite dataSprite = FindRoleSprite(folderPath, "data");
            Sprite dataLockedSprite = FindRoleSprite(folderPath, "data_locked");
            Sprite bridgeSprite = FindRoleSprite(folderPath, "bridge");
            Sprite targetSprite = FindRoleSprite(folderPath, "target");
            Sprite portalSprite = FindRoleSprite(folderPath, "portal");

            wiredSpriteCount += SetSpriteProperty(elem, "dataNode", dataSprite);
            wiredSpriteCount += SetSpriteProperty(elem, "dataLockedNode", dataLockedSprite);
            wiredSpriteCount += SetSpriteProperty(elem, "bridgeNode", bridgeSprite);
            wiredSpriteCount += SetSpriteProperty(elem, "targetNode", targetSprite);
            wiredSpriteCount += SetSpriteProperty(elem, "portalNode", portalSprite);
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(presenter);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log(
            $"[BoomLockSkinsSetupTool] Tamamlandı. Yapılandırılan PNG: {configuredPngCount}, " +
            $"Bağlanan sprite: {wiredSpriteCount}/{totalEntries * 5}. " +
            $"Hedef obje: {presenter.gameObject.name}. Sahne kirli (dirty) olarak işaretlendi.");

        return true;
    }

    private static bool ConfigureTextureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return false;
        }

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

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (Mathf.Abs(importer.spritePixelsPerUnit - 256f) > 0.01f)
        {
            importer.spritePixelsPerUnit = 256f;
            changed = true;
        }

        if (importer.maxTextureSize != 512)
        {
            importer.maxTextureSize = 512;
            changed = true;
        }

        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            changed = true;
        }

        if (importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }

        return true;
    }

    private static Sprite FindRoleSprite(string folderPath, string role)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            return null;
        }

        string directPath = $"{folderPath}/node_{role}.png";
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(directPath);
        if (direct != null)
        {
            return direct;
        }

        string prefixedPath = $"{folderPath}/spr_node_{role}.png";
        Sprite prefixed = AssetDatabase.LoadAssetAtPath<Sprite>(prefixedPath);
        if (prefixed != null)
        {
            return prefixed;
        }

        string[] pngFiles = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly);
        string lowerRole = role.ToLowerInvariant();
        for (int i = 0; i < pngFiles.Length; i++)
        {
            string fileName = Path.GetFileNameWithoutExtension(pngFiles[i]).ToLowerInvariant();
            if (fileName.Contains(lowerRole))
            {
                string assetPath = pngFiles[i].Replace('\\', '/');
                Sprite found = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (found != null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static int AssignSprite(SerializedProperty element, string fieldName, string assetPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        return SetSpriteProperty(element, fieldName, sprite);
    }

    private static int SetSpriteProperty(SerializedProperty element, string fieldName, Sprite sprite)
    {
        SerializedProperty prop = element.FindPropertyRelative(fieldName);
        if (prop == null)
        {
            return 0;
        }

        prop.objectReferenceValue = sprite;
        return sprite != null ? 1 : 0;
    }

    private static GameObject FindStartPanelObject()
    {
        Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] != null && allTransforms[i].name == "StartPanel")
            {
                return allTransforms[i].gameObject;
            }
        }

        return null;
    }
}
#endif
