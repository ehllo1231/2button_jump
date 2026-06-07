using System;
using UnityEngine;

public enum TrackSlopeDirection
{
    Uphill,
    Downhill
}

[Serializable]
public sealed class StagePhaseConfig
{
    [SerializeField] private string phaseName = "Phase";
    [SerializeField, Min(0)] private int startScore;
    [SerializeField, Min(0)] private int endScore;
    [SerializeField, Min(0f)] private float cameraSpeed;
    [SerializeField, Range(0f, 90f)] private float slopeAngleDegrees;

    public StagePhaseConfig()
    {
    }

    public StagePhaseConfig(
        string name,
        int start,
        int end,
        float speed,
        float slopeAngle)
    {
        phaseName = name;
        startScore = start;
        endScore = end;
        cameraSpeed = speed;
        slopeAngleDegrees = slopeAngle;
    }

    public string PhaseName => string.IsNullOrWhiteSpace(phaseName) ? "Phase" : phaseName;
    public int StartScore => Mathf.Max(0, startScore);
    public int EndScore => Mathf.Max(StartScore, endScore);
    public float CameraSpeed => Mathf.Max(0f, cameraSpeed);
    public float SlopeAngleDegrees => Mathf.Clamp(slopeAngleDegrees, 0f, 90f);

    public bool ContainsScore(int score)
    {
        int clampedScore = Mathf.Max(0, score);
        return clampedScore >= StartScore && clampedScore <= EndScore;
    }

    public void Validate(int phaseNumber)
    {
        if (string.IsNullOrWhiteSpace(phaseName))
        {
            phaseName = $"Phase {Mathf.Max(1, phaseNumber)}";
        }

        startScore = Mathf.Max(0, startScore);
        endScore = Mathf.Max(startScore, endScore);
        cameraSpeed = Mathf.Max(0f, cameraSpeed);
        slopeAngleDegrees = Mathf.Clamp(slopeAngleDegrees, 0f, 90f);
    }

    public static StagePhaseConfig[] CreateDefaultStageOnePhases()
    {
        return new[]
        {
            new StagePhaseConfig("Phase 1", 0, 9, 0f, 0f),
            new StagePhaseConfig("Phase 2", 10, 39, 5f, 15f),
            new StagePhaseConfig("Phase 3", 40, 69, 7f, 30f),
            new StagePhaseConfig("Phase 4", 70, 99, 9f, 45f)
        };
    }

    public static StagePhaseConfig[] CreateDefaultStageTwoPhases()
    {
        return new[]
        {
            new StagePhaseConfig("Phase 1", 100, 109, 0f, 0f),
            new StagePhaseConfig("Phase 2", 110, 139, 5f, 15f),
            new StagePhaseConfig("Phase 3", 140, 169, 7f, 30f),
            new StagePhaseConfig("Phase 4", 170, 199, 9f, 45f)
        };
    }
}

[CreateAssetMenu(
    fileName = "JumpRunnerGameConfig",
    menuName = "Jump Runner/Game Config")]
public sealed class JumpRunnerGameConfig : ScriptableObject
{
    public static event Action<JumpRunnerGameConfig> ConfigChanged;

    [Header("Jump")]
    [SerializeField, Min(1)] private int jumpTwoDistance = 2;
    [SerializeField, Min(1)] private int jumpThreeDistance = 3;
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

    [Header("Stage 1")]
    [SerializeField] private Color stageOnePlatformColor = new Color(0.18f, 0.74f, 0.48f, 1f);
    [SerializeField, Min(0.05f)] private float stageOneJumpDuration = 0.6f;
    [SerializeField, Min(0f)] private float stageOneJumpHeight = 2f;
    [SerializeField] private StagePhaseConfig[] stageOnePhases = StagePhaseConfig.CreateDefaultStageOnePhases();

    [Header("Stage 2")]
    [SerializeField, Min(1)] private int stageTwoStartScore = 100;
    [SerializeField] private Color stageTwoPlatformColor = new Color(0.24f, 0.58f, 0.95f, 1f);
    [SerializeField, Min(0.05f)] private float stageTwoJumpDuration = 0.5f;
    [SerializeField, Min(0f)] private float stageTwoJumpHeight = 1.6f;
    [SerializeField] private StagePhaseConfig[] stageTwoPhases = StagePhaseConfig.CreateDefaultStageTwoPhases();

    [Header("Fallback Slope")]
    [SerializeField, Min(0)] private int slopeStartScore = 10;
    [SerializeField, Range(0f, 90f)] private float slopeAngleDegrees = 8f;
    [SerializeField] private TrackSlopeDirection slopeDirection = TrackSlopeDirection.Uphill;

