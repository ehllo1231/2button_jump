using UnityEngine;
using UnityEngine.InputSystem;

public sealed class GameManager : MonoBehaviour
{
    private const int TargetFrameRate = 60;

    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlatformManager platformManager;
    [SerializeField] private UIManager uiManager;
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
        JumpRunnerGameConfig config)
    {
        playerController = player;
        platformManager = platforms;
        uiManager = ui;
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

        CameraFollow cameraFollow = Object.FindFirstObjectByType<CameraFollow>();
        if (cameraFollow != null)
        {
            cameraFollow.ApplyConfig(gameConfig);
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
