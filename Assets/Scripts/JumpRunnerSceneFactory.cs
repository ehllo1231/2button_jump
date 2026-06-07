using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class JumpRunnerSceneReferences
{
    public GameManager GameManager;
    public PlatformManager PlatformManager;
    public PlayerController PlayerController;
    public CameraFollow CameraFollow;
    public UIManager UIManager;
    public Canvas Canvas;
}

public static class JumpRunnerSceneFactory
{
    private static readonly Color BackgroundColor = new Color(0.08f, 0.1f, 0.13f, 1f);
    private static readonly Color PlayerColor = new Color(1f, 0.48f, 0.18f, 1f);
    private static readonly Color RestartButtonColor = new Color(0.74f, 0.26f, 0.22f, 0.95f);

    public static JumpRunnerSceneReferences BuildPlayableScene(
        GameObject playerPrefab,
        GameObject platformPrefab,
        JumpRunnerGameConfig gameConfig)
    {
        if (gameConfig == null)
        {
            gameConfig = ScriptableObject.CreateInstance<JumpRunnerGameConfig>();
        }

        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();

        Transform platformRoot = new GameObject("Platforms").transform;

        GameObject platformManagerObject = new GameObject("PlatformManager");
        PlatformManager platformManager = platformManagerObject.AddComponent<PlatformManager>();
        platformManager.Configure(
            platformPrefab,
            platformRoot,
            gameConfig);

        GameObject player = CreatePlayer(playerPrefab);
        PlayerController playerController = player.GetComponent<PlayerController>();
        playerController.Configure(
            gameManager,
            platformManager,
            gameConfig);
        playerController.ResetPlayer(platformManager.StartTileIndex, platformManager.PlatformY);

        Camera camera = EnsureCamera(player.transform, gameConfig);
        CameraFollow cameraFollow = camera.GetComponent<CameraFollow>();

        Canvas canvas = CreateCanvas();
        EnsureEventSystem();

        GameObject uiManagerObject = new GameObject("UIManager");
        UIManager uiManager = uiManagerObject.AddComponent<UIManager>();
        UiReferences ui = CreateUi(canvas.transform);
        uiManager.Configure(
            ui.ScoreText,
            ui.GameOverPanel,
            ui.GameOverScoreText,
            ui.RestartButton,
            ui.StartScreenPanel,
            ui.StartButton,
            ui.StageSelectPanel,
            ui.StageOneButton,
            ui.StageTwoButton,
            gameManager);

        gameManager.Configure(playerController, platformManager, uiManager, cameraFollow, gameConfig);
        gameManager.PrepareStartScreen();

        return new JumpRunnerSceneReferences
        {
            GameManager = gameManager,
            PlatformManager = platformManager,
            PlayerController = playerController,
            CameraFollow = cameraFollow,
            UIManager = uiManager,
            Canvas = canvas
        };
    }

    private static GameObject CreatePlayer(GameObject playerPrefab)
    {
        GameObject player = playerPrefab != null
            ? Object.Instantiate(playerPrefab)
            : new GameObject("Player");

        player.name = "Player";
        player.transform.position = Vector3.zero;
        EnsureSpriteRenderer(player, PlayerColor, 10);

        if (player.GetComponent<PlayerController>() == null)
        {
            player.AddComponent<PlayerController>();
        }

        return player;
    }

    private static Camera EnsureCamera(Transform target, JumpRunnerGameConfig gameConfig)
    {
        Camera camera = Object.FindFirstObjectByType<Camera>();

        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            camera = cameraObject.AddComponent<Camera>();
        }

        camera.gameObject.name = "Main Camera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = BackgroundColor;
        camera.orthographic = true;

        CameraFollow cameraFollow = camera.GetComponent<CameraFollow>();
        if (cameraFollow == null)
        {
            cameraFollow = camera.gameObject.AddComponent<CameraFollow>();
        }

        cameraFollow.Configure(target, gameConfig.CameraOffset, gameConfig.CameraViewSize, gameConfig.CameraSmoothTime);

