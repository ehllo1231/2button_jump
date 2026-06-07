using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerController : MonoBehaviour
{
    private const float LeftTouchHalfMaxX = 0.5f;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlatformManager platformManager;
    [SerializeField] private JumpRunnerGameConfig gameConfig;
    [SerializeField] private int twoTileJumpDistance = 2;
    [SerializeField] private int threeTileJumpDistance = 3;
    [SerializeField] private Key twoTileJumpKey = Key.J;
    [SerializeField] private Key threeTileJumpKey = Key.K;
    [SerializeField, Min(0.05f)] private float jumpDuration = 0.34f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.35f;
    [SerializeField] private float groundOffset = 0.58f;
    [SerializeField] private Vector2 playerSize = new Vector2(0.7f, 0.7f);
    [SerializeField] private Color fallbackPlayerColor = new Color(1f, 0.48f, 0.18f, 1f);

    private int currentTileIndex;
    private bool isJumping;
    private Coroutine jumpCoroutine;
    private Vector3 cameraFocusPosition;
    private float cameraFocusSlopeAngleDegrees;

    public int CurrentTileIndex => currentTileIndex;
    public bool IsJumping => isJumping;
    public int TwoTileJumpDistance => twoTileJumpDistance;
    public int ThreeTileJumpDistance => threeTileJumpDistance;
    public Vector3 CameraFocusPosition => cameraFocusPosition;
    public float CameraFocusSlopeAngleDegrees => cameraFocusSlopeAngleDegrees;

    public void Configure(
        GameManager manager,
        PlatformManager platforms,
        JumpRunnerGameConfig config)
    {
        gameManager = manager;
        platformManager = platforms;
        ApplyConfig(config);
    }

    public void ApplyConfig(JumpRunnerGameConfig config)
    {
        if (config == null)
        {
            NormalizeJumpSettings();
            EnsureVisual();
            return;
        }

        gameConfig = config;
        twoTileJumpDistance = config.JumpTwoDistance;
        threeTileJumpDistance = config.JumpThreeDistance;
        int currentScore = gameManager != null ? gameManager.EffectiveScore : 0;
        ApplyStageJumpSettings(
            config.GetJumpDurationForScore(currentScore),
            config.GetJumpHeightForScore(currentScore));
        groundOffset = config.PlayerGroundOffset;
        playerSize = config.PlayerSize;
        NormalizeJumpSettings();
        EnsureVisual();
        AlignToCurrentTileIfGrounded();
    }

    private void Awake()
    {
        if (gameConfig != null)
        {
            ApplyConfig(gameConfig);
            return;
        }

        NormalizeJumpSettings();
        EnsureVisual();
    }

    public void ApplyStageJumpSettings(float duration, float height)
    {
        jumpDuration = Mathf.Max(0.05f, duration);
        jumpHeight = Mathf.Max(0f, height);
    }

    private void Update()
    {
        if (gameManager == null || !gameManager.CanAcceptJump || isJumping)
        {
            return;
        }

        if (TryHandleKeyboardJump())
        {
            return;
        }

        HandleTouchJump();
    }

    private bool TryHandleKeyboardJump()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return false;
        }

        if (WasPressedThisFrame(keyboard, twoTileJumpKey))
        {
            RequestJumpByDistance(twoTileJumpDistance);
            return true;
        }

        if (WasPressedThisFrame(keyboard, threeTileJumpKey))
        {
            RequestJumpByDistance(threeTileJumpDistance);
            return true;
        }

        return false;
    }

    private void HandleTouchJump()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null
            || Screen.width <= 0
            || !touchscreen.primaryTouch.press.wasPressedThisFrame)
        {
            return;
        }

        Vector2 touchPosition = touchscreen.primaryTouch.position.ReadValue();
        float normalizedTouchX = touchPosition.x / Screen.width;
        int jumpDistance = normalizedTouchX < LeftTouchHalfMaxX
            ? twoTileJumpDistance
            : threeTileJumpDistance;

        RequestJumpByDistance(jumpDistance);
    }

    public void RequestTwoTileJump()
    {
        RequestJumpByDistance(twoTileJumpDistance);
    }

    public void RequestThreeTileJump()
    {
        RequestJumpByDistance(threeTileJumpDistance);
    }

    public void RequestJumpByDistance(int tileDistance)
    {
        if (!CanStartJump(tileDistance))
        {
            return;
        }

        int targetTileIndex = currentTileIndex + tileDistance;
        jumpCoroutine = StartCoroutine(JumpToTile(targetTileIndex));
    }

    public void ResetPlayer(int tileIndex, float platformY)
    {
        if (jumpCoroutine != null)
        {
            StopCoroutine(jumpCoroutine);
            jumpCoroutine = null;
        }

        currentTileIndex = tileIndex;
        isJumping = false;
        transform.position = GetWorldPositionForTile(tileIndex, platformY);
        transform.localRotation = GetWorldRotationForTile(tileIndex);
        cameraFocusPosition = transform.position;
        cameraFocusSlopeAngleDegrees = GetPlatformSlopeAngleForTile(tileIndex);
        EnsureVisual();
    }

    private bool CanStartJump(int tileDistance)
    {
        return tileDistance > 0
            && gameManager != null
            && platformManager != null
            && gameManager.CanAcceptJump
            && !isJumping;
    }

    private void NormalizeJumpSettings()
    {
        twoTileJumpDistance = Mathf.Max(1, twoTileJumpDistance);
        threeTileJumpDistance = Mathf.Max(1, threeTileJumpDistance);
        jumpDuration = Mathf.Max(0.05f, jumpDuration);
        jumpHeight = Mathf.Max(0f, jumpHeight);

        if (twoTileJumpKey == Key.None)
        {
            twoTileJumpKey = Key.J;
        }

        if (threeTileJumpKey == Key.None)
        {
            threeTileJumpKey = Key.K;
        }
    }

    private static bool WasPressedThisFrame(Keyboard keyboard, Key key)
    {
        return keyboard[key] != null && keyboard[key].wasPressedThisFrame;
    }

    private IEnumerator JumpToTile(int targetTileIndex)
    {
        isJumping = true;

        Vector3 startGroundPosition = GetWorldPositionForTile(currentTileIndex, platformManager.PlatformY);
        float startSlopeAngle = GetPlatformSlopeAngleForTile(currentTileIndex);
        Quaternion startRotation = transform.localRotation;
        Vector3 targetGroundPosition = GetWorldPositionForTile(targetTileIndex, platformManager.PlatformY);
        float targetSlopeAngle = GetPlatformSlopeAngleForTile(targetTileIndex);
        Quaternion targetRotation = GetWorldRotationForTile(targetTileIndex);
        float elapsed = 0f;

        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            targetGroundPosition = GetWorldPositionForTile(targetTileIndex, platformManager.PlatformY);
            targetSlopeAngle = GetPlatformSlopeAngleForTile(targetTileIndex);
            targetRotation = GetWorldRotationForTile(targetTileIndex);
            float progress = Mathf.Clamp01(elapsed / jumpDuration);
            float currentSlopeAngle = Mathf.LerpAngle(startSlopeAngle, targetSlopeAngle, progress);
            Vector3 groundPosition = Vector3.Lerp(startGroundPosition, targetGroundPosition, progress);
            cameraFocusPosition = groundPosition;
            cameraFocusSlopeAngleDegrees = currentSlopeAngle;
            transform.position = groundPosition + GetJumpOffsetForSlope(currentSlopeAngle, progress);
            transform.localRotation = Quaternion.Slerp(startRotation, targetRotation, progress);
            yield return null;
        }

        targetGroundPosition = GetWorldPositionForTile(targetTileIndex, platformManager.PlatformY);
        transform.position = targetGroundPosition;
        transform.localRotation = GetWorldRotationForTile(targetTileIndex);
        cameraFocusPosition = targetGroundPosition;
        cameraFocusSlopeAngleDegrees = GetPlatformSlopeAngleForTile(targetTileIndex);
        currentTileIndex = targetTileIndex;
        isJumping = false;
        jumpCoroutine = null;

        if (platformManager.HasPlatformAt(targetTileIndex))
        {
            gameManager.RegisterSuccessfulLanding(targetTileIndex);
        }
        else
        {
            gameManager.TriggerGameOver();
        }
    }

    private Vector3 GetWorldPositionForTile(int tileIndex, float platformY)
    {
        if (platformManager != null)
        {
            Vector3 platformPosition = platformManager.GetPlatformWorldPosition(tileIndex);
            float platformAngle = platformManager.GetPlatformSlopeAngleDegrees(tileIndex);
            Vector3 offset = Quaternion.Euler(0f, 0f, platformAngle) * Vector3.up * groundOffset;
            return new Vector3(platformPosition.x + offset.x, platformPosition.y + offset.y, 0f);
        }

        return new Vector3(tileIndex * 2.25f, platformY + groundOffset, 0f);
    }

    private Quaternion GetWorldRotationForTile(int tileIndex)
    {
        float platformAngle = GetPlatformSlopeAngleForTile(tileIndex);
        return Quaternion.Euler(0f, 0f, platformAngle);
    }

    private Vector3 GetJumpOffsetForSlope(float slopeAngleDegrees, float progress)
    {
        float arcHeight = Mathf.Sin(progress * Mathf.PI) * jumpHeight;
        return GetSlopeNormalVector(slopeAngleDegrees) * arcHeight;
    }

    private static Vector3 GetSlopeNormalVector(float slopeAngleDegrees)
    {
        return Quaternion.Euler(0f, 0f, slopeAngleDegrees) * Vector3.up;
    }

    private float GetPlatformSlopeAngleForTile(int tileIndex)
    {
        return platformManager != null
            ? platformManager.GetPlatformSlopeAngleDegrees(tileIndex)
            : 0f;
    }

    private void AlignToCurrentTileIfGrounded()
    {
        if (!Application.isPlaying || isJumping || platformManager == null)
        {
            return;
        }

        transform.position = GetWorldPositionForTile(currentTileIndex, platformManager.PlatformY);
        transform.localRotation = GetWorldRotationForTile(currentTileIndex);
        cameraFocusPosition = transform.position;
        cameraFocusSlopeAngleDegrees = GetPlatformSlopeAngleForTile(currentTileIndex);
    }

    private void EnsureVisual()
    {
        transform.localScale = new Vector3(playerSize.x, playerSize.y, 1f);

        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        bool createdRenderer = false;

        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            createdRenderer = true;
        }

        if (spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = RuntimeSpriteFactory.WhiteSquare;
            createdRenderer = true;
        }

        if (createdRenderer)
        {
            spriteRenderer.color = fallbackPlayerColor;
        }

        spriteRenderer.sortingOrder = 10;
        SpriteRendererPerformance.ApplyStatic2DSettings(spriteRenderer);
    }
}
