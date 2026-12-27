#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Blender'da üretilen seviye haritası sprite'larının import ayarlarını yapılandırır ve
/// SampleScene içindeki GameUIManager referanslarını Unity Editor API ile güvenle bağlar.
/// </summary>
public static class BoomLockLevelMapSetupTool
{
    private const string MapSpritesFolder = "Assets/Sprites/Map";
    private const string UiSpritesFolder = "Assets/Sprites/UI";
    private const string FontPath = "Assets/Fonts/Baloo2-ExtraBold SDF.asset";

    [MenuItem("BoomLock/Seviye Haritası Asset & Sahne Kurulumu")]
    public static void ConfigureSpritesAndWireScene()
    {
        ConfigureMapSpriteImporters();

        GameUIManager uiManager = Object.FindFirstObjectByType<GameUIManager>();
        if (uiManager == null)
        {
            Debug.LogError("[BoomLockLevelMapSetupTool] Sahnede GameUIManager bulunamadı!");
            return;
        }

        SerializedObject so = new SerializedObject(uiManager);
        SerializedProperty assetsProp = so.FindProperty("levelMapAssets");
        if (assetsProp == null)
        {
            Debug.LogError("[BoomLockLevelMapSetupTool] levelMapAssets alanı bulunamadı!");
            return;
        }

        SetSpriteProp(assetsProp, "nodeUnlockedSprite", $"{MapSpritesFolder}/map_node_unlocked.png");
        SetSpriteProp(assetsProp, "nodeActiveSprite", $"{MapSpritesFolder}/map_node_active.png");
        SetSpriteProp(assetsProp, "nodeCompletedSprite", $"{MapSpritesFolder}/map_node_completed.png");
        SetSpriteProp(assetsProp, "nodeLockedSprite", $"{MapSpritesFolder}/map_node_locked.png");
        SetSpriteProp(assetsProp, "nodeMilestoneSprite", $"{MapSpritesFolder}/map_node_milestone.png");

        SetSpriteProp(assetsProp, "iconLockSprite", $"{MapSpritesFolder}/map_icon_lock.png");
        SetSpriteProp(assetsProp, "iconStarFilledSprite", $"{MapSpritesFolder}/map_icon_star_filled.png");
        SetSpriteProp(assetsProp, "iconStarEmptySprite", $"{MapSpritesFolder}/map_icon_star_empty.png");

        SetSpriteProp(assetsProp, "pinFrameSprite", $"{MapSpritesFolder}/map_pin_frame.png");
        SetSpriteProp(assetsProp, "bridgeDividerSprite", $"{MapSpritesFolder}/map_bridge_divider.png");
        SetSpriteProp(assetsProp, "propCrystalSprite", $"{MapSpritesFolder}/map_prop_crystal.png");

        SetSpriteProp(assetsProp, "hudPillSprite", $"{UiSpritesFolder}/ui_hud_pill.png");
        SetSpriteProp(assetsProp, "btnEmeraldSprite", $"{UiSpritesFolder}/ui_btn_emerald.png");
        SetSpriteProp(assetsProp, "btnBlueSprite", $"{UiSpritesFolder}/ui_btn_blue.png");
        SetSpriteProp(assetsProp, "btnAmberSprite", $"{UiSpritesFolder}/ui_btn_amber.png");
        SetSpriteProp(assetsProp, "iconBackSprite", $"{UiSpritesFolder}/icon_arrow_right.png");
        SetSpriteProp(assetsProp, "iconTargetSprite", "Assets/Sprites/Generated/spr_node_target.png");

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null)
        {
            assetsProp.FindPropertyRelative("fontAsset").objectReferenceValue = font;
        }

        // LevelMapRoot sahnede oluşturup bağla (başlangıçta pasif kalır)
        Transform existingRoot = uiManager.transform.Find("LevelMapRoot");
        GameObject mapRoot = existingRoot != null ? existingRoot.gameObject : null;
        if (mapRoot == null)
        {
            mapRoot = new GameObject("LevelMapRoot", typeof(RectTransform));
            mapRoot.transform.SetParent(uiManager.transform, false);
            RectTransform rt = mapRoot.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            SerializedProperty startPanelProp = so.FindProperty("startPanel");
            if (startPanelProp != null && startPanelProp.objectReferenceValue is GameObject startPanelGo)
            {
                mapRoot.transform.SetSiblingIndex(startPanelGo.transform.GetSiblingIndex() + 1);
            }
        }

        LevelMapController controller = mapRoot.GetComponent<LevelMapController>();
        if (controller == null)
        {
            controller = mapRoot.AddComponent<LevelMapController>();
        }

        mapRoot.SetActive(false);

        so.FindProperty("levelMapRoot").objectReferenceValue = mapRoot;
        so.FindProperty("levelMapController").objectReferenceValue = controller;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(uiManager);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        Debug.Log("[BoomLockLevelMapSetupTool] Seviye haritası sprite'ları ve SampleScene bağlantıları tamamlandı.");
    }

    private static void ConfigureMapSpriteImporters()
    {
        if (!Directory.Exists(MapSpritesFolder))
        {
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        string[] files = Directory.GetFiles(MapSpritesFolder, "*.png", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++)
        {
            string assetPath = files[i].Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                continue;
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
            if (importer.maxTextureSize > 512)
            {
                importer.maxTextureSize = 512;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }
    }

    private static void SetSpriteProp(SerializedProperty parent, string propName, string assetPath)
    {
        SerializedProperty prop = parent.FindPropertyRelative(propName);
        if (prop == null)
        {
            return;
        }

        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sp != null)
        {
            prop.objectReferenceValue = sp;
        }
        else
        {
            Debug.LogWarning($"[BoomLockLevelMapSetupTool] Sprite bulunamadı: {assetPath}");
        }
    }
}
#endif
