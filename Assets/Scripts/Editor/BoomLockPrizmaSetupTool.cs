#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Prizma Atölyesi teması için yeni mekanik (LockedData, Pillar, Portal) ve FX (Shard, Ring)
/// sprite import ayarlarını yapılandırıp SampleScene içindeki GridManager ve BoomLockJuiceFX'e bağlar.
/// </summary>
public static class BoomLockPrizmaSetupTool
{
    private const string LockedDataPath = "Assets/Sprites/Generated/spr_node_data_locked.png";
    private const string PillarPath = "Assets/Sprites/Generated/spr_node_pillar.png";
    private const string PortalPath = "Assets/Sprites/Generated/spr_node_portal.png";
    private const string ShardPath = "Assets/Sprites/FX/spr_fx_shard.png";
    private const string RingPath = "Assets/Sprites/FX/spr_fx_ring.png";
    private const string FontPath = "Assets/Fonts/Baloo2-ExtraBold SDF.asset";

    [MenuItem("BoomLock/Prizma Atölyesi Asset & FX Kurulumu")]
    public static void ConfigureAndWireScene()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureSpriteImporter(LockedDataPath, 256f, 512);
        ConfigureSpriteImporter(PillarPath, 256f, 512);
        ConfigureSpriteImporter(PortalPath, 256f, 512);
        ConfigureSpriteImporter(ShardPath, 64f, 128);
        ConfigureSpriteImporter(RingPath, 128f, 256);

        // 1. GridManager yeni mekanik sprite bağlantıları
        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
        if (gridManager == null)
        {
            Debug.LogError("[BoomLockPrizmaSetupTool] Sahnede GridManager bulunamadı!");
            return;
        }

        SerializedObject gmSo = new SerializedObject(gridManager);
        SetSprite(gmSo, "lockedDataNodeSprite", LockedDataPath);
        SetSprite(gmSo, "pillarNodeSprite", PillarPath);
        SetSprite(gmSo, "portalNodeSprite", PortalPath);
        gmSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(gridManager);

        // 2. BoomLockJuiceFX tekil nesnesi ve sprite/font bağlantıları
        BoomLockJuiceFX juice = Object.FindFirstObjectByType<BoomLockJuiceFX>();
        if (juice == null)
        {
            GameObject juiceGo = new GameObject("BoomLockJuiceFX");
            juice = juiceGo.AddComponent<BoomLockJuiceFX>();
        }

        SerializedObject jSo = new SerializedObject(juice);
        SetSprite(jSo, "shardSprite", ShardPath);
        SetSprite(jSo, "ringSprite", RingPath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null)
        {
            SerializedProperty fontProp = jSo.FindProperty("popupFont");
            if (fontProp != null)
            {
                fontProp.objectReferenceValue = font;
            }
        }
        jSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(juice);

        // 3. Sahne kaydet (yalnızca Editor API)
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        Debug.Log("[BoomLockPrizmaSetupTool] Prizma Atölyesi sprite ve BoomLockJuiceFX kurulumu tamamlandı.");
    }

    private static void ConfigureSpriteImporter(string assetPath, float pixelsPerUnit, int maxSize)
    {
        if (!File.Exists(assetPath))
        {
            Debug.LogWarning($"[BoomLockPrizmaSetupTool] Dosya yok: {assetPath}");
            return;
        }

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return;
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
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
        {
            importer.spritePixelsPerUnit = pixelsPerUnit;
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
        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            changed = true;
        }
        if (importer.maxTextureSize != maxSize)
        {
            importer.maxTextureSize = maxSize;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static void SetSprite(SerializedObject so, string propName, string assetPath)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop == null)
        {
            Debug.LogWarning($"[BoomLockPrizmaSetupTool] SerializedProperty bulunamadı: {propName}");
            return;
        }

        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sp != null)
        {
            prop.objectReferenceValue = sp;
        }
        else
        {
            Debug.LogWarning($"[BoomLockPrizmaSetupTool] Sprite bulunamadı: {assetPath}");
        }
    }
}
#endif
