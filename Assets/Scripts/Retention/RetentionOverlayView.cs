using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RetentionOverlayView : MonoBehaviour
{
    [Header("Optional roots")]
    [SerializeField] private GameObject menuStack;
    [SerializeField] private GameObject clearanceWidget;
    [SerializeField] private CanvasGroup alertGroup;
    [SerializeField] private RectTransform alertRect;
    [SerializeField] private Image scanlineImage;

    private RetentionSceneMode _currentMode = RetentionSceneMode.Hidden;
    private RetentionSessionState _lastState;
    private RectTransform _menuStackRect;
    private CanvasGroup _menuStackGroup;
    private RectTransform _clearanceRect;
    private CanvasGroup _clearanceGroup;
    private Image _clearanceImage;
    private Image _alertImage;

    private TMP_Text _protocolTitleText;
    private TMP_Text _protocolValueText;
    private TMP_Text _systemTitleText;
    private TMP_Text _systemMessageText;
    private TMP_Text _memoryTitleText;
    private TMP_Text _memoryText;
    private TMP_Text _streakTitleText;
    private TMP_Text _streakText;
    private TMP_Text _clearanceTitleText;
    private TMP_Text _clearanceText;
    private TMP_Text _suspicionText;
    private TMP_Text _observationText;
    private TMP_Text _alertText;
    private TMP_Text _alertCaptionText;
    private Coroutine _alertRoutine;
    private Coroutine _messagePulseRoutine;
    private Coroutine _ambientRoutine;
    private Coroutine _glitchRoutine;
    private Coroutine _gameplayStatusRoutine;
    private string _lastSystemMessage;
    private Vector2 _menuStackBasePosition;

    private void Awake()
    {
        CacheRefs();
        HideAlertImmediate();
    }

    public bool IsShowingResult
    {
        get { return _currentMode == RetentionSceneMode.Result; }
    }

    public void SetMode(RetentionSceneMode mode)
    {
        CacheRefs();
        _currentMode = mode;

        if (menuStack != null)
            menuStack.SetActive(mode == RetentionSceneMode.MainMenu);

        if (clearanceWidget != null)
            clearanceWidget.SetActive(mode == RetentionSceneMode.Quiz);

        ApplyModeLayout();
        ApplySecurityText();
        UpdateAmbientRoutine();
        AutoHideEmptyMenuWidgets();
    }

    public void SetSessionState(RetentionSessionState state)
    {
        CacheRefs();
        _lastState = state;

        if (_protocolTitleText != null)
            _protocolTitleText.text = "ПРОТОКОЛ";

        if (_protocolValueText != null)
            _protocolValueText.text = BuildDailyProtocolLine(state);

        if (_systemTitleText != null)
            _systemTitleText.text = "СИГНАЛ";

        if (_memoryTitleText != null)
            _memoryTitleText.gameObject.SetActive(false);

        if (_memoryText != null)
            _memoryText.gameObject.SetActive(false);

        if (_streakTitleText != null)
            _streakTitleText.text = "СЕРИЯ";

        if (_streakText != null)
            _streakText.text = BuildStreakLine(state.streakDays);

        ApplySecurityText();
        AutoHideEmptyMenuWidgets();
    }

    public void SetSystemMessage(string message, bool rare)
    {
        CacheRefs();

        if (_systemMessageText == null || string.IsNullOrEmpty(message))
            return;

        if (message == _lastSystemMessage)
            return;

        _lastSystemMessage = message;
        _systemMessageText.text = CompactLine(SimplifyMenuMessage(message), 42);
        _systemMessageText.color = rare ? new Color(0.84f, 1f, 0.96f, 0.98f) : new Color(0.8f, 0.91f, 0.9f, 0.92f);

        if (_messagePulseRoutine != null)
            StopCoroutine(_messagePulseRoutine);

        _messagePulseRoutine = StartCoroutine(PulseText(_systemMessageText, rare));
        TriggerSystemReaction(rare);
        AutoHideEmptyMenuWidgets();
    }

    public void SetGameplayStatus(string message, bool rare)
    {
        CacheRefs();

        if (_currentMode != RetentionSceneMode.Quiz || clearanceWidget == null || _clearanceText == null || string.IsNullOrEmpty(message))
            return;

        clearanceWidget.SetActive(true);
        ApplySecurityLayout();

        _clearanceText.text = CompactLine(message, 36);
        _clearanceText.fontSize = rare ? 17.5f : 16f;
        _clearanceText.alignment = TextAlignmentOptions.Center;
        _clearanceText.enableWordWrapping = false;
        _clearanceText.overflowMode = TextOverflowModes.Ellipsis;
        _clearanceText.color = rare ? new Color(0.9f, 1f, 0.95f, 0.84f) : new Color(0.86f, 0.97f, 0.94f, 0.76f);
        SetTextRect(_clearanceText, new Vector2(14f, 4f), new Vector2(-14f, -4f));

        SetTextActive(_clearanceTitleText, false);
        SetTextActive(_suspicionText, false);
        SetTextActive(_observationText, false);

        if (_gameplayStatusRoutine != null)
            StopCoroutine(_gameplayStatusRoutine);

        _gameplayStatusRoutine = StartCoroutine(GameplayStatusFadeRoutine(rare));
    }

    public void ShowAlert(string message, RetentionAlertType type)
    {
        CacheRefs();

        if (alertGroup == null || _alertText == null || string.IsNullOrEmpty(message))
            return;

        if (!ShouldShowAlertInCurrentLayout())
        {
            HideAlertImmediate();
            return;
        }

        if (_alertRoutine != null)
            StopCoroutine(_alertRoutine);

        _alertRoutine = StartCoroutine(ShowAlertRoutine(message, type));
    }

    public void ShowHiddenProfile(HiddenPersonalityResult result)
    {
        if (!result.unlocked)
            return;

        string message = _currentMode == RetentionSceneMode.Result
            ? "Скрытый протокол добавлен в архив"
            : "Обнаружен нестандартный профиль";

        ShowAlert(message, RetentionAlertType.HiddenProfile);
    }

    private IEnumerator ShowAlertRoutine(string message, RetentionAlertType type)
    {
        ApplyAlertLayout(type);

        Color accent = GetAccentColor(type);
        if (_alertCaptionText != null)
        {
            _alertCaptionText.text = GetCaption(type);
            _alertCaptionText.color = accent;
        }

        _alertText.text = CompactAlertMessage(message, type);
        _alertText.color = _currentMode == RetentionSceneMode.Result
            ? new Color(0.82f, 0.95f, 0.9f, 0.58f)
            : new Color(0.95f, 0.98f, 0.97f, 0.96f);

        if (scanlineImage != null)
            scanlineImage.color = new Color(accent.r, accent.g, accent.b, _currentMode == RetentionSceneMode.MainMenu ? 0.01f : 0.003f);

        alertGroup.gameObject.SetActive(true);
        alertGroup.alpha = 0f;

        Vector2 basePosition = alertRect != null ? alertRect.anchoredPosition : Vector2.zero;
        Vector2 slideFrom = basePosition + GetToastSlideOffset();
        if (alertRect != null)
            alertRect.anchoredPosition = slideFrom;

        float elapsed = 0f;
        const float inTime = 0.42f;
        while (elapsed < inTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Smooth01(elapsed / inTime);
            alertGroup.alpha = t;
            if (alertRect != null)
                alertRect.anchoredPosition = Vector2.Lerp(slideFrom, basePosition, t);
            yield return null;
        }

        alertGroup.alpha = 1f;
        if (alertRect != null)
            alertRect.anchoredPosition = basePosition;

        float hold = _currentMode == RetentionSceneMode.MainMenu ? 2.05f : (_currentMode == RetentionSceneMode.Result ? 3.25f : 1.65f);
        yield return new WaitForSecondsRealtime(hold);

        elapsed = 0f;
        const float outTime = 0.5f;
        while (elapsed < outTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Smooth01(elapsed / outTime);
            alertGroup.alpha = 1f - t;
            if (alertRect != null)
                alertRect.anchoredPosition = Vector2.Lerp(basePosition, basePosition + GetToastSlideOffset(), t);
            yield return null;
        }

        if (alertRect != null)
            alertRect.anchoredPosition = basePosition;

        HideAlertImmediate();
        _alertRoutine = null;
    }

    private IEnumerator PulseText(TMP_Text text, bool rare)
    {
        if (text == null)
            yield break;

        Color target = text.color;
        Color pulse = rare ? new Color(0.48f, 1f, 0.88f, 1f) : new Color(0.9f, 1f, 0.96f, 0.96f);
        float duration = rare ? 0.48f : 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
            text.color = Color.Lerp(target, pulse, t * 0.38f);
            yield return null;
        }

        text.color = target;
        _messagePulseRoutine = null;
    }

    private void HideAlertImmediate()
    {
        if (alertGroup == null)
            return;

        alertGroup.alpha = 0f;
        alertGroup.blocksRaycasts = false;
        alertGroup.interactable = false;
        alertGroup.gameObject.SetActive(false);
    }

    private void CacheRefs()
    {
        if (menuStack == null)
            menuStack = FindChildGameObject("MenuStack");

        if (_menuStackRect == null && menuStack != null)
            _menuStackRect = menuStack.GetComponent<RectTransform>();

        if (_menuStackGroup == null && menuStack != null)
            _menuStackGroup = menuStack.GetComponent<CanvasGroup>();

        if (_menuStackGroup == null && menuStack != null)
            _menuStackGroup = menuStack.AddComponent<CanvasGroup>();

        if (clearanceWidget == null)
            clearanceWidget = FindChildGameObject("SecurityClearanceWidget");

        if (_clearanceRect == null && clearanceWidget != null)
            _clearanceRect = clearanceWidget.GetComponent<RectTransform>();

        if (_clearanceGroup == null && clearanceWidget != null)
            _clearanceGroup = clearanceWidget.GetComponent<CanvasGroup>();

        if (_clearanceGroup == null && clearanceWidget != null)
            _clearanceGroup = clearanceWidget.AddComponent<CanvasGroup>();

        if (_clearanceImage == null && clearanceWidget != null)
            _clearanceImage = clearanceWidget.GetComponent<Image>();

        if (alertGroup == null)
        {
            GameObject alert = FindChildGameObject("RareAlertWidget");
            if (alert != null)
                alertGroup = alert.GetComponent<CanvasGroup>();
        }

        if (alertRect == null && alertGroup != null)
            alertRect = alertGroup.GetComponent<RectTransform>();

        if (_alertImage == null && alertGroup != null)
            _alertImage = alertGroup.GetComponent<Image>();

        if (scanlineImage == null)
        {
            GameObject scanline = FindChildGameObject("ScanlineVeil");
            if (scanline != null)
                scanlineImage = scanline.GetComponent<Image>();
        }

        _protocolTitleText = FindTextIfNeeded(_protocolTitleText, "DailyProtocolTitle");
        _protocolValueText = FindTextIfNeeded(_protocolValueText, "DailyProtocolValue");
        _systemTitleText = FindTextIfNeeded(_systemTitleText, "RotatingMessageTitle");
        _systemMessageText = FindTextIfNeeded(_systemMessageText, "RotatingMessageValue");
        _memoryTitleText = FindTextIfNeeded(_memoryTitleText, "MemoryTitle");
        _memoryText = FindTextIfNeeded(_memoryText, "MemoryValue");
        _streakTitleText = FindTextIfNeeded(_streakTitleText, "LoginStreakTitle");
        _streakText = FindTextIfNeeded(_streakText, "LoginStreakValue");
        _clearanceTitleText = FindTextIfNeeded(_clearanceTitleText, "ClearanceTitle");
        _clearanceText = FindTextIfNeeded(_clearanceText, "ClearanceValue");
        if (_clearanceText == null && clearanceWidget != null)
        {
            RectTransform clearanceParent = clearanceWidget.GetComponent<RectTransform>();
            if (clearanceParent != null)
                _clearanceText = CreateRuntimeText(clearanceParent, "ClearanceValue", false);
        }

        _suspicionText = FindTextIfNeeded(_suspicionText, "SuspicionValue");
        _observationText = FindTextIfNeeded(_observationText, "ObservationValue");
        _alertText = FindTextIfNeeded(_alertText, "RareAlertValue");
        _alertCaptionText = FindTextIfNeeded(_alertCaptionText, "RareAlertCaption");

        EnsureMenuTextRefs();
    }

    private void ApplyModeLayout()
    {
        ApplyMenuLayout();
        ApplySecurityLayout();
        ApplyAlertLayout(RetentionAlertType.Normal);
    }

    private void ApplyMenuLayout()
    {
        if (_menuStackRect == null || menuStack == null)
            return;

        GameObject memory = FindChildGameObject("MemoryWidget");
        if (memory != null)
            memory.SetActive(false);

        _menuStackRect.anchorMin = new Vector2(0f, 1f);
        _menuStackRect.anchorMax = new Vector2(0f, 1f);
        _menuStackRect.pivot = new Vector2(0f, 1f);
        _menuStackRect.anchoredPosition = new Vector2(44f, -74f);
        _menuStackBasePosition = _menuStackRect.anchoredPosition;
        _menuStackRect.sizeDelta = new Vector2(455f, 236f);

        VerticalLayoutGroup vertical = menuStack.GetComponent<VerticalLayoutGroup>();
        if (vertical != null)
        {
            vertical.spacing = 10f;
            vertical.padding = new RectOffset(0, 0, 0, 0);
            vertical.childControlWidth = true;
            vertical.childControlHeight = false;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
        }

        LayoutElement[] elements = menuStack.GetComponentsInChildren<LayoutElement>(true);
        for (int i = 0; i < elements.Length; i++)
        {
            if (elements[i].gameObject == menuStack)
                continue;

            elements[i].preferredHeight = 66f;
            elements[i].minHeight = 62f;
        }

        Image[] images = menuStack.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject.name == "AccentBar")
            {
                images[i].color = new Color(0.58f, 1f, 0.86f, 0.2f);
                RectTransform accentRect = images[i].GetComponent<RectTransform>();
                if (accentRect != null)
                    accentRect.sizeDelta = new Vector2(2f, 0f);
            }
            else
            {
                images[i].color = new Color(0.012f, 0.024f, 0.03f, 0.2f);
                EnsureOutline(images[i], new Color(0.56f, 1f, 0.86f, 0.055f), new Vector2(1f, -1f));
            }
        }

        EnsureMenuWidgetDecoration();
        ApplyPanelTextStyle(_protocolTitleText, _protocolValueText);
        ApplyPanelTextStyle(_systemTitleText, _systemMessageText);
        ApplyPanelTextStyle(_streakTitleText, _streakText);
        AutoHideEmptyMenuWidgets();
    }

    private void ApplySecurityLayout()
    {
        if (_clearanceRect == null)
            return;

        if (_currentMode == RetentionSceneMode.Quiz)
        {
            _clearanceRect.anchorMin = new Vector2(1f, 1f);
            _clearanceRect.anchorMax = new Vector2(1f, 1f);
            _clearanceRect.pivot = new Vector2(1f, 1f);
            _clearanceRect.anchoredPosition = new Vector2(-34f, -18f);
            _clearanceRect.sizeDelta = new Vector2(340f, 30f);
            SetClearanceAlpha(0.5f, new Color(0.012f, 0.024f, 0.03f, 0.25f));
            SetTextActive(_clearanceTitleText, false);
            SetTextActive(_suspicionText, false);
            SetTextActive(_observationText, false);
            return;
        }

        if (clearanceWidget != null)
            clearanceWidget.SetActive(false);
    }

    private void ApplySecurityText()
    {
        if (_clearanceText == null)
            return;

        if (_currentMode == RetentionSceneMode.Quiz)
        {
            _clearanceText.text = "Наблюдение активно";
            _clearanceText.fontSize = 16.5f;
            _clearanceText.alignment = TextAlignmentOptions.Center;
            _clearanceText.enableWordWrapping = false;
            _clearanceText.overflowMode = TextOverflowModes.Ellipsis;
            _clearanceText.color = new Color(0.86f, 0.97f, 0.94f, 0.78f);
            SetTextRect(_clearanceText, new Vector2(14f, 4f), new Vector2(-14f, -4f));
        }
    }

    private void ApplyAlertLayout(RetentionAlertType type)
    {
        if (alertRect == null)
            return;

        if (_currentMode == RetentionSceneMode.Result)
        {
            alertRect.anchorMin = new Vector2(0.5f, 0.39f);
            alertRect.anchorMax = new Vector2(0.5f, 0.39f);
            alertRect.pivot = new Vector2(0.5f, 0.5f);
            alertRect.anchoredPosition = Vector2.zero;
            alertRect.sizeDelta = new Vector2(500f, 22f);
        }
        else if (_currentMode == RetentionSceneMode.Quiz)
        {
            alertRect.anchorMin = new Vector2(0.5f, 0f);
            alertRect.anchorMax = new Vector2(0.5f, 0f);
            alertRect.pivot = new Vector2(0.5f, 0f);
            alertRect.anchoredPosition = new Vector2(0f, 22f);
            alertRect.sizeDelta = new Vector2(440f, 46f);
        }
        else
        {
            alertRect.anchorMin = new Vector2(1f, 1f);
            alertRect.anchorMax = new Vector2(1f, 1f);
            alertRect.pivot = new Vector2(1f, 1f);
            alertRect.anchoredPosition = new Vector2(-40f, -70f);
            alertRect.sizeDelta = new Vector2(420f, 46f);
        }

        if (alertGroup != null)
        {
            alertGroup.blocksRaycasts = false;
            alertGroup.interactable = false;
        }

        if (_alertImage != null)
        {
            float alpha = _currentMode == RetentionSceneMode.Result ? 0f : 0.2f;
            _alertImage.color = new Color(0.014f, 0.026f, 0.032f, alpha);
            EnsureOutline(_alertImage, new Color(0.64f, 1f, 0.9f, _currentMode == RetentionSceneMode.Result ? 0f : 0.08f), new Vector2(1f, -1f));
        }

        EnsureAlertDecoration(type);

        if (_alertCaptionText != null)
        {
            bool showCaption = _currentMode != RetentionSceneMode.Result;
            _alertCaptionText.gameObject.SetActive(showCaption);
            if (showCaption)
            {
                _alertCaptionText.fontSize = 10.5f;
                _alertCaptionText.alignment = TextAlignmentOptions.Center;
                _alertCaptionText.enableWordWrapping = false;
                _alertCaptionText.overflowMode = TextOverflowModes.Ellipsis;
                SetTextRect(_alertCaptionText, new Vector2(16f, alertRect.sizeDelta.y - 20f), new Vector2(-16f, -6f));
            }
        }

        if (_alertText != null)
        {
            bool resultLine = _currentMode == RetentionSceneMode.Result;
            _alertText.fontSize = resultLine ? 13.5f : 17.5f;
            _alertText.alignment = TextAlignmentOptions.Center;
            _alertText.enableWordWrapping = false;
            _alertText.overflowMode = TextOverflowModes.Ellipsis;
            SetTextRect(_alertText, resultLine ? new Vector2(26f, 0f) : new Vector2(18f, 8f), resultLine ? new Vector2(-26f, 0f) : new Vector2(-18f, -21f));
        }
    }

    private bool ShouldShowAlertInCurrentLayout()
    {
        if (_currentMode != RetentionSceneMode.Result)
            return true;

        return Screen.height >= 820 && Screen.width >= 900;
    }

    private Vector2 GetToastSlideOffset()
    {
        if (_currentMode == RetentionSceneMode.MainMenu)
            return new Vector2(18f, 0f);

        if (_currentMode == RetentionSceneMode.Result)
            return Vector2.zero;

        return new Vector2(0f, -12f);
    }

    private void SetClearanceAlpha(float alpha, Color background)
    {
        if (_clearanceGroup != null)
        {
            _clearanceGroup.alpha = alpha;
            _clearanceGroup.blocksRaycasts = false;
            _clearanceGroup.interactable = false;
        }

        if (_clearanceImage != null)
        {
            _clearanceImage.color = background;
            EnsureOutline(_clearanceImage, new Color(0.7f, 1f, 0.9f, 0.18f), new Vector2(1f, -1f));
        }
    }

    private IEnumerator AmbientRoutine()
    {
        float nextGlitchAt = Time.unscaledTime + Random.Range(7f, 13f);

        while (_currentMode == RetentionSceneMode.MainMenu || _currentMode == RetentionSceneMode.Quiz)
        {
            float time = Time.unscaledTime;

            if (_currentMode == RetentionSceneMode.MainMenu)
            {
                if (_menuStackGroup != null)
                    _menuStackGroup.alpha = 0.76f + Mathf.Sin(time * 0.68f) * 0.032f;

                if (_menuStackRect != null && _glitchRoutine == null)
                    _menuStackRect.anchoredPosition = _menuStackBasePosition + new Vector2(0f, Mathf.Sin(time * 0.5f) * 0.85f);

                if (scanlineImage != null)
                {
                    Color color = scanlineImage.color;
                    color.a = 0.01f + Mathf.Sin(time * 0.42f) * 0.003f;
                    scanlineImage.color = color;
                }

                if (time >= nextGlitchAt)
                {
                    bool rareGlitch = Random.value < 0.28f;
                    TriggerSystemReaction(rareGlitch);
                    nextGlitchAt = time + Random.Range(8f, 16f);
                }
            }
            else if (_currentMode == RetentionSceneMode.Quiz && _clearanceGroup != null && clearanceWidget != null && clearanceWidget.activeSelf)
            {
                _clearanceGroup.alpha = 0.46f + Mathf.Sin(time * 0.72f) * 0.035f;
            }

            yield return null;
        }

        _ambientRoutine = null;
    }

    private IEnumerator GameplayStatusFadeRoutine(bool rare)
    {
        if (_clearanceGroup == null)
            yield break;

        float target = rare ? 0.6f : 0.5f;
        float elapsed = 0f;
        const float inTime = 0.42f;

        while (elapsed < inTime)
        {
            elapsed += Time.unscaledDeltaTime;
            _clearanceGroup.alpha = Mathf.Lerp(0.08f, target, Smooth01(elapsed / inTime));
            yield return null;
        }

        _clearanceGroup.alpha = target;
        _gameplayStatusRoutine = null;
    }

    private IEnumerator MenuGlitchRoutine(bool rare)
    {
        if (_menuStackRect == null)
            yield break;

        Vector2 basePosition = _menuStackBasePosition;
        float offset = rare ? 3f : 1.4f;

        if (_menuStackGroup != null)
            _menuStackGroup.alpha = rare ? 0.92f : 0.84f;

        _menuStackRect.anchoredPosition = basePosition + new Vector2(offset, 0f);
        yield return new WaitForSecondsRealtime(0.035f);
        _menuStackRect.anchoredPosition = basePosition + new Vector2(-offset * 0.65f, 0f);
        yield return new WaitForSecondsRealtime(0.045f);
        _menuStackRect.anchoredPosition = basePosition;

        if (rare)
            ShowAlert("Аномалия сигнала", RetentionAlertType.Anomaly);

        _glitchRoutine = null;
    }

    private void TriggerSystemReaction(bool rare)
    {
        if (_currentMode != RetentionSceneMode.MainMenu || _menuStackRect == null)
            return;

        if (_glitchRoutine != null)
            StopCoroutine(_glitchRoutine);

        _glitchRoutine = StartCoroutine(MenuGlitchRoutine(rare));
    }

    private void UpdateAmbientRoutine()
    {
        if (_currentMode == RetentionSceneMode.MainMenu || _currentMode == RetentionSceneMode.Quiz)
        {
            if (_ambientRoutine == null)
                _ambientRoutine = StartCoroutine(AmbientRoutine());
            return;
        }

        if (_ambientRoutine != null)
        {
            StopCoroutine(_ambientRoutine);
            _ambientRoutine = null;
        }

        if (_menuStackGroup != null)
            _menuStackGroup.alpha = 1f;
    }

    private static void EnsureOutline(Image image, Color color, Vector2 distance)
    {
        if (image == null)
            return;

        Outline outline = image.GetComponent<Outline>();
        if (outline == null)
            outline = image.gameObject.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static void ApplyPanelTextStyle(TMP_Text title, TMP_Text value)
    {
        if (title != null)
        {
            title.fontSize = 14f;
            title.color = new Color(0.62f, 1f, 0.88f, 0.74f);
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.characterSpacing = 2f;
            SetTextRect(title, new Vector2(20f, 43f), new Vector2(-20f, -8f));
        }

        if (value != null)
        {
            value.fontSize = 19.5f;
            value.enableAutoSizing = true;
            value.fontSizeMin = 17f;
            value.fontSizeMax = 19.5f;
            value.color = new Color(0.9f, 0.98f, 0.96f, 0.9f);
            value.enableWordWrapping = false;
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.characterSpacing = 0f;
            SetTextRect(value, new Vector2(20f, 10f), new Vector2(-20f, -30f));
        }
    }

    private void EnsureMenuTextRefs()
    {
        EnsureMenuTextPair("DailyProtocolWidget", ref _protocolTitleText, "DailyProtocolTitle", ref _protocolValueText, "DailyProtocolValue");
        EnsureMenuTextPair("RotatingMessageWidget", ref _systemTitleText, "RotatingMessageTitle", ref _systemMessageText, "RotatingMessageValue");
        EnsureMenuTextPair("LoginStreakWidget", ref _streakTitleText, "LoginStreakTitle", ref _streakText, "LoginStreakValue");
    }

    private void EnsureMenuWidgetDecoration()
    {
        EnsureWidgetDecoration("DailyProtocolWidget");
        EnsureWidgetDecoration("RotatingMessageWidget");
        EnsureWidgetDecoration("LoginStreakWidget");
    }

    private void EnsureAlertDecoration(RetentionAlertType type)
    {
        if (alertRect == null)
            return;

        Color accent = GetAccentColor(type);
        float topAlpha = _currentMode == RetentionSceneMode.Result ? 0.13f : 0.22f;
        float bottomAlpha = _currentMode == RetentionSceneMode.Result ? 0.06f : 0.12f;
        float sideAlpha = _currentMode == RetentionSceneMode.Result ? 0.22f : 0.32f;
        CreateLineIfMissing(alertRect, "AlertSignalTop", new Vector2(0.08f, 1f), new Vector2(0.92f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -1f), new Vector2(0f, 1f), new Color(accent.r, accent.g, accent.b, topAlpha));
        CreateLineIfMissing(alertRect, "AlertSignalBottom", new Vector2(0.18f, 0f), new Vector2(0.82f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(1f, 0.72f, 0.28f, bottomAlpha));
        CreateLineIfMissing(alertRect, "AlertSignalLeft", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(2f, 18f), new Color(accent.r, accent.g, accent.b, sideAlpha));
    }

    private void EnsureWidgetDecoration(string widgetName)
    {
        GameObject widget = FindChildGameObject(widgetName);
        if (widget == null)
            return;

        RectTransform rect = widget.GetComponent<RectTransform>();
        if (rect == null)
            return;

        CreateLineIfMissing(rect, "SignalTop", new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, 1f), new Vector2(0f, -1f), new Vector2(0f, 1f), new Color(0.62f, 1f, 0.88f, 0.2f));
        CreateLineIfMissing(rect, "SignalBottom", new Vector2(0.25f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(1f, 0.72f, 0.28f, 0.13f));
        CreateLineIfMissing(rect, "SignalNode", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(18f, 2f), new Color(0.62f, 1f, 0.88f, 0.24f));
    }

    private static void CreateLineIfMissing(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            RectTransform existingRect = existing.GetComponent<RectTransform>();
            if (existingRect != null)
            {
                existingRect.anchorMin = anchorMin;
                existingRect.anchorMax = anchorMax;
                existingRect.pivot = pivot;
                existingRect.anchoredPosition = anchoredPosition;
                existingRect.sizeDelta = sizeDelta;
            }

            Image existingImage = existing.GetComponent<Image>();
            if (existingImage != null)
                existingImage.color = color;

            return;
        }

        GameObject lineObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform lineRect = lineObject.GetComponent<RectTransform>();
        lineRect.SetParent(parent, false);
        lineRect.anchorMin = anchorMin;
        lineRect.anchorMax = anchorMax;
        lineRect.pivot = pivot;
        lineRect.anchoredPosition = anchoredPosition;
        lineRect.sizeDelta = sizeDelta;

        Image image = lineObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private void EnsureMenuTextPair(string widgetName, ref TMP_Text title, string titleName, ref TMP_Text value, string valueName)
    {
        GameObject widget = FindChildGameObject(widgetName);
        if (widget == null)
            return;

        RectTransform parent = widget.GetComponent<RectTransform>();
        if (parent == null)
            return;

        if (title == null)
            title = CreateRuntimeText(parent, titleName, true);

        if (value == null)
            value = CreateRuntimeText(parent, valueName, false);
    }

    private TMP_Text CreateRuntimeText(RectTransform parent, string objectName, bool title)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = TextAlignmentOptions.Left;
        text.text = string.Empty;

        if (title)
        {
            text.fontSize = 14.5f;
            text.fontStyle = FontStyles.Bold;
            text.color = new Color(0.62f, 1f, 0.88f, 0.74f);
            SetTextRect(text, new Vector2(20f, 43f), new Vector2(-20f, -8f));
        }
        else
        {
            text.fontSize = 19.5f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 17f;
            text.fontSizeMax = 19.5f;
            text.fontStyle = FontStyles.Normal;
            text.color = new Color(0.9f, 0.98f, 0.96f, 0.9f);
            SetTextRect(text, new Vector2(20f, 10f), new Vector2(-20f, -30f));
        }

        return text;
    }

    private void AutoHideEmptyMenuWidgets()
    {
        if (_currentMode != RetentionSceneMode.MainMenu)
            return;

        HideEmptyDirectMenuChildren();
    }

    private void HideEmptyDirectMenuChildren()
    {
        if (menuStack == null)
            return;

        for (int i = 0; i < menuStack.transform.childCount; i++)
        {
            Transform child = menuStack.transform.GetChild(i);
            if (child == null)
                continue;

            bool knownWidget = child.name.Contains("DailyProtocolWidget") || child.name.Contains("RotatingMessageWidget") || child.name.Contains("LoginStreakWidget");
            bool visible = knownWidget && HasVisibleWidgetText(child);
            child.gameObject.SetActive(visible);
        }
    }

    private static bool HasVisibleWidgetText(Transform widget)
    {
        if (widget == null)
            return false;

        TMP_Text[] texts = widget.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null && texts[i].gameObject.activeSelf && HasText(texts[i]))
                return true;
        }

        return false;
    }

    private static bool HasText(TMP_Text text)
    {
        return text != null && !string.IsNullOrEmpty(text.text) && text.text.Trim().Length > 0;
    }

    private TMP_Text FindTextIfNeeded(TMP_Text current, string objectName)
    {
        if (current != null)
            return current;

        Transform child = FindDeep(transform, objectName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private GameObject FindChildGameObject(string objectName)
    {
        Transform child = FindDeep(transform, objectName);
        return child != null ? child.gameObject : null;
    }

    private static Transform FindDeep(Transform root, string objectName)
    {
        if (root == null)
            return null;

        if (root.name == objectName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform result = FindDeep(root.GetChild(i), objectName);
            if (result != null)
                return result;
        }

        return null;
    }

    private static void SetTextRect(TMP_Text text, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (text == null)
            return;

        RectTransform rect = text.GetComponent<RectTransform>();
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void SetTextActive(TMP_Text text, bool active)
    {
        if (text != null)
            text.gameObject.SetActive(active);
    }

    private static string CompactAlertMessage(string message, RetentionAlertType type)
    {
        if (type == RetentionAlertType.HiddenProfile)
            return "Скрытый протокол добавлен в архив";

        return CompactLine(message, 38);
    }

    private static string SimplifyMenuMessage(string message)
    {
        if (string.IsNullOrEmpty(message))
            return string.Empty;

        string lower = message.ToLowerInvariant();
        if (lower.Contains("архив предыдущих проверок"))
            return "Архив проверок синхронизирован";

        if (lower.Contains("сравнивает текущую реакцию"))
            return "Сверка реакции с архивом";

        if (lower.Contains("повторная проверка"))
            return "Рекомендован повторный протокол";

        if (lower.Contains("некоторые протоколы"))
            return "Протоколы обновляются ежедневно";

        if (lower.Contains("скрытый анализатор"))
            return "Скрытый анализ активен";

        if (lower.Contains("аномалия:"))
            return "Аномалия внутренней сверки";

        if (lower.Contains("протокол не был объявлен"))
            return "Закрытый протокол наблюдает";

        if (lower.Contains("несовпадение профиля"))
            return "Архив переиндексирует профиль";

        if (lower.Contains("ночной протокол"))
            return "Ночной протокол активен";

        if (lower.Contains("ночная смена"))
            return "Ночная смена зафиксировала сдвиг";

        if (lower.Contains("скрытый режим анализа"))
            return "Скрытый режим анализа включен";

        if (lower.Contains("тихий контур"))
            return "Тихий контур наблюдения активен";

        return message;
    }

    private static string CompactLine(string message, int maxLength)
    {
        if (string.IsNullOrEmpty(message))
            return string.Empty;

        string compact = message.Replace("\n", " ");
        if (compact.Length > maxLength)
            compact = compact.Substring(0, maxLength - 3) + "...";

        return compact;
    }

    private static string BuildDailyProtocolLine(RetentionSessionState state)
    {
        string title = string.IsNullOrEmpty(state.dailyProtocol.title) ? "Активен" : state.dailyProtocol.title;
        string description = SimplifyProtocolDescription(state.dailyProtocol.description);

        if (string.IsNullOrEmpty(description))
            return CompactLine(title, 34);

        return CompactLine(title + " · " + description, 34);
    }

    private static string BuildStreakLine(int streakDays)
    {
        int safeDays = Mathf.Max(1, streakDays);
        return safeDays + " " + GetDayWord(safeDays) + " наблюдения";
    }

    private static string SimplifyProtocolDescription(string description)
    {
        if (string.IsNullOrEmpty(description))
            return string.Empty;

        string text = description.ToLowerInvariant();
        if (text.Contains("манипулятор"))
            return "поиск манипуляций";

        if (text.Contains("паттерн"))
            return "анализ паттернов";

        if (text.Contains("эмоцион"))
            return "эмоциональный контроль";

        if (text.Contains("архив"))
            return "сверка архива";

        if (text.Contains("нестандарт"))
            return "скрытая сверка";

        return CompactLine(description, 20);
    }

    private static string GetDayWord(int value)
    {
        int lastTwo = value % 100;
        if (lastTwo >= 11 && lastTwo <= 14)
            return "дней";

        switch (value % 10)
        {
            case 1:
                return "день";
            case 2:
            case 3:
            case 4:
                return "дня";
            default:
                return "дней";
        }
    }

    private static string BuildRiskLabel(int suspicionIndex)
    {
        if (suspicionIndex >= 70)
            return "HIGH";

        if (suspicionIndex >= 42)
            return "MED";

        return "LOW";
    }

    private static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private static string GetCaption(RetentionAlertType type)
    {
        switch (type)
        {
            case RetentionAlertType.Night:
                return "NIGHT PROTOCOL";
            case RetentionAlertType.Anomaly:
                return "ANOMALY";
            case RetentionAlertType.HiddenProfile:
                return "ARCHIVE UPDATED";
            case RetentionAlertType.Rare:
                return "SECURE SIGNAL";
            default:
                return "SYSTEM NOTICE";
        }
    }

    private static Color GetAccentColor(RetentionAlertType type)
    {
        switch (type)
        {
            case RetentionAlertType.Night:
                return new Color(0.55f, 0.72f, 1f, 0.95f);
            case RetentionAlertType.Anomaly:
                return new Color(1f, 0.45f, 0.48f, 0.95f);
            case RetentionAlertType.HiddenProfile:
                return new Color(0.72f, 1f, 0.82f, 0.95f);
            case RetentionAlertType.Rare:
                return new Color(0.45f, 1f, 0.86f, 0.95f);
            default:
                return new Color(0.72f, 0.88f, 0.88f, 0.92f);
        }
    }
}
