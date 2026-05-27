using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlatformManager : MonoBehaviour
{
    private const int DefaultMinTilesPerGroup = 1;
    private const int DefaultMaxTilesPerGroup = 7;
    private const int FallbackPlanPickAttempts = 32;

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
    [SerializeField] private Color fallbackPlatformColor = new Color(0.18f, 0.74f, 0.48f, 1f);

    private readonly Dictionary<int, GameObject> platformsByTile = new Dictionary<int, GameObject>();
    private readonly HashSet<int> platformTiles = new HashSet<int>();
    private readonly Queue<GameObject> platformPool = new Queue<GameObject>();
    private readonly HashSet<GameObject> pooledPlatforms = new HashSet<GameObject>();
    private readonly List<int> tilesToRemove = new List<int>();

    private System.Random random;
    private int[] validJumpDistances = DefaultJumpDistances;
    private int nextGroupStartTileIndex;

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
        RefreshValidJumpDistances();
    }

    public void ResetPlatforms()
    {
        ClearPlatforms();
        RefreshValidJumpDistances();

        int seed = useRandomSeed ? Environment.TickCount : fixedSeed;
        random = new System.Random(seed);
        nextGroupStartTileIndex = startTileIndex;

        while (CountPlatformsAtOrAhead(startTileIndex) < generatedAheadCount + 1)
        {
            GenerateNextPlatformGroup();
        }
    }

    public bool HasPlatformAt(int tileIndex)
    {
        return platformTiles.Contains(tileIndex);
    }

    public void AdvanceFromTile(int currentTileIndex)
    {
        RemovePlatformsBehind(currentTileIndex - cleanupTilesBehind);

        while (CountPlatformsAtOrAhead(currentTileIndex) < generatedAheadCount + 1)
        {
            GenerateNextPlatformGroup();
        }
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
        if (gameConfig != null
            && gameConfig.TryPickReachablePlan(random, validJumpDistances, out tilesPerGroup, out nextGroupDistance))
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
        platform.transform.localRotation = Quaternion.identity;
        platform.transform.localScale = new Vector3(platformSize.x, platformSize.y, 1f);

        SpriteRenderer spriteRenderer = platform.GetComponent<SpriteRenderer>();
        bool createdRenderer = false;

        if (spriteRenderer == null)
        {
            spriteRenderer = platform.AddComponent<SpriteRenderer>();
            createdRenderer = true;
        }

        if (spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = RuntimeSpriteFactory.WhiteSquare;
            createdRenderer = true;
        }

        if (createdRenderer)
        {
            spriteRenderer.color = fallbackPlatformColor;
        }

        spriteRenderer.sortingOrder = 0;
        SpriteRendererPerformance.ApplyStatic2DSettings(spriteRenderer);

        platformsByTile.Add(tileIndex, platform);
        platformTiles.Add(tileIndex);
    }

    private Vector3 GetWorldPosition(int tileIndex)
    {
        return new Vector3(tileIndex * tileSpacing, platformY, 0f);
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
        tilesToRemove.Clear();

        foreach (int tileIndex in platformTiles)
        {
            if (tileIndex < oldestTileToKeep)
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
}
