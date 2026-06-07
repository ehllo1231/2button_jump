using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProjectSetupEditor
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";
    private const string PlayerPrefabPath = "Assets/Prefabs/PlayerPrefab.prefab";
    private const string PlatformPrefabPath = "Assets/Prefabs/PlatformPrefab.prefab";
    private const string ConfigFolderPath = "Assets/Config";
    private const string GameConfigPath = "Assets/Config/DefaultJumpRunnerGameConfig.asset";
    private const string SpriteFolderPath = "Assets/Sprites";
    private const string DefaultSquarePath = "Assets/Sprites/DefaultSquare.png";

    private static JumpRunnerGameConfig pendingAutoApplyConfig;
    private static bool isAutoApplyScheduled;

    [InitializeOnLoadMethod]
    private static void AutoCreateMissingAssets()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsureFolders();
            GameObject playerPrefab = GetOrCreatePlayerPrefab();
            GameObject platformPrefab = GetOrCreatePlatformPrefab();
            JumpRunnerGameConfig gameConfig = GetOrCreateGameConfig();
            EnsureMainSceneReady(playerPrefab, platformPrefab, gameConfig);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
        };
    }

    [InitializeOnLoadMethod]
    private static void RegisterGameConfigAutoApply()
    {
        JumpRunnerGameConfig.ConfigChanged -= HandleGameConfigChanged;
        JumpRunnerGameConfig.ConfigChanged += HandleGameConfigChanged;
    }

    [MenuItem("Tools/Jump Runner/Create MVP Scene")]
    public static void CreateJumpRunnerMvpScene()
    {
        EnsureFolders();

        GameObject playerPrefab = GetOrCreatePlayerPrefab();
        GameObject platformPrefab = GetOrCreatePlatformPrefab();
        JumpRunnerGameConfig gameConfig = GetOrCreateGameConfig();

        CreateMainScene(playerPrefab, platformPrefab, gameConfig);

        EditorUtility.DisplayDialog(
            "Jump Runner MVP",
            "Main scene, PlayerPrefab, and PlatformPrefab are ready.",
            "OK");
    }

    [MenuItem("Tools/Jump Runner/Open Game Config")]
    public static void OpenGameConfig()
    {
        EnsureFolders();
        JumpRunnerGameConfig gameConfig = GetOrCreateGameConfig();
        Selection.activeObject = gameConfig;
        EditorGUIUtility.PingObject(gameConfig);
    }

    private static void ApplyGameConfigToCurrentScene(JumpRunnerGameConfig gameConfig)
    {
        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager != null)
        {
            gameManager.SetGameConfig(gameConfig);
            EditorUtility.SetDirty(gameManager);
        }

        PlatformManager platformManager = Object.FindFirstObjectByType<PlatformManager>();
        if (platformManager != null)
        {
            platformManager.ApplyConfig(gameConfig);
            EditorUtility.SetDirty(platformManager);
        }

        PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
        if (playerController != null)
        {
            playerController.ApplyConfig(gameConfig);
            EditorUtility.SetDirty(playerController);
        }

        CameraFollow cameraFollow = Object.FindFirstObjectByType<CameraFollow>();
        if (cameraFollow != null)
        {
            cameraFollow.ApplyConfig(gameConfig);
            EditorUtility.SetDirty(cameraFollow);
        }

        if (gameManager != null || platformManager != null || playerController != null || cameraFollow != null)
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

    }

    private static void HandleGameConfigChanged(JumpRunnerGameConfig changedConfig)
    {
        if (changedConfig == null
            || Application.isBatchMode
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        pendingAutoApplyConfig = changedConfig;

        if (isAutoApplyScheduled)
        {
            return;
        }

        isAutoApplyScheduled = true;
        EditorApplication.delayCall += ApplyPendingGameConfigChange;
    }

    private static void ApplyPendingGameConfigChange()
    {
        isAutoApplyScheduled = false;

        if (pendingAutoApplyConfig == null
            || Application.isBatchMode
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            pendingAutoApplyConfig = null;
            return;
        }

        JumpRunnerGameConfig gameConfig = pendingAutoApplyConfig;
        pendingAutoApplyConfig = null;

        if (!ShouldAutoApplyConfig(gameConfig))
        {
            return;
        }

        ApplyGameConfigToCurrentScene(gameConfig);
    }

    private static bool ShouldAutoApplyConfig(JumpRunnerGameConfig gameConfig)
    {
        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager != null)
        {
            return gameManager.GameConfig == null || gameManager.GameConfig == gameConfig;
        }

        return AssetDatabase.GetAssetPath(gameConfig) == GameConfigPath;
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Scripts");
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Editor");
        EnsureFolder(ConfigFolderPath);
        EnsureFolder(SpriteFolderPath);
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);

        if (string.IsNullOrEmpty(parent))
        {
            parent = "Assets";
        }

        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static GameObject GetOrCreatePlayerPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab != null)
        {
            RepairPrefabSpriteIfNeeded(PlayerPrefabPath, GetOrCreateDefaultSquareSprite());
            return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        }

        Sprite square = GetOrCreateDefaultSquareSprite();
        GameObject player = new GameObject("PlayerPrefab");
        player.transform.localScale = new Vector3(0.7f, 0.7f, 1f);

        SpriteRenderer spriteRenderer = player.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = square;
        spriteRenderer.color = new Color(1f, 0.48f, 0.18f, 1f);
        spriteRenderer.sortingOrder = 10;

        player.AddComponent<PlayerController>();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
        Object.DestroyImmediate(player);
        return savedPrefab;
    }

    private static GameObject GetOrCreatePlatformPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlatformPrefabPath);
        if (prefab != null)
        {
            RepairPrefabSpriteIfNeeded(PlatformPrefabPath, GetOrCreateDefaultSquareSprite());
            return AssetDatabase.LoadAssetAtPath<GameObject>(PlatformPrefabPath);
        }

        Sprite square = GetOrCreateDefaultSquareSprite();
        GameObject platform = new GameObject("PlatformPrefab");
        platform.transform.localScale = new Vector3(1.55f, 0.32f, 1f);

        SpriteRenderer spriteRenderer = platform.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = square;
        spriteRenderer.color = new Color(0.18f, 0.74f, 0.48f, 1f);
        spriteRenderer.sortingOrder = 0;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(platform, PlatformPrefabPath);
        Object.DestroyImmediate(platform);
        return savedPrefab;
    }

    private static JumpRunnerGameConfig GetOrCreateGameConfig()
    {
        JumpRunnerGameConfig config = AssetDatabase.LoadAssetAtPath<JumpRunnerGameConfig>(GameConfigPath);
        if (config != null)
        {
            return config;
        }

        config = ScriptableObject.CreateInstance<JumpRunnerGameConfig>();
        AssetDatabase.CreateAsset(config, GameConfigPath);
        return config;
    }

    private static Sprite GetOrCreateDefaultSquareSprite()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultSquarePath);
        if (sprite != null)
        {
            return sprite;
        }

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        File.WriteAllBytes(DefaultSquarePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(DefaultSquarePath);

        TextureImporter importer = AssetImporter.GetAtPath(DefaultSquarePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1f;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(DefaultSquarePath);
    }

    private static void RepairPrefabSpriteIfNeeded(string prefabPath, Sprite sprite)
    {
        if (sprite == null)
        {
            return;
        }

        GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
        SpriteRenderer spriteRenderer = prefabContents.GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = sprite;
            PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        }

        PrefabUtility.UnloadPrefabContents(prefabContents);
    }

    private static void EnsureMainSceneReady(
        GameObject playerPrefab,
        GameObject platformPrefab,
        JumpRunnerGameConfig gameConfig)
    {
        if (!File.Exists(MainScenePath) || MainSceneNeedsGeneration())
        {
            CreateMainScene(playerPrefab, platformPrefab, gameConfig);
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != MainScenePath && CanOpenMainScene(activeScene))
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }
    }

    private static bool MainSceneNeedsGeneration()
    {
        if (!File.Exists(MainScenePath))
        {
            return true;
        }

        string sceneText = File.ReadAllText(MainScenePath);
        return !sceneText.Contains("m_Name: GameManager")
            || !sceneText.Contains("m_Name: PlatformManager")
            || !sceneText.Contains("m_Name: Player")
            || !sceneText.Contains("m_Name: Canvas");
    }

    private static bool CanOpenMainScene(Scene activeScene)
    {
        return !activeScene.isDirty
            || string.IsNullOrEmpty(activeScene.path)
            || activeScene.path == MainScenePath;
    }

    private static void CreateMainScene(
        GameObject playerPrefab,
        GameObject platformPrefab,
        JumpRunnerGameConfig gameConfig)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        JumpRunnerSceneFactory.BuildPlayableScene(
            playerPrefab,
            platformPrefab,
            gameConfig);
        EditorSceneManager.SaveScene(scene, MainScenePath);

        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
    }

    private static void UpdateBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainScenePath, true)
        };
    }
}
