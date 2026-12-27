#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Projeye eklenen tüm sahne objelerini, prefabları, blok şekli verilerini ve
/// Inspector bağlantılarını Unity Editor API ile tek tıkla kuran/güncelleyen araç.
/// </summary>
public static class GridSceneSetupTool
{
    private const string PrefabsFolder = "Assets/Prefabs";
    private const string DataFolder = "Assets/Data";
    private const string BlockShapesFolder = "Assets/Data/BlockShapes";

    private const string CellPrefabPath = "Assets/Prefabs/GridCell.prefab";
    private const string DraggableBlockPrefabPath = "Assets/Prefabs/DraggableBlock.prefab";

    [MenuItem("BoomLock/Tüm Kurulumu Güncelle")]
    public static void CompleteAllSetup()
    {
        EnsureFoldersExist();

        // 1. GridCell prefabını kontrol et
        GameObject cellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CellPrefabPath);
        if (cellPrefab == null)
        {
            Debug.LogError($"[BoomLock Kurulum] GridCell prefabı bulunamadı: {CellPrefabPath}");
            return;
        }

        ResetPrefabRootPosition(CellPrefabPath);

        // 2. DraggableBlock prefabını oluştur veya güncelle
        DraggableBlock draggableBlockPrefab = EnsureDraggableBlockPrefab(cellPrefab);

        // 3. Örnek BlockShapeData varlıklarını oluştur ve klasördeki tüm şekilleri topla
        BlockShapeData[] allShapes = EnsureDefaultBlockShapes();

        // 4. Kamera + Physics2DRaycaster ve EventSystem kurulumu
        SetupCameraAndRaycaster();
        SetupEventSystem();

        // 5. Eski PathConnectionManager objesini sahneden temizle, GridManager ve BridgePuzzleManager kur
        CleanupLegacySceneObject("PathConnectionManager");
        GridManager gridManager = SetupGridManager(cellPrefab);
        BridgePuzzleManager bridgePuzzleManager = SetupBridgePuzzleManager(gridManager);

        // 6. BlockSpawner ve 3 Slot kurulumu
        SetupBlockSpawner(gridManager, draggableBlockPrefab, cellPrefab, allShapes);

