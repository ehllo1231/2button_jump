using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "JumpRunnerGameConfig",
    menuName = "Jump Runner/Game Config")]
public sealed class JumpRunnerGameConfig : ScriptableObject
{
    [Header("Jump")]
    [SerializeField, Min(1)] private int jumpTwoDistance = 2;
    [SerializeField, Min(1)] private int jumpThreeDistance = 3;
    [SerializeField, Min(0.05f)] private float jumpDuration = 0.34f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.35f;
    [SerializeField] private float playerGroundOffset = 0.58f;
    [SerializeField] private Vector2 playerSize = new Vector2(0.7f, 0.7f);

    [Header("Platform")]
    [SerializeField, Min(0.5f)] private float tileSpacing = 2.25f;
    [SerializeField] private float platformY = -1.25f;
    [SerializeField] private Vector2 platformSize = new Vector2(1.55f, 0.32f);
    [SerializeField] private int startTileIndex = 0;
    [SerializeField, Min(1)] private int generatedAheadCount = 14;
    [SerializeField, Min(0)] private int cleanupTilesBehind = 6;

    [Header("Generation")]
    [SerializeField, Min(1)] private int minTilesPerGroup = 1;
    [SerializeField, Min(1)] private int maxTilesPerGroup = 7;
    [SerializeField] private int[] nextGroupDistances = { 2, 3 };
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;

    [Header("Camera")]
    [SerializeField] private Vector3 cameraOffset = new Vector3(5.2f, 1.45f, -10f);
    [SerializeField, Min(1f)] private float cameraViewSize = 7.25f;
    [SerializeField, Min(0.01f)] private float cameraSmoothTime = 0.12f;
    [SerializeField] private bool cameraAutoScrollEnabled = true;
    [SerializeField, Min(0)] private int cameraAutoScrollStartScore = 50;
    [SerializeField, Min(0f)] private float cameraAutoScrollStartSpeed = 2f;
    [SerializeField, Min(0f)] private float cameraAutoScrollSpeedPerScore = 0.04f;
    [SerializeField, Min(0f)] private float cameraAutoScrollMaxSpeed = 8f;
    [SerializeField, Min(0f)] private float cameraAutoScrollGameOverMargin = 1.25f;

    public int JumpTwoDistance => Mathf.Max(1, jumpTwoDistance);
    public int JumpThreeDistance => Mathf.Max(1, jumpThreeDistance);
    public int[] JumpDistances => new[] { JumpTwoDistance, JumpThreeDistance };
    public float JumpDuration => Mathf.Max(0.05f, jumpDuration);
    public float JumpHeight => Mathf.Max(0f, jumpHeight);
    public float PlayerGroundOffset => playerGroundOffset;
    public Vector2 PlayerSize => playerSize;
    public float TileSpacing => Mathf.Max(0.5f, tileSpacing);
    public float PlatformY => platformY;
    public Vector2 PlatformSize => platformSize;
    public int StartTileIndex => startTileIndex;
    public int GeneratedAheadCount => Mathf.Max(1, generatedAheadCount);
    public int CleanupTilesBehind => Mathf.Max(0, cleanupTilesBehind);
    public bool UseRandomSeed => useRandomSeed;
    public int FixedSeed => fixedSeed;
    public Vector3 CameraOffset => cameraOffset;
    public float CameraViewSize => Mathf.Max(1f, cameraViewSize);
    public float CameraSmoothTime => Mathf.Max(0.01f, cameraSmoothTime);
    public bool CameraAutoScrollEnabled => cameraAutoScrollEnabled;
    public int CameraAutoScrollStartScore => Mathf.Max(0, cameraAutoScrollStartScore);
    public float CameraAutoScrollStartSpeed => Mathf.Max(0f, cameraAutoScrollStartSpeed);
    public float CameraAutoScrollSpeedPerScore => Mathf.Max(0f, cameraAutoScrollSpeedPerScore);
    public float CameraAutoScrollMaxSpeed => Mathf.Max(CameraAutoScrollStartSpeed, cameraAutoScrollMaxSpeed);
    public float CameraAutoScrollGameOverMargin => Mathf.Max(0f, cameraAutoScrollGameOverMargin);

    public bool TryPickReachablePlan(
        System.Random random,
        int[] jumpDistances,
        out int tilesPerGroup,
        out int nextGroupDistance)
    {
        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        tilesPerGroup = 0;
        nextGroupDistance = 0;

        int planCount = CountReachablePlans(jumpDistances);
        if (planCount == 0)
        {
            return false;
        }

        int selectedPlanIndex = random.Next(planCount);
        int min = GetMinTilesPerGroup();
        int max = GetMaxTilesPerGroup();

        for (int groupSize = min; groupSize <= max; groupSize++)
        {
            for (int distanceIndex = 0; distanceIndex < nextGroupDistances.Length; distanceIndex++)
            {
                if (!IsUniquePositiveDistance(distanceIndex)
                    || !CanReachNextGroup(groupSize, nextGroupDistances[distanceIndex], jumpDistances))
                {
                    continue;
                }

                if (selectedPlanIndex == 0)
                {
                    tilesPerGroup = groupSize;
                    nextGroupDistance = nextGroupDistances[distanceIndex];
                    return true;
                }

                selectedPlanIndex--;
            }
        }

        return false;
    }

