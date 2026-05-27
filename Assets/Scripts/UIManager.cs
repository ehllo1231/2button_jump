using UnityEngine;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    [SerializeField] private Text scoreText;
    [SerializeField] private Text hintText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text gameOverScoreText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button jumpTwoButton;
    [SerializeField] private Button jumpThreeButton;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GameManager gameManager;

    public void Configure(
        Text score,
        Text hint,
        GameObject gameOverRoot,
        Text gameOverScore,
        Button restart,
        Button jumpTwo,
        Button jumpThree,
        PlayerController player,
        GameManager manager)
    {
        scoreText = score;
        hintText = hint;
        gameOverPanel = gameOverRoot;
        gameOverScoreText = gameOverScore;
        restartButton = restart;
        jumpTwoButton = jumpTwo;
        jumpThreeButton = jumpThree;
        playerController = player;
        gameManager = manager;

        BindButtons();
        UpdateJumpHintText();
    }

    private void Start()
    {
        BindButtons();
        UpdateJumpHintText();
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score}";
        }
    }

    public void ShowGameOver(int score)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (gameOverScoreText != null)
        {
            gameOverScoreText.text = $"Score: {score}";
        }

        SetJumpButtonsInteractable(false);
    }

    public void HideGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        SetJumpButtonsInteractable(true);
    }

    public void RefreshJumpHintText()
    {
        UpdateJumpHintText();
    }

    private void BindButtons()
    {
        if (jumpTwoButton != null)
        {
            jumpTwoButton.onClick.RemoveListener(HandleJumpTwo);
            jumpTwoButton.onClick.AddListener(HandleJumpTwo);
        }

        if (jumpThreeButton != null)
        {
            jumpThreeButton.onClick.RemoveListener(HandleJumpThree);
            jumpThreeButton.onClick.AddListener(HandleJumpThree);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestart);
            restartButton.onClick.AddListener(HandleRestart);
        }
    }

    private void SetJumpButtonsInteractable(bool interactable)
    {
        if (jumpTwoButton != null)
        {
            jumpTwoButton.interactable = interactable;
        }

        if (jumpThreeButton != null)
        {
            jumpThreeButton.interactable = interactable;
        }
    }

    private void UpdateJumpHintText()
    {
        if (playerController == null || hintText == null)
        {
            return;
        }

        hintText.text = playerController.GetJumpHintText();
    }

    private void HandleJumpTwo()
    {
        if (playerController != null)
        {
            playerController.RequestTwoTileJump();
        }
    }

    private void HandleJumpThree()
    {
        if (playerController != null)
        {
            playerController.RequestThreeTileJump();
        }
    }

    private void HandleRestart()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }
}
