using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class StartScreenTests
{
    private JumpRunnerGameConfig gameConfig;

    [SetUp]
    public void SetUp()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        gameConfig = ScriptableObject.CreateInstance<JumpRunnerGameConfig>();
    }

    [TearDown]
    public void TearDown()
    {
        if (gameConfig != null)
        {
            Object.DestroyImmediate(gameConfig);
            gameConfig = null;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [Test]
    public void BuildPlayableScene_ShowsStartScreenBeforeGameplay()
    {
        JumpRunnerSceneReferences scene = JumpRunnerSceneFactory.BuildPlayableScene(null, null, gameConfig);

        Assert.That(scene.GameManager.State, Is.EqualTo(GameState.Ready));
        Assert.That(scene.GameManager.CanAcceptJump, Is.False);

        GameObject startScreen = FindChild(scene.Canvas.transform, "Start Screen Panel");
        Assert.That(startScreen, Is.Not.Null);
        Assert.That(startScreen.activeSelf, Is.True);
        AssertPanelIsOpaque(startScreen);

        AssertTextExists(scene.Canvas.transform, "Jumpbound");

        Button startButton = FindComponent<Button>(scene.Canvas.transform, "Start Button");
        Assert.That(startButton, Is.Not.Null);
        Assert.That(startButton.GetComponentInChildren<Text>(true).text, Is.EqualTo("Start"));
    }

    [Test]
    public void StartButtonClick_BeginsRunAndHidesStartScreen()
    {
        JumpRunnerSceneReferences scene = JumpRunnerSceneFactory.BuildPlayableScene(null, null, gameConfig);

        GameObject startScreen = FindChild(scene.Canvas.transform, "Start Screen Panel");
        Button startButton = FindComponent<Button>(scene.Canvas.transform, "Start Button");

        startButton.onClick.Invoke();

        Assert.That(scene.GameManager.State, Is.EqualTo(GameState.Playing));
        Assert.That(scene.GameManager.Score, Is.EqualTo(0));
        Assert.That(scene.GameManager.CanAcceptJump, Is.True);
        Assert.That(startScreen.activeSelf, Is.False);
    }

    [Test]
    public void GameOverScreen_CoversGameplayWithOpaquePanel()
    {
        JumpRunnerSceneReferences scene = JumpRunnerSceneFactory.BuildPlayableScene(null, null, gameConfig);

        scene.GameManager.StartGame();
        GameObject gameOverPanel = FindChild(scene.Canvas.transform, "Game Over Panel");
        Assert.That(gameOverPanel, Is.Not.Null);

        Image panelImage = gameOverPanel.GetComponent<Image>();
        Assert.That(panelImage, Is.Not.Null);

        Color translucentColor = panelImage.color;
        translucentColor.a = 0.25f;
        panelImage.color = translucentColor;

        scene.GameManager.TriggerGameOver();

        Assert.That(gameOverPanel.activeSelf, Is.True);
        AssertPanelIsOpaque(gameOverPanel);
    }

    private static void AssertTextExists(Transform root, string expectedText)
    {
        foreach (Text text in root.GetComponentsInChildren<Text>(true))
        {
            if (text.text == expectedText)
            {
                return;
            }
        }

        Assert.Fail($"Expected UI text '{expectedText}' was not found.");
    }

    private static void AssertPanelIsOpaque(GameObject panel)
    {
        Image image = panel.GetComponent<Image>();
        Assert.That(image, Is.Not.Null);
        Assert.That(image.color.a, Is.EqualTo(1f).Within(0.0001f));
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

    private static T FindComponent<T>(Transform root, string childName)
        where T : Component
    {
        GameObject child = FindChild(root, childName);
        return child != null ? child.GetComponent<T>() : null;
    }
}