    [Header("Camera Base")]
    [SerializeField] private Vector3 cameraOffset = new Vector3(5.2f, 1.45f, -10f);
    [SerializeField, Min(1f)] private float cameraViewSize = 7.25f;
    [SerializeField, Min(0.01f)] private float cameraSmoothTime = 0.12f;
    [SerializeField] private bool cameraSlopeZoomEnabled = true;
    [SerializeField, Min(0.01f)] private float cameraSlopeZoomOutSmoothTime = 0.65f;
    [SerializeField, Range(0f, 1f)] private float cameraJumpVerticalFollowStrength = 1f;
    [SerializeField] private bool cameraAutoScrollEnabled = true;
    [SerializeField, Min(0)] private int cameraAutoScrollStartScore = 50;
    [SerializeField, Min(0f)] private float cameraAutoScrollStartSpeed = 2f;
    [SerializeField, Min(0f)] private float cameraAutoScrollSpeedPerScore = 0.04f;
    [SerializeField, Min(0f)] private float cameraAutoScrollMaxSpeed = 8f;
    [SerializeField, Min(0f)] private float cameraAutoScrollGameOverMargin = 1.25f;

    public int JumpTwoDistance => Mathf.Max(1, jumpTwoDistance);
    public int JumpThreeDistance => Mathf.Max(1, jumpThreeDistance);
    public int[] JumpDistances => new[] { JumpTwoDistance, JumpThreeDistance };
    public float JumpDuration => StageOneJumpDuration;
    public float JumpHeight => StageOneJumpHeight;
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
    public int StageTwoStartScore => Mathf.Max(1, stageTwoStartScore);
    public Color StageOnePlatformColor => stageOnePlatformColor;
    public float StageOneJumpDuration => Mathf.Max(0.05f, stageOneJumpDuration);
    public float StageOneJumpHeight => Mathf.Max(0f, stageOneJumpHeight);
    public Color StageTwoPlatformColor => stageTwoPlatformColor;
    public float StageTwoJumpDuration => Mathf.Max(0.05f, stageTwoJumpDuration);
    public float StageTwoJumpHeight => Mathf.Max(0f, stageTwoJumpHeight);
    public StagePhaseConfig[] StageOnePhases => GetStageOnePhases();
    public StagePhaseConfig[] StageTwoPhases => GetStageTwoPhases();
    public StagePhaseConfig[] StagePhases => GetStagePhases();
    public int SlopeStartScore => Mathf.Max(0, slopeStartScore);
    public float SlopeAngleDegrees => Mathf.Clamp(slopeAngleDegrees, 0f, 90f);
    public TrackSlopeDirection SlopeDirection => slopeDirection;
    public Vector3 CameraOffset => cameraOffset;
    public float CameraViewSize => Mathf.Max(1f, cameraViewSize);
    public float CameraSmoothTime => Mathf.Max(0.01f, cameraSmoothTime);
    public bool CameraSlopeZoomEnabled => cameraSlopeZoomEnabled;
    public float CameraSlopeZoomOutSmoothTime => Mathf.Max(0.01f, cameraSlopeZoomOutSmoothTime);
    public float CameraJumpVerticalFollowStrength => Mathf.Clamp01(cameraJumpVerticalFollowStrength);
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
        tileSpacing = Mathf.Max(0.5f, tileSpacing);
        generatedAheadCount = Mathf.Max(1, generatedAheadCount);
        cleanupTilesBehind = Mathf.Max(0, cleanupTilesBehind);
        minTilesPerGroup = Mathf.Max(1, minTilesPerGroup);
        maxTilesPerGroup = Mathf.Max(minTilesPerGroup, maxTilesPerGroup);
        stageOneJumpDuration = Mathf.Max(0.05f, stageOneJumpDuration);
        stageOneJumpHeight = Mathf.Max(0f, stageOneJumpHeight);
        stageTwoStartScore = Mathf.Max(1, stageTwoStartScore);
        stageTwoJumpDuration = Mathf.Max(0.05f, stageTwoJumpDuration);
        stageTwoJumpHeight = Mathf.Max(0f, stageTwoJumpHeight);
        ValidateStageOnePhases();
        ValidateStageTwoPhases();
        slopeStartScore = Mathf.Max(0, slopeStartScore);
        slopeAngleDegrees = Mathf.Clamp(slopeAngleDegrees, 0f, 90f);
        if (!Enum.IsDefined(typeof(TrackSlopeDirection), slopeDirection))
        {
            slopeDirection = TrackSlopeDirection.Uphill;
        }
        cameraViewSize = Mathf.Max(1f, cameraViewSize);
        cameraSmoothTime = Mathf.Max(0.01f, cameraSmoothTime);
        cameraSlopeZoomOutSmoothTime = Mathf.Max(0.01f, cameraSlopeZoomOutSmoothTime);
        cameraJumpVerticalFollowStrength = Mathf.Clamp01(cameraJumpVerticalFollowStrength);
        cameraAutoScrollStartScore = Mathf.Max(0, cameraAutoScrollStartScore);
        cameraAutoScrollStartSpeed = Mathf.Max(0f, cameraAutoScrollStartSpeed);
        cameraAutoScrollSpeedPerScore = Mathf.Max(0f, cameraAutoScrollSpeedPerScore);
        cameraAutoScrollMaxSpeed = Mathf.Max(cameraAutoScrollStartSpeed, cameraAutoScrollMaxSpeed);
        cameraAutoScrollGameOverMargin = Mathf.Max(0f, cameraAutoScrollGameOverMargin);
        ConfigChanged?.Invoke(this);
    }

    public int GetStagePhaseIndexForScore(int score)
    {
        StagePhaseConfig[] phases = GetStagePhases();
        int clampedScore = Mathf.Max(0, score);

        for (int i = 0; i < phases.Length; i++)
        {
            if (phases[i].ContainsScore(clampedScore))
            {
                return i;
            }
        }

        for (int i = phases.Length - 1; i >= 0; i--)
        {
            if (clampedScore >= phases[i].StartScore)
            {
                return i;
            }
        }

        return 0;
    }

    public StagePhaseConfig GetStagePhaseForScore(int score)
    {
        StagePhaseConfig[] phases = GetStagePhases();
        return phases[GetStagePhaseIndexForScore(score)];
    }

    public int GetStageNumberForScore(int score)
    {
        return Mathf.Max(0, score) >= StageTwoStartScore ? 2 : 1;
    }

    public Color GetPlatformColorForScore(int score)
    {
        return GetStageNumberForScore(score) >= 2
            ? StageTwoPlatformColor
            : StageOnePlatformColor;
    }

    public float GetJumpDurationForScore(int score)
    {
        return GetStageNumberForScore(score) >= 2
            ? StageTwoJumpDuration
            : StageOneJumpDuration;
    }

    public float GetJumpHeightForScore(int score)
    {
        return GetStageNumberForScore(score) >= 2
            ? StageTwoJumpHeight
            : StageOneJumpHeight;
    }

    private StagePhaseConfig[] GetStageOnePhases()
    {
        if (stageOnePhases == null || stageOnePhases.Length == 0)
        {
            stageOnePhases = StagePhaseConfig.CreateDefaultStageOnePhases();
        }

        return stageOnePhases;
    }

    private StagePhaseConfig[] GetStageTwoPhases()
    {
        if (stageTwoPhases == null || stageTwoPhases.Length == 0)
        {
            stageTwoPhases = StagePhaseConfig.CreateDefaultStageTwoPhases();
        }

        return stageTwoPhases;
    }

    private StagePhaseConfig[] GetStagePhases()
    {
        StagePhaseConfig[] firstStagePhases = GetStageOnePhases();
        StagePhaseConfig[] secondStagePhases = GetStageTwoPhases();
        StagePhaseConfig[] phases = new StagePhaseConfig[firstStagePhases.Length + secondStagePhases.Length];

        Array.Copy(firstStagePhases, 0, phases, 0, firstStagePhases.Length);
        Array.Copy(secondStagePhases, 0, phases, firstStagePhases.Length, secondStagePhases.Length);
        return phases;
    }

    private void ValidateStageOnePhases()
    {
        StagePhaseConfig[] phases = GetStageOnePhases();

        for (int i = 0; i < phases.Length; i++)
        {
            if (phases[i] == null)
            {
                phases[i] = new StagePhaseConfig($"Phase {i + 1}", 0, 0, 0f, 0f);
            }

            phases[i].Validate(i + 1);
        }
    }

    private void ValidateStageTwoPhases()
    {
        StagePhaseConfig[] phases = GetStageTwoPhases();

        for (int i = 0; i < phases.Length; i++)
        {
            if (phases[i] == null)
            {
                phases[i] = new StagePhaseConfig($"Phase {i + 1}", stageTwoStartScore, stageTwoStartScore, 0f, 0f);
            }

            phases[i].Validate(i + 1);
        }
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
