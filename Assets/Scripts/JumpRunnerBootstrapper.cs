using UnityEngine;

public sealed class JumpRunnerBootstrapper : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject platformPrefab;
    [SerializeField] private JumpRunnerGameConfig gameConfig;
    [SerializeField] private bool buildOnAwake = true;

    private void Awake()
    {
        if (!buildOnAwake || Object.FindFirstObjectByType<GameManager>() != null)
        {
            return;
        }

        JumpRunnerSceneFactory.BuildPlayableScene(playerPrefab, platformPrefab, gameConfig);
    }
}
