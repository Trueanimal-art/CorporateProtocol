using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SystemCheckOverlay : MonoBehaviour
{
    [Header("Links")]
    [SerializeField] private QuizManager quizManager;
    [SerializeField] private RectTransform overlayParent;
    [SerializeField] private TMP_Text styleSourceText;

    [Header("Display")]
    [SerializeField] private int questionsPerCheck = 3;
    [SerializeField] private float nextQuestionTimeout = 2.5f;
    [SerializeField] private Vector2 panelAnchoredPosition = new Vector2(0f, 126f);
    [SerializeField] private Vector2 panelSize = new Vector2(1280f, 340f);

    public int Assertiveness { get; private set; }
    public int Stress { get; private set; }
    public int Adaptability { get; private set; }

    private RectTransform _overlayRoot;
    private TextMeshProUGUI _messageText;
    private TextMeshProUGUI _subtitleText;
    private Button _confirmButton;
    private Button _switchButton;
    private Coroutine _showRoutine;
    private Coroutine _fadeRoutine;
    private bool _quizCompleted;
    private int _answersProcessed;

    private const string PromptText = "Система сомневается в вашем ответе";
    private const string SubtitleText = "Подтвердить позицию?";
    private const string ConfirmText = "Подтвердить";
    private const string SwitchText = "Сменить тактику";

    private void Awake()
    {
        EnsureOverlay();
        HideOverlayImmediate();
        ResetSignals();
    }

    private void OnEnable()
    {
        _quizCompleted = false;

        if (quizManager != null)
        {
            quizManager.AnswerSelected += OnAnswerSelected;
            quizManager.QuizCompleted += OnQuizCompleted;
        }
    }

    private void OnDisable()
    {
        if (quizManager != null)
        {
            quizManager.AnswerSelected -= OnAnswerSelected;
            quizManager.QuizCompleted -= OnQuizCompleted;
        }

        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
            _showRoutine = null;
        }

        if (_fadeRoutine != null)
        {
            StopCoroutine(_fadeRoutine);
            _fadeRoutine = null;
        }

        HideOverlayImmediate();
    }

    private void OnAnswerSelected(int questionIndex, int answerIndex)
    {
        _answersProcessed++;

        if (questionsPerCheck <= 0)
            return;

        if (_answersProcessed % questionsPerCheck != 0)
            return;

        if (_showRoutine != null)
            StopCoroutine(_showRoutine);

        _showRoutine = StartCoroutine(ShowOverlayAfterNextQuestion(questionIndex));
    }

    private void OnQuizCompleted()
    {
        _quizCompleted = true;

        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
            _showRoutine = null;
        }

        HideOverlayImmediate();
    }

    private IEnumerator ShowOverlayAfterNextQuestion(int answeredQuestionIndex)
    {
        float startedAt = Time.unscaledTime;

        while (!_quizCompleted && quizManager != null && quizManager.CurrentQuestionIndex == answeredQuestionIndex)
        {
            if (Time.unscaledTime - startedAt >= nextQuestionTimeout)
            {
                _showRoutine = null;
                yield break;
            }

            yield return null;
        }

        if (_quizCompleted || quizManager == null)
        {
            _showRoutine = null;
            yield break;
        }

        ShowOverlay();
        _showRoutine = null;
    }

    private void ResetSignals()
    {
        Assertiveness = 0;
        Stress = 0;
        Adaptability = 0;
    }

    private void ApplyConfirmChoice()
    {
        Assertiveness += 2;
        Stress += 1;
        HideOverlayImmediate();
    }

    private void ApplySwitchChoice()
    {
        Adaptability += 2;
        Stress += 1;
        HideOverlayImmediate();
    }

    private void ShowOverlay()
    {
        EnsureOverlay();
        if (_overlayRoot == null)
            return;

        _overlayRoot.SetAsLastSibling();
        _messageText.text = PromptText;
        if (_subtitleText != null)
            _subtitleText.text = SubtitleText;

        _overlayRoot.gameObject.SetActive(true);

        CanvasGroup canvasGroup = _overlayRoot.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);

            canvasGroup.alpha = 0f;
            _fadeRoutine = StartCoroutine(FadeOverlayIn(canvasGroup));
        }
    }

    private void HideOverlayImmediate()
    {
        if (_overlayRoot == null)
            return;

        _overlayRoot.gameObject.SetActive(false);
    }

    private IEnumerator FadeOverlayIn(CanvasGroup canvasGroup)
    {
        float elapsed = 0f;
        const float duration = 0.22f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = t * t * (3f - 2f * t);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        _fadeRoutine = null;
    }

    private void EnsureOverlay()
    {
        if (_overlayRoot != null)
            return;

        if (overlayParent == null)
        {
            Debug.LogWarning("SystemCheckOverlay: overlayParent is not assigned.");
            return;
        }

        var rootObject = new GameObject("SystemCheckOverlayRuntime", typeof(RectTransform), typeof(CanvasGroup), typeof(LayoutElement));
        _overlayRoot = rootObject.GetComponent<RectTransform>();
        _overlayRoot.SetParent(overlayParent, false);
        _overlayRoot.anchorMin = Vector2.zero;
        _overlayRoot.anchorMax = Vector2.one;
        _overlayRoot.offsetMin = Vector2.zero;
        _overlayRoot.offsetMax = Vector2.zero;

        var canvasGroup = rootObject.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.ignoreParentGroups = false;

        var layoutElement = rootObject.GetComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        CreateBlocker(_overlayRoot);
        CreatePanel(_overlayRoot);
    }

    private void CreateBlocker(RectTransform parent)
    {
        var blockerObject = new GameObject("InputBlocker", typeof(RectTransform), typeof(Image));
        var blockerRect = blockerObject.GetComponent<RectTransform>();
        blockerRect.SetParent(parent, false);
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;

        var blockerImage = blockerObject.GetComponent<Image>();
        blockerImage.color = new Color(0f, 0f, 0f, 0.42f);
        blockerImage.raycastTarget = true;
    }

    private void CreatePanel(RectTransform parent)
    {
        var panelObject = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        var panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = GetInterventionPosition();
        panelRect.sizeDelta = new Vector2(Mathf.Min(panelSize.x, 800f), Mathf.Min(panelSize.y, 266f));

        var panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.018f, 0.032f, 0.032f, 0.84f);
        panelImage.raycastTarget = true;
        AddOutline(panelObject, new Color(0.58f, 1f, 0.9f, 0.22f), new Vector2(1f, -1f));
        AddShadow(panelObject, new Color(0f, 0f, 0f, 0.3f), new Vector2(0f, -8f));
        AddPanelAccent(panelRect, new Color(1f, 0.72f, 0.28f, 0.36f));

        _messageText = CreateMessage(panelRect);
        _subtitleText = CreateSubtitle(panelRect);
        _confirmButton = CreateButton(panelRect, "ConfirmButton", ConfirmText, new Vector2(-176f, -90f), ApplyConfirmChoice, new Color(0.74f, 0.42f, 0.08f, 0.84f), true);
        _switchButton = CreateButton(panelRect, "SwitchButton", SwitchText, new Vector2(176f, -90f), ApplySwitchChoice, new Color(0.035f, 0.12f, 0.11f, 0.88f), false);
    }

    private Vector2 GetInterventionPosition()
    {
        return panelAnchoredPosition;
    }

    private TextMeshProUGUI CreateMessage(RectTransform parent)
    {
        var textObject = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(parent, false);
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(68f, 154f);
        textRect.offsetMax = new Vector2(-68f, -52f);

        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 31f;
        text.text = string.Empty;

        ApplyTextStyle(text, new Color(1f, 0.96f, 0.86f, 1f), 31f);
        return text;
    }

    private TextMeshProUGUI CreateSubtitle(RectTransform parent)
    {
        var textObject = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(parent, false);
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(82f, 112f);
        textRect.offsetMax = new Vector2(-82f, -108f);

        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 23f;
        text.text = SubtitleText;

        ApplyTextStyle(text, new Color(0.86f, 1f, 0.96f, 0.92f), 23f);
        return text;
    }

    private Button CreateButton(RectTransform parent, string objectName, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick, Color backgroundColor, bool primary)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(parent, false);
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = anchoredPosition;
        buttonRect.sizeDelta = new Vector2(278f, 54f);

        var image = buttonObject.GetComponent<Image>();
        image.color = backgroundColor;
        image.raycastTarget = true;
        Color accent = primary ? new Color(1f, 0.74f, 0.22f, 0.56f) : new Color(0.58f, 1f, 0.9f, 0.5f);
        AddOutline(buttonObject, accent, new Vector2(1f, -1f));
        AddButtonAccent(buttonRect, accent);

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);

        var colors = button.colors;
        colors.normalColor = backgroundColor;
        colors.highlightedColor = Color.Lerp(backgroundColor, new Color(1f, 0.88f, 0.48f, 1f), primary ? 0.22f : 0.16f);
        colors.pressedColor = Color.Lerp(backgroundColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, 0.5f);
        button.colors = colors;

        CreateButtonLabel(buttonRect, label, primary);
        return button;
    }

    private void CreateButtonLabel(RectTransform parent, string label, bool primary)
    {
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(parent, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(18f, 10f);
        labelRect.offsetMax = new Vector2(-18f, -10f);

        var text = labelObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 22f;

        ApplyTextStyle(text, primary ? new Color(1f, 0.96f, 0.86f, 1f) : new Color(0.86f, 1f, 0.96f, 0.98f), 22f);
        text.fontStyle |= FontStyles.Bold;
    }

    private static void AddPanelAccent(RectTransform parent, Color color)
    {
        CreateLine(parent, "TopSignalLine", new Vector2(0.16f, 1f), new Vector2(0.84f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(0f, 1f), color);
        CreateLine(parent, "BottomSignalLine", new Vector2(0.26f, 0f), new Vector2(0.74f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(color.r, color.g, color.b, color.a * 0.42f));
        CreateLine(parent, "LeftSignalLine", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(2f, 112f), new Color(0.58f, 1f, 0.9f, color.a * 0.82f));
    }

    private static void AddButtonAccent(RectTransform parent, Color color)
    {
        CreateLine(parent, "ButtonSignalLine", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(0f, 2f), color);
    }

    private static void CreateLine(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
    {
        var lineObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        var lineRect = lineObject.GetComponent<RectTransform>();
        lineRect.SetParent(parent, false);
        lineRect.anchorMin = anchorMin;
        lineRect.anchorMax = anchorMax;
        lineRect.pivot = pivot;
        lineRect.anchoredPosition = anchoredPosition;
        lineRect.sizeDelta = sizeDelta;

        var image = lineObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static void AddOutline(GameObject target, Color color, Vector2 distance)
    {
        var outline = target.GetComponent<Outline>();
        if (outline == null)
            outline = target.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static void AddShadow(GameObject target, Color color, Vector2 distance)
    {
        var shadow = target.GetComponent<Shadow>();
        if (shadow == null)
            shadow = target.AddComponent<Shadow>();

        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    private void ApplyTextStyle(TextMeshProUGUI target, Color fallbackColor, float fallbackFontSize)
    {
        if (target == null)
            return;

        target.fontSize = fallbackFontSize;
        target.color = fallbackColor;

        if (styleSourceText == null)
            return;

        target.font = styleSourceText.font;
        target.fontSharedMaterial = styleSourceText.fontSharedMaterial;
        target.fontStyle = styleSourceText.fontStyle;
        target.characterSpacing = styleSourceText.characterSpacing;
        target.wordSpacing = styleSourceText.wordSpacing;
        target.lineSpacing = styleSourceText.lineSpacing;
    }
}