    private void OnValidate()
    {
        jumpTwoDistance = Mathf.Max(1, jumpTwoDistance);
        jumpThreeDistance = Mathf.Max(1, jumpThreeDistance);
        jumpDuration = Mathf.Max(0.05f, jumpDuration);
        jumpHeight = Mathf.Max(0f, jumpHeight);
        tileSpacing = Mathf.Max(0.5f, tileSpacing);
        generatedAheadCount = Mathf.Max(1, generatedAheadCount);
        cleanupTilesBehind = Mathf.Max(0, cleanupTilesBehind);
        minTilesPerGroup = Mathf.Max(1, minTilesPerGroup);
        maxTilesPerGroup = Mathf.Max(minTilesPerGroup, maxTilesPerGroup);
        cameraViewSize = Mathf.Max(1f, cameraViewSize);
        cameraSmoothTime = Mathf.Max(0.01f, cameraSmoothTime);
        cameraAutoScrollStartScore = Mathf.Max(0, cameraAutoScrollStartScore);
        cameraAutoScrollStartSpeed = Mathf.Max(0f, cameraAutoScrollStartSpeed);
        cameraAutoScrollSpeedPerScore = Mathf.Max(0f, cameraAutoScrollSpeedPerScore);
        cameraAutoScrollMaxSpeed = Mathf.Max(cameraAutoScrollStartSpeed, cameraAutoScrollMaxSpeed);
        cameraAutoScrollGameOverMargin = Mathf.Max(0f, cameraAutoScrollGameOverMargin);
    }

    private int CountReachablePlans(int[] jumpDistances)
    {
        if (nextGroupDistances == null || jumpDistances == null || jumpDistances.Length == 0)
        {
            return 0;
        }

        int count = 0;
        int min = GetMinTilesPerGroup();
        int max = GetMaxTilesPerGroup();

        for (int groupSize = min; groupSize <= max; groupSize++)
        {
            for (int distanceIndex = 0; distanceIndex < nextGroupDistances.Length; distanceIndex++)
            {
                if (IsUniquePositiveDistance(distanceIndex)
                    && CanReachNextGroup(groupSize, nextGroupDistances[distanceIndex], jumpDistances))
                {
                    count++;
                }
            }
        }

        return count;
    }

    private bool IsUniquePositiveDistance(int distanceIndex)
    {
        int distance = nextGroupDistances[distanceIndex];

        if (distance <= 0)
        {
            return false;
        }

        for (int i = 0; i < distanceIndex; i++)
        {
            if (nextGroupDistances[i] == distance)
            {
                return false;
            }
        }

        return true;
    }

    private int GetMinTilesPerGroup()
    {
        return Mathf.Max(1, minTilesPerGroup);
    }

    private int GetMaxTilesPerGroup()
    {
        return Mathf.Max(GetMinTilesPerGroup(), maxTilesPerGroup);
    }

    public static bool CanReachNextGroup(int tilesPerGroup, int nextGroupDistance, int[] jumpDistances)
    {
        if (tilesPerGroup <= 0
            || nextGroupDistance <= 0
            || jumpDistances == null
            || jumpDistances.Length == 0)
        {
            return false;
        }

        int nextGroupOffset = tilesPerGroup - 1 + nextGroupDistance;

        for (int i = 0; i < jumpDistances.Length; i++)
        {
            int launchOffset = nextGroupOffset - jumpDistances[i];

            if (launchOffset >= 0
                && launchOffset < tilesPerGroup
                && CanReachOffsetInGroup(launchOffset, tilesPerGroup, jumpDistances))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CanReachOffsetInGroup(int targetOffset, int tilesPerGroup, int[] jumpDistances)
    {
        if (targetOffset == 0)
        {
            return true;
        }

        if (tilesPerGroup <= 31)
        {
            return CanReachOffsetInSmallGroup(targetOffset, tilesPerGroup, jumpDistances);
        }

        bool[] reachableOffsets = new bool[tilesPerGroup];
        reachableOffsets[0] = true;

        for (int offset = 0; offset < tilesPerGroup; offset++)
        {
            if (!reachableOffsets[offset])
            {
                continue;
            }

            for (int i = 0; i < jumpDistances.Length; i++)
            {
                int nextOffset = offset + jumpDistances[i];

                if (nextOffset == targetOffset)
                {
                    return true;
                }

                if (nextOffset > 0 && nextOffset < tilesPerGroup)
                {
                    reachableOffsets[nextOffset] = true;
                }
            }
        }

        return false;
    }

    private static bool CanReachOffsetInSmallGroup(int targetOffset, int tilesPerGroup, int[] jumpDistances)
    {
        int reachableMask = 1;

        for (int offset = 0; offset < tilesPerGroup; offset++)
        {
            if ((reachableMask & (1 << offset)) == 0)
            {
                continue;
            }

            for (int i = 0; i < jumpDistances.Length; i++)
            {
                int nextOffset = offset + jumpDistances[i];

                if (nextOffset == targetOffset)
                {
                    return true;
                }

                if (nextOffset > 0 && nextOffset < tilesPerGroup)
                {
                    reachableMask |= 1 << nextOffset;
                }
            }
        }

        return false;
    }
}
