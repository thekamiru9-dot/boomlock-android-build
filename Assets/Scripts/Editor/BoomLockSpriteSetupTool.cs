#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Blender MCP ile üretilen 2.5D Seramik & Jöle sprite'larını doğru import ayarlarıyla
/// içe aktarır ve canlı sahnedeki GridManager'a bağlar.
/// </summary>
public static class BoomLockSpriteSetupTool
{
    private const string SpritesFolder = "Assets/Sprites/Generated";

    private const string BoardFramePath = SpritesFolder + "/spr_grid_board_frame.png";
    private const string EmptyPath = SpritesFolder + "/spr_grid_cell_base.png";
    private const string TargetPath = SpritesFolder + "/spr_node_target.png";
    private const string BridgePath = SpritesFolder + "/spr_node_bridge.png";
    private const string DataPath = SpritesFolder + "/spr_node_data.png";
    private const string HazardPath = SpritesFolder + "/spr_node_hazard.png";
    private const string TimeBonusPath = SpritesFolder + "/spr_node_time_bonus.png";

    [MenuItem("BoomLock/Blender Sprite'larını Uygula")]
    public static void ApplyGeneratedSprites()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureAsSprite(BoardFramePath, new Vector4(56f, 56f, 56f, 56f));
        ConfigureAsSprite(EmptyPath);
        ConfigureAsSprite(TargetPath);
        ConfigureAsSprite(BridgePath);
        ConfigureAsSprite(DataPath);
        ConfigureAsSprite(HazardPath);
        ConfigureAsSprite(TimeBonusPath);

        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
        if (gridManager == null)
        {
            Debug.LogError("[BoomLock Sprite] Sahnede GridManager bulunamadı!");
            return;
        }

        SerializedObject so = new SerializedObject(gridManager);
        SerializedProperty showTrayProp = so.FindProperty("showBoardTray");
        if (showTrayProp != null)
        {
            showTrayProp.boolValue = false;
        }
        so.FindProperty("boardFrameSprite").objectReferenceValue = null;
        so.FindProperty("emptyCellSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(EmptyPath);
        so.FindProperty("targetNodeSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TargetPath);
        so.FindProperty("bridgeNodeSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(BridgePath);
        so.FindProperty("dataNodeSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(DataPath);
        so.FindProperty("hazardNodeSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(HazardPath);
        so.FindProperty("timeBonusNodeSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TimeBonusPath);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(gridManager);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[BoomLock Sprite] 7 Blender 2.5D sprite (alt tabla çerçevesi dahil) GridManager'a bağlandı ve sahne kaydedildi!");
    }

    private static void ConfigureAsSprite(string assetPath, Vector4? nineSliceBorder = null)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[BoomLock Sprite] TextureImporter bulunamadı: {assetPath}");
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

        if (Mathf.Abs(importer.spritePixelsPerUnit - 256f) > 0.01f)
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

        Vector4 targetBorder = nineSliceBorder ?? Vector4.zero;
        if (importer.spriteBorder != targetBorder)
        {
            importer.spriteBorder = targetBorder;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }
}
#endif
