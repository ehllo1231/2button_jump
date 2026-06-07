using UnityEngine;

public sealed class CameraFollow : MonoBehaviour
{
    private const float MaxSlopeViewSizeMultiplier = 1.35f;
    private const float NoStagePhaseSlopeViewWeight = -1f;

    [SerializeField] private Transform target;
    [SerializeField, HideInInspector] private Vector3 offset = new Vector3(5.2f, 1.45f, -10f);
    [SerializeField, Min(0f)] private float horizontalLookAhead = 5.2f;
    [SerializeField] private float verticalOffset = 1.45f;
    [SerializeField] private float depthOffset = -10f;
    [SerializeField, Min(1f)] private float cameraViewSize = 7.25f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.12f;
    [SerializeField] private bool slopeZoomEnabled = true;
    [SerializeField, Min(0.01f)] private float slopeZoomOutSmoothTime = 0.65f;
    [SerializeField, Range(0f, 1f)] private float jumpVerticalFollowStrength = 1f;
    [SerializeField] private bool autoScrollEnabled = true;
    [SerializeField, Min(0)] private int autoScrollStartScore = 50;
    [SerializeField, Min(0f)] private float autoScrollStartSpeed = 2f;
    [SerializeField, Min(0f)] private float autoScrollSpeedPerScore = 0.04f;
    [SerializeField, Min(0f)] private float autoScrollMaxSpeed = 8f;
    [SerializeField, Min(0f)] private float autoScrollGameOverMargin = 1.25f;

    private Camera targetCamera;
    private PlayerController targetPlayer;
    private Vector3 velocity;
    private float autoScrollTrackNormalVelocity;
    private float autoScrollZVelocity;
    private float cameraViewSizeVelocity;
    private float cameraViewSlopeWeight;
    private float cameraViewPhaseSlopeWeight = NoStagePhaseSlopeViewWeight;
    private float restingCameraY;
    private bool hasRestingCameraY;
    private bool autoScrollPaused;
    private int score;

    public Vector3 FollowOffset
    {
        get
        {
            SyncLegacyOffset();
            return offset;
        }
    }

    public bool IsAutoScrolling => !autoScrollPaused
        && autoScrollEnabled
        && score >= autoScrollStartScore
        && GetAutoScrollSpeed() > 0f;

    public void Configure(Transform followTarget, Vector3 followOffset, float viewSize, float followSmoothTime)
    {
        target = followTarget;
        CacheTargetPlayer();
        SetOffset(followOffset);
        cameraViewSize = viewSize;
        smoothTime = followSmoothTime;
        ApplyCameraViewSize();
    }

    public void ApplyConfig(JumpRunnerGameConfig config)
    {
        if (config == null)
        {
            return;
        }

        SetOffset(config.CameraOffset);
        cameraViewSize = config.CameraViewSize;
        smoothTime = config.CameraSmoothTime;
        slopeZoomEnabled = config.CameraSlopeZoomEnabled;
        slopeZoomOutSmoothTime = config.CameraSlopeZoomOutSmoothTime;
        jumpVerticalFollowStrength = config.CameraJumpVerticalFollowStrength;
        autoScrollEnabled = config.CameraAutoScrollEnabled;
        autoScrollStartScore = config.CameraAutoScrollStartScore;
        autoScrollStartSpeed = config.CameraAutoScrollStartSpeed;
        autoScrollSpeedPerScore = config.CameraAutoScrollSpeedPerScore;
        autoScrollMaxSpeed = config.CameraAutoScrollMaxSpeed;
        autoScrollGameOverMargin = config.CameraAutoScrollGameOverMargin;
        cameraViewPhaseSlopeWeight = NoStagePhaseSlopeViewWeight;
        restingCameraY = config.PlatformY + config.PlayerGroundOffset + config.CameraOffset.y;
        hasRestingCameraY = true;
        ApplyCameraViewSize();
    }