        // 7. Tüm varlıkları ve açık sahneyi kaydet
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Selection.activeGameObject = bridgePuzzleManager != null ? bridgePuzzleManager.gameObject : gridManager.gameObject;
        Debug.Log("[BoomLock Kurulum] BridgePuzzleManager, GridManager ve BlockSpawner kurulumu güncellendi ve kaydedildi!");
    }

    private static void EnsureFoldersExist()
    {
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        if (!AssetDatabase.IsValidFolder(DataFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }

        if (!AssetDatabase.IsValidFolder(BlockShapesFolder))
        {
            AssetDatabase.CreateFolder(DataFolder, "BlockShapes");
        }
    }

    private static DraggableBlock EnsureDraggableBlockPrefab(GameObject cellPrefab)
    {
        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DraggableBlockPrefabPath);
        if (existingPrefab == null)
        {
            GameObject tempObj = new GameObject("DraggableBlock");
            try
            {
                DraggableBlock draggable = tempObj.AddComponent<DraggableBlock>();
                SerializedObject serializedBlock = new SerializedObject(draggable);
                SerializedProperty tileProp = serializedBlock.FindProperty("blockTilePrefab");
                if (tileProp != null)
                {
                    tileProp.objectReferenceValue = cellPrefab;
                    serializedBlock.ApplyModifiedPropertiesWithoutUndo();
                }

                existingPrefab = PrefabUtility.SaveAsPrefabAsset(tempObj, DraggableBlockPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(tempObj);
            }
        }
        else
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(DraggableBlockPrefabPath);
            try
            {
                DraggableBlock draggable = prefabRoot.GetComponent<DraggableBlock>();
                if (draggable == null)
                {
                    draggable = prefabRoot.AddComponent<DraggableBlock>();
                }

                SerializedObject serializedBlock = new SerializedObject(draggable);
                SerializedProperty tileProp = serializedBlock.FindProperty("blockTilePrefab");
                if (tileProp != null && tileProp.objectReferenceValue == null)
                {
                    tileProp.objectReferenceValue = cellPrefab;
                    serializedBlock.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, DraggableBlockPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DraggableBlockPrefabPath);
        }

        return existingPrefab != null ? existingPrefab.GetComponent<DraggableBlock>() : null;
    }

    private static BlockShapeData[] EnsureDefaultBlockShapes()
    {
        CreateShapeIfMissing(
            "Shape_Single",
            "Tekli",
            new Color(0.24f, 0.65f, 0.98f, 1f), // Canlı Mavi
            new[] { new Vector2Int(0, 0) });

        CreateShapeIfMissing(
            "Shape_Double",
            "Ikili",
            new Color(1.0f, 0.72f, 0.20f, 1f), // Canlı Turuncu-Sarı
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) });

        CreateShapeIfMissing(
            "Shape_L",
            "L_Sekli",
            new Color(1.0f, 0.42f, 0.51f, 1f), // Canlı Mercan
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) });

        CreateShapeIfMissing(
            "Shape_Square2x2",
            "Kare_2x2",
            new Color(0.61f, 0.42f, 1.0f, 1f), // Canlı Mor
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) });

        // Klasördeki tüm BlockShapeData asset'lerini bul (sonradan eklenenler de dahil olur)
        string[] guids = AssetDatabase.FindAssets("t:BlockShapeData", new[] { BlockShapesFolder });
        List<BlockShapeData> shapes = new List<BlockShapeData>(guids.Length);

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            BlockShapeData shape = AssetDatabase.LoadAssetAtPath<BlockShapeData>(path);
            if (shape != null)
            {
                shapes.Add(shape);
            }
        }

        return shapes.ToArray();
    }

    private static void CreateShapeIfMissing(string assetName, string displayName, Color color, Vector2Int[] offsets)
    {
        string assetPath = $"{BlockShapesFolder}/{assetName}.asset";
        if (AssetDatabase.LoadAssetAtPath<BlockShapeData>(assetPath) != null)
        {
            return;
        }

        BlockShapeData shape = ScriptableObject.CreateInstance<BlockShapeData>();
        SerializedObject serializedShape = new SerializedObject(shape);

        SerializedProperty nameProp = serializedShape.FindProperty("blockName");
        if (nameProp != null)
        {
            nameProp.stringValue = displayName;
        }

        SerializedProperty colorProp = serializedShape.FindProperty("blockColor");
        if (colorProp != null)
        {
            colorProp.colorValue = color;
        }

        SerializedProperty offsetsProp = serializedShape.FindProperty("cellOffsets");
        if (offsetsProp != null)
        {
            offsetsProp.arraySize = offsets.Length;
            for (int i = 0; i < offsets.Length; i++)
            {
                offsetsProp.GetArrayElementAtIndex(i).vector2IntValue = offsets[i];
            }
        }

        serializedShape.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(shape, assetPath);
    }

    private static void SetupCameraAndRaycaster()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            mainCamera = Object.FindFirstObjectByType<Camera>();
        }

        if (mainCamera == null)
        {
            Debug.LogWarning("[BoomLock Kurulum] Sahnede Main Camera bulunamadı.");
            return;
        }

        Undo.RecordObject(mainCamera.transform, "Kamera Pozisyonu Ayarla");
        Undo.RecordObject(mainCamera, "Kamera Ayarlari");

        mainCamera.transform.position = new Vector3(0f, 0f, -10f);
        mainCamera.orthographic = true;
        mainCamera.orthographicSize = 6f;
        mainCamera.backgroundColor = new Color(0.969f, 0.976f, 0.988f, 1f); // #F7F9FC

        if (!mainCamera.TryGetComponent<Physics2DRaycaster>(out _))
        {
            Undo.AddComponent<Physics2DRaycaster>(mainCamera.gameObject);
        }

        EditorUtility.SetDirty(mainCamera);
    }

    private static void SetupEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(eventSystemObj, "EventSystem Olustur");
            eventSystem = Undo.AddComponent<EventSystem>(eventSystemObj);
        }

        if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule inputModule = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
#else
            Undo.AddComponent<StandaloneInputModule>(eventSystem.gameObject);