        camera.transform.position = target.position + cameraFollow.FollowOffset;
        return camera;
    }

    private static Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystemObject.transform.position = Vector3.zero;
    }

    private static UiReferences CreateUi(Transform canvasTransform)
    {
        Text scoreText = CreateText("Score Text", canvasTransform, "Score: 0", 40, TextAnchor.MiddleCenter, Color.white);
        SetAnchoredRect(scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(420f, 72f));

        GameObject gameOverPanel = CreatePanel(canvasTransform);

        Text gameOverTitle = CreateText("Game Over Title", gameOverPanel.transform, "Game Over", 72, TextAnchor.MiddleCenter, Color.white);
        SetAnchoredRect(gameOverTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(620f, 96f));

        Text gameOverScoreText = CreateText("Game Over Score Text", gameOverPanel.transform, "Score: 0", 42, TextAnchor.MiddleCenter, Color.white);
        SetAnchoredRect(gameOverScoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(520f, 72f));

        Text restartHintText = CreateText("Restart Hint Text", gameOverPanel.transform, "Press R to Restart", 34, TextAnchor.MiddleCenter, new Color(0.9f, 0.94f, 1f, 1f));
        SetAnchoredRect(restartHintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(620f, 64f));

        Button restartButton = CreateButton(gameOverPanel.transform, "Restart Button", "Restart", RestartButtonColor, 34);
        SetAnchoredRect(restartButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -116f), new Vector2(280f, 82f));

        gameOverPanel.SetActive(false);
        StartScreenUiReferences startScreen = StartScreenViewFactory.Create(canvasTransform);
        StageSelectUiReferences stageSelect = StageSelectViewFactory.Create(canvasTransform);

        return new UiReferences
        {
            ScoreText = scoreText,
            GameOverPanel = gameOverPanel,
            GameOverScoreText = gameOverScoreText,
            RestartButton = restartButton,
            StartScreenPanel = startScreen.Panel,
            StartButton = startScreen.StartButton,
            StageSelectPanel = stageSelect.Panel,
            StageOneButton = stageSelect.StageOneButton,
            StageTwoButton = stageSelect.StageTwoButton
        };
    }

    private static GameObject CreatePanel(Transform parent)
    {
        GameObject panel = new GameObject("Game Over Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        Stretch(rectTransform);

        Image image = panel.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 1f);

        return panel;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color color, int fontSize)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        Text text = CreateText("Label", buttonObject.transform, label, fontSize, TextAnchor.MiddleCenter, Color.white);
        text.raycastTarget = false;
        Stretch(text.rectTransform);

        return button;
    }

    private static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment, Color color)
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
        text.resizeTextMinSize = Mathf.Max(12, fontSize - 14);
        text.resizeTextMaxSize = fontSize;

        return text;
    }

    private static void EnsureSpriteRenderer(GameObject target, Color color, int sortingOrder)
    {
        SpriteRenderer spriteRenderer = target.GetComponent<SpriteRenderer>();
        bool createdRenderer = false;

        if (spriteRenderer == null)
        {
            spriteRenderer = target.AddComponent<SpriteRenderer>();
            createdRenderer = true;
        }

        if (spriteRenderer.sprite == null)
        {
            spriteRenderer.sprite = RuntimeSpriteFactory.WhiteSquare;
            createdRenderer = true;
        }

        if (createdRenderer)
        {
            spriteRenderer.color = color;
        }

        spriteRenderer.sortingOrder = sortingOrder;
        SpriteRendererPerformance.ApplyStatic2DSettings(spriteRenderer);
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

    private sealed class UiReferences
    {
        public Text ScoreText;
        public GameObject GameOverPanel;
        public Text GameOverScoreText;
        public Button RestartButton;
        public GameObject StartScreenPanel;
        public Button StartButton;
        public GameObject StageSelectPanel;
        public Button StageOneButton;
        public Button StageTwoButton;
    }
}
