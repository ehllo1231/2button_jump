using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlatformManager : MonoBehaviour
{
    private const int DefaultMinTilesPerGroup = 1;
    private const int DefaultMaxTilesPerGroup = 7;
    private const int FallbackPlanPickAttempts = 32;
    private const float OffscreenCleanupPadding = 0.25f;
    private const int SlopeTransitionTileCount = 4;
    private const float MinSlopeAngleDegrees = 0.001f;

    private static readonly int[] DefaultJumpDistances = { 2, 3 };
    private static readonly int[] DefaultNextGroupDistances = { 2, 3 };

    [SerializeField] private GameObject platformPrefab;
    [SerializeField] private Transform platformRoot;
    [SerializeField, Min(0.5f)] private float tileSpacing = 2.25f;
    [SerializeField] private float platformY = 0f;
    [SerializeField] private Vector2 platformSize = new Vector2(1.55f, 0.32f);
    [SerializeField] private int startTileIndex = 0;
    [SerializeField, Min(1)] private int generatedAheadCount = 14;
    [SerializeField, Min(0)] private int cleanupTilesBehind = 6;
    [SerializeField] private int[] jumpDistances = { 2, 3 };
    [SerializeField] private JumpRunnerGameConfig gameConfig;
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int fixedSeed = 12345;
    [SerializeField, Min(0)] private int slopeStartScore = 10;
    [SerializeField, Range(0f, 90f)] private float slopeAngleDegrees = 8f;
    [SerializeField] private TrackSlopeDirection slopeDirection = TrackSlopeDirection.Uphill;
    [SerializeField] private Color fallbackPlatformColor = new Color(0.18f, 0.74f, 0.48f, 1f);

    private readonly Dictionary<int, GameObject> platformsByTile = new Dictionary<int, GameObject>();
    private readonly HashSet<int> platformTiles = new HashSet<int>();
    private readonly Queue<GameObject> platformPool = new Queue<GameObject>();
    private readonly HashSet<GameObject> pooledPlatforms = new HashSet<GameObject>();
    private readonly List<int> tilesToRemove = new List<int>();
    private readonly List<ResolvedStagePhase> resolvedStagePhases = new List<ResolvedStagePhase>();

    private System.Random random;
    private int[] validJumpDistances = DefaultJumpDistances;
    private StagePhaseConfig[] stagePhases = new StagePhaseConfig[0];
    private JumpRunnerGameConfig activeGenerationConfig;
    private bool ownsActiveGenerationConfig;
    private int nextGroupStartTileIndex;
    private int slopeAnchorTileIndex;
    private int stagePathOriginTileIndex;
    private int stageTwoStartTileIndex;
    private Color stageOnePlatformColor = new Color(0.18f, 0.74f, 0.48f, 1f);
    private Color stageTwoPlatformColor = new Color(0.24f, 0.58f, 0.95f, 1f);

    public float TileSpacing => tileSpacing;
    public float PlatformY => platformY;
    public int StartTileIndex => startTileIndex;

    public void Configure(
        GameObject prefab,
        Transform root,
        JumpRunnerGameConfig config)
    {
        platformPrefab = prefab;
        platformRoot = root;
        ApplyConfig(config);
    }

    public void ApplyConfig(JumpRunnerGameConfig config)
    {
        if (config == null)
        {
            return;
        }

        gameConfig = config;
        jumpDistances = config.JumpDistances;
        tileSpacing = config.TileSpacing;
        platformY = config.PlatformY;
        platformSize = config.PlatformSize;
        startTileIndex = config.StartTileIndex;
        generatedAheadCount = config.GeneratedAheadCount;
        cleanupTilesBehind = config.CleanupTilesBehind;
        useRandomSeed = config.UseRandomSeed;
        fixedSeed = config.FixedSeed;
        stagePhases = config.StagePhases;
        if (platformsByTile.Count == 0)
        {
            stagePathOriginTileIndex = startTileIndex;
        }
        stageOnePlatformColor = config.StageOnePlatformColor;
        stageTwoPlatformColor = config.StageTwoPlatformColor;
        slopeStartScore = config.SlopeStartScore;
        slopeAngleDegrees = config.SlopeAngleDegrees;
        slopeDirection = config.SlopeDirection;
        SetActiveGenerationConfig(config);
        RefreshValidJumpDistances();
        stageTwoStartTileIndex = GetTileIndexForScore(config.StageTwoStartScore);
        ResolveStagePhases();
        UpdateSlopeAnchorTile();
        RefreshActivePlatformTransforms();
    }

    public void ResetPlatforms()
    {
        ResetPlatforms(startTileIndex);
    }

    public void ResetPlatforms(int initialTileIndex)
    {
        ClearPlatforms();
        RefreshValidJumpDistances();

        int seed = useRandomSeed ? Environment.TickCount : fixedSeed;
        random = new System.Random(seed);
        stagePathOriginTileIndex = initialTileIndex;
        nextGroupStartTileIndex = initialTileIndex;
        ResolveStagePhases();
        UpdateSlopeAnchorTile();

        while (CountPlatformsAtOrAhead(initialTileIndex) < generatedAheadCount + 1)
        {
            GenerateNextPlatformGroup();
        }
    }

    public bool HasPlatformAt(int tileIndex)
    {
        return platformTiles.Contains(tileIndex);
    }

    public Vector3 GetPlatformWorldPosition(int tileIndex)
    {
        return GetWorldPosition(tileIndex);
    }

    public float GetPlatformSlopeAngleDegrees(int tileIndex)
    {
        return GetWorldSlopeAngleDegrees(tileIndex);
    }

    public void AdvanceFromTile(int currentTileIndex)
    {
        AdvanceFromTile(currentTileIndex, float.PositiveInfinity);
    }

    public void AdvanceFromTile(int currentTileIndex, float visibleLeftWorldX)
    {
        RemovePlatformsBehind(currentTileIndex - cleanupTilesBehind, visibleLeftWorldX);
        EnsurePlatformsAhead(currentTileIndex);
    }

    private void EnsurePlatformsAhead(int currentTileIndex)
    {
        while (CountPlatformsAtOrAhead(currentTileIndex) < generatedAheadCount + 1)
        {
            GenerateNextPlatformGroup();
        }
    }

    private bool IsSlopeEnabled()
    {
        return HasStagePhases() || slopeAngleDegrees > MinSlopeAngleDegrees;
    }

    private void UpdateSlopeAnchorTile()
    {
        slopeAnchorTileIndex = startTileIndex + Mathf.RoundToInt(slopeStartScore * GetAverageJumpDistance());
    }

    private float GetAverageJumpDistance()
    {
        if (validJumpDistances == null || validJumpDistances.Length == 0)
        {
            return DefaultJumpDistances[0];
        }

        int distanceSum = 0;
        for (int i = 0; i < validJumpDistances.Length; i++)
        {
            distanceSum += validJumpDistances[i];
        }

        return (float)distanceSum / validJumpDistances.Length;
    }

    private void ResolveStagePhases()
    {
        resolvedStagePhases.Clear();

        if (stagePhases == null || stagePhases.Length == 0)
        {
            return;
        }

        System.Random directionRandom = random ?? new System.Random(useRandomSeed ? Environment.TickCount : fixedSeed);

        for (int i = 0; i < stagePhases.Length; i++)
        {
            StagePhaseConfig phase = stagePhases[i];
            if (phase == null)
            {
                continue;
            }

            float slopeAngle = phase.SlopeAngleDegrees;
            float directionSign = PickStagePhaseDirectionSign(directionRandom, slopeAngle);
            resolvedStagePhases.Add(new ResolvedStagePhase(
                phase.StartScore,
                phase.EndScore,
                GetTileIndexForScore(phase.StartScore),
                slopeAngle * directionSign));
        }
    }

    private static float PickStagePhaseDirectionSign(System.Random directionRandom, float slopeAngle)
    {
        if (slopeAngle <= MinSlopeAngleDegrees)
        {
            return 1f;
        }

        return directionRandom.Next(0, 2) == 0 ? -1f : 1f;
    }

    public int GetTileIndexForScore(int score)
    {
        return startTileIndex + Mathf.RoundToInt(Mathf.Max(0, score) * GetAverageJumpDistance());
    }

    private bool HasStagePhases()
    {
        return resolvedStagePhases.Count > 0;
    }

    private void GenerateNextPlatformGroup()
    {
        int groupStartTileIndex = nextGroupStartTileIndex;
        PickReachableGroupPlan(out int tilesPerGroup, out int nextGroupDistance);

        for (int i = 0; i < tilesPerGroup; i++)
        {
            CreatePlatformAt(groupStartTileIndex + i);
        }

        int lastGroupTileIndex = groupStartTileIndex + tilesPerGroup - 1;
        nextGroupStartTileIndex = lastGroupTileIndex + nextGroupDistance;
    }

    private void PickReachableGroupPlan(out int tilesPerGroup, out int nextGroupDistance)
    {
        if (activeGenerationConfig != null
            && activeGenerationConfig.TryPickReachablePlan(random, validJumpDistances, out tilesPerGroup, out nextGroupDistance))
        {
            return;
        }

        PickFallbackReachableGroupPlan(out tilesPerGroup, out nextGroupDistance);
    }

    private void PickFallbackReachableGroupPlan(out int tilesPerGroup, out int nextGroupDistance)
    {
        for (int i = 0; i < FallbackPlanPickAttempts; i++)
        {
            tilesPerGroup = PickFallbackTilesPerGroup();
            nextGroupDistance = PickFallbackNextGroupDistance();

            if (JumpRunnerGameConfig.CanReachNextGroup(tilesPerGroup, nextGroupDistance, validJumpDistances))
            {
                return;
            }
        }

        for (int groupSize = DefaultMinTilesPerGroup; groupSize <= DefaultMaxTilesPerGroup; groupSize++)
        {
            for (int distanceIndex = 0; distanceIndex < DefaultNextGroupDistances.Length; distanceIndex++)
            {
                int distance = DefaultNextGroupDistances[distanceIndex];

                if (JumpRunnerGameConfig.CanReachNextGroup(groupSize, distance, validJumpDistances))
                {
                    tilesPerGroup = groupSize;
                    nextGroupDistance = distance;
                    return;
                }
            }
        }

        tilesPerGroup = 1;
        nextGroupDistance = validJumpDistances[0];
    }

    private int PickFallbackTilesPerGroup()
    {
        return random.Next(DefaultMinTilesPerGroup, DefaultMaxTilesPerGroup + 1);
    }

    private int PickFallbackNextGroupDistance()
    {
        return DefaultNextGroupDistances[random.Next(DefaultNextGroupDistances.Length)];
    }

    private void RefreshValidJumpDistances()
    {
        if (jumpDistances == null || jumpDistances.Length == 0)
        {
            validJumpDistances = DefaultJumpDistances;
            return;
        }

        int validCount = 0;

        for (int i = 0; i < jumpDistances.Length; i++)
        {
            if (IsUniquePositiveJumpDistance(i))
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            validJumpDistances = DefaultJumpDistances;
            return;
        }

        if (validJumpDistances == DefaultJumpDistances || validJumpDistances.Length != validCount)
        {
            validJumpDistances = new int[validCount];
        }

        int writeIndex = 0;

        for (int i = 0; i < jumpDistances.Length; i++)
        {
            if (IsUniquePositiveJumpDistance(i))
            {
                validJumpDistances[writeIndex] = jumpDistances[i];
                writeIndex++;
            }
        }
    }

    private bool IsUniquePositiveJumpDistance(int distanceIndex)
    {
        int distance = jumpDistances[distanceIndex];

        if (distance <= 0)
        {
            return false;
        }

        for (int i = 0; i < distanceIndex; i++)
        {
            if (jumpDistances[i] == distance)
            {
                return false;
            }
        }

        return true;
    }

    private void SetActiveGenerationConfig(JumpRunnerGameConfig config)
    {
        ReleaseActiveGenerationConfig();

        if (Application.isPlaying)
        {
            activeGenerationConfig = Instantiate(config);
            activeGenerationConfig.hideFlags = HideFlags.HideAndDontSave;
            ownsActiveGenerationConfig = true;
            return;
        }

        activeGenerationConfig = config;
        ownsActiveGenerationConfig = false;
    }

    private void ReleaseActiveGenerationConfig()
    {
        if (ownsActiveGenerationConfig && activeGenerationConfig != null)
        {
            if (Application.isPlaying)
            {
                Destroy(activeGenerationConfig);
            }
            else
            {
                DestroyImmediate(activeGenerationConfig);
            }
        }

        activeGenerationConfig = null;
        ownsActiveGenerationConfig = false;
    }

    private void OnDestroy()
    {
        ReleaseActiveGenerationConfig();
    }

    private void CreatePlatformAt(int tileIndex)
    {
        if (platformTiles.Contains(tileIndex))
        {
            return;
        }

        GameObject platform = GetPlatformObject();

#if UNITY_EDITOR
        platform.name = $"Platform Tile {tileIndex}";
#endif
        if (platformRoot != null && platform.transform.parent != platformRoot)
        {
            platform.transform.SetParent(platformRoot, false);
        }

        platform.transform.position = GetWorldPosition(tileIndex);
        platform.transform.localRotation = GetWorldRotation(tileIndex);
        platform.transform.localScale = new Vector3(platformSize.x, platformSize.y, 1f);

        SpriteRenderer spriteRenderer = platform.GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            spriteRenderer = platform.AddComponent<SpriteRenderer>();
        }

        if (spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = RuntimeSpriteFactory.WhiteSquare;
        }

        spriteRenderer.color = GetPlatformColor(tileIndex);

        spriteRenderer.sortingOrder = 0;
        SpriteRendererPerformance.ApplyStatic2DSettings(spriteRenderer);

        platformsByTile.Add(tileIndex, platform);
        platformTiles.Add(tileIndex);
    }

    private Vector3 GetWorldPosition(int tileIndex)
    {
        if (HasStagePhases())
        {
            return GetStageWorldPosition(tileIndex);
        }

        if (!IsSlopeEnabled())
        {
            return new Vector3(tileIndex * tileSpacing, platformY, 0f);
        }

        float offsetTiles = tileIndex - slopeAnchorTileIndex;
        if (offsetTiles <= 0f)
        {
            return new Vector3(tileIndex * tileSpacing, platformY, 0f);
        }

        Vector2 slopeOffset = GetSlopePathOffset(offsetTiles);
        return new Vector3(slopeAnchorTileIndex * tileSpacing + slopeOffset.x, platformY + slopeOffset.y, 0f);
    }

    private Vector3 GetStageWorldPosition(int tileIndex)
    {
        float offsetTiles = tileIndex - stagePathOriginTileIndex;
        if (offsetTiles <= 0f)
        {
            return new Vector3(stagePathOriginTileIndex * tileSpacing + offsetTiles * tileSpacing, platformY, 0f);
        }

        Vector2 stageOffset = AccumulateStagePathSteps(stagePathOriginTileIndex, offsetTiles);
        return new Vector3(stagePathOriginTileIndex * tileSpacing + stageOffset.x, platformY + stageOffset.y, 0f);
    }

    private Quaternion GetWorldRotation(int tileIndex)
    {
        return Quaternion.Euler(0f, 0f, GetWorldSlopeAngleDegrees(tileIndex));
    }

    private float GetWorldSlopeAngleDegrees(int tileIndex)
    {
        if (HasStagePhases())
        {
            return GetStageSlopeAngleDegrees(tileIndex);
        }

        if (!IsSlopeEnabled())
        {
            return 0f;
        }

        return GetSignedSlopeAngleDegrees() * GetSlopeBlend(tileIndex);
    }

    private Vector2 AccumulateStagePathSteps(int originTileIndex, float offsetTiles)
    {
        if (offsetTiles <= 0f)
        {
            return Vector2.zero;
        }

        Vector2 offset = Vector2.zero;
        int wholeSteps = Mathf.FloorToInt(offsetTiles);

        for (int stepIndex = 0; stepIndex < wholeSteps; stepIndex++)
        {
            AddStagePathStep(ref offset, originTileIndex + stepIndex + 0.5f, 1f);
        }

        float remainingStep = offsetTiles - wholeSteps;
        if (remainingStep > 0f)
        {
            AddStagePathStep(ref offset, originTileIndex + wholeSteps + remainingStep * 0.5f, remainingStep);
        }

        return offset;
    }

    private void AddStagePathStep(
        ref Vector2 offset,
        float sampleTileIndex,
        float stepTiles)
    {
        float sampleAngleRadians = GetStageSlopeAngleForTile(sampleTileIndex) * Mathf.Deg2Rad;
        float stepDistance = stepTiles * tileSpacing;
        offset.x += Mathf.Cos(sampleAngleRadians) * stepDistance;
        offset.y += Mathf.Sin(sampleAngleRadians) * stepDistance;
    }

    private float GetStageSlopeAngleDegrees(int tileIndex)
    {
        return GetStageSlopeAngleForTile(tileIndex);
    }

    private float GetStageSlopeAngleForTile(float sampleTileIndex)
    {
        if (!HasStagePhases())
        {
            return 0f;
        }

        int phaseIndex = GetStagePhaseIndexForTile(sampleTileIndex);
        float targetAngle = resolvedStagePhases[phaseIndex].SignedSlopeAngleDegrees;
        if (phaseIndex == 0)
        {
            return targetAngle;
        }

        float previousAngle = resolvedStagePhases[phaseIndex - 1].SignedSlopeAngleDegrees;
        float transitionStartTileIndex = resolvedStagePhases[phaseIndex].StartTileIndex;
        if (transitionStartTileIndex <= stagePathOriginTileIndex)
        {
            return targetAngle;
        }

        float blend = GetStagePhaseBlendForTile(sampleTileIndex, transitionStartTileIndex);
        return Mathf.LerpAngle(previousAngle, targetAngle, blend);
    }

    private int GetStagePhaseIndexForTile(float sampleTileIndex)
    {
        int sampleTile = Mathf.FloorToInt(Mathf.Max(startTileIndex, sampleTileIndex));

        for (int i = resolvedStagePhases.Count - 1; i >= 0; i--)
        {
            if (sampleTile >= resolvedStagePhases[i].StartTileIndex)
            {
                return i;
            }
        }

        return 0;
    }

    private static float GetStagePhaseBlendForTile(float sampleTileIndex, float transitionStartTileIndex)
    {
        float t = Mathf.Clamp01((sampleTileIndex - transitionStartTileIndex) / SlopeTransitionTileCount);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    private Vector2 GetSlopePathOffset(float offsetTiles)
    {
        if (offsetTiles <= 0f)
        {
            return Vector2.zero;
        }

        float signedAngleRadians = GetSignedSlopeAngleDegrees() * Mathf.Deg2Rad;
        float transitionTiles = Mathf.Min(offsetTiles, SlopeTransitionTileCount);
        Vector2 transitionOffset = AccumulateSlopePathSteps(transitionTiles, signedAngleRadians);
        if (offsetTiles <= SlopeTransitionTileCount)
        {
            return transitionOffset;
        }

        float remainingDistance = (offsetTiles - transitionTiles) * tileSpacing;
        Vector2 slopeDirectionVector = new Vector2(Mathf.Cos(signedAngleRadians), Mathf.Sin(signedAngleRadians));
        return transitionOffset + slopeDirectionVector * remainingDistance;
    }

    private Vector2 AccumulateSlopePathSteps(float offsetTiles, float signedAngleRadians)
    {
        if (offsetTiles <= 0f)
        {
            return Vector2.zero;
        }

        Vector2 offset = Vector2.zero;
        int wholeSteps = Mathf.FloorToInt(offsetTiles);

        for (int stepIndex = 0; stepIndex < wholeSteps; stepIndex++)
        {
            AddSlopePathStep(ref offset, stepIndex + 0.5f, 1f, signedAngleRadians);
        }

        float remainingStep = offsetTiles - wholeSteps;
        if (remainingStep > 0f)
        {
            AddSlopePathStep(ref offset, wholeSteps + remainingStep * 0.5f, remainingStep, signedAngleRadians);
        }

        return offset;
    }

    private void AddSlopePathStep(
        ref Vector2 offset,
        float sampleOffsetTiles,
        float stepTiles,
        float signedAngleRadians)
    {
        float sampleAngleRadians = signedAngleRadians * GetSlopeBlendForOffset(sampleOffsetTiles);
        float stepDistance = stepTiles * tileSpacing;
        offset.x += Mathf.Cos(sampleAngleRadians) * stepDistance;
        offset.y += Mathf.Sin(sampleAngleRadians) * stepDistance;
    }

    private float GetSlopeBlend(int tileIndex)
    {
        return GetSlopeBlendForOffset(tileIndex - slopeAnchorTileIndex);
    }

    private float GetSlopeBlendForOffset(float offsetTiles)
    {
        if (offsetTiles <= 0f)
        {
            return 0f;
        }

        float t = Mathf.Clamp01(offsetTiles / SlopeTransitionTileCount);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    private float GetSignedSlopeAngleDegrees()
    {
        return slopeDirection == TrackSlopeDirection.Downhill
            ? -slopeAngleDegrees
            : slopeAngleDegrees;
    }

    private void RefreshActivePlatformTransforms()
    {
        foreach (KeyValuePair<int, GameObject> platformEntry in platformsByTile)
        {
            GameObject platform = platformEntry.Value;
            if (platform == null)
            {
                continue;
            }

            platform.transform.position = GetWorldPosition(platformEntry.Key);
            platform.transform.localRotation = GetWorldRotation(platformEntry.Key);
            platform.transform.localScale = new Vector3(platformSize.x, platformSize.y, 1f);
            SpriteRenderer spriteRenderer = platform.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.color = GetPlatformColor(platformEntry.Key);
            }
        }
    }

    private Color GetPlatformColor(int tileIndex)
    {
        if (!HasStagePhases())
        {
            return fallbackPlatformColor;
        }

        return tileIndex >= stageTwoStartTileIndex
            ? stageTwoPlatformColor
            : stageOnePlatformColor;
    }

    private int CountPlatformsAtOrAhead(int tileIndex)
    {
        int count = 0;

        foreach (int platformTile in platformTiles)
        {
            if (platformTile >= tileIndex)
            {
                count++;
            }
        }

        return count;
    }

    private void RemovePlatformsBehind(int oldestTileToKeep)
    {
        RemovePlatformsBehind(oldestTileToKeep, float.PositiveInfinity);
    }

    private void RemovePlatformsBehind(int oldestTileToKeep, float visibleLeftWorldX)
    {
        tilesToRemove.Clear();

        foreach (int tileIndex in platformTiles)
        {
            if (tileIndex < oldestTileToKeep && IsPlatformPastCleanupEdge(tileIndex, visibleLeftWorldX))
            {
                tilesToRemove.Add(tileIndex);
            }
        }

        for (int i = 0; i < tilesToRemove.Count; i++)
        {
            int tileIndex = tilesToRemove[i];

            if (platformsByTile.TryGetValue(tileIndex, out GameObject platform))
            {
                ReleasePlatformObject(platform);
                platformsByTile.Remove(tileIndex);
            }

            platformTiles.Remove(tileIndex);
        }

        tilesToRemove.Clear();
    }

    private bool IsPlatformPastCleanupEdge(int tileIndex, float visibleLeftWorldX)
    {
        if (float.IsNaN(visibleLeftWorldX) || float.IsInfinity(visibleLeftWorldX))
        {
            return true;
        }

        float platformAngleRadians = GetWorldSlopeAngleDegrees(tileIndex) * Mathf.Deg2Rad;
        float halfPlatformWidth = Mathf.Abs(Mathf.Cos(platformAngleRadians)) * platformSize.x * 0.5f
            + Mathf.Abs(Mathf.Sin(platformAngleRadians)) * platformSize.y * 0.5f;
        float platformRightEdge = GetWorldPosition(tileIndex).x + halfPlatformWidth;
        return platformRightEdge < visibleLeftWorldX - OffscreenCleanupPadding;
    }

    private void ClearPlatforms()
    {
        foreach (GameObject platform in platformsByTile.Values)
        {
            ReleasePlatformObject(platform);
        }

        platformsByTile.Clear();
        platformTiles.Clear();
        tilesToRemove.Clear();

        AbsorbUntrackedRootChildren();
    }

    private GameObject GetPlatformObject()
    {
        while (platformPool.Count > 0)
        {
            GameObject pooledPlatform = platformPool.Dequeue();
            pooledPlatforms.Remove(pooledPlatform);

            if (pooledPlatform == null)
            {
                continue;
            }

            pooledPlatform.SetActive(true);
            return pooledPlatform;
        }

        return platformPrefab != null
            ? Instantiate(platformPrefab, platformRoot)
            : new GameObject("Platform");
    }

    private void ReleasePlatformObject(GameObject platform)
    {
        if (platform == null || pooledPlatforms.Contains(platform))
        {
            return;
        }

        if (platformRoot != null && platform.transform.parent != platformRoot)
        {
            platform.transform.SetParent(platformRoot, false);
        }

        platform.SetActive(false);
        platformPool.Enqueue(platform);
        pooledPlatforms.Add(platform);
    }

    private void AbsorbUntrackedRootChildren()
    {
        if (platformRoot == null)
        {
            return;
        }

        for (int i = platformRoot.childCount - 1; i >= 0; i--)
        {
            ReleasePlatformObject(platformRoot.GetChild(i).gameObject);
        }
    }

    private struct ResolvedStagePhase
    {
        public readonly int StartScore;
        public readonly int EndScore;
        public readonly int StartTileIndex;
        public readonly float SignedSlopeAngleDegrees;

        public ResolvedStagePhase(
            int startScore,
            int endScore,
            int startTileIndex,
            float signedSlopeAngleDegrees)
        {
            StartScore = startScore;
            EndScore = endScore;
            StartTileIndex = startTileIndex;
            SignedSlopeAngleDegrees = signedSlopeAngleDegrees;
        }
    }
}