#endif
        }

        EditorUtility.SetDirty(eventSystem);
    }

    private static GridManager SetupGridManager(GameObject cellPrefab)
    {
        GridManager gridManager = Object.FindFirstObjectByType<GridManager>();
        if (gridManager == null)
        {
            GameObject gridManagerObj = new GameObject("GridManager");
            Undo.RegisterCreatedObjectUndo(gridManagerObj, "GridManager Olustur");
            gridManagerObj.transform.position = Vector3.zero;
            gridManager = Undo.AddComponent<GridManager>(gridManagerObj);
        }
        else
        {
            Undo.RecordObject(gridManager.transform, "GridManager Pozisyon Sifirla");
            gridManager.transform.position = Vector3.zero;
        }

        SerializedObject serializedGrid = new SerializedObject(gridManager);
        SerializedProperty cellPrefabProp = serializedGrid.FindProperty("cellPrefab");
        if (cellPrefabProp != null)
        {
            cellPrefabProp.objectReferenceValue = cellPrefab;
        }

        // Rol renklerinin (Target=Zümrüt Yeşili, Bridge=Altın Sarısı, Data=Mercan Pembe) net ayrışmasını sağla
        SerializedProperty targetColorProp = serializedGrid.FindProperty("targetColor");
        if (targetColorProp != null) targetColorProp.colorValue = new Color(0.16f, 0.84f, 0.62f, 1f);

        SerializedProperty bridgeColorProp = serializedGrid.FindProperty("bridgeColor");
        if (bridgeColorProp != null) bridgeColorProp.colorValue = new Color(1.0f, 0.72f, 0.18f, 1f);

        SerializedProperty dataColorProp = serializedGrid.FindProperty("dataColor");
        if (dataColorProp != null) dataColorProp.colorValue = new Color(0.98f, 0.36f, 0.52f, 1f);

        serializedGrid.ApplyModifiedProperties();
        EditorUtility.SetDirty(gridManager);

        return gridManager;
    }

    private static void CleanupLegacySceneObject(string objectName)
    {
        GameObject legacyObj = GameObject.Find(objectName);
        if (legacyObj != null)
        {
            Undo.DestroyObjectImmediate(legacyObj);
        }
    }

    private static BridgePuzzleManager SetupBridgePuzzleManager(GridManager gridManager)
    {
        BridgePuzzleManager puzzleManager = Object.FindFirstObjectByType<BridgePuzzleManager>();
        if (puzzleManager == null)
        {
            GameObject managerObj = new GameObject("BridgePuzzleManager");
            Undo.RegisterCreatedObjectUndo(managerObj, "BridgePuzzleManager Olustur");
            managerObj.transform.position = Vector3.zero;
            puzzleManager = Undo.AddComponent<BridgePuzzleManager>(managerObj);
        }

        SerializedObject serializedPuzzle = new SerializedObject(puzzleManager);
        SerializedProperty gridProp = serializedPuzzle.FindProperty("gridManager");
        if (gridProp != null)
        {
            gridProp.objectReferenceValue = gridManager;
            serializedPuzzle.ApplyModifiedProperties();
            EditorUtility.SetDirty(puzzleManager);
        }

        return puzzleManager;
    }

    private static BlockSpawner SetupBlockSpawner(
        GridManager gridManager,
        DraggableBlock draggableBlockPrefab,
        GameObject cellPrefab,
        BlockShapeData[] allShapes)
    {
        BlockSpawner spawner = Object.FindFirstObjectByType<BlockSpawner>();
        if (spawner == null)
        {
            GameObject spawnerObj = new GameObject("BlockSpawner");
            Undo.RegisterCreatedObjectUndo(spawnerObj, "BlockSpawner Olustur");
            spawnerObj.transform.position = Vector3.zero;
            spawner = Undo.AddComponent<BlockSpawner>(spawnerObj);
        }

        Transform[] slots = new Transform[3];
        Vector3[] slotPositions =
        {
            new Vector3(-2f, -4.3f, 0f),
            new Vector3(0f, -4.3f, 0f),
            new Vector3(2f, -4.3f, 0f)
        };

        for (int i = 0; i < 3; i++)
        {
            string slotName = $"Slot_{i + 1}";
            Transform existingSlot = spawner.transform.Find(slotName);
            if (existingSlot == null)
            {
                GameObject slotObj = new GameObject(slotName);
                Undo.RegisterCreatedObjectUndo(slotObj, $"{slotName} Olustur");
                slotObj.transform.SetParent(spawner.transform, false);
                slotObj.transform.localPosition = slotPositions[i];
                existingSlot = slotObj.transform;
            }

            slots[i] = existingSlot;
        }

        SerializedObject serializedSpawner = new SerializedObject(spawner);

        SerializedProperty gridProp = serializedSpawner.FindProperty("gridManager");
        if (gridProp != null) gridProp.objectReferenceValue = gridManager;

        SerializedProperty blockPrefabProp = serializedSpawner.FindProperty("blockPrefab");
        if (blockPrefabProp != null) blockPrefabProp.objectReferenceValue = draggableBlockPrefab;

        SerializedProperty tilePrefabProp = serializedSpawner.FindProperty("tilePrefab");
        if (tilePrefabProp != null) tilePrefabProp.objectReferenceValue = cellPrefab;

        SerializedProperty slotsProp = serializedSpawner.FindProperty("spawnSlots");
        if (slotsProp != null)
        {
            slotsProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
        }

        SerializedProperty shapesProp = serializedSpawner.FindProperty("availableShapes");
        if (shapesProp != null)
        {
            shapesProp.arraySize = allShapes.Length;
            for (int i = 0; i < allShapes.Length; i++)
            {
                shapesProp.GetArrayElementAtIndex(i).objectReferenceValue = allShapes[i];
            }
        }

        serializedSpawner.ApplyModifiedProperties();
        EditorUtility.SetDirty(spawner);

        return spawner;
    }

    private static void ResetPrefabRootPosition(string prefabPath)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            if (prefabRoot.transform.position != Vector3.zero)
            {
                prefabRoot.transform.position = Vector3.zero;
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }
}
#endif
