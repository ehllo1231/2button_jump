using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerController : MonoBehaviour
{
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

    public int CurrentTileIndex => currentTileIndex;
    public bool IsJumping => isJumping;
    public int TwoTileJumpDistance => twoTileJumpDistance;
    public int ThreeTileJumpDistance => threeTileJumpDistance;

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
        jumpDuration = config.JumpDuration;
        jumpHeight = config.JumpHeight;
        groundOffset = config.PlayerGroundOffset;
        playerSize = config.PlayerSize;
        NormalizeJumpSettings();
        EnsureVisual();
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

    private void Update()
    {
        if (gameManager == null || !gameManager.CanAcceptJump || isJumping)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (WasPressedThisFrame(keyboard, twoTileJumpKey))
        {
            RequestJumpByDistance(twoTileJumpDistance);
        }
        else if (WasPressedThisFrame(keyboard, threeTileJumpKey))
        {
            RequestJumpByDistance(threeTileJumpDistance);
        }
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

    public string GetJumpHintText()
    {
        return $"{twoTileJumpKey} / +{twoTileJumpDistance}        {threeTileJumpKey} / +{threeTileJumpDistance}";
    }

    private void NormalizeJumpSettings()
    {
        twoTileJumpDistance = Mathf.Max(1, twoTileJumpDistance);
        threeTileJumpDistance = Mathf.Max(1, threeTileJumpDistance);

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

        Vector3 startPosition = transform.position;
        Vector3 targetPosition = GetWorldPositionForTile(targetTileIndex, platformManager.PlatformY);
        float elapsed = 0f;

        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / jumpDuration);
            Vector3 nextPosition = Vector3.Lerp(startPosition, targetPosition, progress);
            nextPosition.y += Mathf.Sin(progress * Mathf.PI) * jumpHeight;
            transform.position = nextPosition;
            yield return null;
        }

        transform.position = targetPosition;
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
        float tileSpacing = platformManager != null ? platformManager.TileSpacing : 2.25f;
        return new Vector3(tileIndex * tileSpacing, platformY + groundOffset, 0f);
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
