using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class RetentionOverlayViewFallback
{
    public static GameObject Create()
    {
        GameObject canvasObject = new GameObject("RetentionOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(RetentionOverlayView));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        GameObject safeRoot = CreateRect("SafeArea", canvasRect);
        safeRoot.AddComponent<RetentionSafeArea>();

        GameObject menuStack = CreateRect("MenuStack", safeRoot.GetComponent<RectTransform>());
        RectTransform menuRect = menuStack.GetComponent<RectTransform>();
        menuRect.anchorMin = new Vector2(0f, 1f);
        menuRect.anchorMax = new Vector2(0f, 1f);
        menuRect.pivot = new Vector2(0f, 1f);
        menuRect.anchoredPosition = new Vector2(24f, -24f);
        menuRect.sizeDelta = new Vector2(560f, 340f);
        VerticalLayoutGroup layout = menuStack.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandHeight = false;

        CreateWidget(menuRect, "DailyProtocolWidget", "DailyProtocolTitle", "ПРОТОКОЛ ДНЯ", "DailyProtocolValue", "Система обновляет регламент.");
        CreateWidget(menuRect, "RotatingMessageWidget", "RotatingMessageTitle", "СИСТЕМА", "RotatingMessageValue", "Система наблюдения активна.");
        CreateWidget(menuRect, "MemoryWidget", "MemoryTitle", "АРХИВ", "MemoryValue", "Архив ожидает первичную проверку.");
        CreateWidget(menuRect, "LoginStreakWidget", "LoginStreakTitle", "СЕРИЯ", "LoginStreakValue", "Наблюдение непрерывно: 1 день");

        GameObject clearance = CreateWidget(safeRoot.GetComponent<RectTransform>(), "SecurityClearanceWidget", "ClearanceTitle", "ДОПУСК", "ClearanceValue", "Допуск: C2");
        RectTransform clearanceRect = clearance.GetComponent<RectTransform>();
        clearanceRect.anchorMin = new Vector2(1f, 1f);
        clearanceRect.anchorMax = new Vector2(1f, 1f);
        clearanceRect.pivot = new Vector2(1f, 1f);
        clearanceRect.anchoredPosition = new Vector2(-24f, -24f);
        clearanceRect.sizeDelta = new Vector2(420f, 150f);
        CreateText(clearanceRect, "SuspicionValue", "Индекс подозрения: 42%", 18f, new Vector2(16f, 45f), new Vector2(-16f, 20f));
        CreateText(clearanceRect, "ObservationValue", "Статус наблюдения: активен", 16f, new Vector2(16f, 8f), new Vector2(-16f, 54f));

        GameObject alert = CreateRect("RareAlertWidget", safeRoot.GetComponent<RectTransform>());
        alert.AddComponent<CanvasGroup>();
        Image alertImage = alert.AddComponent<Image>();
        alertImage.color = new Color(0.02f, 0.05f, 0.06f, 0.92f);
        alertImage.raycastTarget = false;
        RectTransform alertRect = alert.GetComponent<RectTransform>();
        alertRect.anchorMin = new Vector2(0.5f, 1f);
        alertRect.anchorMax = new Vector2(0.5f, 1f);
        alertRect.pivot = new Vector2(0.5f, 1f);
        alertRect.anchoredPosition = new Vector2(0f, -22f);
        alertRect.sizeDelta = new Vector2(740f, 128f);
        CreateText(alertRect, "RareAlertCaption", "СИСТЕМНОЕ СООБЩЕНИЕ", 16f, new Vector2(18f, 92f), new Vector2(-18f, 12f));
        CreateText(alertRect, "RareAlertValue", "Система наблюдения активна.", 22f, new Vector2(18f, 16f), new Vector2(-18f, 42f));

        GameObject scanline = CreateRect("ScanlineVeil", canvasRect);
        Image scanlineImage = scanline.AddComponent<Image>();
        scanlineImage.color = new Color(0.2f, 0.9f, 0.8f, 0.03f);
        scanlineImage.raycastTarget = false;

        return canvasObject;
    }

    private static GameObject CreateWidget(RectTransform parent, string name, string titleName, string title, string valueName, string value)
    {
        GameObject widget = CreateRect(name, parent);
        Image image = widget.AddComponent<Image>();
        image.color = new Color(0.015f, 0.035f, 0.04f, 0.82f);
        image.raycastTarget = false;
        LayoutElement layout = widget.AddComponent<LayoutElement>();
        layout.preferredHeight = 76f;

        RectTransform rect = widget.GetComponent<RectTransform>();
        CreateText(rect, titleName, title, 14f, new Vector2(14f, 45f), new Vector2(-14f, 8f));
        CreateText(rect, valueName, value, 19f, new Vector2(14f, 10f), new Vector2(-14f, 35f));
        return widget;
    }

    private static TMP_Text CreateText(RectTransform parent, string name, string value, float fontSize, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject textObject = CreateRect(name, parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.offsetMin = offsetMin;
        rect.offsetMax = -offsetMax;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = new Color(0.78f, 0.92f, 0.92f, 1f);
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateRect(string name, RectTransform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return obj;
    }
}
