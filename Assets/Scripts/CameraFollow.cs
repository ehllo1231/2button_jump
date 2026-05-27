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

    private Camera targetCamera;
    private Vector3 velocity;

    public Vector3 FollowOffset
    {
        get
        {
            SyncLegacyOffset();
            return offset;
        }
    }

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
        ApplyCameraViewSize();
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
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
    }

    private void ApplyCameraViewSize()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        if (targetCamera == null)
        {
            return;
        }

        targetCamera.orthographic = true;
        targetCamera.orthographicSize = cameraViewSize;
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