    public void SetScore(int currentScore)
    {
        score = Mathf.Max(0, currentScore);
    }

    public void ApplyStagePhase(StagePhaseConfig phase)
    {
        if (phase == null)
        {
            return;
        }

        float phaseCameraSpeed = phase.CameraSpeed;
        autoScrollEnabled = phaseCameraSpeed > 0f;
        autoScrollStartScore = 0;
        autoScrollStartSpeed = phaseCameraSpeed;
        autoScrollSpeedPerScore = 0f;
        autoScrollMaxSpeed = phaseCameraSpeed;
        cameraViewPhaseSlopeWeight = GetSlopeViewWeight(phase.SlopeAngleDegrees);
    }

    public void SetAutoScrollPaused(bool isPaused)
    {
        autoScrollPaused = isPaused;

        if (autoScrollPaused)
        {
            autoScrollTrackNormalVelocity = 0f;
            autoScrollZVelocity = 0f;
        }
    }

    public void ResetToTarget()
    {
        if (target == null)
        {
            return;
        }

        float framingAngleDegrees = GetCameraFramingAngleDegrees();
        transform.position = GetCameraTargetPosition(out _) + GetFramedOffset(framingAngleDegrees);
        velocity = Vector3.zero;
        autoScrollTrackNormalVelocity = 0f;
        autoScrollZVelocity = 0f;
        ApplyCameraViewSizeForSlope(framingAngleDegrees, true);
    }

    public bool HasTargetFallenBehindView()
    {
        if (!IsAutoScrolling || target == null)
        {
            return false;
        }

        Camera camera = GetTargetCamera();
        if (camera == null)
        {
            return false;
        }

        Vector2 trackForward = GetTrackForwardVector(GetCameraFramingAngleDegrees());
        float halfCameraWidth = camera.orthographicSize * camera.aspect;
        float halfForwardView = Mathf.Abs(trackForward.x) * halfCameraWidth
            + Mathf.Abs(trackForward.y) * camera.orthographicSize;
        float cameraForwardPosition = Vector2.Dot(transform.position, trackForward);
        float targetForwardPosition = Vector2.Dot(target.position, trackForward);

        return targetForwardPosition < cameraForwardPosition - halfForwardView - autoScrollGameOverMargin;
    }

    public void SetFollowTarget(Transform followTarget)
    {
        target = followTarget;
        CacheTargetPlayer();
        ApplyCameraViewSize();
    }

    private void Awake()
    {
        ApplyCameraViewSize();
    }

