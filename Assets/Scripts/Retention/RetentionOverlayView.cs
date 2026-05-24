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
    private string _lastSystemMessage;

    private void Awake()
    {
        CacheRefs();
        HideAlertImmediate();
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
    }

    public void SetSessionState(RetentionSessionState state)
    {
        CacheRefs();
        _lastState = state;

        if (_protocolTitleText != null)
            _protocolTitleText.text = "DAILY PROTOCOL";

        if (_protocolValueText != null)
            _protocolValueText.text = state.dailyProtocol.description;

        if (_systemTitleText != null)
            _systemTitleText.text = "SYSTEM SIGNAL";

        if (_memoryTitleText != null)
            _memoryTitleText.gameObject.SetActive(false);

        if (_memoryText != null)
            _memoryText.gameObject.SetActive(false);

        if (_streakTitleText != null)
            _streakTitleText.text = "CONTINUITY";

        if (_streakText != null)
            _streakText.text = "Observation: " + state.streakDays + "d";

        ApplySecurityText();
    }

    public void SetSystemMessage(string message, bool rare)
    {
        CacheRefs();

        if (_systemMessageText == null || string.IsNullOrEmpty(message))
            return;

        if (message == _lastSystemMessage)
            return;

        _lastSystemMessage = message;
        _systemMessageText.text = CompactLine(message, 58);
        _systemMessageText.color = rare ? new Color(0.77f, 0.98f, 0.94f, 0.96f) : new Color(0.74f, 0.86f, 0.86f, 0.88f);

        if (_messagePulseRoutine != null)
            StopCoroutine(_messagePulseRoutine);

        _messagePulseRoutine = StartCoroutine(PulseText(_systemMessageText, rare));
    }

    public void ShowAlert(string message, RetentionAlertType type)
    {
        CacheRefs();

        if (alertGroup == null || _alertText == null || string.IsNullOrEmpty(message))
            return;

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
        _alertText.color = new Color(0.95f, 0.98f, 0.97f, 0.96f);

        if (scanlineImage != null)
            scanlineImage.color = new Color(accent.r, accent.g, accent.b, _currentMode == RetentionSceneMode.MainMenu ? 0.012f : 0.004f);

        alertGroup.gameObject.SetActive(true);
        alertGroup.alpha = 0f;

        Vector2 basePosition = alertRect != null ? alertRect.anchoredPosition : Vector2.zero;
        Vector2 slideFrom = basePosition + GetToastSlideOffset();
        if (alertRect != null)
            alertRect.anchoredPosition = slideFrom;

        float elapsed = 0f;
        const float inTime = 0.22f;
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

        float hold = _currentMode == RetentionSceneMode.MainMenu ? 2.4f : 2f;
        yield return new WaitForSecondsRealtime(hold);

        elapsed = 0f;
        const float outTime = 0.22f;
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
        _suspicionText = FindTextIfNeeded(_suspicionText, "SuspicionValue");
        _observationText = FindTextIfNeeded(_observationText, "ObservationValue");
        _alertText = FindTextIfNeeded(_alertText, "RareAlertValue");
        _alertCaptionText = FindTextIfNeeded(_alertCaptionText, "RareAlertCaption");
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
        _menuStackRect.anchoredPosition = new Vector2(24f, -24f);
        _menuStackRect.sizeDelta = new Vector2(330f, 196f);

        VerticalLayoutGroup vertical = menuStack.GetComponent<VerticalLayoutGroup>();
        if (vertical != null)
        {
            vertical.spacing = 8f;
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

            elements[i].preferredHeight = 52f;
            elements[i].minHeight = 48f;
        }

        Image[] images = menuStack.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject.name == "AccentBar")
            {
                images[i].color = new Color(0.58f, 1f, 0.86f, 0.42f);
                RectTransform accentRect = images[i].GetComponent<RectTransform>();
                if (accentRect != null)
                    accentRect.sizeDelta = new Vector2(2f, 0f);
            }
            else
            {
                images[i].color = new Color(0.012f, 0.024f, 0.03f, 0.38f);
                EnsureOutline(images[i], new Color(0.56f, 1f, 0.86f, 0.12f), new Vector2(1f, -1f));
            }
        }

        ApplyPanelTextStyle(_protocolTitleText, _protocolValueText);
        ApplyPanelTextStyle(_systemTitleText, _systemMessageText);
        ApplyPanelTextStyle(_streakTitleText, _streakText);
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
            _clearanceRect.anchoredPosition = new Vector2(-24f, -20f);
            _clearanceRect.sizeDelta = new Vector2(154f, 64f);
            SetClearanceAlpha(0.72f, new Color(0.015f, 0.026f, 0.032f, 0.72f));
            SetTextActive(_clearanceTitleText, false);
            SetTextActive(_suspicionText, true);
            SetTextActive(_observationText, true);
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
            _clearanceText.text = _lastState.clearanceCode;
            _clearanceText.fontSize = 22f;
            _clearanceText.alignment = TextAlignmentOptions.Left;
            _clearanceText.enableWordWrapping = false;
            _clearanceText.overflowMode = TextOverflowModes.Ellipsis;
            _clearanceText.color = new Color(0.94f, 1f, 0.96f, 0.98f);
            SetTextRect(_clearanceText, new Vector2(14f, 27f), new Vector2(-78f, -8f));

            if (_suspicionText != null)
            {
                _suspicionText.text = "RISK " + BuildRiskLabel(_lastState.suspicionIndex);
                _suspicionText.fontSize = 10f;
                _suspicionText.alignment = TextAlignmentOptions.Right;
                _suspicionText.enableWordWrapping = false;
                _suspicionText.overflowMode = TextOverflowModes.Ellipsis;
                _suspicionText.color = new Color(0.72f, 0.94f, 0.88f, 0.92f);
                SetTextRect(_suspicionText, new Vector2(54f, 36f), new Vector2(-12f, -10f));
            }

            if (_observationText != null)
            {
                _observationText.text = "OBS ACTIVE";
                _observationText.fontSize = 9f;
                _observationText.alignment = TextAlignmentOptions.Left;
                _observationText.enableWordWrapping = false;
                _observationText.overflowMode = TextOverflowModes.Ellipsis;
                _observationText.color = new Color(0.62f, 0.82f, 0.84f, 0.86f);
                SetTextRect(_observationText, new Vector2(14f, 9f), new Vector2(-12f, -40f));
            }
        }
    }

    private void ApplyAlertLayout(RetentionAlertType type)
    {
        if (alertRect == null)
            return;

        if (_currentMode == RetentionSceneMode.Result)
        {
            alertRect.anchorMin = new Vector2(0.5f, 0f);
            alertRect.anchorMax = new Vector2(0.5f, 0f);
            alertRect.pivot = new Vector2(0.5f, 0f);
            alertRect.anchoredPosition = new Vector2(0f, 28f);
            alertRect.sizeDelta = new Vector2(420f, 50f);
        }
        else if (_currentMode == RetentionSceneMode.Quiz)
        {
            alertRect.anchorMin = new Vector2(0.5f, 0f);
            alertRect.anchorMax = new Vector2(0.5f, 0f);
            alertRect.pivot = new Vector2(0.5f, 0f);
            alertRect.anchoredPosition = new Vector2(0f, 26f);
            alertRect.sizeDelta = new Vector2(500f, 52f);
        }
        else
        {
            alertRect.anchorMin = new Vector2(1f, 1f);
            alertRect.anchorMax = new Vector2(1f, 1f);
            alertRect.pivot = new Vector2(1f, 1f);
            alertRect.anchoredPosition = new Vector2(-24f, -24f);
            alertRect.sizeDelta = new Vector2(330f, 52f);
        }

        if (alertGroup != null)
        {
            alertGroup.blocksRaycasts = false;
            alertGroup.interactable = false;
        }

        if (_alertImage != null)
        {
            _alertImage.color = new Color(0.014f, 0.026f, 0.032f, _currentMode == RetentionSceneMode.MainMenu ? 0.56f : 0.66f);
            EnsureOutline(_alertImage, new Color(0.64f, 1f, 0.9f, 0.16f), new Vector2(1f, -1f));
        }

        if (_alertCaptionText != null)
        {
            _alertCaptionText.fontSize = 9f;
            _alertCaptionText.alignment = TextAlignmentOptions.Center;
            _alertCaptionText.enableWordWrapping = false;
            _alertCaptionText.overflowMode = TextOverflowModes.Ellipsis;
            SetTextRect(_alertCaptionText, new Vector2(16f, alertRect.sizeDelta.y - 20f), new Vector2(-16f, -6f));
        }

        if (_alertText != null)
        {
            _alertText.fontSize = _currentMode == RetentionSceneMode.Result ? 13f : 14f;
            _alertText.alignment = TextAlignmentOptions.Center;
            _alertText.enableWordWrapping = false;
            _alertText.overflowMode = TextOverflowModes.Ellipsis;
            SetTextRect(_alertText, new Vector2(16f, 8f), new Vector2(-16f, -21f));
        }
    }

    private Vector2 GetToastSlideOffset()
    {
        if (_currentMode == RetentionSceneMode.MainMenu)
            return new Vector2(18f, 0f);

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
            EnsureOutline(_clearanceImage, new Color(0.7f, 1f, 0.9f, 0.14f), new Vector2(1f, -1f));
        }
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
            title.fontSize = 8.5f;
            title.color = new Color(0.58f, 1f, 0.86f, 0.72f);
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.characterSpacing = 6f;
            SetTextRect(title, new Vector2(14f, 32f), new Vector2(-14f, -6f));
        }

        if (value != null)
        {
            value.fontSize = 12f;
            value.color = new Color(0.88f, 0.96f, 0.95f, 0.9f);
            value.enableWordWrapping = false;
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.characterSpacing = 0f;
            SetTextRect(value, new Vector2(14f, 9f), new Vector2(-14f, -25f));
        }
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

        return CompactLine(message, 72);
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
