using UnityEngine;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    private const string StageClearPanelName = "Stage Clear Panel";
    private const string StageClearTitleName = "Stage Clear Title";
    private const string StageClearHintName = "Stage Clear Hint";

    [SerializeField] private Text scoreText;
    [SerializeField] private Text hintText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text gameOverScoreText;
    [SerializeField] private Button restartButton;
    [SerializeField] private GameObject startScreenPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject stageSelectPanel;
    [SerializeField] private Button stageOneButton;
    [SerializeField] private Button stageTwoButton;
    [SerializeField] private GameObject stageClearPanel;
    [SerializeField] private Text stageClearTitleText;
    [SerializeField] private Button jumpTwoButton;
    [SerializeField] private Button jumpThreeButton;
    [SerializeField] private GameManager gameManager;

    public void Configure(
        Text score,
        GameObject gameOverRoot,
        Text gameOverScore,
        Button restart,
        GameManager manager)
    {
        Configure(score, gameOverRoot, gameOverScore, restart, null, null, null, null, null, manager);
    }

    public void Configure(
        Text score,
        GameObject gameOverRoot,
        Text gameOverScore,
        Button restart,
        GameObject startRoot,
        Button start,
        GameManager manager)
    {
        Configure(score, gameOverRoot, gameOverScore, restart, startRoot, start, null, null, null, manager);
    }

    public void Configure(
        Text score,
        GameObject gameOverRoot,
        Text gameOverScore,
        Button restart,
        GameObject startRoot,
        Button start,
        GameObject stageSelectRoot,
        Button stageOne,
        Button stageTwo,
        GameManager manager)
    {
        scoreText = score;
        gameOverPanel = gameOverRoot;
        gameOverScoreText = gameOverScore;
        restartButton = restart;
        startScreenPanel = startRoot;
        startButton = start;
        stageSelectPanel = stageSelectRoot;
        stageOneButton = stageOne;
        stageTwoButton = stageTwo;
        gameManager = manager;

        RemoveJumpInputUi();
        EnsureStartScreenExists();
        EnsureStageSelectScreenExists();
        EnsureStageClearPanelExists();
        BindButtons();
    }

    private void Start()
    {
        RemoveJumpInputUi();
        EnsureStartScreenExists();
        EnsureStageSelectScreenExists();
        EnsureStageClearPanelExists();
        BindButtons();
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
            MakePanelOpaque(gameOverPanel);
            gameOverPanel.SetActive(true);
        }

        if (gameOverScoreText != null)
        {
            gameOverScoreText.text = $"Score: {score}";
        }
    }

    public void HideGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    public void ShowStageClear()
    {
        EnsureStageClearPanelExists();

        if (stageClearPanel != null)
        {
            stageClearPanel.SetActive(true);
        }

        if (stageClearTitleText != null)
        {
            stageClearTitleText.text = "Stage Clear!";
        }
    }

    public void HideStageClear()
    {
        if (stageClearPanel != null)
        {
            stageClearPanel.SetActive(false);
        }
    }

    public void ShowStartScreen()
    {
        EnsureStartScreenExists();

        if (startScreenPanel != null)
        {
            HideStageSelectScreen();
            MakePanelOpaque(startScreenPanel);
            startScreenPanel.SetActive(true);
        }
    }

    public void HideStartScreen()
    {
        if (startScreenPanel != null)
        {
            startScreenPanel.SetActive(false);
        }
    }

    public void ShowStageSelectScreen()
    {
        EnsureStageSelectScreenExists();

        if (stageSelectPanel != null)
        {
            HideStartScreen();
            MakePanelOpaque(stageSelectPanel);
            stageSelectPanel.SetActive(true);
        }
    }

    public void HideStageSelectScreen()
    {
        if (stageSelectPanel != null)
        {
            stageSelectPanel.SetActive(false);
        }
    }

    public void RemoveJumpInputUi()
    {
        RemoveJumpInputObject(hintText != null ? hintText.gameObject : null);
        RemoveJumpInputObject(jumpTwoButton != null ? jumpTwoButton.gameObject : null);
        RemoveJumpInputObject(jumpThreeButton != null ? jumpThreeButton.gameObject : null);

        hintText = null;
        jumpTwoButton = null;
        jumpThreeButton = null;
    }

    private void BindButtons()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestart);
            restartButton.onClick.AddListener(HandleRestart);
        }

        if (startButton != null)
        {
            startButton.onClick.RemoveListener(HandleOpenStageSelect);
            startButton.onClick.AddListener(HandleOpenStageSelect);
        }

        if (stageOneButton != null)
        {
            stageOneButton.onClick.RemoveListener(HandleStartStageOne);
            stageOneButton.onClick.AddListener(HandleStartStageOne);
        }

        if (stageTwoButton != null)
        {
            stageTwoButton.onClick.RemoveListener(HandleStartStageTwo);
            stageTwoButton.onClick.AddListener(HandleStartStageTwo);
        }
    }

    private void EnsureStartScreenExists()
    {
        if (startScreenPanel != null && startButton != null)
        {
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        if (startScreenPanel == null)
        {
            startScreenPanel = FindChild(canvas.transform, StartScreenViewFactory.PanelName);
        }

        if (startButton == null && startScreenPanel != null)
        {
            GameObject startButtonObject = FindChild(startScreenPanel.transform, StartScreenViewFactory.StartButtonName);
            if (startButtonObject != null)
            {
                startButton = startButtonObject.GetComponent<Button>();
            }
        }

        if (startScreenPanel != null && startButton != null)
        {
            return;
        }

        StartScreenUiReferences startScreen = StartScreenViewFactory.Create(canvas.transform);
        startScreenPanel = startScreen.Panel;
        startButton = startScreen.StartButton;
    }

    private void EnsureStageSelectScreenExists()
    {
        if (stageSelectPanel != null && stageOneButton != null && stageTwoButton != null)
        {
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        if (stageSelectPanel == null)
        {
            stageSelectPanel = FindChild(canvas.transform, StageSelectViewFactory.PanelName);
        }

        if (stageOneButton == null && stageSelectPanel != null)
        {
            GameObject stageOneButtonObject = FindChild(stageSelectPanel.transform, StageSelectViewFactory.StageOneButtonName);
            if (stageOneButtonObject != null)
            {
                stageOneButton = stageOneButtonObject.GetComponent<Button>();
            }
        }

        if (stageTwoButton == null && stageSelectPanel != null)
        {
            GameObject stageTwoButtonObject = FindChild(stageSelectPanel.transform, StageSelectViewFactory.StageTwoButtonName);
            if (stageTwoButtonObject != null)
            {
                stageTwoButton = stageTwoButtonObject.GetComponent<Button>();
            }
        }

        if (stageSelectPanel != null && stageOneButton != null && stageTwoButton != null)
        {
            return;
        }

        StageSelectUiReferences stageSelect = StageSelectViewFactory.Create(canvas.transform);
        stageSelectPanel = stageSelect.Panel;
        stageOneButton = stageSelect.StageOneButton;
        stageTwoButton = stageSelect.StageTwoButton;
    }

    private void EnsureStageClearPanelExists()
    {
        if (stageClearPanel != null && stageClearTitleText != null)
        {
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        if (stageClearPanel == null)
        {
            stageClearPanel = FindChild(canvas.transform, StageClearPanelName);
        }

        if (stageClearTitleText == null && stageClearPanel != null)
        {
            GameObject titleObject = FindChild(stageClearPanel.transform, StageClearTitleName);
            if (titleObject != null)
            {
                stageClearTitleText = titleObject.GetComponent<Text>();
            }
        }

        if (stageClearPanel != null && stageClearTitleText != null)
        {
            return;
        }

        CreateStageClearPanel(canvas.transform);
    }

    private void CreateStageClearPanel(Transform parent)
    {
        stageClearPanel = new GameObject(StageClearPanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        stageClearPanel.transform.SetParent(parent, false);
        Stretch(stageClearPanel.GetComponent<RectTransform>());

        Image image = stageClearPanel.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.92f);

        stageClearTitleText = CreateRuntimeText(
            StageClearTitleName,
            stageClearPanel.transform,
            "Stage Clear!",
            84,
            TextAnchor.MiddleCenter,
            Color.white);
        SetAnchoredRect(
            stageClearTitleText.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 48f),
            new Vector2(720f, 120f));

        Text hintText = CreateRuntimeText(
            StageClearHintName,
            stageClearPanel.transform,
            "Press any button to continue",
            34,
            TextAnchor.MiddleCenter,
            new Color(0.9f, 0.94f, 1f, 1f));
        SetAnchoredRect(
            hintText.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -62f),
            new Vector2(720f, 72f));

        stageClearPanel.SetActive(false);
    }

    private static void RemoveJumpInputObject(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        target.SetActive(false);
        if (Application.isPlaying)
        {
            Object.Destroy(target);
        }
    }

    private static void MakePanelOpaque(GameObject panel)
    {
        Image image = panel.GetComponent<Image>();
        if (image == null)
        {
            return;
        }

        Color color = image.color;
        color.a = 1f;
        image.color = color;
    }

    private void HandleRestart()
    {
        if (gameManager != null)
        {
            gameManager.RestartGame();
        }
    }

    private void HandleOpenStageSelect()
    {
        if (gameManager != null)
        {
            gameManager.ShowStageSelectScreen();
        }
    }

    private void HandleStartStageOne()
    {
        if (gameManager != null)
        {
            gameManager.StartStageOne();
        }
    }

    private void HandleStartStageTwo()
    {
        if (gameManager != null)
        {
            gameManager.StartStageTwo();
        }
    }

    private static Text CreateRuntimeText(
        string name,
        Transform parent,
        string value,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = GetDefaultFont();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(12, fontSize - 18);
        text.resizeTextMaxSize = fontSize;

        return text;
    }

    private static Font GetDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    private static void SetAnchoredRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.localScale = Vector3.one;
    }

    private static GameObject FindChild(Transform root, string childName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
            {
                return child.gameObject;
            }
        }

        return null;
    }
}
