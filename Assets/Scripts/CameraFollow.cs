using UnityEngine;

public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, HideInInspector] private Vector3 offset = new Vector3(5.2f, 1.45f, -10f);
    [SerializeField, Min(0f)] private float horizontalLookAhead = 5.2f;
    [SerializeField] private float verticalOffset = 1.45f;
    [SerializeField] private float depthOffset = -10f;
    [SerializeField, Min(1f)] private float cameraViewSize = 7.25f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.12f;
    [SerializeField] private bool autoScrollEnabled = true;
    [SerializeField, Min(0)] private int autoScrollStartScore = 50;
    [SerializeField, Min(0f)] private float autoScrollStartSpeed = 2f;
    [SerializeField, Min(0f)] private float autoScrollSpeedPerScore = 0.04f;
    [SerializeField, Min(0f)] private float autoScrollMaxSpeed = 8f;
    [SerializeField, Min(0f)] private float autoScrollGameOverMargin = 1.25f;

    private Camera targetCamera;
    private Vector3 velocity;
    private float autoScrollYVelocity;
    private float autoScrollZVelocity;
    private int score;

    public Vector3 FollowOffset
    {
        get
        {
            SyncLegacyOffset();
            return offset;
        }
    }

    public bool IsAutoScrolling => autoScrollEnabled && score >= autoScrollStartScore;

    public void Configure(Transform followTarget, Vector3 followOffset, float viewSize, float followSmoothTime)
    {
        target = followTarget;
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
        autoScrollEnabled = config.CameraAutoScrollEnabled;
        autoScrollStartScore = config.CameraAutoScrollStartScore;
        autoScrollStartSpeed = config.CameraAutoScrollStartSpeed;
        autoScrollSpeedPerScore = config.CameraAutoScrollSpeedPerScore;
        autoScrollMaxSpeed = config.CameraAutoScrollMaxSpeed;
        autoScrollGameOverMargin = config.CameraAutoScrollGameOverMargin;
        ApplyCameraViewSize();
    }

    public void SetScore(int currentScore)
    {
        score = Mathf.Max(0, currentScore);
    }

    public void ResetToTarget()
    {
        if (target == null)
        {
            return;
        }

        transform.position = target.position + GetOffset();
        velocity = Vector3.zero;
        autoScrollYVelocity = 0f;
        autoScrollZVelocity = 0f;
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

        float halfCameraWidth = camera.orthographicSize * camera.aspect;
        float leftEdge = transform.position.x - halfCameraWidth;
        return target.position.x < leftEdge - autoScrollGameOverMargin;
    }

    public void SetFollowTarget(Transform followTarget)
    {
        target = followTarget;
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

        Vector3 desiredPosition = target.position + GetOffset();

        if (IsAutoScrolling)
        {
            MoveForwardAtAutoScrollSpeed(desiredPosition);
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
    }

    private void MoveForwardAtAutoScrollSpeed(Vector3 desiredPosition)
    {
        float speed = GetAutoScrollSpeed();
        Vector3 nextPosition = transform.position;

        nextPosition.x += speed * Time.deltaTime;
        nextPosition.y = Mathf.SmoothDamp(
            nextPosition.y,
            desiredPosition.y,
            ref autoScrollYVelocity,
            smoothTime);
        nextPosition.z = Mathf.SmoothDamp(
            nextPosition.z,
            desiredPosition.z,
            ref autoScrollZVelocity,
            smoothTime);

        transform.position = nextPosition;
        velocity = Vector3.zero;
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
