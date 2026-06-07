using UnityEngine;
using UnityEngine.InputSystem;

public sealed class GameManager : MonoBehaviour
{
    private const int TargetFrameRate = 60;

    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlatformManager platformManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private JumpRunnerGameConfig gameConfig;

    private int score;
    private GameState state = GameState.Ready;
    private int activeStagePhaseIndex = -1;
    private int runDisplayStartScore;
    private int runScoreOffset;

    public int Score => score;
    public int EffectiveScore => GetEffectiveScore();
    public GameState State => state;
    public bool CanAcceptJump => state == GameState.Playing;
    public JumpRunnerGameConfig GameConfig => gameConfig;

    public void Configure(
        PlayerController player,
        PlatformManager platforms,
        UIManager ui,
        CameraFollow camera,
        JumpRunnerGameConfig config)
    {
        playerController = player;
        platformManager = platforms;
        uiManager = ui;
        cameraFollow = camera;
        gameConfig = config;
        ApplyGameConfig();
    }

    public void ApplyGameConfig()
    {
        if (gameConfig == null)
        {
            return;
        }

        if (platformManager != null)
        {
            platformManager.ApplyConfig(gameConfig);
        }

        if (playerController != null)
        {
            playerController.ApplyConfig(gameConfig);
        }

        EnsureCameraReference();
        if (cameraFollow != null)
        {
            cameraFollow.ApplyConfig(gameConfig);
        }

        ApplyStagePhaseForScore(true);

        if (uiManager != null)
        {
            uiManager.RemoveJumpInputUi();
        }
    }

    public void SetGameConfig(JumpRunnerGameConfig config)
    {
        gameConfig = config;
        ApplyGameConfig();
    }

    private void Awake()
    {
        ApplyPerformanceSettings();
        Screen.orientation = ScreenOrientation.LandscapeLeft;
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        JumpRunnerGameConfig.ConfigChanged += HandleGameConfigChanged;
    }

    private void OnDisable()
    {
        JumpRunnerGameConfig.ConfigChanged -= HandleGameConfigChanged;
    }

    private void Start()
    {
        PrepareStartScreen();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (state == GameState.GameOver && keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            RestartGame();
        }

        if (state == GameState.Playing && HasPlayerFallenBehindCamera())
        {
            TriggerGameOver();
        }
    }

    public void StartNewRun()
    {
        StartNewRun(runDisplayStartScore, runScoreOffset);
    }

    public void StartNewRun(int startingScore)
    {
        StartNewRun(startingScore, 0);
    }

    private void StartNewRun(int startingScore, int scoreOffset)
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        runDisplayStartScore = Mathf.Max(0, startingScore);
        runScoreOffset = Mathf.Max(0, scoreOffset);
        score = runDisplayStartScore;
        state = GameState.Playing;
        activeStagePhaseIndex = -1;

        ApplyGameConfig();

        int runStartTileIndex = GetRunStartTileIndex(EffectiveScore);
        platformManager.ResetPlatforms(runStartTileIndex);
        playerController.ResetPlayer(runStartTileIndex, platformManager.PlatformY);
        ResetCameraForRun();

