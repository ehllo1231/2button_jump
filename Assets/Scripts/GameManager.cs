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

    public int Score => score;
    public GameState State => state;
    public bool CanAcceptJump => state == GameState.Playing;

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
            cameraFollow.SetScore(score);
        }

        if (uiManager != null)
        {
            uiManager.RefreshJumpHintText();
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

    private void Start()
    {
        StartNewRun();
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
        if (!HasRequiredReferences())
        {
            return;
        }

        ApplyGameConfig();

        score = 0;
        state = GameState.Playing;

        platformManager.ResetPlatforms();
        playerController.ResetPlayer(platformManager.StartTileIndex, platformManager.PlatformY);
        ResetCameraForRun();

        uiManager.UpdateScore(score);
        uiManager.HideGameOver();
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
        platformManager.AdvanceFromTile(landedTileIndex);
    }

    public void TriggerGameOver()
    {
        if (state == GameState.GameOver)
        {
            return;
        }

        state = GameState.GameOver;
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

        cameraFollow.SetScore(score);
        cameraFollow.ResetToTarget();
    }

    private void UpdateCameraScore()
    {
        EnsureCameraReference();

        if (cameraFollow != null)
        {
            cameraFollow.SetScore(score);
        }
    }

    private bool HasPlayerFallenBehindCamera()
    {
        EnsureCameraReference();
        return cameraFollow != null && cameraFollow.HasTargetFallenBehindView();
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
