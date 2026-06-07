using UnityEngine;
using UnityEngine.UI;

public sealed class StageSelectUiReferences
{
    public GameObject Panel;
    public Button StageOneButton;
    public Button StageTwoButton;
}

public static class StageSelectViewFactory
{
    public const string PanelName = "Stage Select Panel";
    public const string StageOneButtonName = "Stage 1 Button";
    public const string StageTwoButtonName = "Stage 2 Button";
    public const string TitleTextName = "Stage Select Title";

    private static readonly Color PanelColor = new Color(0f, 0f, 0f, 1f);
    private static readonly Color StageOneButtonColor = new Color(0.18f, 0.62f, 0.52f, 0.95f);
    private static readonly Color StageTwoButtonColor = new Color(0.24f, 0.58f, 0.95f, 0.95f);

    public static StageSelectUiReferences Create(Transform parent)
    {
        GameObject panel = CreatePanel(parent);

        Text titleText = CreateText(TitleTextName, panel.transform, "Select Stage", 72, TextAnchor.MiddleCenter, Color.white);
        SetAnchoredRect(
            titleText.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 138f),
            new Vector2(740f, 104f));

        Button stageOneButton = CreateButton(panel.transform, StageOneButtonName, "Stage 1", StageOneButtonColor, 36);
        SetAnchoredRect(
            stageOneButton.GetComponent<RectTransform>(),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(-190f, -32f),
            new Vector2(300f, 88f));

        Button stageTwoButton = CreateButton(panel.transform, StageTwoButtonName, "Stage 2", StageTwoButtonColor, 36);
        SetAnchoredRect(
            stageTwoButton.GetComponent<RectTransform>(),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(190f, -32f),
            new Vector2(300f, 88f));

        panel.SetActive(false);

        return new StageSelectUiReferences
        {
            Panel = panel,
            StageOneButton = stageOneButton,
            StageTwoButton = stageTwoButton
        };
    }

    private static GameObject CreatePanel(Transform parent)
    {
        GameObject panel = new GameObject(PanelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        Stretch(panel.GetComponent<RectTransform>());

        Image image = panel.GetComponent<Image>();
        image.color = PanelColor;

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
}