        uiManager.UpdateScore(score);
        uiManager.HideGameOver();
        uiManager.HideStageClear();
        uiManager.HideStartScreen();
        uiManager.HideStageSelectScreen();
    }

    public void PrepareStartScreen()
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        score = 0;
        runDisplayStartScore = 0;
        runScoreOffset = 0;
        state = GameState.Ready;
        activeStagePhaseIndex = -1;

        ApplyGameConfig();

        platformManager.ResetPlatforms();
        playerController.ResetPlayer(platformManager.StartTileIndex, platformManager.PlatformY);
        ResetCameraForRun();

        uiManager.UpdateScore(score);
        uiManager.HideGameOver();
        uiManager.HideStageClear();
        uiManager.HideStageSelectScreen();
        uiManager.ShowStartScreen();
    }

    public void StartGame()
    {
        ShowStageSelectScreen();
    }

    public void ShowStageSelectScreen()
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        state = GameState.Ready;
        PauseCameraAutoScroll(true);
        uiManager.HideGameOver();
        uiManager.HideStageClear();
        uiManager.HideStartScreen();
        uiManager.ShowStageSelectScreen();
    }

    public void StartStageOne()
    {
        StartNewRun(0);
    }

    public void StartStageTwo()
    {
        int stageTwoStartScore = gameConfig != null ? gameConfig.StageTwoStartScore : 100;
        StartNewRun(0, stageTwoStartScore);
    }

    public void RegisterSuccessfulLanding(int landedTileIndex)
    {
        if (state != GameState.Playing)
        {
            return;
        }

        score++;
        UpdateCameraScore();
        uiManager.UpdateScore(score);
        AdvancePlatformsFromTile(landedTileIndex);
    }

    public void TriggerGameOver()
    {
        if (state == GameState.GameOver)
        {
            return;
        }

        state = GameState.GameOver;
        PauseCameraAutoScroll(true);
        uiManager.ShowGameOver(score);
    }

    public void RestartGame()
    {
        StartNewRun();
    }

    private bool HasRequiredReferences()
    {
        if (playerController != null && platformManager != null && uiManager != null)
        {
            return true;
        }

        Debug.LogError("GameManager is missing required scene references.");
        return false;
    }

    private void ResetCameraForRun()
    {
        EnsureCameraReference();

        if (cameraFollow == null)
        {
            return;
        }

        cameraFollow.SetScore(EffectiveScore);
        cameraFollow.SetAutoScrollPaused(state != GameState.Playing);
        cameraFollow.ResetToTarget();
    }

    private int GetEffectiveScore()
    {
        return Mathf.Max(0, score + runScoreOffset);
    }

    private int GetRunStartTileIndex(int startingScore)
    {
        return platformManager != null
            ? platformManager.GetTileIndexForScore(startingScore)
            : 0;
    }

    private void UpdateCameraScore()
    {
        ApplyStagePhaseForScore(false);
    }

    private bool HasPlayerFallenBehindCamera()
    {
        EnsureCameraReference();
        return cameraFollow != null && cameraFollow.HasTargetFallenBehindView();
    }

    private void HandleGameConfigChanged(JumpRunnerGameConfig changedConfig)
    {
        if (changedConfig == null || changedConfig != gameConfig)
        {
            return;
        }

        ApplyGameConfig();

        if (state == GameState.Playing && platformManager != null && playerController != null)
        {
            AdvancePlatformsFromTile(playerController.CurrentTileIndex);
        }
    }

    private void ApplyStagePhaseForScore(bool force)
    {
        ApplyStageJumpSettingsForScore();
        EnsureCameraReference();

        if (cameraFollow == null)
        {
            return;
        }

        int effectiveScore = EffectiveScore;
        cameraFollow.SetScore(effectiveScore);

        if (gameConfig == null)
        {
            cameraFollow.SetAutoScrollPaused(state != GameState.Playing);
            return;
        }

        int phaseIndex = gameConfig.GetStagePhaseIndexForScore(effectiveScore);
        if (force || phaseIndex != activeStagePhaseIndex)
        {
            activeStagePhaseIndex = phaseIndex;
            cameraFollow.ApplyStagePhase(gameConfig.GetStagePhaseForScore(effectiveScore));
        }

        cameraFollow.SetAutoScrollPaused(state != GameState.Playing);
    }

    private void ApplyStageJumpSettingsForScore()
    {
        if (gameConfig == null || playerController == null)
        {
            return;
        }

        playerController.ApplyStageJumpSettings(
            gameConfig.GetJumpDurationForScore(EffectiveScore),
            gameConfig.GetJumpHeightForScore(EffectiveScore));
    }

    private void PauseCameraAutoScroll(bool isPaused)
    {
        EnsureCameraReference();

        if (cameraFollow != null)
        {
            cameraFollow.SetAutoScrollPaused(isPaused);
        }
    }

    private void AdvancePlatformsFromTile(int tileIndex)
    {
        if (platformManager == null)
        {
            return;
        }

        if (TryGetVisibleLeftWorldX(out float visibleLeftWorldX))
        {
            platformManager.AdvanceFromTile(tileIndex, visibleLeftWorldX);
            return;
        }

        platformManager.AdvanceFromTile(tileIndex);
    }

    private bool TryGetVisibleLeftWorldX(out float visibleLeftWorldX)
    {
        visibleLeftWorldX = 0f;
        EnsureCameraReference();

        if (cameraFollow == null)
        {
            return false;
        }

        Camera camera = cameraFollow.GetComponent<Camera>();
        if (camera == null)
        {
            return false;
        }

        float halfCameraWidth = camera.orthographicSize * camera.aspect;
        visibleLeftWorldX = cameraFollow.transform.position.x - halfCameraWidth;
        return true;
    }

    private void EnsureCameraReference()
    {
        if (cameraFollow == null)
        {
            cameraFollow = Object.FindFirstObjectByType<CameraFollow>();
        }
    }

    private static void ApplyPerformanceSettings()
    {
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.shadowDistance = 0f;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        Application.targetFrameRate = TargetFrameRate;
    }
}