    private void OnValidate()
    {
        horizontalLookAhead = Mathf.Max(0f, horizontalLookAhead);
        cameraViewSize = Mathf.Max(1f, cameraViewSize);
        smoothTime = Mathf.Max(0.01f, smoothTime);
        slopeZoomOutSmoothTime = Mathf.Max(0.01f, slopeZoomOutSmoothTime);
        jumpVerticalFollowStrength = Mathf.Clamp01(jumpVerticalFollowStrength);
        autoScrollStartScore = Mathf.Max(0, autoScrollStartScore);
        autoScrollStartSpeed = Mathf.Max(0f, autoScrollStartSpeed);
        autoScrollSpeedPerScore = Mathf.Max(0f, autoScrollSpeedPerScore);
        autoScrollMaxSpeed = Mathf.Max(autoScrollStartSpeed, autoScrollMaxSpeed);
        autoScrollGameOverMargin = Mathf.Max(0f, autoScrollGameOverMargin);
        SyncLegacyOffset();
        ApplyCameraViewSize();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float framingAngleDegrees = GetCameraFramingAngleDegrees();
        Vector3 desiredPosition = GetCameraTargetPosition(out bool usesPlayerCameraFocus)
            + GetFramedOffset(framingAngleDegrees);
        if (!usesPlayerCameraFocus)
        {
            desiredPosition.y = GetCameraFollowY(desiredPosition.y);
        }

        ApplyCameraViewSizeForSlope(framingAngleDegrees, false);

        if (IsAutoScrolling)
        {
            MoveForwardAtAutoScrollSpeed(desiredPosition, framingAngleDegrees);
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
    }

    private void ApplyCameraViewSize()
    {
        Camera camera = GetTargetCamera();
        if (camera == null)
        {
            return;
        }

        camera.orthographic = true;
        camera.orthographicSize = cameraViewSize;
        cameraViewSizeVelocity = 0f;
        cameraViewSlopeWeight = 0f;
    }

    private void ApplyCameraViewSizeForSlope(float slopeAngleDegrees, bool immediate)
    {
        Camera camera = GetTargetCamera();
        if (camera == null)
        {
            return;
        }

        camera.orthographic = true;
        if (!slopeZoomEnabled)
        {
            cameraViewSlopeWeight = 0f;
            ApplyCameraViewSize(camera, cameraViewSize, immediate);
            return;
        }

        cameraViewSlopeWeight = GetTargetSlopeViewWeight(slopeAngleDegrees);
        float targetSize = cameraViewSize * Mathf.Lerp(1f, MaxSlopeViewSizeMultiplier, cameraViewSlopeWeight);
        ApplyCameraViewSize(camera, targetSize, immediate);
    }

    private void ApplyCameraViewSize(Camera camera, float targetSize, bool immediate)
    {
        if (immediate || !Application.isPlaying)
        {
            camera.orthographicSize = targetSize;
            cameraViewSizeVelocity = 0f;
            return;
        }

        camera.orthographicSize = Mathf.SmoothDamp(
            camera.orthographicSize,
            targetSize,
            ref cameraViewSizeVelocity,
            GetCameraViewSizeSmoothTime(camera.orthographicSize, targetSize));
    }

    private float GetCameraViewSizeSmoothTime(float currentSize, float targetSize)
    {
        return targetSize > currentSize
            ? slopeZoomOutSmoothTime
            : smoothTime;
    }

    private float GetTargetSlopeViewWeight(float slopeAngleDegrees)
    {
        float slopeWeight = GetSlopeViewWeight(slopeAngleDegrees);
        if (cameraViewPhaseSlopeWeight < 0f)
        {
            return slopeWeight;
        }

        return Mathf.Max(slopeWeight, cameraViewPhaseSlopeWeight);
    }

    private static float GetSlopeViewWeight(float slopeAngleDegrees)
    {
        return Mathf.Abs(Mathf.Sin(slopeAngleDegrees * Mathf.Deg2Rad));
    }

    private float GetCameraFollowY(float targetBasedCameraY)
    {
        if (!hasRestingCameraY || jumpVerticalFollowStrength >= 1f)
        {
            return targetBasedCameraY;
        }

        return Mathf.Lerp(restingCameraY, targetBasedCameraY, jumpVerticalFollowStrength);
    }

    private Vector3 GetCameraTargetPosition(out bool usesPlayerCameraFocus)
    {
        if (TryGetPlayerCameraFocusPosition(out Vector3 cameraFocusPosition))
        {
            usesPlayerCameraFocus = true;
            if (target != null)
            {
                cameraFocusPosition += GetSlopeNormalJumpFollowOffset(cameraFocusPosition);
            }

            return cameraFocusPosition;
        }

        usesPlayerCameraFocus = false;
        return target != null ? target.position : transform.position;
    }

    private bool TryGetPlayerCameraFocusPosition(out Vector3 cameraFocusPosition)
    {
        cameraFocusPosition = Vector3.zero;
        if (targetPlayer == null)
        {
            CacheTargetPlayer();
        }

        if (targetPlayer == null)
        {
            return false;
        }

        cameraFocusPosition = targetPlayer.CameraFocusPosition;
        return true;
    }

    private void CacheTargetPlayer()
    {
        targetPlayer = target != null ? target.GetComponent<PlayerController>() : null;
    }

    private Vector3 GetSlopeNormalJumpFollowOffset(Vector3 cameraFocusPosition)
    {
        if (target == null || jumpVerticalFollowStrength <= 0f)
        {
            return Vector3.zero;
        }

        Vector2 trackForward = GetTrackForwardVector(GetCameraFramingAngleDegrees());
        Vector2 trackNormal = GetTrackNormalVector(trackForward);
        Vector2 jumpDelta = target.position - cameraFocusPosition;
        float jumpLift = Mathf.Max(0f, Vector2.Dot(jumpDelta, trackNormal));
        Vector2 jumpOffset = trackNormal * jumpLift * jumpVerticalFollowStrength;
        return new Vector3(jumpOffset.x, jumpOffset.y, 0f);
    }

    private void MoveForwardAtAutoScrollSpeed(Vector3 desiredPosition, float slopeAngleDegrees)
    {
        float speed = GetAutoScrollSpeed();
        Vector2 trackForward = GetTrackForwardVector(slopeAngleDegrees);
        Vector2 trackNormal = GetTrackNormalVector(trackForward);
        Vector2 nextPosition2D = transform.position;
        Vector2 desiredPosition2D = desiredPosition;

        nextPosition2D += trackForward * speed * Time.deltaTime;

        float currentNormalPosition = Vector2.Dot(nextPosition2D, trackNormal);
        float desiredNormalPosition = Vector2.Dot(desiredPosition2D, trackNormal);
        float smoothedNormalPosition = Mathf.SmoothDamp(
            currentNormalPosition,
            desiredNormalPosition,
            ref autoScrollTrackNormalVelocity,
            smoothTime);

        nextPosition2D += trackNormal * (smoothedNormalPosition - currentNormalPosition);

        Vector3 nextPosition = new Vector3(nextPosition2D.x, nextPosition2D.y, transform.position.z);
        nextPosition.z = Mathf.SmoothDamp(
            nextPosition.z,
            desiredPosition.z,
            ref autoScrollZVelocity,
            smoothTime);

        transform.position = nextPosition;
        velocity = Vector3.zero;
    }

    private Vector3 GetFramedOffset(float slopeAngleDegrees)
    {
        Vector3 flatOffset = new Vector3(horizontalLookAhead, verticalOffset, 0f);
        Vector3 rotatedOffset = Quaternion.Euler(0f, 0f, slopeAngleDegrees) * flatOffset;
        return new Vector3(rotatedOffset.x, rotatedOffset.y, depthOffset);
    }

    private float GetCameraFramingAngleDegrees()
    {
        if (targetPlayer == null)
        {
            CacheTargetPlayer();
        }

        return targetPlayer != null ? targetPlayer.CameraFocusSlopeAngleDegrees : 0f;
    }

    private static Vector2 GetTrackForwardVector(float slopeAngleDegrees)
    {
        float radians = slopeAngleDegrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static Vector2 GetTrackNormalVector(Vector2 trackForward)
    {
        return new Vector2(-trackForward.y, trackForward.x);
    }

    private float GetAutoScrollSpeed()
    {
        int scorePastStart = Mathf.Max(0, score - autoScrollStartScore);
        float speed = autoScrollStartSpeed + scorePastStart * autoScrollSpeedPerScore;
        return Mathf.Min(speed, autoScrollMaxSpeed);
    }

    private Camera GetTargetCamera()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        return targetCamera;
    }

    private void SetOffset(Vector3 followOffset)
    {
        offset = followOffset;
        horizontalLookAhead = Mathf.Max(0f, followOffset.x);
        verticalOffset = followOffset.y;
        depthOffset = followOffset.z;
    }

    private Vector3 GetOffset()
    {
        SyncLegacyOffset();
        return offset;
    }

    private void SyncLegacyOffset()
    {
        offset = new Vector3(horizontalLookAhead, verticalOffset, depthOffset);
    }
}
